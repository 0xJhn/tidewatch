using TideWatch.Flow.Domain.Coins;
using TideWatch.ServiceDefaults.Solana;

namespace TideWatch.Flow.Infrastructure.Gmgn;

internal static class GmgnCoinMapper
{
    public static IReadOnlyList<Coin> ToCoins(IEnumerable<GmgnCoinRow>? rows) =>
        [.. (rows ?? []).Select(ToCoin).OfType<Coin>().DistinctBy(c => c.Address)];

    public static Coin? ToCoin(GmgnCoinRow row)
    {
        if (!Untrusted.IsSolanaAddress(row.Address) || MoneyTokens.Contains(row.Address!))
        {
            return null;
        }

        return new Coin
        {
            Address = row.Address!,
            Name = row.Name ?? row.Symbol ?? "Unnamed",
            Symbol = row.Symbol ?? row.Name ?? "?",
            LogoUrl = GmgnValues.Link(row.Logo),
            PriceUsd = row.Price,
            MarketCapUsd = row.UsdMarketCap ?? row.MarketCap,
            HighestMarketCapUsd = row.HistoryHighestMarketCap,
            LiquidityUsd = row.Liquidity,
            VolumeUsd = row.Volume ?? row.DayVolume,
            Buys = row.Buys ?? row.DayBuys,
            Sells = row.Sells ?? row.DaySells,
            Change5m = row.Change5m,
            Change1h = row.Change1h,
            Holders = row.HolderCount,
            Top10Share = row.Top10HolderRate,
            SmartWallets = row.SmartDegenCount,
            KolWallets = row.RenownedCount,
            Snipers = row.SniperCount,
            BundledShare = row.BundlerRate ?? row.BundlerTraderAmountRate,
            InsiderShare = row.RatTraderAmountRate,
            BotShare = row.BotDegenRate,
            FreshWalletShare = row.FreshWalletRate,
            RugRisk = row.RugRatio,
            IsWashTraded = row.IsWashTrading,
            MintRevoked = row.RenouncedMint,
            FreezeRevoked = row.RenouncedFreezeAccount,
            SameImageCoins = row.ImageDup,
            Creator = Untrusted.IsSolanaAddress(row.Creator) ? row.Creator : null,
            CreatorSoldOut = SoldOut(row.CreatorTokenStatus),
            CreatorShare = row.CreatorBalanceRate ?? row.DevTeamHoldRate,
            CreatorCoins = row.CreatorCreatedCount,
            CreatorGraduatedShare = row.CreatorCreatedOpenRatio,
            IsCommunityTakeover = row.CtoFlag,
            Launchpad = row.LaunchpadPlatform,
            Progress = row.Progress,
            CreatedAt = GmgnValues.Time(row.OpenTimestamp) ?? GmgnValues.Time(row.CreatedTimestamp) ?? GmgnValues.Time(row.CreationTimestamp),
            XUrl = GmgnValues.XUrl(row.Twitter) ?? GmgnValues.XUrl(row.TwitterUsername),
            XFollowers = row.XUserFollower,
            Website = GmgnValues.Link(row.Website),
            Telegram = GmgnValues.Link(row.Telegram),
            Visitors = row.VisitingCount,
        };
    }

    public static Coin? ToCoin(GmgnTokenInfo info, GmgnSecurity? security)
    {
        if (!Untrusted.IsSolanaAddress(info.Address) || (info.Symbol ?? info.Name) is null)
        {
            return null;
        }

        var (price, stat, dev) = (info.Price, info.Stat, info.Dev);
        return new Coin
        {
            Address = info.Address!,
            Name = info.Name ?? info.Symbol!,
            Symbol = info.Symbol ?? info.Name!,
            LogoUrl = GmgnValues.Link(info.Logo),
            PriceUsd = price?.Price,
            MarketCapUsd = Multiply(price?.Price, info.CirculatingSupply),
            HighestMarketCapUsd = Multiply(info.AthPrice, info.CirculatingSupply),
            LiquidityUsd = info.Liquidity,
            VolumeUsd = price?.Volume1h,
            Buys = price?.Buys1h,
            Sells = price?.Sells1h,
            Change5m = Change(price?.Price5m, price?.Price),
            Change1h = Change(price?.Price1h, price?.Price),
            Holders = info.HolderCount,
            Top10Share = stat?.Top10HolderRate,
            SmartWallets = info.WalletTagsStat?.SmartWallets,
            KolWallets = info.WalletTagsStat?.RenownedWallets,
            Snipers = info.WalletTagsStat?.SniperWallets,
            BundledShare = stat?.TopBundlerTraderPercentage,
            InsiderShare = stat?.TopRatTraderPercentage,
            BotShare = stat?.BotDegenRate,
            FreshWalletShare = stat?.FreshWalletRate,
            MintRevoked = security?.RenouncedMint,
            FreezeRevoked = security?.RenouncedFreezeAccount,
            SameImageCoins = info.ImageDupCount,
            Creator = Untrusted.IsSolanaAddress(dev?.CreatorAddress) ? dev!.CreatorAddress : null,
            CreatorSoldOut = SoldOut(dev?.CreatorTokenStatus),
            CreatorShare = stat?.CreatorHoldRate,
            IsCommunityTakeover = dev?.CtoFlag,
            Launchpad = info.LaunchpadPlatform,
            Progress = info.LaunchpadProgress,
            CreatedAt = GmgnValues.Time(info.OpenTimestamp) ?? GmgnValues.Time(info.CreationTimestamp),
            XUrl = GmgnValues.XUrl(info.Link?.TwitterUsername),
            Website = GmgnValues.Link(info.Link?.Website),
            Telegram = GmgnValues.Link(info.Link?.Telegram),
            Visitors = info.VisitingCount,
        };
    }

    private static bool? SoldOut(string? status) => status switch
    {
        "creator_close" => true,
        "creator_hold" => false,
        _ => null,
    };

    /// <summary>Null instead of a crash when a nonsense price would overflow.</summary>
    private static decimal? Multiply(decimal? price, decimal? supply)
    {
        try
        {
            return price * supply;
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    private static decimal? Change(decimal? from, decimal? to) =>
        from is > 0 && to is not null ? Math.Round((to.Value / from.Value - 1) * 100, 2) : null;
}
