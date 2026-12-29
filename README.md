# TideWatch

A radar for crypto themes ("narratives") on Solana, and for the coins and traders behind them. It shows which themes are heating up, what smart money buys and leaves, who is early, and what is wrong with a coin. It discounts volume that looks faked and grades its own past calls.

TideWatch only reads public data. It has no wallet, places no trades and gives no buy or sell advice.

## Run it

You need the .NET 10 SDK and Node 24.

```powershell
npm ci --prefix web
```

```powershell
dotnet run --project src/TideWatch.AppHost
```

Open http://localhost:4200. The first themes appear within a minute. Growth and stages become more reliable as history builds up.

### Connect GMGN

Smart money, coins, traders, launches and calls come from GMGN, and need your own free key. Run this in a terminal and follow its steps:

```powershell
node tools/gmgn-key.mjs
```

It keeps the key in .NET user secrets on your own Windows account, never in this folder. Leave trading permissions off: TideWatch only reads. Restart TideWatch afterwards.

### Keep the history

Data lives in memory, so **stopping TideWatch erases its history**. With Podman or Docker running, add `-- --UseContainers=true` to the second command to keep it in PostgreSQL.

## Test it

```powershell
dotnet test
```

```powershell
npm test --prefix web
```

```powershell
node tests/smoke/smoke.mjs
```

The last one starts every service against a fake market and checks the result end to end. Run `dotnet build` first.

## Read more

- [Architecture](docs/architecture.md) and [class diagram](docs/class-diagram.md)
- [Events and HTTP API](docs/contracts.md)
- [Ask Claude](docs/ask-claude.md)
- [GitHub Copilot](docs/copilot.md)
- [Deploying to Kubernetes](docs/deploy.md)
- [Decisions](docs/decisions/) and [working agreement](docs/working-agreement.md)

Keep any running copy private. DEX Screener's terms don't allow passing its data on to others, and TideWatch has no login. This repository holds only code and small test examples, no recorded market data and no keys.
