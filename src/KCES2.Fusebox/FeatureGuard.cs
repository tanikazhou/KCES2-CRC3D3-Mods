#nullable enable
using BepInEx.Logging;

// ReSharper disable once CheckNamespace
namespace KCES2.Fusebox;

/// <summary>
/// Per-feature exception fuse guard.
/// Provides methods for catching exceptions per feature, logging once, and turning off only that feature.
/// </summary>
/// <remarks>
/// <para>Catches exceptions per feature, logs once and turns off only that feature for this session.
/// Never writes config file: error must not switch feature off on disk.</para>
/// <para>Lock guards set of stopped features: some plugins call <see cref="Run"/> or <see cref="Fail"/> from loader threads of KCES2
/// and of games that use it.</para>
/// <para>Keep references to KCES2 and game types and members inside lambdas or other methods.
/// In Awake body or static initializer, Mono fails while it compiles method, outside any try.</para>
/// </remarks>
/// <example>
/// Usage (Plugin.Awake):
/// <code>
/// Guard = new FeatureGuard(Log);
/// Guard.Start(PlayerPosition.Feature, () =&gt;
/// {
///     PlayerPosition.Bind(settings);
///     Guard.AddTick(PlayerPosition.Feature, PlayerPosition.Tick);
/// }, [PlayerPosition.Hint]);
/// </code>
/// Plugin Update: <c>Guard.TickAll()</c>.
/// </example>
internal sealed class FeatureGuard
{
    private readonly ManualLogSource _log;

    private readonly HashSet<string> _off = new(StringComparer.Ordinal);
    private readonly List<Entry> _ticks = [];

    /// <remarks>Tags per feature, marked when feature turns off; guarded by same lock as stopped features.</remarks>
    private readonly Dictionary<string, IGuardedTag[]> _tags = new(StringComparer.Ordinal);

    /// <remarks>Count of stopped features, so <see cref="IsOff"/> skips lock while none is stopped (normal case, called per frame).</remarks>
    private volatile int _offCount;

    /// <summary>Initializes guard that logs to plugin log.</summary>
    /// <param name="log">Plugin log for errors of stopped features.</param>
    public FeatureGuard(ManualLogSource log)
    {
        _log = log;
    }

    /// <summary>Determines whether exception turned feature off, at start or while running.</summary>
    // ReSharper disable once MemberCanBePrivate.Global
    public bool IsOff(string feature)
    {
        if (_offCount == 0)
        {
            return false;
        }

        lock (_off)
        {
            return _off.Contains(feature);
        }
    }

    /// <summary>Runs start steps (Bind, patches, registration).</summary>
    /// <param name="feature">Feature name.</param>
    /// <param name="start">Start steps.</param>
    /// <param name="tags">Tags of feature (key hints, menu rows), or <see langword="null"/>.
    /// When feature turns off, guard calls <see cref="IGuardedTag.MarkFailed"/> on each.</param>
    /// <returns><see langword="true"/> if start steps ran without exception; otherwise, <see langword="false"/> (feature is then off).</returns>
    /// <remarks>Tags of repeated feature name add to stored ones. If feature is off already, its tags are marked at once.</remarks>
    public bool Start(string feature, Action start, IGuardedTag[]? tags = null)
    {
        if (tags is { Length: > 0 })
        {
            bool off;
            lock (_off)
            {
                _tags[feature] = _tags.TryGetValue(feature, out IGuardedTag[]? stored) ? [.. stored, .. tags] : tags;
                off = _off.Contains(feature);
            }

            if (off)
            {
                MarkFailed(feature, tags);
            }
        }

        try
        {
            start();
            return true;
        }
        catch (Exception e)
        {
            Disable(feature, "start", e);
            return false;
        }
    }

    /// <summary>Registers per-frame call. Main thread only.</summary>
    /// <remarks>Delegate made once; <see cref="TickAll"/> walks list by index, so no allocation per frame. Call added during tick runs in same pass.</remarks>
    public void AddTick(string feature, Action tick) => _ticks.Add(new Entry(feature, tick));

    /// <summary>Runs per-frame calls of features not off, in registration order. Main thread only.</summary>
    public void TickAll() => RunAll(_ticks, "tick");

    /// <summary>Guards one call.</summary>
    /// <remarks>For work not registered, e.g. inside event.</remarks>
    public void Run(string feature, Action action)
    {
        if (IsOff(feature))
        {
            return;
        }

        try
        {
            action();
        }
        catch (Exception e)
        {
            Disable(feature, "run", e);
        }
    }

    /// <summary>Turns feature off and logs exception.</summary>
    /// <remarks>For caller's own catch, e.g. inside patch where no delegate is wanted.</remarks>
    public void Fail(string feature, Exception e) => Disable(feature, "run", e);

    private void RunAll(List<Entry> list, string phase)
    {
        for (int i = 0; i < list.Count; i++)
        {
            Entry entry = list[i];
            if (IsOff(entry.Feature))
            {
                continue;
            }

            try
            {
                entry.Action();
            }
            catch (Exception e)
            {
                Disable(entry.Feature, phase, e);
            }
        }
    }

    private void Disable(string feature, string phase, Exception e)
    {
        IGuardedTag[]? tags;
        lock (_off)
        {
            if (!_off.Add(feature))
            {
                return;
            }

            _offCount = _off.Count;
            _tags.TryGetValue(feature, out tags);
        }

        _log.LogError($"{feature} off ({phase}): {e}");
        if (tags != null)
        {
            MarkFailed(feature, tags);
        }
    }

    /// <summary>Marks tags of stopped feature.</summary>
    /// <remarks>Runs outside lock: tag can call code of other plugin (key hint change signal).</remarks>
    private void MarkFailed(string feature, IGuardedTag?[] tags)
    {
        foreach (IGuardedTag? tag in tags)
        {
            if (tag == null)
            {
                continue;
            }

            try
            {
                tag.MarkFailed();
            }
            catch (Exception e)
            {
                _log.LogWarning($"{feature} tag not updated: {e.Message}");
            }
        }
    }

    private sealed class Entry
    {
        public readonly string Feature;
        public readonly Action Action;

        public Entry(string feature, Action action)
        {
            Feature = feature;
            Action = action;
        }
    }
}
