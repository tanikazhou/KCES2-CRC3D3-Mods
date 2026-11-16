using KCES2.Fusebox;

namespace CRC3D3.EscMenu;

/// <summary>Guard tag that runs an action when its feature turns off.</summary>
/// <remarks>
/// <see cref="FeatureGuard.Run"/> does nothing once feature is off, so cleanup that must still run (close of open panel, whose
/// input layer and blocker would otherwise take all input) goes through this tag.
/// </remarks>
internal sealed class OnFeatureOff : IGuardedTag
{
    private readonly Action _action;

    /// <summary>Initializes a new instance of the <see cref="OnFeatureOff"/> class.</summary>
    /// <param name="action">Action to run once, when feature turns off.</param>
    public OnFeatureOff(Action action)
    {
        _action = action;
    }

    /// <inheritdoc/>
    void IGuardedTag.MarkFailed() => _action();
}
