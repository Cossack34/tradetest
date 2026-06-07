using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text;
using Indigo.Application.Abstractions;
using Indigo.Application.Configuration;
using Indigo.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Indigo.Infrastructure.WebSockets;

public sealed class WebSocketExchangeClient : IExchangeClient
{
    private static readonly TimeSpan[] ReconnectDelays =
    [
        TimeSpan.FromSeconds(1),
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(10)
    ];

    private readonly ExchangeOptions _exchange;
    private readonly ILogger<WebSocketExchangeClient> _logger;
    private readonly TimeProvider _timeProvider;

    public WebSocketExchangeClient(
        ExchangeOptions exchange,
        ILogger<WebSocketExchangeClient> logger,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        exchange.Validate();

        _exchange = exchange;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public string Source => _exchange.Name;

    public async IAsyncEnumerable<RawExchangeMessage> StreamAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var reconnectAttempt = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            using var socket = new ClientWebSocket();

            if (!await TryConnectAsync(socket, reconnectAttempt, cancellationToken))
            {
                reconnectAttempt++;
                continue;
            }

            reconnectAttempt = 0;
            _logger.LogInformation("Connected to exchange {ExchangeName}", _exchange.Name);

            while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                var payload = await ReceiveTextMessageOrNullAsync(socket, cancellationToken);
                if (payload is null)
                {
                    break;
                }

                yield return new RawExchangeMessage(
                    _exchange.Name,
                    _exchange.Format,
                    payload,
                    _timeProvider.GetUtcNow());
            }

            _logger.LogWarning("Disconnected from exchange {ExchangeName}", _exchange.Name);

            if (!cancellationToken.IsCancellationRequested)
            {
                await DelayBeforeReconnectAsync(reconnectAttempt++, cancellationToken);
            }
        }
    }

    private async Task<bool> TryConnectAsync(
        ClientWebSocket socket,
        int reconnectAttempt,
        CancellationToken cancellationToken)
    {
        try
        {
            await socket.ConnectAsync(new Uri(_exchange.Url), cancellationToken);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to connect to exchange {ExchangeName}", _exchange.Name);
            await DelayBeforeReconnectAsync(reconnectAttempt, cancellationToken);
            return false;
        }
    }

    private async Task<string?> ReceiveTextMessageOrNullAsync(
        ClientWebSocket socket,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[8192];
        using var message = new MemoryStream();

        try
        {
            WebSocketReceiveResult result;

            do
            {
                result = await socket.ReceiveAsync(buffer, cancellationToken);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return null;
                }

                if (result.MessageType != WebSocketMessageType.Text)
                {
                    _logger.LogWarning("Exchange {ExchangeName} sent non-text WebSocket message", _exchange.Name);
                    return null;
                }

                message.Write(buffer, 0, result.Count);
            }
            while (!result.EndOfMessage);

            return Encoding.UTF8.GetString(message.ToArray());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to receive message from exchange {ExchangeName}", _exchange.Name);
            return null;
        }
    }

    private Task DelayBeforeReconnectAsync(int reconnectAttempt, CancellationToken cancellationToken)
    {
        var delay = ReconnectDelays[Math.Min(reconnectAttempt, ReconnectDelays.Length - 1)];
        _logger.LogInformation(
            "Waiting {DelaySeconds}s before reconnecting to exchange {ExchangeName}",
            delay.TotalSeconds,
            _exchange.Name);

        return Task.Delay(delay, cancellationToken);
    }
}
