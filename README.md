# TideWatch

A radar for crypto themes ("narratives") on Solana, and for the coins and traders behind them. It shows which themes are heating up, what smart money buys and leaves, who is early, and what is wrong with a coin. It discounts volume that looks faked and grades its own past calls.

TideWatch only reads public data. It has no wallet, places no trades and gives no buy or sell advice.

[![TideWatch in 24 seconds: themes ranked without the faked volume, smart-money trades, coin checks and graded signals](docs/media/demo.webp)](docs/media/demo.mp4)

[Watch the demo with sound](docs/media/demo.mp4) (24 seconds). The video and the screenshots use the built-in demo mode: every coin, trader and number in them is made up.

## What it shows

**Radar.** Which themes are heating up, steady or fading. Solid is volume you can trust, hatched is volume that looks faked.

![The radar: a tide chart of trusted and doubtful volume above a ranked list of themes](docs/media/radar.png)

**Desk.** Where smart money and well-known traders put their money, by theme and by coin, with their trades as they come in.

![The desk: strong narratives, crowded coins and a list of live trades](docs/media/desk.png)

**Coins.** What is wrong with a coin, in plain words, next to its chart and the wallets that trade it.

![A coin's details, marked risky because its volume looks faked and its liquidity is low](docs/media/coin.png)

**Traders.** Who bought before the others did, and whether you could have followed them by hand.

![The traders list with early buys, profit, win rate and whether a trader can be copied](docs/media/traders.png)

There is more: public calls and how they turned out, a watchlist, a report card that grades TideWatch's own signals, and [tools for asking Claude](docs/ask-claude.md) about all of it.

## Run it

You need the .NET 10 SDK and Node 24.

```powershell
npm ci --prefix web
```

```powershell
dotnet run --project src/TideWatch.AppHost
```

Open http://localhost:4200. The first themes appear within a minute. Growth and stages become more reliable as history builds up.

### Just look around

This starts only the web app, with made-up data. It needs no key and no .NET.

```powershell
npm run start:mock --prefix web
```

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
