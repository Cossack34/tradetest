using Microsoft.Data.Sqlite;

namespace Indigo.Infrastructure.Persistence;

public sealed class SqliteOptions
{
    public string DatabasePath { get; set; } = Path.Combine("data", "indigo.db");

    public string ConnectionString
    {
        get
        {
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = DatabasePath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Cache = SqliteCacheMode.Shared
            };

            return builder.ToString();
        }
    }
}
