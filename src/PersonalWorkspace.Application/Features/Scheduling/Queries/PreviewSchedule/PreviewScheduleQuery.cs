using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Common.Models;
using PersonalWorkspace.Application.DTOs;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.Scheduling.Queries.PreviewSchedule;

public sealed record PreviewScheduleQuery(
    int HorizonDays = 7,
    int MaxSearchMillis = 500) : IRequest<SchedulePreviewDto>;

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

    public async Task<SchedulePreviewDto> Handle(
        PreviewScheduleQuery request,
        CancellationToken cancellationToken)
    {
        var activeTasks = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(task => !task.IsDeleted
                           && task.Status != TaskStatus.Completed
                           && task.Status != TaskStatus.Cancelled)
            .OrderByDescending(task => task.Priority)
            .ThenBy(task => task.DueDate)
            .ToListAsync(cancellationToken);

        var hasUnscheduledTasks = activeTasks.Any(t =>
            t.Status == TaskStatus.Backlog || t.Status == TaskStatus.Overdue);

        if (!hasUnscheduledTasks)
        {
            return new SchedulePreviewDto(true, [], [], null);
        }

        var workHoursSetting = await _context.SystemSettings.FindAsync(["WorkHoursJson"], cancellationToken);
        var workHoursJson = workHoursSetting?.Value is { Length: > 0 } configured
            ? configured
            : WorkspaceSettings.DefaultWorkHoursJson;

        var workHours = DeserializeWorkHours(workHoursJson);

        var rangeStartUtc = DateTime.UtcNow;
        var horizonDays = Math.Clamp(request.HorizonDays, 1, 30);
        var rangeEndUtc = DateTime.SpecifyKind(
            DateTime.Today.AddDays(horizonDays),
            DateTimeKind.Local).ToUniversalTime();

        var taskItems = activeTasks.Select(task =>
        {
            var isFixed = (task.Status == TaskStatus.Scheduled || task.Status == TaskStatus.InProgress)
                          && task.ScheduledStart.HasValue
                          && task.ScheduledEnd.HasValue;

            return new SchedulableTaskItem(
                task.Id,
                task.Priority,
                task.EstimatedMinutes,
                ToUtc(task.DueDate),
                isFixed ? ToUtc(task.ScheduledStart) : null,
                isFixed ? ToUtc(task.ScheduledEnd) : null);
        }).ToList();

        var solverRequest = new ScheduleSolverRequest(
            taskItems,
            workHours,
            rangeStartUtc,
            rangeEndUtc,
            Math.Clamp(request.MaxSearchMillis, 50, 5000));

        var result = _scheduler.Solve(solverRequest);

        return new SchedulePreviewDto(
            result.Success,
            result.Assignments
                .Select(a => new ScheduleAssignmentDto(
                    a.TaskId,
                    a.ScheduledStartUtc,
                    a.ScheduledEndUtc))
                .ToList(),
            result.UnscheduledTaskIds,
            result.WarningMessage);
    }

    private static DateTime? ToUtc(DateTime? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        return value.Value.Kind switch
        {
            DateTimeKind.Utc => value.Value,
            DateTimeKind.Local => value.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Local).ToUniversalTime()
        };
    }

    private static List<WorkHourSlot> DeserializeWorkHours(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<WorkHourSlot>>(json, WorkHoursOptions) ?? [];
        }
        catch (JsonException)
        {
            return JsonSerializer.Deserialize<List<WorkHourSlot>>(
                WorkspaceSettings.DefaultWorkHoursJson, WorkHoursOptions) ?? [];
        }
    }
}