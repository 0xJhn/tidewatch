using Microsoft.Extensions.DependencyInjection;
using TideWatch.Trust.Application;
using TideWatch.Trust.Domain;
using TideWatch.Trust.Infrastructure;
using TideWatch.Trust.Tests.Fakes;

namespace TideWatch.Trust.Tests.Infrastructure;

public class ScopedEvidenceSinkTests
{
    [Theory]
    [InlineData(4, 5, true)]
    [InlineData(5, 5, false)]
    public async Task A_failed_write_is_tried_five_times(int failures, int attempts, bool succeeds)
    {
        var store = new FlakyStore(failures);
        await using var services = new ServiceCollection()
            .AddScoped(_ => new TrustScoring(store, Sample.Assessor, new RescoreRules(), new FakeClock()))
            .BuildServiceProvider();
        var sink = new ScopedEvidenceSink(services.GetRequiredService<IServiceScopeFactory>());

        var error = await Record.ExceptionAsync(() =>
            sink.RecordAsync(new Dictionary<string, IDeepEvidence>(), CancellationToken.None));

        Assert.Equal(succeeds, error is null);
        Assert.Equal(attempts, store.Attempts);
    }

    private sealed class FlakyStore(int failures) : ITrustStore
    {
        public int Attempts { get; private set; }

        public Task<Dictionary<string, TokenTrust>> FindAsync(
            IReadOnlyCollection<string> addresses, CancellationToken cancellationToken) =>
            Task.FromResult(new Dictionary<string, TokenTrust>());

        public void Add(TokenTrust token) => throw new NotSupportedException();

        public Task SaveAndPublishAsync(IEnumerable<object> events, CancellationToken cancellationToken) =>
            ++Attempts <= failures ? throw new InvalidOperationException("conflict") : Task.CompletedTask;
    }
}
