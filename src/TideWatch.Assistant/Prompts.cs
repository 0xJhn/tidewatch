using System.ComponentModel;
using ModelContextProtocol.Server;

namespace TideWatch.Assistant;

/// <summary>Ready-made questions. In Claude Code they show up as slash commands.</summary>
[McpServerPromptType]
public sealed class Prompts
{
    [McpServerPrompt(Name = "market_brief")]
    [Description("Which narratives are strong right now, and who is early")]
    public static string MarketBrief() =>
        """
        Use get_market_brief, then get_radar for volume growth. Tell me in plain words:
        1. Which narratives are strong, which are fading, and whether smart money, KOLs or only volume drives them.
        2. Which coins several watched wallets are buying, and which they are leaving. Name every failed safety check.
        3. Which traders were early, and whether they are actually profitable.
        4. What is new: words that many launches suddenly share.
        5. How reliable this is, using the scorecard and its number of graded alerts.
        Keep it under 300 words, with the numbers that matter.
        """;

    [McpServerPrompt(Name = "check_coin")]
    [Description("The case for and against one coin")]
    public static string CheckCoin([Description("Coin address")] string address) =>
        $"""
        Use check_coin, get_coin_wallets and get_creator on this Solana coin: {address}
        Give me the strongest case for it and the strongest case against it, with numbers.
        Say what watched wallets did, what the creator did before, what is unknown,
        and what would prove each side wrong. Don't tell me to buy or sell.
        """;

    [McpServerPrompt(Name = "check_trader")]
    [Description("Is this wallet good, and could you follow it?")]
    public static string CheckTrader([Description("Wallet address")] string wallet) =>
        $"""
        Use get_trader on this wallet: {wallet}
        Tell me how it trades, how it earns, whether that looks like skill, luck or insider access,
        and whether someone following by hand could get similar prices.
        """;
}
