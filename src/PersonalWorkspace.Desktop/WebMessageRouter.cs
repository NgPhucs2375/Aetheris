using System.Text.Json;
using System.Text.Json.Serialization;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application.Backup.Commands.CreateBackup;
using PersonalWorkspace.Application.Backup.Commands.RestoreBackup;
using PersonalWorkspace.Application.Backup.Queries.InspectBackup;
using PersonalWorkspace.Application.Categories.Commands.CreateCategory;
using PersonalWorkspace.Application.Categories.Commands.DeleteCategory;
using PersonalWorkspace.Application.Categories.Commands.UpdateCategory;
using PersonalWorkspace.Application.Categories.Queries.GetCategories;
using PersonalWorkspace.Application.Categories.Queries.GetCategorySpendingSummary;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Dashboard.Commands.InitializeDashboardSession;
using PersonalWorkspace.Application.Dashboard.Queries.GetDashboardSummary;
using PersonalWorkspace.Application.Dashboard.Queries.GetFinancialHealthPulse;
using PersonalWorkspace.Application.Dashboard.Queries.GetTodayFocus;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Application.Goals.Queries.GetGoalsSummary;
using PersonalWorkspace.Application.Goals.Commands.ContributeGoal;
using PersonalWorkspace.Application.Goals.Commands.CreateGoal;
using PersonalWorkspace.Application.Goals.Commands.DeleteGoal;
using PersonalWorkspace.Application.Goals.Commands.UpdateGoal;
using PersonalWorkspace.Application.Goals.Queries.GetGoals;
using PersonalWorkspace.Application.Ledger.Commands.SetLedgerLock;
using PersonalWorkspace.Application.Ledger.Queries.ExportTransactionsExcel;
using PersonalWorkspace.Application.Ledger.Queries.GetLedgerLockState;
using PersonalWorkspace.Application.Ledger.Queries.GetLedgerMonthlySummary;
using PersonalWorkspace.Application.Features.Licensing;
using PersonalWorkspace.Application.Templates.Commands.ApplyLedgerBatchTemplates;
using PersonalWorkspace.Application.Templates.Commands.ApplyLedgerTemplate;
using PersonalWorkspace.Application.Templates.Commands.CreateLedgerTemplate;
using PersonalWorkspace.Application.Templates.Commands.DeleteLedgerTemplate;
using PersonalWorkspace.Application.Templates.Commands.UpdateLedgerTemplate;
using PersonalWorkspace.Application.Templates.Queries.GetLedgerTemplates;
using PersonalWorkspace.Application.Templates.Queries.GetPendingLedgerTemplatesForMonth;
using PersonalWorkspace.Application.ScheduleTasks.Commands.CreateTask;
using PersonalWorkspace.Application.ScheduleTasks.Commands.DeleteTask;
using PersonalWorkspace.Application.ScheduleTasks.Commands.RescheduleTask;
using PersonalWorkspace.Application.ScheduleTasks.Commands.TransitionTask;
using PersonalWorkspace.Application.ScheduleTasks.Commands.UpdateTask;
using PersonalWorkspace.Application.ScheduleTasks.Queries.GetTasks;
using PersonalWorkspace.Application.ScheduleTasks.Queries.GetTaskTags;
using PersonalWorkspace.Application.Scheduling.Commands.ApplySchedule;
using PersonalWorkspace.Application.Scheduling.Queries.GetDailyTimeBlocking;
using PersonalWorkspace.Application.Scheduling.Queries.GetScheduleOverview;
using PersonalWorkspace.Application.Scheduling.Queries.GetUpcomingReminders;
using PersonalWorkspace.Application.Scheduling.Queries.GetTaskDetail;
using PersonalWorkspace.Application.Scheduling.Queries.PreviewSchedule;
using PersonalWorkspace.Application.Settings.Commands.ResetSettingsToDefault;
using PersonalWorkspace.Application.Settings.Commands.UpdateExchangeRates;
using PersonalWorkspace.Application.Settings.Commands.UpdateVaultAutoLock;
using PersonalWorkspace.Application.Settings.Commands.UpdateVaultRoot;
using PersonalWorkspace.Application.Settings.Commands.UpdateWorkHours;
using PersonalWorkspace.Application.Settings.Queries.GetSettings;
using PersonalWorkspace.Application.Settings.Queries.GetSystemDiagnostics;
using PersonalWorkspace.Application.Transactions.Commands.CreateTransaction;
using PersonalWorkspace.Application.Transactions.Commands.DeleteTransaction;
using PersonalWorkspace.Application.Transactions.Commands.ExecuteRecurringTransaction;
using PersonalWorkspace.Application.Transactions.Commands.UpdateTransaction;
using PersonalWorkspace.Application.Transactions.Queries.GetTransactions;
using PersonalWorkspace.Application.Transactions.Queries.GetUpcomingRecurring;
using PersonalWorkspace.Application.VaultDocuments.Commands.ChangeVaultMasterPassword;
using PersonalWorkspace.Application.VaultDocuments.Commands.ImportDocument;
using PersonalWorkspace.Application.VaultDocuments.Commands.ManageDocument;
using PersonalWorkspace.Application.VaultDocuments.Commands.SetupVaultMasterPassword;
using PersonalWorkspace.Application.VaultDocuments.Queries.ExportDocument;
using PersonalWorkspace.Application.VaultDocuments.Queries.GetVaultDocuments;
using PersonalWorkspace.Application.VaultDocuments.Queries.GetVaultSummary;
using PersonalWorkspace.Application.VaultDocuments.Queries.GetDocumentAssociations;
using PersonalWorkspace.Application.VaultDocuments.Queries.PreviewDocument;
using PersonalWorkspace.Application.VaultDocuments.Queries.SearchVault;
using PersonalWorkspace.Application.VaultDocuments.Queries.UnlockVault;
using PersonalWorkspace.Application.VaultDocuments.Queries.VerifyVaultIntegrity;
using PersonalWorkspace.Application.Wallets.Commands.ArchiveWallet;
using PersonalWorkspace.Application.Wallets.Commands.CreateWallet;
using PersonalWorkspace.Application.Wallets.Commands.DeleteWallet;
using PersonalWorkspace.Application.Wallets.Commands.UpdateWallet;
using PersonalWorkspace.Application.Wallets.Commands.TransferBetweenWallets;
using PersonalWorkspace.Application.Wallets.Commands.AdjustWalletBalance;
using PersonalWorkspace.Application.Wallets.Queries.GetWallets;
using PersonalWorkspace.Application.Wallets.Queries.GetWalletOverview;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using Photino.NET;

