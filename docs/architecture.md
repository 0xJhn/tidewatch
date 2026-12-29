# Architecture

```mermaid
flowchart LR
    Browser[Angular app] --> Gateway
    Claude[Claude Code] -->|MCP| Assistant --> Gateway
    Gateway --> Discovery & Themes & Trust & Radar & Flow
    Gmgn[(GMGN)] --> Flow
    Dex[(DEX Screener)] --> Discovery
    Gecko[(GeckoTerminal)] --> Trust
    Gecko --> Discovery
    Rug[(RugCheck)] --> Trust
    Copilot[(GitHub Copilot)] -.optional.- Themes
    Discovery ==>|token-observed| Themes & Radar
    Discovery ==>|market-snapshots-taken| Trust & Radar
    Themes ==>|theme-assigned| Radar & Flow
    Flow ==>|coins-spotted| Discovery & Trust
    Trust ==>|trust-scored| Radar
```

Thin arrows are web requests and thick arrows are events. Services never call each other directly: they announce what happened, and whoever cares listens.

| Service | Its one job |
|---|---|
| Discovery | Finds tokens and records their market data every 5 minutes |
| Themes | Decides which theme a token belongs to |
| Trust | Flags volume that looks faked, and says why |
| Radar | Ranks themes, keeps history, grades its own calls |
| Flow | Follows smart money, coins, traders and launches through GMGN, and grades its own alerts |
| Assistant | Lets Claude read all of it |
| Gateway | The single address for the browser and the assistant |

## Two ways to run

| | Default | Containers and Kubernetes |
|---|---|---|
| Data | In memory, lost when the app stops | PostgreSQL, one database per service |
| Events | Direct sockets | RabbitMQ, with an outbox so data and events commit together |
| Switch | nothing | `Database__Provider=Postgres`, `Messaging__Transport=RabbitMq` |

## The GMGN key

Only Flow has it. `node tools/gmgn-key.mjs` stores it in .NET user secrets on your own account, outside the repository. In Kubernetes it is a Secret that only Flow's container gets. The browser never sees it, and TideWatch has no code that trades or signs anything.

GMGN allows a number of units per second for each key: 5 on the free plan, 20 on Plus, 50 on Pro. The regular feeds use about 1.25 a second, which leaves room for pages you open. All calls go through one budget (`GmgnBudget`). Its costs per route are measured, because GMGN charges more than its documentation says, and it learns when a refusal names a higher cost. After a "too many requests" answer Flow waits until GMGN's own reset time.

## Known limits

- Each service runs as one copy. Rate limits are counted per process, and live updates would need a SignalR backplane.
- There is no login. Run it locally, or put authentication in front.
- The suspicion limits are starting guesses from a small sample. They are all in Trust's configuration.
- No feed covers every token. Discovery sees new DEX Screener profiles, DEX Screener's trending themes and GeckoTerminal's trending pools, up to 1,000 tokens. Flow adds the coins that trend on GMGN or that watched wallets trade.
- Flow only sees trades GMGN puts in its smart-money and KOL feeds. "Nobody sold" means nobody in those feeds.

The reasons behind the main choices are in [decisions](decisions/).
