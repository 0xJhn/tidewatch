namespace TideWatch.Flow.Domain.Coins.Checks;

/// <summary>Whether the creator can still print coins or freeze your wallet.</summary>
public sealed class AuthorityCheck : ICoinCheck
{
    public CheckResult? Run(Coin coin)
    {
        const string code = "authority", label = "Creator powers";
        if (coin.MintRevoked == false)
        {
            return new(code, label, CheckLevel.Fail, "The creator can still print more coins");
        }

        if (coin.FreezeRevoked == false)
        {
            return new(code, label, CheckLevel.Fail, "The creator can still freeze wallets");
        }

        return coin is { MintRevoked: true, FreezeRevoked: true }
            ? new(code, label, CheckLevel.Pass, "Nobody can print coins or freeze wallets")
            : null;
    }
}
