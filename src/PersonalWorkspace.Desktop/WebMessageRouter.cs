using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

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
        var mediator = scope.ServiceProvider.GetRequiredService<MediatR.IMediator>();

        return action switch
        {
            "system.ping" => new
            {
                pong = true,
                version = scope.ServiceProvider
                    .GetRequiredService<PersonalWorkspace.Infrastructure.Native.IVaultCryptoService>()
                    .Version()
            },
            "wallets.list" => await mediator.Send(
                new PersonalWorkspace.Application.Wallets.Queries.GetWallets.GetWalletsQuery()),
            "wallets.create" => await mediator.Send(
                JsonSerializer.Deserialize<PersonalWorkspace.Application.Wallets.Commands.CreateWallet.CreateWalletCommand>(
                    payloadJson, JsonOptions)
                ?? throw new InvalidOperationException("Invalid wallets.create payload.")),
            _ => throw new InvalidOperationException($"Unknown action '{action}'.")
        };
    }

    private static string Serialize(EnvelopeResponse response)
    {
        return JsonSerializer.Serialize(response, JsonOptions);
    }
}
