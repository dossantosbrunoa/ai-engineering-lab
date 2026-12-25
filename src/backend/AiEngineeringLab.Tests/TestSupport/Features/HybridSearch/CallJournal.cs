namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>
/// The calls made to the test doubles of one lab, in order. A test can make a call slow, to see which measured time
/// includes it.
/// </summary>
public sealed class CallJournal
{
    public List<string> Calls { get; } = [];

    public Dictionary<string, TimeSpan> Delays { get; } = [];

    public Task RecordAsync(string call)
    {
        Calls.Add(call);
        return Delays.TryGetValue(call, out var delay) ? Task.Delay(delay) : Task.CompletedTask;
    }
}
