using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace Indigo.Infrastructure.Persistence;

public sealed class DatabaseInitializer
{
    private readonly SqliteOptions _options;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        SqliteOptions options,
        SqliteConnectionFactory connectionFactory,
        ILogger<DatabaseInitializer> logger)
    {
        _options = options;
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        EnsureDatabaseDirectoryExists();

        await using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync("""
            create table if not exists ticks
            (
                id integer primary key autoincrement,
                source text not null,
                ticker text not null,
                price text not null,
                volume text not null,
                timestamp_utc text not null,
                received_at_utc text not null,
                raw_payload text not null,
                deduplication_hash text not null,
                created_at_utc text not null default (strftime('%Y-%m-%dT%H:%M:%fZ', 'now'))
            );

            create unique index if not exists ux_ticks_deduplication_hash
                on ticks(deduplication_hash);

            create index if not exists ix_ticks_ticker_timestamp_utc
                on ticks(ticker, timestamp_utc);

            create index if not exists ix_ticks_source_timestamp_utc
                on ticks(source, timestamp_utc);
            """);

        _logger.LogInformation("SQLite database initialized at {DatabasePath}", _options.DatabasePath);
    }

    private void EnsureDatabaseDirectoryExists()
    {
        if (string.Equals(_options.DatabasePath, ":memory:", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var directory = Path.GetDirectoryName(Path.GetFullPath(_options.DatabasePath));
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
