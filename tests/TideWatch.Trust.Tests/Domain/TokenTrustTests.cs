using TideWatch.Trust.Domain;
using TideWatch.Trust.Tests.Fakes;

namespace TideWatch.Trust.Tests.Domain;

public class TokenTrustTests
{
    private static readonly RescoreRules Rules = new();
    private readonly TokenTrust _token = new("token");

    [Fact]
    public void Repeated_and_late_snapshots_are_ignored()
    {
        Assert.True(_token.TryUpdateMarket(Sample.Market(Sample.Noon)));
        Assert.False(_token.TryUpdateMarket(Sample.Market(Sample.Noon, volume: 1)));
        Assert.False(_token.TryUpdateMarket(Sample.Market(Sample.Noon.AddMinutes(-1), volume: 1)));
        Assert.Equal(20_000, _token.Market!.VolumeH1);
    }

    [Fact]
    public void A_score_is_news_when_new_changed_or_not_told_for_five_minutes()
    {
        Assert.True(Rescore(Sample.Market(Sample.Noon), minute: 0));
        Assert.False(Rescore(Sample.Market(Sample.Noon.AddMinutes(4)), minute: 4));
        Assert.True(Rescore(Sample.Market(Sample.Noon.AddMinutes(5)), minute: 5));
        Assert.False(Rescore(Sample.Market(Sample.Noon.AddMinutes(6)), minute: 6));
        Assert.True(Rescore(Sample.FakedMarket(Sample.Noon.AddMinutes(7)), minute: 7));
    }

    [Fact]
    public void Another_flag_at_the_same_level_is_news()
    {
        Rescore(Sample.Market(Sample.Noon), minute: 0);
        Assert.True(Rescore(Sample.Market(Sample.Noon.AddMinutes(1), buys: 250, sells: 250), minute: 1));
        Assert.Equal(Suspicion.Low, _token.Suspicion);
        Assert.Equal("balanced-trades", Assert.Single(_token.Flags).Code);
    }

    [Fact]
    public void Deep_evidence_survives_snapshots_and_expires_after_an_hour()
    {
        _token.Attach(new TraderStats(1_000, 50, Sample.Noon));
        _token.Attach(new InsiderStats(500, 1_000, Sample.Noon));

        Rescore(Sample.Market(Sample.Noon.AddMinutes(59)), minute: 59);
        Assert.Equal(["repeat-traders", "linked-insiders"], _token.Flags.Select(f => f.Code));

        Rescore(Sample.Market(Sample.Noon.AddMinutes(60)), minute: 60);
        Assert.Empty(_token.Flags);
        Assert.Null(_token.Traders);
        Assert.Null(_token.Insiders);
    }

    [Fact]
    public void Evidence_expires_piece_by_piece()
    {
        _token.Attach(new TraderStats(1_000, 50, Sample.Noon.AddMinutes(30)));
        _token.Attach(new InsiderStats(500, 1_000, Sample.Noon));
        Rescore(Sample.Market(Sample.Noon.AddMinutes(61)), minute: 61);
        Assert.Equal("repeat-traders", Assert.Single(_token.Flags).Code);
    }

    private bool Rescore(MarketActivity market, int minute)
    {
        Assert.True(_token.TryUpdateMarket(market));
        return _token.Rescore(Sample.Assessor, Rules, Sample.Noon.AddMinutes(minute));
    }
}
