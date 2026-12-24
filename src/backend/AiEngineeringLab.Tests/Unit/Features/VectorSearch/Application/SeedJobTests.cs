using AiEngineeringLab.Api.Features.VectorSearch.Application;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using Microsoft.Extensions.Logging.Abstractions;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Application;

public sealed class SeedJobTests
{
    private sealed class CountingLease : IDisposable
    {
        public int Disposed { get; private set; }

        public void Dispose() => Disposed++;
    }

    [Fact]
    public void Start_ReleasesTheLeaseWhenTheLoadingCannotBeQueued()
    {
        // The service is not running, so the first loading stays in the queue of one and the second cannot enter it.
        var job = new SeedJob(null!, NullLogger<SeedJob>.Instance);
        var plan = new SeedPlan(100, new Corpus(new string('0', 64), "fixture/source", "20240101", new string('0', 40), []), [], 0);
        var first = new CountingLease();
        var second = new CountingLease();

        job.Start(plan, first);
        Assert.Throws<InvalidOperationException>(() => job.Start(plan, second));

        Assert.Equal((0, 1), (first.Disposed, second.Disposed));
    }
}
