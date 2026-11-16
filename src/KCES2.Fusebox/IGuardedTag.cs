#nullable enable

// ReSharper disable once CheckNamespace
namespace KCES2.Fusebox;

/// <summary>Tag of feature that <see cref="FeatureGuard"/> marks when feature turns off.</summary>
/// <remarks>Guard knows tag classes only through this interface, so each tag class stays opt-in per plugin.</remarks>
internal interface IGuardedTag
{
    /// <summary>Marks tag as failed for session.</summary>
    /// <remarks>Called once, outside guard lock, possibly on loader thread.</remarks>
    void MarkFailed();
}
