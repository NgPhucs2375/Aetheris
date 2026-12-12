using System.Text.Json;
using System.Text.Json.Serialization;
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.Scheduling.Queries.PreviewSchedule;

public sealed record PreviewScheduleQuery(int HorizonDays = 7) : IRequest<SchedulePreviewDto>;

public sealed class PreviewScheduleQueryHandler
    : IRequestHandler<PreviewScheduleQuery, SchedulePreviewDto>
{
    private static readonly JsonSerializerOptions WorkHoursOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IApplicationDbContext _context;
    private readonly ISchedulerService _scheduler;

    public PreviewScheduleQueryHandler(IApplicationDbContext context, ISchedulerService scheduler)
    {
        _context = context;
        _scheduler = scheduler;
    }

    private sealed record WorkPeriod(string Start, string End);

    private sealed record SchedulerAssignment(
        [property: JsonPropertyName("task_id")] string TaskId,
        [property: JsonPropertyName("block_id")] string BlockId,
        [property: JsonPropertyName("start_ms")] long StartMs,
        [property: JsonPropertyName("end_ms")] long EndMs);

    private sealed record SchedulerResult(
        [property: JsonPropertyName("assignments")] List<SchedulerAssignment> Assignments,
        [property: JsonPropertyName("unassigned")] List<string> Unassigned);

    public async Task<SchedulePreviewDto> Handle(
        PreviewScheduleQuery request,
        CancellationToken cancellationToken)
    {
        var backlogTasks = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(task => !task.IsDeleted
                           && (task.Status == TaskStatus.Backlog || task.Status == TaskStatus.Overdue))
            .OrderByDescending(task => task.Priority)
            .ThenBy(task => task.DueDate)
            .ToListAsync(cancellationToken);

        if (backlogTasks.Count == 0)
        {
            return new SchedulePreviewDto([], []);
        }

        var workHoursSetting = await _context.SystemSettings.FindAsync(["WorkHoursJson"], cancellationToken);
        var workHoursJson = workHoursSetting?.Value is { Length: > 0 } configured
            ? configured
            : WorkspaceSettings.DefaultWorkHoursJson;

        var periods = DeserializePeriods(workHoursJson);
        var busyTasks = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(task => !task.IsDeleted
                           && (task.Status == TaskStatus.Scheduled || task.Status == TaskStatus.InProgress)
                           && task.ScheduledStart != null
                           && task.ScheduledEnd != null)
            .ToListAsync(cancellationToken);

        var horizonDays = Math.Clamp(request.HorizonDays, 1, 30);
        var blocks = BuildFreeBlocks(periods, busyTasks, horizonDays);

        var requestJson = JsonSerializer.Serialize(new
        {
            tasks = backlogTasks.Select(task => new
            {
                id = task.Id.ToString(),
                estimated_minutes = task.EstimatedMinutes,
                priority = (int)task.Priority,
                deadline_ms = task.DueDate is null
                    ? (long?)null
                    : new DateTimeOffset(task.DueDate.Value).ToUnixTimeMilliseconds()
            }),
            blocks = blocks.Select(block => new
            {
                id = block.Id,
                start_ms = block.StartMs,
                end_ms = block.EndMs
            })
        });

        var resultJson = _scheduler.ScheduleJson(requestJson);
        var result = JsonSerializer.Deserialize<SchedulerResult>(resultJson)
                     ?? throw new BusinessRuleException(
                         DomainErrorCode.InvalidScheduleRange,
                         "Bộ lập lịch trả về dữ liệu không hợp lệ.");

        return new SchedulePreviewDto(
            result.Assignments
                .Select(assignment => new ScheduleAssignmentDto(
                    assignment.TaskId,
                    assignment.BlockId,
                    assignment.StartMs,
                    assignment.EndMs))
                .ToList(),
            result.Unassigned);
    }

    private static List<WorkPeriod> DeserializePeriods(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<WorkPeriod>>(json, WorkHoursOptions) ?? [];
        }
        catch (JsonException)
        {
            return JsonSerializer.Deserialize<List<WorkPeriod>>(
                WorkspaceSettings.DefaultWorkHoursJson, WorkHoursOptions) ?? [];
        }
    }

    private static List<(string Id, long StartMs, long EndMs)> BuildFreeBlocks(
        List<WorkPeriod> periods,
        List<ScheduleTask> busyTasks,
        int horizonDays)
    {
        var now = DateTime.Now;
        var blocks = new List<(string Id, long StartMs, long EndMs)>();

        for (var day = 0; day < horizonDays; day++)
        {
            var date = DateTime.Today.AddDays(day);
            var busy = busyTasks
                .Where(task => task.ScheduledStart!.Value.Date == date)
                .Select(task => (Start: task.ScheduledStart!.Value, End: task.ScheduledEnd!.Value))
                .OrderBy(interval => interval.Start)
                .ToList();

            foreach (var period in periods)
            {
                if (!TimeSpan.TryParse(period.Start, out var startTime)
                    || !TimeSpan.TryParse(period.End, out var endTime))
                {
                    continue;
                }

                var periodStart = date + startTime;
                var periodEnd = date + endTime;
                if (day == 0 && periodStart < now)
                {
                    periodStart = now;
                }

                if (periodEnd <= periodStart)
                {
                    continue;
                }

                var cursor = periodStart;
                foreach (var interval in busy)
                {
                    if (interval.End <= cursor)
                    {
                        continue;
                    }

                    if (interval.Start >= periodEnd)
                    {
                        break;
                    }

                    if (interval.Start > cursor)
                    {
                        AddBlock(blocks, day, cursor, interval.Start);
                    }

                    if (interval.End > cursor)
                    {
                        cursor = interval.End;
                    }
                }

                if (cursor < periodEnd)
                {
                    AddBlock(blocks, day, cursor, periodEnd);
                }
            }
        }

        return blocks;
    }

    private static void AddBlock(
        List<(string Id, long StartMs, long EndMs)> blocks,
        int day,
        DateTime start,
        DateTime end)
    {
        if ((end - start).TotalMinutes < 1)
        {
            return;
        }

        blocks.Add((
            $"d{day}-b{blocks.Count}",
            new DateTimeOffset(start).ToUnixTimeMilliseconds(),
            new DateTimeOffset(end).ToUnixTimeMilliseconds()));
    }
}