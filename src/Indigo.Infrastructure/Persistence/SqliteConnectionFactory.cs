using Microsoft.Data.Sqlite;

namespace Indigo.Infrastructure.Persistence;

public sealed class SqliteConnectionFactory
{
    private readonly SqliteOptions _options;

    public SqliteConnectionFactory(SqliteOptions options)
    {
        _options = options;
    }

    public async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
