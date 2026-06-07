using Indigo.Application.Abstractions;
using Indigo.Application.Configuration;
using Microsoft.Extensions.Logging;

namespace Indigo.Infrastructure.WebSockets;

public sealed class WebSocketExchangeClientFactory : IExchangeClientFactory
{
    private readonly ILoggerFactory _loggerFactory;
    private readonly TimeProvider _timeProvider;

    public WebSocketExchangeClientFactory(ILoggerFactory loggerFactory, TimeProvider? timeProvider = null)
    {
        _loggerFactory = loggerFactory;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public IExchangeClient Create(ExchangeOptions exchange)
    {
        return new WebSocketExchangeClient(
            exchange,
            _loggerFactory.CreateLogger<WebSocketExchangeClient>(),
            _timeProvider);
    }
}
