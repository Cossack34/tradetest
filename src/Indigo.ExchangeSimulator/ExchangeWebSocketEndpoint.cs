using System.Net.WebSockets;
using System.Text;
using Indigo.Domain.Enums;
using Microsoft.Extensions.Options;

namespace Indigo.ExchangeSimulator;

public sealed class ExchangeWebSocketEndpoint
{
    private readonly IOptions<ExchangeSimulatorOptions> _options;
    private readonly TickPayloadFactory _payloadFactory;
    private readonly ILogger<ExchangeWebSocketEndpoint> _logger;

    public ExchangeWebSocketEndpoint(
        IOptions<ExchangeSimulatorOptions> options,
        TickPayloadFactory payloadFactory,
        ILogger<ExchangeWebSocketEndpoint> logger)
    {
        _options = options;
        _payloadFactory = payloadFactory;
        _logger = logger;
    }

    public async Task HandleAsync(
        HttpContext context,
        string exchangeName,
        ExchangeMessageFormat format)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("WebSocket request expected.");
            return;
        }

        var options = _options.Value;
        options.Validate();

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var market = new SimulatedMarketState(options);
        var interval = TimeSpan.FromMilliseconds(Math.Max(1, 1000d / options.TicksPerSecondPerExchange));
        var disconnectAfter = GetDisconnectAfter(options);

        _logger.LogInformation(
            "Client connected to {ExchangeName}; rate={TicksPerSecond}/s, disconnectAfter={DisconnectAfter}",
            exchangeName,
            options.TicksPerSecondPerExchange,
            disconnectAfter == int.MaxValue ? "disabled" : disconnectAfter.ToString());

        var sent = 0;
        string? previousPayload = null;

        using var timer = new PeriodicTimer(interval);

        try
        {
            while (socket.State == WebSocketState.Open
                   && await timer.WaitForNextTickAsync(context.RequestAborted))
            {
                var payload = ShouldSendDuplicate(options, previousPayload)
                    ? previousPayload!
                    : _payloadFactory.Create(format, market.NextTick());

                previousPayload = payload;

                await SendTextAsync(socket, payload, context.RequestAborted);
                sent++;

                if (sent >= disconnectAfter)
                {
                    _logger.LogWarning(
                        "Simulator closes {ExchangeName} connection after {Sent} messages",
                        exchangeName,
                        sent);

                    await socket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure,
                        "Simulated connection interruption.",
                        context.RequestAborted);

                    return;
                }
            }
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
        }
        catch (WebSocketException ex)
        {
            _logger.LogWarning(ex, "WebSocket client disconnected from {ExchangeName}", exchangeName);
        }
        finally
        {
            _logger.LogInformation(
                "Client disconnected from {ExchangeName}; sent={Sent}",
                exchangeName,
                sent);
        }
    }

    private static bool ShouldSendDuplicate(ExchangeSimulatorOptions options, string? previousPayload)
    {
        return previousPayload is not null && Random.Shared.NextDouble() < options.DuplicateProbability;
    }

    private static int GetDisconnectAfter(ExchangeSimulatorOptions options)
    {
        if (options.DisconnectAfterMessages == 0)
        {
            return int.MaxValue;
        }

        var min = Math.Max(1, (int)(options.DisconnectAfterMessages * 0.8));
        var max = Math.Max(min + 1, (int)(options.DisconnectAfterMessages * 1.2));

        return Random.Shared.Next(min, max);
    }

    private static Task SendTextAsync(
        WebSocket socket,
        string payload,
        CancellationToken cancellationToken)
    {
        return socket.SendAsync(
            Encoding.UTF8.GetBytes(payload),
            WebSocketMessageType.Text,
            true,
            cancellationToken);
    }
}
