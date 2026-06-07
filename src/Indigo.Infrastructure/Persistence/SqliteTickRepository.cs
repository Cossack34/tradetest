using System.Globalization;
using Dapper;
using Indigo.Application.Abstractions;
using Indigo.Domain.Entities;

namespace Indigo.Infrastructure.Persistence;

public sealed class SqliteTickRepository : ITickRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;

    public SqliteTickRepository(SqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task SaveBatchAsync(IReadOnlyCollection<NormalizedTick> ticks, CancellationToken cancellationToken)
    {
        if (ticks.Count == 0)
        {
            return;
        }

        await using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var rows = ticks.Select(tick => new
        {
            tick.Source,
            tick.Ticker,
            Price = tick.Price.ToString("G29", CultureInfo.InvariantCulture),
            Volume = tick.Volume.ToString("G29", CultureInfo.InvariantCulture),
            TimestampUtc = tick.TimestampUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture),
            ReceivedAtUtc = tick.ReceivedAtUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture),
            tick.RawPayload,
            tick.DeduplicationHash
        });

        await connection.ExecuteAsync(
            """
            insert or ignore into ticks
            (
                source,
                ticker,
                price,
                volume,
                timestamp_utc,
                received_at_utc,
                raw_payload,
                deduplication_hash
            )
            values
            (
                @Source,
                @Ticker,
                @Price,
                @Volume,
                @TimestampUtc,
                @ReceivedAtUtc,
                @RawPayload,
                @DeduplicationHash
            );
            """,
            rows,
            transaction);

        await transaction.CommitAsync(cancellationToken);
    }
}
