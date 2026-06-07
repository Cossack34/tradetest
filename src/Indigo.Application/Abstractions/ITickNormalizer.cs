using System.Diagnostics.CodeAnalysis;
using Indigo.Domain.Entities;
using Indigo.Domain.Enums;

namespace Indigo.Application.Abstractions;

public interface ITickNormalizer
{
    ExchangeMessageFormat Format { get; }

    bool TryNormalize(RawExchangeMessage message, [NotNullWhen(true)] out NormalizedTick? tick);
}
