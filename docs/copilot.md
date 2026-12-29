# GitHub Copilot in TideWatch

**In the app.** The keyword rules can't place every token. Copilot sorts the rest: up to 20 per prompt, and at most 20 prompts a day. It gets no tools and no files, and may only pick an existing theme. It is off by default because it uses your Copilot allowance.

Turn it on:

1. Sign in to the GitHub CLI yourself with an account that has Copilot: `gh auth login`
2. Start TideWatch from a PowerShell window with these two settings:

```powershell
$env:CopilotSkipCliDownload = "false"
$env:Copilot__Enabled = "true"
dotnet run --project src/TideWatch.AppHost
```

The first setting puts Copilot's runtime in the build, a download of about 100 MB the first time. Set it for every start, because the launcher builds again each time. Both settings last until you close the window.

The System page shows whether it works. `GET /api/themes/status` also shows how many prompts were used today. With in-memory data, that count starts over at every restart.

Copilot receives the name, symbol, address and description of each token. Most of that comes from DEX Screener, whose terms do not allow passing its data on, so turning this on is your decision.

**In your editor.** `.github/copilot-instructions.md` and `.github/instructions/` teach Copilot this project's SOLID and KISS rules. The `solid-reviewer` agent in `.github/agents/` reviews a change against them.
