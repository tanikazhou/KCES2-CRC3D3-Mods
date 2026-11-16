using AwesomeAssertions;
using KCES2.Fusebox;
using KCES2.Fusebox.Tests.Support;
using Xunit;

namespace CRC3D3.EscMenu.Tests;

/// <summary>Tests of <see cref="OnFeatureOff"/>: action runs when guard turns feature off, after which guarded calls do nothing.</summary>
public class OnFeatureOffTests : IDisposable
{
    private const string MenuFeature = "EscMenu";

    private readonly LogCapture _log = new();

    public void Dispose() => _log.Dispose();

    /// <summary>Panel close must not go through guarded call: once feature is off, guarded close does nothing.</summary>
    [Fact]
    public void FeatureFails_RunsActionOnce()
    {
        var guard = new FeatureGuard(_log.Source);
        int closed = 0;
        guard.Start(MenuFeature, static () => { }, [new OnFeatureOff(() => closed++)]);

        guard.Run(MenuFeature, static () => throw new InvalidOperationException("text hook"));
        guard.Run(MenuFeature, () => closed += 100);

        closed.Should().Be(1);
    }
}
