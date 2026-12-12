using System.Text.Json;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application.ScheduleTasks.Queries.GetTasks;
using PersonalWorkspace.Application.Transactions.Queries.GetUpcomingRecurring;
using PersonalWorkspace.Domain.Enums;
using Photino.NET;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Desktop;

internal sealed class ReminderService : IDisposable
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(60);

    private readonly PhotinoWindow _window;
    private readonly IServiceProvider _services;
    private readonly HashSet<string> _notifiedKeys = [];
    private readonly Timer _timer;
    private int _checking;

    public ReminderService(PhotinoWindow window, IServiceProvider services)
    {
        _window = window;
        _services = services;
        _timer = new Timer(
            static state => ((ReminderService)state!).Check(),
            this,
            Timeout.InfiniteTimeSpan,
            Timeout.InfiniteTimeSpan);
    }

    public void Start()
    {
        _timer.Change(TimeSpan.FromSeconds(10), CheckInterval);
    }

    public void Dispose()
    {
        _timer.Dispose();
    }

    private void Check()
    {
        if (Interlocked.Exchange(ref _checking, 1) == 1)
        {
            return;
        }

        try
        {
            using var scope = _services.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var now = DateTime.UtcNow;

            if (_notifiedKeys.Count > 2000)
            {
                _notifiedKeys.Clear();
            }

            CheckTaskReminders(mediator, now);
            CheckUpcomingBills(mediator, now);
        }
        catch
        {
            // Nhắc nhở không được làm sập ứng dụng chính.
        }
        finally
        {
            Interlocked.Exchange(ref _checking, 0);
        }
    }

    private void CheckTaskReminders(IMediator mediator, DateTime now)
    {
        var tasks = mediator.Send(new GetTasksQuery()).GetAwaiter().GetResult();
        foreach (var task in tasks)
        {
            if (task.Status is TaskStatus.Completed or TaskStatus.Cancelled)
            {
                continue;
            }

            if (task.ScheduledStart is null || task.RemindMinutesBefore is null)
            {
                continue;
            }

            var startUtc = NormalizeUtc(task.ScheduledStart.Value);
            var remindAt = startUtc.AddMinutes(-task.RemindMinutesBefore.Value);
            if (now < remindAt || now >= startUtc)
            {
                continue;
            }

            var key = $"task:{task.Id}|{startUtc:O}";
            if (!_notifiedKeys.Add(key))
            {
                continue;
            }

            Notify(
                "Nhắc việc",
                $"{task.Title} — bắt đầu lúc {startUtc.ToLocalTime():HH:mm dd/MM}.");
        }
    }

    private void CheckUpcomingBills(IMediator mediator, DateTime now)
    {
        var bills = mediator.Send(new GetUpcomingRecurringQuery(1)).GetAwaiter().GetResult();
        foreach (var bill in bills)
        {
            var dueUtc = NormalizeUtc(bill.DueDate);
            if (dueUtc < now)
            {
                continue;
            }

            var key = $"bill:{bill.TransactionId}|{dueUtc:O}";
            if (!_notifiedKeys.Add(key))
            {
                continue;
            }

            var label = bill.Type == TransactionType.Income ? "khoản thu" : "khoản chi";
            Notify(
                "Nhắc hóa đơn định kỳ",
                $"{bill.CategoryName} {bill.Amount:N0} đ · {bill.WalletName} · {label} đến hạn {dueUtc.ToLocalTime():HH:mm dd/MM}.");
        }
    }

    private static DateTime NormalizeUtc(DateTime value)
    {
        return value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();
    }

    private void Notify(string title, string message)
    {
        try
        {
            var json = JsonSerializer.Serialize(new
            {
                action = "notification.show",
                payload = new { title, message }
            });
            _window.SendWebMessage(json);
        }
        catch
        {
            // Cửa sổ có thể đang đóng; bỏ qua nhắc nhở này.
        }
    }
}
