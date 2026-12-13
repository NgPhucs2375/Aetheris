using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Application.ScheduleTasks.Commands.MarkOverdueTasks;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.Dashboard.Commands.InitializeDashboardSession;

public sealed record InitializeDashboardSessionCommand : IRequest<DashboardSessionInitResult>;

public sealed class InitializeDashboardSessionCommandHandler
    : IRequestHandler<InitializeDashboardSessionCommand, DashboardSessionInitResult>
{
    private readonly IApplicationDbContext _context;
    private readonly IMediator _mediator;

    public InitializeDashboardSessionCommandHandler(
        IApplicationDbContext context,
        IMediator mediator)
    {
        _context = context;
        _mediator = mediator;
    }

    public async Task<DashboardSessionInitResult> Handle(
        InitializeDashboardSessionCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Cập nhật trạng thái các công việc quá hạn
        var newlyOverdueCount = await _mediator.Send(new MarkOverdueTasksCommand(), cancellationToken);

        var now = DateTime.Now;

        // 2. Đếm số giao dịch định kỳ đã đến hoặc quá ngày NextDueDate
        var dueRecurringCount = await _context.Transactions
            .AsNoTracking()
            .CountAsync(t => !t.IsDeleted
                             && t.IsRecurring
                             && t.NextDueDate != null
                             && t.NextDueDate <= now
                             && !t.Wallet!.IsArchived,
                cancellationToken);

        // 3. Đếm số công việc có nhắc hẹn trong vòng 60 phút tới
        var reminderHorizon = now.AddMinutes(60);
        var taskCandidates = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.RemindMinutesBefore != null
                        && t.Status != TaskStatus.Completed
                        && t.Status != TaskStatus.Cancelled
                        && (t.ScheduledStart != null || t.DueDate != null))
            .Select(t => new
            {
                TargetTime = t.ScheduledStart ?? t.DueDate!.Value,
                RemindMinutes = t.RemindMinutesBefore!.Value
            })
            .ToListAsync(cancellationToken);

        var upcomingRemindersCount = taskCandidates.Count(c =>
        {
            var remindAt = c.TargetTime.AddMinutes(-c.RemindMinutes);
            return remindAt >= now.AddMinutes(-5) && remindAt <= reminderHorizon;
        });

        return new DashboardSessionInitResult(
            newlyOverdueCount,
            dueRecurringCount,
            upcomingRemindersCount);
    }
}