namespace PersonalWorkspace.Desktop;

internal sealed record EnvelopeResponse(string? RequestId, bool Success, object? Data, IReadOnlyList<string> Errors);

internal static class WebMessageRouter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly JsonSerializerOptions ResponseOptions = CreateResponseOptions();

    private static JsonSerializerOptions CreateResponseOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new UtcDateTimeJsonConverter());
        return options;
    }

    public static string Handle(string message, IServiceProvider services, PhotinoWindow? window = null)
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

            // Hộp thoại native phải chạy trên UI thread, trước Task.Run (tránh deadlock Invoke).
            if (action == "dialog.pickfolder")
            {
                if (window is null)
                {
                    throw new InvalidOperationException(
                        "Chọn thư mục chỉ khả dụng trong ứng dụng desktop.");
                }

                string? defaultPath = null;
                using (var scope = services.CreateScope())
                {
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                    defaultPath = mediator.Send(new GetSettingsQuery()).GetAwaiter().GetResult().VaultRootPath;
                }

                var picked = window.ShowOpenFolder("Chọn thư mục lưu Kho tài liệu", defaultPath);
                var folder = picked.Length > 0 ? picked[0] : null;
                return Serialize(new EnvelopeResponse(requestId, true, new { path = folder }, []));
            }

            if (action == "dialog.pickbackup")
            {
                if (window is null)
                {
                    throw new InvalidOperationException(
                        "Chọn tệp sao lưu chỉ khả dụng trong ứng dụng desktop.");
                }

                var defaultBackupDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "PersonalWorkspace",
                    "Backups");
                Directory.CreateDirectory(defaultBackupDir);

                var picked = window.ShowOpenFile(
                    "Chọn tệp sao lưu (.zip)",
                    defaultBackupDir,
                    multiSelect: false,
                    filters: [("Backup Archive", ["*.zip"])]);
                var filePath = picked.Length > 0 ? picked[0] : null;
                return Serialize(new EnvelopeResponse(requestId, true, new { path = filePath }, []));
            }

            var data = Task.Run(() => DispatchAsync(action, payloadJson, services)).GetAwaiter().GetResult();

            return Serialize(new EnvelopeResponse(requestId, true, data, []));
        }
        catch (FluentValidation.ValidationException validationException)
        {
            var errors = validationException.Errors
                .Select(e => e.ErrorMessage)
                .Distinct()
                .ToList();
            return Serialize(new EnvelopeResponse(requestId, false, null, errors));
        }
        catch (BusinessRuleException businessException)
        {
            return Serialize(new EnvelopeResponse(requestId, false, null, [businessException.Message]));
        }
        catch (Exception exception)
        {
            AppLogger.Error($"Unhandled router error for request {requestId ?? "unknown"}", exception);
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
                    version = scope.ServiceProvider.GetRequiredService<IVaultCryptoService>().Version(),
                    appVersion = typeof(WebMessageRouter).Assembly.GetName().Version?.ToString(3) ?? "1.2.0",
                    logDirectory = AppLogger.LogDirectory
                };

            case "license.status":
                return await mediator.Send(new GetLicenseStatusQuery());

            case "license.activate":
                return await mediator.Send(new ActivateLicenseCommand(Payload<ActivateLicensePayload>(payloadJson).LicenseKey));

            case "license.deactivate":
                return await mediator.Send(new DeactivateLicenseCommand());

            case "dashboard.init":
                return await mediator.Send(new InitializeDashboardSessionCommand());

            case "dashboard.summary":
                {
                    var payload = payloadJson == "null"
                        ? new DashboardPeriodPayload(null, null)
                        : Payload<DashboardPeriodPayload>(payloadJson);
                    return await mediator.Send(new GetDashboardSummaryQuery(payload.Year, payload.Month));
                }

            case "dashboard.focus":
                return await mediator.Send(new GetTodayFocusQuery());

            case "dashboard.pulse":
                {
                    var payload = payloadJson == "null"
                        ? new DashboardPeriodPayload(null, null)
                        : Payload<DashboardPeriodPayload>(payloadJson);
                    return await mediator.Send(new GetFinancialHealthPulseQuery(payload.Year, payload.Month));
                }

            case "wallets.list":
                return await mediator.Send(new GetWalletsQuery());

            case "wallets.overview":
                {
                    var payload = Payload<TransactionsListPayload>(payloadJson);
                    return await mediator.Send(new GetWalletOverviewQuery(payload.Year, payload.Month));
                }

            case "wallets.create":
                {
                    var payload = Payload<CreateWalletPayload>(payloadJson);
                    return await mediator.Send(new CreateWalletCommand(
                        payload.Name,
                        payload.Balance,
                        string.IsNullOrWhiteSpace(payload.Currency) ? "VND" : payload.Currency));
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

            case "wallets.transfer":
                {
                    var payload = Payload<WalletTransferPayload>(payloadJson);
                    return await mediator.Send(new TransferBetweenWalletsCommand(
                        payload.SourceWalletId,
                        payload.DestinationWalletId,
                        payload.Amount,
                        payload.ExchangeRate,
                        payload.TransactionDate,
                        payload.Note));
                }

            case "wallets.adjust":
                {
                    var payload = Payload<WalletAdjustmentPayload>(payloadJson);
                    return await mediator.Send(new AdjustWalletBalanceCommand(
                        payload.WalletId,
                        payload.ActualBalance,
                        payload.Note));
                }

            case "categories.list":
                return await mediator.Send(new GetCategoriesQuery());

            case "categories.create":
                return await mediator.Send(Payload<CreateCategoryCommand>(payloadJson));

            case "categories.update":
                {
                    var payload = Payload<UpdateCategoryPayload>(payloadJson);
                    return await mediator.Send(new UpdateCategoryCommand(
                        payload.Id,
                        payload.Name,
                        payload.MonthlyLimit,
                        payload.ColorHex));
                }

            case "categories.delete":
                return await mediator.Send(new DeleteCategoryCommand(Payload<IdPayload>(payloadJson).Id));

            case "categories.spending":
                {
                    var payload = Payload<TransactionsListPayload>(payloadJson);
                    return await mediator.Send(
                        new GetCategorySpendingSummaryQuery(payload.Year, payload.Month));
                }

            case "transactions.list":
                {
                    var payload = Payload<TransactionsListPayload>(payloadJson);
                    return await mediator.Send(new GetTransactionsQuery(payload.Year, payload.Month));
                }

            case "transactions.exportxlsx":
                {
                    var payload = Payload<TransactionsListPayload>(payloadJson);
                    return await mediator.Send(
                        new ExportTransactionsExcelQuery(payload.Year, payload.Month));
                }

            case "transactions.create":
                {
                    var payload = Payload<CreateTransactionPayload>(payloadJson);
                    return await mediator.Send(new CreateTransactionCommand(
                        payload.WalletId,
                        payload.CategoryId,
                        payload.Amount,
                        payload.Type,
                        payload.TransactionDate,
                        payload.Note,
                        payload.AttachmentDocId,
                        payload.IsRecurring,
                        ParseRecurrenceUnit(payload.RecurrenceUnit),
                        payload.RecurrenceInterval,
                        payload.NextDueDate,
                        payload.IsAdjustment));
                }

            case "transactions.executeRecurring":
                {
                    var payload = Payload<RecurringExecutionPayload>(payloadJson);
                    return await mediator.Send(
                        new ExecuteRecurringTransactionCommand(payload.TransactionId, payload.ActualDate));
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
                        ParseRecurrenceUnit(payload.RecurrenceUnit),
                        payload.RecurrenceInterval,
                        payload.NextDueDate,
                        payload.IsAdjustment));
                }

            case "transactions.delete":
                return await mediator.Send(new DeleteTransactionCommand(Payload<IdPayload>(payloadJson).Id));

            case "transactions.upcoming":
                {
                    var payload = Payload<UpcomingPayload>(payloadJson);
                    return await mediator.Send(new GetUpcomingRecurringQuery(payload.Days));
                }

            case "vault.list":
                return await mediator.Send(new GetVaultDocumentsQuery());

            case "vault.summary":
                return await mediator.Send(new GetVaultSummaryQuery());

            case "vault.associations":
                return await mediator.Send(
                    new GetDocumentAssociationsQuery(Payload<IdPayload>(payloadJson).Id));

            case "vault.setuppassword":
                return await mediator.Send(new SetupVaultMasterPasswordCommand(Payload<PasswordPayload>(payloadJson).Password));

            case "vault.changepassword":
                {
                    var payload = Payload<ChangePasswordPayload>(payloadJson);
                    return await mediator.Send(new ChangeVaultMasterPasswordCommand(payload.CurrentPassword, payload.NewPassword));
                }

            case "vault.import":
                return await mediator.Send(Payload<ImportDocumentCommand>(payloadJson));

            case "vault.export":
                return await mediator.Send(Payload<ExportDocumentQuery>(payloadJson));

            case "vault.update":
                {
                    var payload = Payload<UpdateDocumentPayload>(payloadJson);
                    return await mediator.Send(new UpdateDocumentCommand(payload.Id, payload.Title, payload.Tags, payload.Folder));
                }

            case "vault.archive":
                return await mediator.Send(new ArchiveDocumentCommand(Payload<IdPayload>(payloadJson).Id));

            case "vault.purge":
                return await mediator.Send(new PurgeDocumentCommand(Payload<IdPayload>(payloadJson).Id));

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

            case "vault.openexternal":
                {
                    var payload = Payload<PreviewPayload>(payloadJson);
                    var preview = await mediator.Send(new PreviewDocumentQuery(payload.Id, payload.Password));

                    var safeName = Path.GetFileName(preview.FileName);
                    if (string.IsNullOrWhiteSpace(safeName))
                    {
                        safeName = "document.bin";
                    }

                    var ext = Path.GetExtension(safeName).ToLowerInvariant();
                    string[] blockedExtensions =
                    [
                        ".exe", ".bat", ".cmd", ".ps1", ".psm1", ".vbs", ".vbe", ".js", ".jse",
                        ".wsf", ".wsh", ".hta", ".lnk", ".msi", ".msp", ".scr", ".com", ".pif",
                        ".dll", ".cpl", ".reg", ".inf"
                    ];
                    if (blockedExtensions.Contains(ext))
                    {
                        throw new BusinessRuleException(
                            DomainErrorCode.ExecutableFileBlocked,
                            $"Không cho phép mở trực tiếp tệp thực thi ({ext}) vì lý do bảo mật.");
                    }

                    var baseDir = Path.Combine(Path.GetTempPath(), "PersonalWorkspace", "open");
                    Directory.CreateDirectory(baseDir);
                    foreach (var stale in Directory.EnumerateDirectories(baseDir))
                    {
                        try
                        {
                            if (Directory.GetLastWriteTimeUtc(stale) < DateTime.UtcNow.AddHours(-24))
                            {
                                Directory.Delete(stale, recursive: true);
                            }
                        }
                        catch (IOException)
                        {
                            // File đang mở bởi ứng dụng khác — bỏ qua dọn dẹp.
                        }
                    }

                    var folder = Path.Combine(baseDir, Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(folder);
                    var path = Path.Combine(folder, safeName);
                    await File.WriteAllBytesAsync(
                        path,
                        Convert.FromBase64String(preview.Base64),
                        CancellationToken.None);

                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = path,
                        UseShellExecute = true
                    });

                    return new { path };
                }

            case "tasks.list":
                return await mediator.Send(new GetTasksQuery());

            case "tasks.tags":
                return await mediator.Send(new GetTaskTagsQuery());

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
                        payload.RemindMinutesBefore,
                        payload.ScheduledStart,
                        payload.ScheduledEnd));
                }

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

            case "tasks.transition":
                {
                    var payload = Payload<TransitionTaskPayload>(payloadJson);
                    return await mediator.Send(new TransitionTaskCommand(
                        payload.Id,
                        payload.Action,
                        payload.ScheduledStart,
                        payload.ScheduledEnd));
                }

            case "tasks.reschedule":
                {
                    var payload = Payload<RescheduleTaskPayload>(payloadJson);
                    return await mediator.Send(new RescheduleTaskCommand(
                        payload.Id,
                        payload.ScheduledStart,
                        payload.ScheduledEnd));
                }

            case "tasks.delete":
                return await mediator.Send(new DeleteTaskCommand(Payload<IdPayload>(payloadJson).Id));

            case "schedule.preview":
                return await mediator.Send(new PreviewScheduleQuery());

            case "schedule.overview":
                return await mediator.Send(new GetScheduleOverviewQuery());

            case "schedule.daily":
                {
                    var payload = Payload<DailyTimeBlockingPayload>(payloadJson);
                    return await mediator.Send(new GetDailyTimeBlockingQuery(payload.Date));
                }

            case "schedule.reminders":
                {
                    var payload = Payload<ReminderWindowPayload>(payloadJson);
                    return await mediator.Send(new GetUpcomingRemindersQuery(payload.WindowMinutes));
                }

            case "tasks.detail":
                return await mediator.Send(
                    new GetTaskDetailQuery(Payload<IdPayload>(payloadJson).Id));

            case "schedule.apply":
                {
                    var payload = Payload<ApplySchedulePayload>(payloadJson);
                    return await mediator.Send(new ApplyScheduleCommand(payload.Assignments ?? []));
                }

            case "goals.list":
                return await mediator.Send(new GetGoalsQuery());

            case "goals.summary":
                return await mediator.Send(new GetGoalsSummaryQuery());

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

            case "goals.contribute":
                {
                    var payload = Payload<ContributeGoalPayload>(payloadJson);
                    return await mediator.Send(new ContributeGoalCommand(payload.Id, payload.AmountDelta));
                }

            case "goals.delete":
                return await mediator.Send(new DeleteGoalCommand(Payload<IdPayload>(payloadJson).Id));

            case "settings.get":
                return await mediator.Send(new GetSettingsQuery());

            case "settings.diagnostics":
                return await mediator.Send(new GetSystemDiagnosticsQuery());

            case "settings.reset":
                return await mediator.Send(new ResetSettingsToDefaultCommand());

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

            case "settings.vaultroot.update":
                {
                    var payload = Payload<UpdateVaultRootPayload>(payloadJson);
                    return await mediator.Send(
                        new UpdateVaultRootCommand(payload.Path ?? string.Empty, payload.MigrateExisting ?? true));
                }

            case "settings.vaultautolock.update":
                {
                    var payload = Payload<VaultAutoLockPayload>(payloadJson);
                    return await mediator.Send(new UpdateVaultAutoLockCommand(payload.Minutes));
                }

            case "backup.create":
                return await mediator.Send(new CreateBackupCommand());

            case "backup.inspect":
                return await mediator.Send(new InspectBackupQuery(Payload<BackupArchivePayload>(payloadJson).ZipFilePath));

            case "backup.restore":
                await mediator.Send(new RestoreBackupCommand(Payload<BackupArchivePayload>(payloadJson).ZipFilePath));
                return new { restored = true };

            case "templates.list":
                return await mediator.Send(new GetLedgerTemplatesQuery());

            case "templates.pending":
                {
                    var payload = Payload<TransactionsListPayload>(payloadJson);
                    return await mediator.Send(
                        new GetPendingLedgerTemplatesForMonthQuery(payload.Year, payload.Month));
                }

            case "templates.applyBatch":
                {
                    var payload = Payload<ApplyTemplateBatchPayload>(payloadJson);
                    return await mediator.Send(new ApplyLedgerBatchTemplatesCommand(
                        payload.TemplateIds,
                        payload.Year,
                        payload.Month));
                }

            case "templates.create":
                {
                    var payload = Payload<CreateTemplatePayload>(payloadJson);
                    return await mediator.Send(new CreateLedgerTemplateCommand(
                        payload.Name,
                        payload.Type,
                        payload.WalletId,
                        payload.CategoryId,
                        payload.Amount,
                        payload.DayOfMonth,
                        payload.Note));
                }

            case "templates.update":
                {
                    var payload = Payload<UpdateTemplatePayload>(payloadJson);
                    return await mediator.Send(new UpdateLedgerTemplateCommand(
                        payload.Id,
                        payload.Name,
                        payload.Type,
                        payload.WalletId,
                        payload.CategoryId,
                        payload.Amount,
                        payload.DayOfMonth,
                        payload.Note));
                }

            case "templates.delete":
                return await mediator.Send(new DeleteLedgerTemplateCommand(Payload<IdPayload>(payloadJson).Id));

            case "templates.apply":
                return await mediator.Send(new ApplyTemplateCommand(Payload<IdPayload>(payloadJson).Id));
            case "ledger.lockstate":
                return await mediator.Send(new GetLedgerLockStateQuery());

            case "ledger.monthlysummary":
                {
                    var payload = Payload<TransactionsListPayload>(payloadJson);
                    return await mediator.Send(
                        new GetLedgerMonthlySummaryQuery(payload.Year, payload.Month));
                }

            case "ledger.setlock":
                return await mediator.Send(new SetLedgerLockCommand(
                    Payload<LedgerLockPayload>(payloadJson).LockedMonth));

            default:
                throw new InvalidOperationException($"Unknown action '{action}'.");
        }
    }

    private static RecurrenceUnit? ParseRecurrenceUnit(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        return Enum.TryParse<RecurrenceUnit>(raw.Trim(), ignoreCase: true, out var unit)
            ? unit
            : null;
    }

    private static T Payload<T>(string json)
    {
        return JsonSerializer.Deserialize<T>(json, JsonOptions)
               ?? throw new InvalidOperationException("Payload không hợp lệ.");
    }

    private static string Serialize(EnvelopeResponse response)
    {
        return JsonSerializer.Serialize(response, ResponseOptions);
    }

    // Ngày giờ trong DB về với Kind=Unspecified (ticks UTC); phải trả về UI dạng UTC
    // có hậu tố "Z" để dayjs chuyển đúng sang giờ địa phương.
    private sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.GetDateTime();
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            var utc = value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
            };
            writer.WriteStringValue(utc);
        }
    }

    private sealed record DashboardPeriodPayload(int? Year, int? Month);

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
        int? RemindMinutesBefore = null,
        DateTime? ScheduledStart = null,
        DateTime? ScheduledEnd = null);

    private sealed record TransitionTaskPayload(
        Guid Id,
        string Action,
        DateTime? ScheduledStart,
        DateTime? ScheduledEnd);

    private sealed record RescheduleTaskPayload(
        Guid Id,
        DateTime ScheduledStart,
        DateTime ScheduledEnd);

    private sealed record ApplySchedulePayload(List<ScheduleAssignmentDto>? Assignments);

    private sealed record UpdateWalletPayload(Guid Id, string Name, string Currency);

    private sealed record ArchiveWalletPayload(Guid Id, bool Archived);

    private sealed record WalletTransferPayload(
        Guid SourceWalletId,
        Guid DestinationWalletId,
        decimal Amount,
        decimal? ExchangeRate,
        DateTime? TransactionDate,
        string? Note);

    private sealed record WalletAdjustmentPayload(Guid WalletId, decimal ActualBalance, string? Note);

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
        DateTime? NextDueDate = null,
        bool IsAdjustment = false);

    private sealed record CreateTransactionPayload(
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
        DateTime? NextDueDate = null,
        bool IsAdjustment = false);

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

    private sealed record ContributeGoalPayload(Guid Id, decimal AmountDelta);

    private sealed record UpcomingPayload(int Days);

    private sealed record RecurringExecutionPayload(Guid TransactionId, DateTime? ActualDate);

    private sealed record DailyTimeBlockingPayload(DateTime Date);

    private sealed record ReminderWindowPayload(int WindowMinutes);

    private sealed record ApplyTemplateBatchPayload(
        IReadOnlyList<Guid>? TemplateIds,
        int? Year,
        int? Month);

    private sealed record PasswordPayload(string Password);

    private sealed record ActivateLicensePayload(string LicenseKey);

    private sealed record ChangePasswordPayload(string CurrentPassword, string NewPassword);

    private sealed record PreviewPayload(Guid Id, string Password);

    private sealed record SearchVaultPayload(string Query);

    private sealed record WorkHoursPayload(List<WorkPeriodDto>? Periods);

    private sealed record ExchangeRatesPayload(List<ExchangeRateDto>? Rates);

    private sealed record UpdateVaultRootPayload(string? Path, bool? MigrateExisting);

    private sealed record VaultAutoLockPayload(int Minutes);

    private sealed record BackupArchivePayload(string ZipFilePath);

    private sealed record CreateTemplatePayload(
        string Name,
        TransactionType Type,
        Guid WalletId,
        Guid CategoryId,
        decimal Amount,
        string? Note,
        int DayOfMonth);

    private sealed record UpdateTemplatePayload(
        Guid Id,
        string Name,
        TransactionType Type,
        Guid WalletId,
        Guid CategoryId,
        decimal Amount,
        string? Note,
        int DayOfMonth);

    private sealed record LedgerLockPayload(string? LockedMonth);
}