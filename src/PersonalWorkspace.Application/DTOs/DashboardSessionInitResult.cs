namespace PersonalWorkspace.Application.DTOs;

public sealed record DashboardSessionInitResult(
    int NewlyOverdueTasksCount,
    int DueRecurringCount,
    int UpcomingRemindersCount);