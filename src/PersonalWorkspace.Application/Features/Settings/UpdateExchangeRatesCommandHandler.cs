using System.Text.Json;
using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Application.Settings;

public sealed class UpdateExchangeRatesCommandHandler
    : IRequestHandler<UpdateExchangeRatesCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateExchangeRatesCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateExchangeRatesCommand request, CancellationToken cancellationToken)
    {
        var rates = request.Rates
            .Where(rate => !string.IsNullOrWhiteSpace(rate.Currency)
                           && !rate.Currency.Equals("VND", StringComparison.OrdinalIgnoreCase)
                           && rate.RateToVnd > 0)
            .ToDictionary(
                rate => rate.Currency.Trim().ToUpperInvariant(),
                rate => rate.RateToVnd);

        var json = JsonSerializer.Serialize(rates);

        var setting = await _context.SystemSettings.FindAsync(["ExchangeRatesJson"], cancellationToken);
        if (setting is null)
        {
            _context.SystemSettings.Add(new SystemSetting { Key = "ExchangeRatesJson", Value = json });
        }
        else
        {
            setting.Value = json;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
