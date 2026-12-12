// ExportTransactionsExcelQueryValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Ledger.Queries.ExportTransactionsExcel;

public sealed class ExportTransactionsExcelQueryValidator : AbstractValidator<ExportTransactionsExcelQuery>
{
    public ExportTransactionsExcelQueryValidator()
    {
        RuleFor(query => query.Year).InclusiveBetween(1900, 2200);
        RuleFor(query => query.Month).InclusiveBetween(1, 12);
    }
}