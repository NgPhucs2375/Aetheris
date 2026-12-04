using System.Text.Json;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application.Categories.Commands.CreateCategory;
using PersonalWorkspace.Application.Categories.Queries.GetCategories;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Dashboard.Queries.GetDashboardSummary;
using PersonalWorkspace.Application.ScheduleTasks.Commands.CreateTask;
using PersonalWorkspace.Application.ScheduleTasks.Commands.TransitionTask;
using PersonalWorkspace.Application.ScheduleTasks.Queries.GetTasks;
using PersonalWorkspace.Application.Scheduling.Commands.ApplySchedule;
using PersonalWorkspace.Application.Scheduling.Commands.PreviewSchedule;
using PersonalWorkspace.Application.Transactions.Commands.CreateTransaction;
using PersonalWorkspace.Application.Transactions.Queries.GetTransactions;
using PersonalWorkspace.Application.VaultDocuments.Commands.ImportDocument;
using PersonalWorkspace.Application.VaultDocuments.Queries.ExportDocument;
using PersonalWorkspace.Application.VaultDocuments.Queries.GetVaultDocuments;
using PersonalWorkspace.Application.Wallets.Commands.CreateWallet;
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
                        payload.DueDate));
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
        DateTime? DueDate);

    private sealed record TransitionTaskPayload(
        Guid Id,
        string Action,
        DateTime? ScheduledStart,
        DateTime? ScheduledEnd);

    private sealed record ApplySchedulePayload(List<ScheduleAssignmentDto>? Assignments);
}
