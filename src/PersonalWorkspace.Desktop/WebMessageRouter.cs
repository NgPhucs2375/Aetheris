using System.Text.Json;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application.Backup;
using PersonalWorkspace.Application.Categories.Commands.CreateCategory;
using PersonalWorkspace.Application.Categories.Commands.UpdateCategory;
using PersonalWorkspace.Application.Categories.Queries.GetCategories;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Dashboard.Queries.GetDashboardSummary;
using PersonalWorkspace.Application.Goals.Commands.CreateGoal;
using PersonalWorkspace.Application.Goals.Commands.UpdateGoal;
using PersonalWorkspace.Application.Goals.Queries.GetGoals;
using PersonalWorkspace.Application.ScheduleTasks.Commands.CreateTask;
using PersonalWorkspace.Application.ScheduleTasks.Commands.TransitionTask;
using PersonalWorkspace.Application.ScheduleTasks.Commands.UpdateTask;
using PersonalWorkspace.Application.ScheduleTasks.Queries.GetTasks;
using PersonalWorkspace.Application.Scheduling.Commands.ApplySchedule;
using PersonalWorkspace.Application.Scheduling.Commands.PreviewSchedule;
using PersonalWorkspace.Application.Settings;
using PersonalWorkspace.Application.Transactions.Commands.CreateTransaction;
using PersonalWorkspace.Application.Transactions.Commands.UpdateTransaction;
using PersonalWorkspace.Application.Transactions.Queries.GetTransactions;
using PersonalWorkspace.Application.Transactions.Queries.GetUpcomingRecurring;
using PersonalWorkspace.Application.VaultDocuments.Commands.ImportDocument;
using PersonalWorkspace.Application.VaultDocuments.Commands.ManageDocument;
using PersonalWorkspace.Application.VaultDocuments.Queries.ExportDocument;
using PersonalWorkspace.Application.VaultDocuments.Queries.GetVaultDocuments;
using PersonalWorkspace.Application.VaultDocuments.Queries.PreviewDocument;
using PersonalWorkspace.Application.VaultDocuments.Queries.SearchVault;
using PersonalWorkspace.Application.VaultDocuments.Queries.UnlockVault;
using PersonalWorkspace.Application.VaultDocuments.Queries.VerifyVaultIntegrity;
using PersonalWorkspace.Application.Wallets.Commands.CreateWallet;
using PersonalWorkspace.Application.Wallets.Commands.DeleteWallet;
using PersonalWorkspace.Application.Wallets.Commands.UpdateWallet;
using PersonalWorkspace.Application.Wallets.Queries.GetWallets;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Desktop;

internal sealed record EnvelopeResponse(string? RequestId, bool Success, object? Data, IReadOnlyList<string> Errors);

