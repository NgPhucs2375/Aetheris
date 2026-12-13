// UpdateExchangeRatesCommand.cs
using System.Text.Json;
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Application.Settings.Commands.UpdateExchangeRates;

public sealed record UpdateExchangeRatesCommand(IReadOnlyList<ExchangeRateDto> Rates) : IRequest<Unit>;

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
        var rates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var rate in request.Rates)
        {
            var code = rate.Currency.Trim().ToUpperInvariant();
            if (code == "VND" || rate.RateToVnd <= 0m)
            {
                continue;
            }

            rates[code] = rate.RateToVnd;
        }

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