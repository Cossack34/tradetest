using Indigo.Application.Abstractions;
using Indigo.Application.Configuration;
using Indigo.Application.Processing;
using Indigo.Infrastructure.DependencyInjection;
using Indigo.Worker;

var builder = Host.CreateApplicationBuilder(args);

var processingOptions = builder.Configuration
    .GetSection("Processing")
    .Get<ProcessingOptions>() ?? new ProcessingOptions();

processingOptions.Validate();

builder.Services.AddSingleton(processingOptions);
builder.Services.AddSingleton<IProcessingMetrics, ProcessingMetrics>();
builder.Services.AddSingleton<ITickDeduplicator, InMemoryTickDeduplicator>();

builder.Services.AddSingleton(_ => TickProcessingChannelsFactory.Create(processingOptions));
builder.Services.AddSingleton(sp => sp.GetRequiredService<TickProcessingChannels>().RawMessages.Reader);
builder.Services.AddSingleton(sp => sp.GetRequiredService<TickProcessingChannels>().RawMessages.Writer);
builder.Services.AddSingleton(sp => sp.GetRequiredService<TickProcessingChannels>().NormalizedTicks.Reader);
builder.Services.AddSingleton(sp => sp.GetRequiredService<TickProcessingChannels>().NormalizedTicks.Writer);

builder.Services.AddSingleton<TickProcessingPipeline>();
builder.Services.AddSingleton<RawTickProcessor>();
builder.Services.AddSingleton<TickBatchWriter>();
builder.Services.AddSingleton<ExchangeStreamProcessor>();

builder.Services.AddIndigoInfrastructure(sqlite =>
{
    var databasePath = builder.Configuration.GetValue<string>("Storage:Sqlite:DatabasePath");
    if (!string.IsNullOrWhiteSpace(databasePath))
    {
        sqlite.DatabasePath = databasePath;
    }
});

builder.Services.Configure<MarketDataWorkerOptions>(builder.Configuration);
builder.Services.AddHostedService<MarketDataWorker>();

await builder.Build().RunAsync();
