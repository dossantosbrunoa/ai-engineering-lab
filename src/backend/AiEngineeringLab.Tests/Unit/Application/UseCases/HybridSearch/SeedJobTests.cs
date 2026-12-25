using AiEngineeringLab.Api.Features.HybridSearch;
using AiEngineeringLab.Application.UseCases.HybridSearch;
using AiEngineeringLab.Domain.HybridSearch;
using AiEngineeringLab.Infrastructure.PostgreSql;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using static AiEngineeringLab.Tests.TestSupport.Features.HybridSearch.HybridCorpusFixture;

namespace AiEngineeringLab.Tests.Unit.Application.UseCases.HybridSearch;

public sealed class SeedJobTests
{
    private static readonly SeedPlan Plan = new(new Corpus("sha", "fixture", "fixture", "1", [Passage("a", "one"), Passage("b", "two")]), [], 1);

    private sealed class CountingLease : IDisposable
    {
        public int Disposed { get; private set; }

        public void Dispose() => Disposed++;
    }

    [Fact]
    public void Start_ReleasesTheLeaseWhenTheLoadingCannotBeQueued()
    {
        // The service is not running, so the first loading stays in the queue of one and the second cannot enter it.
        var job = new SeedJob(null!, null!, NullLogger<SeedJob>.Instance);
        var first = new CountingLease();
        var second = new CountingLease();

        job.Start(Plan, first);
        Assert.Throws<InvalidOperationException>(() => job.Start(Plan, second));

        Assert.Equal((0, 1), (first.Disposed, second.Disposed));
    }

    [Fact]
    public void Cancel_MarksOnlyALoadingThatIsRunning()
    {
        var job = new SeedJob(null!, null!, NullLogger<SeedJob>.Instance);
        Assert.Equal(SeedProgress.Idle, job.Cancel());

        Assert.Equal(new SeedProgress(true, 2, 1, false, null), job.Start(Plan, new CountingLease()));

        Assert.Equal(new SeedProgress(true, 2, 1, true, null), job.Cancel());
        Assert.True(job.Progress.CancelRequested);
    }

    [Fact]
    public async Task AnUnexpectedFailure_EndsWithAStableCodeAndReleasesTheLease()
    {
        // The container has no SeedUseCase, so the loading fails as soon as it starts.
        await using var services = new ServiceCollection().BuildServiceProvider();
        using var job = new SeedJob(services.GetRequiredService<IServiceScopeFactory>(), new DatabaseFailureClassifier(), NullLogger<SeedJob>.Instance);
        var lease = new CountingLease();
        await job.StartAsync(CancellationToken.None);

        job.Start(Plan, lease);
        await job.Completion.WaitAsync(TimeSpan.FromSeconds(10));
        await job.StopAsync(CancellationToken.None);

        Assert.False(job.Progress.Running);
        Assert.Equal("HYBRID_SEARCH_FAILED", job.Progress.Error?.Code);
        Assert.Equal(1, lease.Disposed);
    }
}
