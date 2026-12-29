namespace TideWatch.Flow.Domain.Coins.Checks;

public sealed class CreatorHoldingCheck : ICoinCheck
{
    private const decimal LargeBag = 0.05m;

    public CheckResult? Run(Coin coin)
    {
        const string code = "creator-holding", label = "Creator's own bag";
        if (coin.CreatorSoldOut == true)
        {
            return new(code, label, CheckLevel.Pass, "The creator has already sold, so that dump is behind you");
        }

        return coin.CreatorShare switch
        {
            null => null,
            >= LargeBag and var share => new(code, label, CheckLevel.Warn, $"The creator still holds {share * 100:0}%"),
            var share => new(code, label, CheckLevel.Pass, $"The creator holds {share * 100:0.0}%"),
        };
    }
}
