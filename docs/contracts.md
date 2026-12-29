# Contracts

The agreement between services. Change this file first, then the code.

## Services

| Service | HTTP | Events (TCP mode) | Owns |
|---|---|---|---|
| gateway | 5100 | - | routing only |
| discovery | 5101 | 5201 | tokens, market snapshots |
| themes | 5102 | 5202 | themes, keywords, token assignments |
| trust | 5103 | 5203 | suspicion scores |
| radar | 5104 | 5204 | theme history, signals, report card |
| flow | 5106 | 5206 | smart-money trades, traders, alerts, coin checks, all GMGN data |
| assistant (MCP) | 5105 | - | nothing, reads through the gateway |
| web | 4200 | - | - |

No service reads another service's database. No service calls another over HTTP, except assistant and web, which go through the gateway.

## Integration events

Each service keeps **its own copy** of the record in a `Contracts` folder, marked `[MessageIdentity("...")]`. Copies may leave out fields they don't need. The JSON files in `/contracts` are the shared truth: every publisher and subscriber has a test that (de)serializes them with web JSON defaults and string enums.

| Name | From | To | When |
|---|---|---|---|
| `tidewatch.token-observed` | discovery | themes, radar | First sighting, and again for every tracked token at each refresh, so late consumers catch up |
| `tidewatch.market-snapshots-taken` | discovery | trust, radar | Every refresh, max 30 snapshots per message |
| `tidewatch.theme-assigned` | themes | radar, flow | A token's theme was set or changed |
| `tidewatch.trust-scored` | trust | radar | A token's suspicion was set or changed |
| `tidewatch.coins-spotted` | flow | discovery, trust | Every 2 minutes: coins that trend on GMGN or that watched wallets traded. `imageUrl` and `isWashTraded` can be null |

Events can arrive twice or out of order. Handlers must be idempotent, and a handler that meets an unknown token must create a stub instead of failing. Nullable: `description`, `imageUrl`, `themeHint`, `poolAddress`, `liquidityUsd`, `marketCapUsd`, `priceChangeH1`, `priceChangeH24`, `pairCreatedAt`, `themeIcon`. `method` is `SourceHint | Keyword | Copilot | Manual`. `suspicion` is `Low | Medium | High` with `trustedShare` 1, 0.5 and 0. Tokens that fit nowhere get theme slug `unsorted`.

## HTTP API (same paths directly and through the gateway)

JSON is camelCase, enums are strings, times are UTC ISO 8601, money is a plain number in USD, percentages are numbers (12.5 = 12.5%). Errors use RFC 9457 problem details. Lists that can grow return `{ "items": [], "total": 0 }` and take `skip` and `take` (default 50, max 200).

### discovery
- `GET /api/tokens?search=&sort=VolumeH24&descending=true&skip=&take=` -> `Token[]` page. `sort` is `Name | Price | ChangeH1 | ChangeH24 | VolumeH1 | VolumeH24 | Trades | Liquidity | MarketCap | Age`; tokens without the value come last
- `GET /api/tokens/{address}` -> `Token`
- `GET /api/tokens/{address}/snapshots?hours=24` -> `Snapshot[]`, oldest first
- `GET /api/discovery/status` -> `{ "trackedTokens": 0, "lastRefreshAt": null, "lastError": null, "sources": [{ "name": "", "lastRunAt": null, "lastFound": 0, "lastError": null }] }`

`Token` = `{ address, name, symbol, description, imageUrl, url, themeHint, pairCreatedAt, firstSeenAt, lastSeenAt, latest: Snapshot | null }`. `Snapshot` = the event's snapshot fields plus `takenAt`.

### themes
- `GET /api/themes` -> `Theme[]`; `GET|PUT|DELETE /api/themes/{slug}`; `POST /api/themes`
- `GET /api/themes/{slug}/tokens?skip=&take=` -> `Assignment[]` page
- `PUT /api/assignments/{address}` body `{ "themeSlug": "ai" }` -> manual override, always wins
- `GET /api/theme-suggestions` -> `[{ "word": "", "tokenCount": 0, "examples": [""] }]`
- `POST /api/theme-suggestions/{word}/accept` body `{ "name": "", "icon": "" }` -> creates the theme and re-sorts
- `GET /api/themes/status` -> `{ "assigned": 0, "unsorted": 0, "copilot": { "enabled": false, "promptsToday": 0, "dailyLimit": 0, "lastError": null } }`

`Theme` = `{ slug, name, icon, description, keywords: [""], isBuiltIn, tokenCount }`. `Assignment` = `{ tokenAddress, name, symbol, themeSlug, method, assignedAt }`.

### trust
- `GET /api/trust?suspicion=High&skip=&take=` -> `TrustScore[]` page
- `GET /api/trust/{address}` -> `TrustScore`
- `GET /api/trust/status` -> `{ "scored": 0, "low": 0, "medium": 0, "high": 0, "lastDeepCheckAt": null, "lastError": null }`

`TrustScore` = `{ tokenAddress, suspicion, trustedShare, flags: [{ code, label, detail }], uniqueTradersH1: number | null, deepCheckedAt, scoredAt }`

