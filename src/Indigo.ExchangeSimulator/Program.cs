using Indigo.Domain.Enums;
using Indigo.ExchangeSimulator;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ExchangeSimulatorOptions>(
    builder.Configuration.GetSection("Simulator"));

builder.Services.AddSingleton<TickPayloadFactory>();
builder.Services.AddSingleton<ExchangeWebSocketEndpoint>();

var app = builder.Build();

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(15)
});

app.MapGet("/", () => Results.Ok(new
{
    Service = "Indigo Exchange Simulator",
    Endpoints = new[]
    {
        "ws://localhost:5101/ws/alpha",
        "ws://localhost:5101/ws/beta",
        "ws://localhost:5101/ws/gamma"
    }
}));

app.Map("/ws/alpha", context =>
    context.RequestServices
        .GetRequiredService<ExchangeWebSocketEndpoint>()
        .HandleAsync(context, "Alpha", ExchangeMessageFormat.Alpha));

app.Map("/ws/beta", context =>
    context.RequestServices
        .GetRequiredService<ExchangeWebSocketEndpoint>()
        .HandleAsync(context, "Beta", ExchangeMessageFormat.Beta));

app.Map("/ws/gamma", context =>
    context.RequestServices
        .GetRequiredService<ExchangeWebSocketEndpoint>()
        .HandleAsync(context, "Gamma", ExchangeMessageFormat.Gamma));

await app.RunAsync();
