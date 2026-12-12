using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Ledger.Queries.ExportTransactionsExcel;

public sealed record ExcelFileDto(string FileName, string Base64);

public sealed record ExportTransactionsExcelQuery(int Year, int Month)
    : IRequest<ExcelFileDto>;

public sealed class ExportTransactionsExcelQueryValidator : AbstractValidator<ExportTransactionsExcelQuery>
{
    public ExportTransactionsExcelQueryValidator()
    {
        RuleFor(query => query.Year).InclusiveBetween(1900, 2200);
        RuleFor(query => query.Month).InclusiveBetween(1, 12);
    }
}

public sealed class ExportTransactionsExcelQueryHandler
    : IRequestHandler<ExportTransactionsExcelQuery, ExcelFileDto>
{
    private readonly IApplicationDbContext _context;

    public ExportTransactionsExcelQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ExcelFileDto> Handle(
        ExportTransactionsExcelQuery request,
        CancellationToken cancellationToken)
    {
        var from = new DateTime(request.Year, request.Month, 1);
        var to = from.AddMonths(1);

        var transactions = await _context.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.Wallet)
            .Include(transaction => transaction.Category)
            .Where(transaction => transaction.TransactionDate >= from
                                  && transaction.TransactionDate < to)
            .OrderBy(transaction => transaction.TransactionDate)
            .Select(transaction => new
            {
                transaction.TransactionDate,
                transaction.Type,
                CategoryName = transaction.Category!.Name,
                WalletName = transaction.Wallet!.Name,
                WalletCurrency = transaction.Wallet!.Currency,
                transaction.Amount,
                transaction.Note,
                transaction.IsRecurring,
                transaction.RecurrenceUnit,
                RecurrenceInterval = transaction.RecurrenceInterval ?? 1,
                transaction.IsAdjustment
            })
            .ToListAsync(cancellationToken);

        string[] headers =
        [
            "Thời gian", "Loại", "Danh mục", "Ví", "Số tiền", "Ghi chú", "Định kỳ", "Điều chỉnh"
        ];

        var rows = new List<IReadOnlyList<object?>>();

        foreach (var transaction in transactions)
        {
            var recurrence = transaction.IsRecurring
                ? (transaction.RecurrenceUnit switch
                {
                    "daily" => "Hàng ngày",
                    "weekly" => "Hàng tuần",
                    "monthly" => "Hàng tháng",
                    "yearly" => "Hàng năm",
                    _ => "Định kỳ"
                }) + (transaction.RecurrenceInterval > 1 ? $" x{transaction.RecurrenceInterval}" : string.Empty)
                : string.Empty;

            rows.Add(new object?[]
            {
                transaction.TransactionDate.ToString("dd/MM/yyyy HH:mm"),
                transaction.Type == TransactionType.Income ? "Thu nhập" : "Chi tiêu",
                transaction.CategoryName,
                transaction.WalletName,
                transaction.Amount,
                transaction.Note ?? string.Empty,
                recurrence,
                transaction.IsAdjustment ? "Có" : string.Empty
            });
        }

        var rates = await WorkspaceSettings.GetExchangeRatesAsync(_context, cancellationToken);
        decimal RateFor(string currency) => rates.GetValueOrDefault(currency.ToUpperInvariant(), 1m);

        var income = transactions
            .Where(transaction => transaction.Type == TransactionType.Income)
            .Sum(transaction => transaction.Amount * RateFor(transaction.WalletCurrency));
        var expense = transactions
            .Where(transaction => transaction.Type == TransactionType.Expense)
            .Sum(transaction => transaction.Amount * RateFor(transaction.WalletCurrency));

        rows.Add(Array.Empty<object?>());
        rows.Add(new object?[] { string.Empty, string.Empty, string.Empty, string.Empty, income, "Tổng thu quy đổi VND trong tháng", string.Empty, string.Empty });
        rows.Add(new object?[] { string.Empty, string.Empty, string.Empty, string.Empty, expense, "Tổng chi quy đổi VND trong tháng", string.Empty, string.Empty });

        var bytes = XlsxWriter.Build("Giao dich", headers, rows);
        var fileName = $"giao-dich-{request.Year:D4}-{request.Month:D2}.xlsx";
        return new ExcelFileDto(fileName, Convert.ToBase64String(bytes));
    }
}