### radar
- `GET /api/radar?at=` -> `RadarView`. `at` rewinds to the last recorded moment at or before it.
- `GET /api/radar/timeline` -> `{ "from": null, "to": null, "points": 0 }`
- `GET /api/radar/volume?from=&to=` -> `[{ "at": "...", "rawVolumeH1": 0, "trustedVolumeH1": 0 }]`, oldest first
- `GET /api/radar/themes/{slug}?at=&hours=24` -> `ThemeDetail`
- `GET /api/radar/signals?skip=&take=` -> `Signal[]` page, newest first
- `GET /api/radar/report-card` -> `ReportCard`
- SignalR hub `/hubs/radar`, server to client: `radarUpdated(RadarView)`, `signalRaised(Signal)`

```jsonc
// RadarView
{ "asOf": "...", "isLive": true, "tokensTracked": 0, "rawVolumeH1": 0, "trustedVolumeH1": 0, "themes": [ThemeRow] }
// ThemeRow, sorted by stage (Heating, Early, OneCoin, Steady, Fading, Quiet), then by growth
{ "slug": "ai", "name": "AI agents", "icon": "🤖", "stage": "Heating", "reason": "14 of 20 coins rising, 3.0x normal volume",
  "rawVolumeH1": 0, "trustedVolumeH1": 0, "normalVolumeH1": 0, "growth": 3.0, "tokensRising": 14, "tokenCount": 20,
  "newTokensH24": 2, "topTokenShare": 0.31, "medianPriceChangeH1": 4.2, "sparkline": [0] }
// ThemeDetail: ThemeRow fields plus
{ "asOf": "...", "history": [{ "at": "...", "rawVolumeH1": 0, "trustedVolumeH1": 0, "growth": 1.0, "stage": "Steady" }],
  "tokens": [{ "address": "", "name": "", "symbol": "", "imageUrl": null, "url": "", "priceUsd": 0, "volumeH1": 0, "liquidityUsd": null,
    "marketCapUsd": null, "priceChangeH1": 0, "priceChangeH24": 0, "ageHours": 0, "suspicion": "Low", "flags": [] }] }
// Signal
{ "id": "guid", "at": "...", "themeSlug": "ai", "themeName": "AI agents", "icon": "🤖", "from": "Steady", "to": "Heating", "reason": "",
  "outcomes": [{ "horizonHours": 1, "medianPriceChange": 2.1, "wasRight": true }] }
// ReportCard
{ "graded": 0, "pending": 0, "horizons": [{ "horizonHours": 1, "signals": 0, "right": 0, "hitRate": null,
    "medianPriceChange": null, "baselineHitRate": null, "baselineMedianPriceChange": null }] }
```

`growth` is `null` when there is no baseline yet. Stages: `Early | Heating | Steady | Fading | OneCoin | Quiet`.

### flow
Everything here comes from GMGN. Without a key the lists stay empty and calls that need GMGN right away answer 503 with a `code`: `NoKey | BadKey | RateLimited | Unreachable | ...`. Unknown facts are `null`, never 0. A coin's `createdAt` is when trading opened, or its launch while it has no open market yet. Shares and multiples are ratios (0.25 = 25%, 2 = doubled), changes are percentages.

- `GET /api/coins?list=5m|1h|6h|24h|searched` -> `CoinBoard`, GMGN's order
- `GET /api/launches?stage=new|graduating|graduated` -> `CoinBoard`
- `GET /api/watchlist?address=&address=` -> `CoinCard[]`, at most 20 addresses
- `GET /api/coins/{address}` -> `{ card: CoinCard, trades: Trade[], alerts: Alert[] }`
- `GET /api/coins/{address}/chart?size=OneMinute|FiveMinutes|FifteenMinutes|OneHour|FourHours` -> `{ candles, reading | null }`
- `GET /api/coins/{address}/wallets?group=Smart|Kol|Winners|Holders` -> `CoinWallet[]`
- `GET /api/creators/{wallet}` -> what else this wallet launched, and how that went
- `GET /api/traders` -> `TraderRow[]` of the last 24 hours, whoever is early most often first; `GET /api/traders/{wallet}` -> `{ row, trades }`
- `GET /api/flow/tape?kind=&side=&take=100` -> `{ trade, trader, verdict }[]`, newest first
- `GET /api/flow/setups?minutes=60` -> `{ flow, state, reason, verdict }[]`, most crowded first
- `GET /api/flow/alerts?skip=&take=` -> `Alert[]` page, newest first; `GET /api/flow/scorecard` -> how alerts turned out per state after 15, 60 and 360 minutes
- `GET /api/flow/narratives` -> `Narrative[]`, most net buyers first; `GET /api/flow/words` -> words that many new coins suddenly share
- `GET /api/flow/signals?type=&take=`, `GET /api/flow/calls?take=` -> newest first
- `GET /api/flow/brief` -> all of the above on one page, made to be put into words
- `GET /api/flow/status` -> `{ source: { hasKey, lastAnswerAt, pausedUntil, problem, message, planLimit, planRemaining }, feeds: [] }`

`CoinCard` = `{ coin, inspection: { verdict, checks: [{ code, label, level, detail }] }, theme | null, flow | null }`. `verdict` is `Unknown | Clean | Careful | Risky` and `level` is `Pass | Warn | Fail`. Flow states: `Cluster | Hype | Split | Exit | Mixed`. The fields of every shape are in `web/src/app/core/models/flow.ts`.
