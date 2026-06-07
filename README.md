# Indigo Trade Test

Simulation of a real-time market data aggregation pipeline for several exchanges.

## Projects

- `Indigo.Domain` - immutable domain models and value objects.
- `Indigo.Application` - processing pipeline, channels, deduplication, batching and metrics contracts.
- `Indigo.Infrastructure` - WebSocket client, JSON normalizers, SQLite/Dapper persistence.
- `Indigo.ExchangeSimulator` - local WebSocket server that simulates three exchanges with different payload formats.
- `Indigo.Worker` - hosted worker that connects to exchanges, processes ticks and stores them.
- `Indigo.Application.Tests` / `Indigo.Infrastructure.Tests` - basic unit and integration tests.

## Run

Start the simulator:

```powershell
dotnet run --project .\src\Indigo.ExchangeSimulator\Indigo.ExchangeSimulator.csproj
```

Start the worker in another terminal:

```powershell
dotnet run --project .\src\Indigo.Worker\Indigo.Worker.csproj
```

The worker connects to:

- `ws://localhost:5101/ws/alpha`
- `ws://localhost:5101/ws/beta`
- `ws://localhost:5101/ws/gamma`

SQLite storage is created automatically at `src/Indigo.Worker/data/indigo.db`.

## Test

```powershell
dotnet test .\Indigo.slnx
```
