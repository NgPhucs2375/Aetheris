using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Common;

internal static class RecurrenceCalculatorHelper
{
    public static DateTime Advance(DateTime from, RecurrenceUnit unit, int interval)
    {
        return unit switch
        {
            RecurrenceUnit.Daily => from.AddDays(interval),
            RecurrenceUnit.Weekly => from.AddDays(7 * interval),
            RecurrenceUnit.Monthly => from.AddMonths(interval),
            RecurrenceUnit.Yearly => from.AddYears(interval),
            _ => throw new BusinessRuleException(
                DomainErrorCode.InvalidScheduleRange,
                "Chu kỳ lặp lại không hợp lệ.")
        };
    }
}