internal static class WebMessageRouter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string Handle(string message, IServiceProvider services)
    {
        string? requestId = null;
        try
        {
            using var document = JsonDocument.Parse(message);
            var root = document.RootElement;

            requestId = root.TryGetProperty("requestId", out var idElement) ? idElement.GetString() : null;
            var action = root.TryGetProperty("action", out var actionElement) ? actionElement.GetString() : null;
            var payloadJson = root.TryGetProperty("payload", out var payloadElement)
                ? payloadElement.GetRawText()
                : "{}";

            var data = Task.Run(() => DispatchAsync(action, payloadJson, services)).GetAwaiter().GetResult();

            return Serialize(new EnvelopeResponse(requestId, true, data, []));
        }
        catch (Exception exception)
        {
            return Serialize(new EnvelopeResponse(requestId, false, null, [exception.Message]));
        }
    }

    private static async Task<object?> DispatchAsync(string? action, string payloadJson, IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        switch (action)
        {
            case "system.ping":
                return new
                {
                    pong = true,
                    version = scope.ServiceProvider.GetRequiredService<IVaultCryptoService>().Version()
                };

            case "dashboard.summary":
                return await mediator.Send(new GetDashboardSummaryQuery());

            case "wallets.list":
                return await mediator.Send(new GetWalletsQuery());

            case "wallets.create":
                {
                    var payload = Payload<CreateWalletPayload>(payloadJson);
                    return await mediator.Send(new CreateWalletCommand(
                        payload.Name,
                        payload.Balance,
                        string.IsNullOrWhiteSpace(payload.Currency) ? "VND" : payload.Currency));
                }

            case "categories.list":
                return await mediator.Send(new GetCategoriesQuery());

            case "categories.create":
                return await mediator.Send(Payload<CreateCategoryCommand>(payloadJson));

            case "transactions.list":
                {
                    var payload = Payload<TransactionsListPayload>(payloadJson);
                    return await mediator.Send(new GetTransactionsQuery(payload.Year, payload.Month));
                }

            case "transactions.create":
                return await mediator.Send(Payload<CreateTransactionCommand>(payloadJson));

            case "vault.list":
                return await mediator.Send(new GetVaultDocumentsQuery());

            case "vault.import":
                return await mediator.Send(Payload<ImportDocumentCommand>(payloadJson));

            case "vault.export":
                return await mediator.Send(Payload<ExportDocumentQuery>(payloadJson));

            case "tasks.list":
                return await mediator.Send(new GetTasksQuery());

            case "tasks.create":
                {
                    var payload = Payload<CreateTaskPayload>(payloadJson);
                    return await mediator.Send(new CreateTaskCommand(
                        payload.Title,
                        payload.Description,
                        payload.Priority,
                        payload.EstimatedMinutes,
                        payload.DueDate,
                        payload.Tags,
                        payload.ParentId,
                        payload.DocumentId,
                        payload.RemindMinutesBefore));
                }

            case "tasks.transition":
                {
                    var payload = Payload<TransitionTaskPayload>(payloadJson);
                    return await mediator.Send(new TransitionTaskCommand(
                        payload.Id,
                        payload.Action,
                        payload.ScheduledStart,
                        payload.ScheduledEnd));
                }

            case "schedule.preview":
                return await mediator.Send(new PreviewScheduleQuery());

            case "schedule.apply":
                {
                    var payload = Payload<ApplySchedulePayload>(payloadJson);
                    return await mediator.Send(new ApplyScheduleCommand(payload.Assignments ?? []));
                }

            case "wallets.update":
                {
                    var payload = Payload<UpdateWalletPayload>(payloadJson);
                    return await mediator.Send(new UpdateWalletCommand(payload.Id, payload.Name, payload.Currency));
                }

            case "wallets.archive":
                {
                    var payload = Payload<ArchiveWalletPayload>(payloadJson);
                    return await mediator.Send(new ArchiveWalletCommand(payload.Id, payload.Archived));
                }

            case "wallets.delete":
                return await mediator.Send(new DeleteWalletCommand(Payload<IdPayload>(payloadJson).Id));

            case "categories.update":
                {
                    var payload = Payload<UpdateCategoryPayload>(payloadJson);
                    return await mediator.Send(new UpdateCategoryCommand(
                        payload.Id,
                        payload.Name,
                        payload.MonthlyLimit,
                        payload.ColorHex));
                }

            case "transactions.update":
                {
                    var payload = Payload<UpdateTransactionPayload>(payloadJson);
                    return await mediator.Send(new UpdateTransactionCommand(
                        payload.Id,
                        payload.WalletId,
                        payload.CategoryId,
                        payload.Amount,
                        payload.Type,
                        payload.TransactionDate,
                        payload.Note,
                        payload.AttachmentDocId,
                        payload.IsRecurring,
                        payload.RecurrenceUnit,
                        payload.RecurrenceInterval,
                        payload.NextDueDate));
                }

            case "transactions.delete":
                return await mediator.Send(new DeleteTransactionCommand(Payload<IdPayload>(payloadJson).Id));

            case "vault.update":
                {
                    var payload = Payload<UpdateDocumentPayload>(payloadJson);
                    return await mediator.Send(new UpdateDocumentCommand(payload.Id, payload.Title, payload.Tags, payload.Folder));
                }

            case "vault.archive":
                return await mediator.Send(new ArchiveDocumentCommand(Payload<IdPayload>(payloadJson).Id));

            case "vault.purge":
                return await mediator.Send(new PurgeDocumentCommand(Payload<IdPayload>(payloadJson).Id));

            case "tasks.update":
                {
                    var payload = Payload<UpdateTaskPayload>(payloadJson);
                    return await mediator.Send(new UpdateTaskCommand(
                        payload.Id,
                        payload.Title,
                        payload.Description,
                        payload.Priority,
                        payload.EstimatedMinutes,
                        payload.DueDate,
                        payload.Tags,
                        payload.ParentId,
                        payload.DocumentId,
                        payload.RemindMinutesBefore,
                        payload.ScheduledStart,
                        payload.ScheduledEnd));
                }

            case "tasks.delete":
                return await mediator.Send(new DeleteTaskCommand(Payload<IdPayload>(payloadJson).Id));

            case "goals.list":
                return await mediator.Send(new GetGoalsQuery());

            case "goals.create":
                {
                    var payload = Payload<CreateGoalPayload>(payloadJson);
                    return await mediator.Send(new CreateGoalCommand(
                        payload.Name,
                        payload.TargetAmount,
                        payload.CurrentAmount,
                        payload.Deadline));
                }

            case "goals.update":
                {
                    var payload = Payload<UpdateGoalPayload>(payloadJson);
                    return await mediator.Send(new UpdateGoalCommand(
                        payload.Id,
                        payload.Name,
                        payload.TargetAmount,
                        payload.CurrentAmount,
                        payload.Deadline));
                }

            case "goals.delete":
                return await mediator.Send(new DeleteGoalCommand(Payload<IdPayload>(payloadJson).Id));

            case "transactions.upcoming":
                {
                    var payload = Payload<UpcomingPayload>(payloadJson);
                    return await mediator.Send(new GetUpcomingRecurringQuery(payload.Days));
                }

            case "vault.unlock":
                return await mediator.Send(new UnlockVaultQuery(Payload<PasswordPayload>(payloadJson).Password));

            case "vault.integrity":
                return await mediator.Send(new VerifyVaultIntegrityQuery(Payload<PasswordPayload>(payloadJson).Password));

            case "vault.preview":
                {
                    var payload = Payload<PreviewPayload>(payloadJson);
                    return await mediator.Send(new PreviewDocumentQuery(payload.Id, payload.Password));
                }

            case "vault.search":
                return await mediator.Send(new SearchVaultQuery(Payload<SearchVaultPayload>(payloadJson).Query));

            case "settings.get":
                return await mediator.Send(new GetSettingsQuery());

            case "settings.workhours.update":
                {
                    var payload = Payload<WorkHoursPayload>(payloadJson);
                    return await mediator.Send(new UpdateWorkHoursCommand(payload.Periods ?? []));
                }

            case "settings.exchangerates.update":
                {
                    var payload = Payload<ExchangeRatesPayload>(payloadJson);
                    return await mediator.Send(new UpdateExchangeRatesCommand(payload.Rates ?? []));
                }

            case "backup.create":
                return await mediator.Send(new CreateBackupCommand());

            default:
                throw new InvalidOperationException($"Unknown action '{action}'.");
        }
    }

    private static T Payload<T>(string json)
    {
        return JsonSerializer.Deserialize<T>(json, JsonOptions)
               ?? throw new InvalidOperationException("Payload không hợp lệ.");
    }

    private static string Serialize(EnvelopeResponse response)
    {
        return JsonSerializer.Serialize(response, JsonOptions);
    }

    private sealed record CreateWalletPayload(string Name, decimal Balance, string? Currency);

    private sealed record TransactionsListPayload(int Year, int Month);

    private sealed record CreateTaskPayload(
        string Title,
        string? Description,
        TaskPriority Priority,
        int EstimatedMinutes,
        DateTime? DueDate,
        string? Tags = null,
        Guid? ParentId = null,
        Guid? DocumentId = null,
        int? RemindMinutesBefore = null);

    private sealed record TransitionTaskPayload(
        Guid Id,
        string Action,
        DateTime? ScheduledStart,
        DateTime? ScheduledEnd);

    private sealed record ApplySchedulePayload(List<ScheduleAssignmentDto>? Assignments);

    private sealed record UpdateWalletPayload(Guid Id, string Name, string Currency);

    private sealed record ArchiveWalletPayload(Guid Id, bool Archived);

    private sealed record UpdateCategoryPayload(Guid Id, string Name, decimal? MonthlyLimit, string? ColorHex);

    private sealed record UpdateTransactionPayload(
        Guid Id,
        Guid WalletId,
        Guid CategoryId,
        decimal Amount,
        TransactionType Type,
        DateTime? TransactionDate,
        string? Note,
        Guid? AttachmentDocId = null,
        bool IsRecurring = false,
        string? RecurrenceUnit = null,
        int? RecurrenceInterval = null,
        DateTime? NextDueDate = null);

    private sealed record IdPayload(Guid Id);

    private sealed record UpdateDocumentPayload(Guid Id, string Title, string? Tags, string? Folder = null);

    private sealed record UpdateTaskPayload(
        Guid Id,
        string Title,
        string? Description,
        TaskPriority Priority,
        int EstimatedMinutes,
        DateTime? DueDate,
        string? Tags = null,
        Guid? ParentId = null,
        Guid? DocumentId = null,
        int? RemindMinutesBefore = null,
        DateTime? ScheduledStart = null,
        DateTime? ScheduledEnd = null);

    private sealed record CreateGoalPayload(string Name, decimal TargetAmount, decimal CurrentAmount, DateTime? Deadline);

    private sealed record UpdateGoalPayload(Guid Id, string Name, decimal TargetAmount, decimal CurrentAmount, DateTime? Deadline);

    private sealed record UpcomingPayload(int Days);

    private sealed record PasswordPayload(string Password);

    private sealed record PreviewPayload(Guid Id, string Password);

    private sealed record SearchVaultPayload(string Query);

    private sealed record WorkHoursPayload(List<WorkPeriodDto>? Periods);

    private sealed record ExchangeRatesPayload(List<ExchangeRateDto>? Rates);
}
