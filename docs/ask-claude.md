# Ask Claude

You ask a question in Claude Code, Claude reads what TideWatch knows, and explains it.

```mermaid
sequenceDiagram
    participant You
    participant Claude as Claude Code
    participant Assistant as Assistant (MCP server)
    participant Gateway
    participant Radar
    You->>Claude: What changed overnight?
    Claude->>Assistant: what_changed(hours: 10)
    Assistant->>Gateway: GET /api/radar, now and 10 hours ago
    Gateway->>Radar: forwards
    Radar-->>Assistant: themes then and now, stage changes
    Assistant-->>Claude: the differences, as JSON
    Claude-->>You: a plain-English explanation
```

MCP is an open standard that lets an AI app call tools another program offers. Every tool here only reads:

| Tool | Answers |
|---|---|
| `get_market_brief` | What is strong right now, who is early, and how reliable is that? |
| `get_narratives` | Which themes do watched wallets move into or out of? |
| `get_smart_money_coins` | Which coins do several good wallets trade together? |
| `get_flow_alerts` | Which alerts fired, and what happened next? |
| `list_coins` | What is trending, searched, just launched or almost graduated? |
| `check_coin` | What speaks for and against this coin? |
| `get_coin_wallets` | Who is in this coin? |
| `get_creator` | What did this creator launch before? |
| `list_traders` | Which traders are early most often? |
| `get_trader` | Is this wallet good, and could you follow it? |
| `get_public_calls` | What do people recommend, and did they sell? |
| `get_radar` | Which themes are moving, now or at a past moment? |
| `get_theme` | What is inside this theme? |
| `what_changed` | What moved in the last hours? |
| `get_report_card` | How often has the radar been right? |
| `search_tokens` | Which tracked tokens match this name? |
| `check_token` | Does this token's volume look real, and why? |

## Set it up

Start TideWatch, then run this once in the repository folder:

```powershell
claude mcp add --transport http tidewatch http://localhost:5105/mcp
```

Ask things like "use tidewatch: which narratives are strong and who is early?" or "is the frog theme real or just one coin?".

Three ready-made questions come with it. Type `/` in Claude Code and look for `market_brief`, `check_coin` and `check_trader`.

Without Claude Code, press **Copy for Claude** on the Desk or on any coin or trader, and paste it into any chat.

## Good to know

- It counts as normal Claude Code usage. There is no API key and no separate bill.
- The services do the maths. Claude only explains, so a persuasive token name can't change a score.
- Claude sees the data it asks for, which includes token names written by strangers. They are marked as untrusted.
- It works while TideWatch is running. Coins, traders and flow need a GMGN key, see the [README](../README.md).
