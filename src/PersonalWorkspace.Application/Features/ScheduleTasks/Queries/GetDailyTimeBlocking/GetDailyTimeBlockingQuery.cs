using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Common.Models;
using PersonalWorkspace.Application.DTOs;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.Scheduling.Queries.GetDailyTimeBlocking;

public sealed record GetDailyTimeBlockingQuery(DateTime Date) : IRequest<DailyTimeBlockingDto>;

public sealed class GetDailyTimeBlockingQueryHandler
    : IRequestHandler<GetDailyTimeBlockingQuery, DailyTimeBlockingDto>
{
    private static readonly JsonSerializerOptions WorkHoursOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IApplicationDbContext _context;

    public GetDailyTimeBlockingQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DailyTimeBlockingDto> Handle(
        GetDailyTimeBlockingQuery request,
        CancellationToken cancellationToken)
    {
        var dayStart = request.Date.Date;
        var dayEnd = dayStart.AddDays(1);

        var workHoursSetting = await _context.SystemSettings.FindAsync(["WorkHoursJson"], cancellationToken);
        var workHoursJson = workHoursSetting?.Value is { Length: > 0 } configured
            ? configured
            : WorkspaceSettings.DefaultWorkHoursJson;

        var totalWorkMinutes = CalculateWorkMinutes(workHoursJson);

        var tasks = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.Status != TaskStatus.Cancelled
                        && t.ScheduledStart != null
                        && t.ScheduledEnd != null
                        && t.ScheduledStart < dayEnd
                        && t.ScheduledEnd > dayStart)
            .OrderBy(t => t.ScheduledStart)
            .Select(t => new ScheduleTaskDto(
                t.Id,
                t.Title,
                t.Description,
                t.Priority,
                t.EstimatedMinutes,
                t.ScheduledStart,
                t.ScheduledEnd,
                t.DueDate,
                t.Status,
                t.Tags,
                t.ParentId,
                t.Parent != null ? t.Parent.Title : null,
                t.DocumentId,
                t.Document != null ? t.Document.Title : null,
                t.RemindMinutesBefore,
                t.Subtasks.Count(s => !s.IsDeleted),
                t.Subtasks.Count(s => !s.IsDeleted && s.Status == TaskStatus.Completed)))
            .ToListAsync(cancellationToken);

        int scheduledMinutes = 0;
        int completedMinutes = 0;

        foreach (var task in tasks)
        {
            var effectiveStart = task.ScheduledStart!.Value < dayStart ? dayStart : task.ScheduledStart.Value;
            var effectiveEnd = task.ScheduledEnd!.Value > dayEnd ? dayEnd : task.ScheduledEnd.Value;
            var minutes = Math.Max(0, (int)(effectiveEnd - effectiveStart).TotalMinutes);

            scheduledMinutes += minutes;
            if (task.Status == TaskStatus.Completed)
            {
                completedMinutes += minutes;
            }
        }

        var freeMinutes = Math.Max(0, totalWorkMinutes - scheduledMinutes);
        var utilization = totalWorkMinutes > 0
            ? Math.Round((decimal)scheduledMinutes * 100m / totalWorkMinutes, 1)
            : 0m;

        return new DailyTimeBlockingDto(
            dayStart,
            totalWorkMinutes,
            scheduledMinutes,
            completedMinutes,
            freeMinutes,
            utilization,
            tasks);
    }

    private static int CalculateWorkMinutes(string json)
    {
        List<WorkHourSlot> slots;
        try
        {
            slots = JsonSerializer.Deserialize<List<WorkHourSlot>>(json, WorkHoursOptions) ?? [];
        }
        catch (JsonException)
        {
            slots = JsonSerializer.Deserialize<List<WorkHourSlot>>(
                WorkspaceSettings.DefaultWorkHoursJson, WorkHoursOptions) ?? [];
        }

        var total = 0;
        foreach (var slot in slots)
        {
            if (TimeSpan.TryParse(slot.Start, out var start)
                && TimeSpan.TryParse(slot.End, out var end)
                && end > start)
            {
                total += (int)(end - start).TotalMinutes;
            }
        }

        return total;
    }
}