using Indigo.Application.Abstractions;
using Indigo.Infrastructure.Normalization;
using Indigo.Infrastructure.Persistence;
using Indigo.Infrastructure.WebSockets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Indigo.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIndigoInfrastructure(
        this IServiceCollection services,
        Action<SqliteOptions>? configureSqlite = null)
    {
        var sqliteOptions = new SqliteOptions();
        configureSqlite?.Invoke(sqliteOptions);

        services.TryAddSingleton(TimeProvider.System);

        services.AddSingleton(sqliteOptions);
        services.AddSingleton<SqliteConnectionFactory>();
        services.AddSingleton<DatabaseInitializer>();
        services.AddSingleton<ITickRepository, SqliteTickRepository>();

        services.AddSingleton<IExchangeClientFactory, WebSocketExchangeClientFactory>();

        services.AddSingleton<ITickNormalizer, AlphaTickNormalizer>();
        services.AddSingleton<ITickNormalizer, BetaTickNormalizer>();
        services.AddSingleton<ITickNormalizer, GammaTickNormalizer>();

        return services;
    }
}
