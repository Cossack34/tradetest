using Indigo.Application.Configuration;

namespace Indigo.Application.Abstractions;

public interface IExchangeClientFactory
{
    IExchangeClient Create(ExchangeOptions exchange);
}
