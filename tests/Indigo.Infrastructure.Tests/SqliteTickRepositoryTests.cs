using Dapper;
using Indigo.Domain.Entities;
using Indigo.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;

namespace Indigo.Infrastructure.Tests;

public sealed class SqliteTickRepositoryTests : IDisposable
{
    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(),
        "indigo-tests",
        $"{Guid.NewGuid():N}.db");

    [Fact]
    public async Task InitializeAsync_CreatesTicksTableAndIndexes()
    {
        var options = CreateOptions();
        var connectionFactory = new SqliteConnectionFactory(options);
        var initializer = new DatabaseInitializer(
            options,
            connectionFactory,
            NullLogger<DatabaseInitializer>.Instance);

        await initializer.InitializeAsync(CancellationToken.None);

        await using var connection = new SqliteConnection(options.ConnectionString);
        var tableCount = await connection.ExecuteScalarAsync<int>(
            "select count(*) from sqlite_master where type = 'table' and name = 'ticks';");
        var indexCount = await connection.ExecuteScalarAsync<int>(
            "select count(*) from sqlite_master where type = 'index' and tbl_name = 'ticks';");

        Assert.Equal(1, tableCount);
        Assert.True(indexCount >= 3);
    }

    [Fact]
    public async Task SaveBatchAsync_InsertsTicksAndKeepsRawPayload()
    {
        var options = CreateOptions();
        var connectionFactory = await InitializeDatabaseAsync(options);
        var repository = new SqliteTickRepository(connectionFactory);

        await repository.SaveBatchAsync(
            [
                CreateTick("BTCUSDT"),
                CreateTick("ETHUSDT", price: 3500.5m)
            ],
            CancellationToken.None);

        await using var connection = new SqliteConnection(options.ConnectionString);
        var count = await connection.ExecuteScalarAsync<int>("select count(*) from ticks;");
        var rawPayload = await connection.ExecuteScalarAsync<string>(
            "select raw_payload from ticks where ticker = 'BTCUSDT';");

        Assert.Equal(2, count);
        Assert.Equal("""{"symbol":"BTCUSDT"}""", rawPayload);
    }

    [Fact]
    public async Task SaveBatchAsync_IgnoresDuplicateDeduplicationHash()
    {
        var options = CreateOptions();
        var connectionFactory = await InitializeDatabaseAsync(options);
        var repository = new SqliteTickRepository(connectionFactory);
        var tick = CreateTick("BTCUSDT");

        await repository.SaveBatchAsync([tick, tick], CancellationToken.None);

        await using var connection = new SqliteConnection(options.ConnectionString);
        var count = await connection.ExecuteScalarAsync<int>("select count(*) from ticks;");

        Assert.Equal(1, count);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }

    private SqliteOptions CreateOptions()
    {
        return new SqliteOptions { DatabasePath = _databasePath };
    }

    private static async Task<SqliteConnectionFactory> InitializeDatabaseAsync(SqliteOptions options)
    {
        var connectionFactory = new SqliteConnectionFactory(options);
        var initializer = new DatabaseInitializer(
            options,
            connectionFactory,
            NullLogger<DatabaseInitializer>.Instance);

        await initializer.InitializeAsync(CancellationToken.None);
        return connectionFactory;
    }

    private static NormalizedTick CreateTick(
        string ticker,
        decimal price = 68000.12m,
        decimal volume = 0.42m)
    {
        return new NormalizedTick(
            "Alpha",
            ticker,
            price,
            volume,
            new DateTimeOffset(2026, 6, 7, 18, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 6, 7, 18, 0, 1, TimeSpan.Zero),
            $$"""{"symbol":"{{ticker}}"}""");
    }
}
