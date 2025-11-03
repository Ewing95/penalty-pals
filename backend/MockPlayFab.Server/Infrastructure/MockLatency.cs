using Microsoft.Extensions.Options;

namespace MockPlayFab.Server.Infrastructure;

public sealed class MockLatencyOptions
{
    /// <summary>Delay added before every grant, to imitate the real economy service under load.</summary>
    public int GrantMs { get; set; }
}

public sealed class MockLatency(IOptionsMonitor<MockLatencyOptions> options)
{
    public Task BeforeGrantAsync()
    {
        var delay = options.CurrentValue.GrantMs;
        return delay > 0 ? Task.Delay(delay) : Task.CompletedTask;
    }
}
