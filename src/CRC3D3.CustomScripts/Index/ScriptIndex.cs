using System.Diagnostics;

namespace CRC3D3.CustomScripts.Index;

/// <summary>Current served scripts of mod folders.</summary>
/// <remarks>
/// Call scans root again when last scan is <see cref="RescanMs"/> old or more, so new, edited and removed files count within that time.
/// CRC3D3 asks for many scripts within one second (e.g. at day end), and each scan reads folder entries + file sizes.
/// Callers run on any thread: one lock covers scan, compare, report and store, so change is reported once.
/// </remarks>
internal sealed class ScriptIndex
{
    /// <summary>Min time between two scans, in ms.</summary>
    internal const long RescanMs = 1000;

    private readonly object _lock = new();
    private readonly string _root;
    private readonly Action<ModSnapshot> _changed;
    private readonly Func<string, byte[]> _readAllBytes;
    private readonly Func<long> _nowMs;
    private ModSnapshot _last;
    private long _scannedAtMs;

    /// <summary>Initializes a new instance of the <see cref="ScriptIndex"/> class.</summary>
    /// <param name="root">Root folder of mod folders.</param>
    /// <param name="changed">Called with new snapshot at first scan and at each change; runs inside lock.</param>
    internal ScriptIndex(string root, Action<ModSnapshot> changed)
        : this(root, changed, File.ReadAllBytes, Stopwatch.StartNew())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ScriptIndex"/> class.</summary>
    /// <param name="root">Root folder of mod folders.</param>
    /// <param name="changed">Called with new snapshot at first scan and at each change; runs inside lock.</param>
    /// <param name="readAllBytes">Reads file; tests replace it to fail between scan and read.</param>
    /// <param name="nowMs">Current time in ms; tests replace it to move time.</param>
    internal ScriptIndex(string root, Action<ModSnapshot> changed, Func<string, byte[]> readAllBytes, Func<long> nowMs)
    {
        _root = root;
        _changed = changed;
        _readAllBytes = readAllBytes;
        _nowMs = nowMs;
    }

    private ScriptIndex(string root, Action<ModSnapshot> changed, Func<string, byte[]> readAllBytes, Stopwatch clock)
        : this(root, changed, readAllBytes, () => clock.ElapsedMilliseconds)
    {
    }

    /// <summary>Scans root, if due, and reports change.</summary>
    internal void Refresh() => Current();

    /// <summary>Determines whether a mod serves key.</summary>
    internal bool Has(string key) => Current().Served.ContainsKey(key);

    /// <summary>Reads served file of key.</summary>
    /// <returns>Bytes, or error with entry when read fails or file is now empty or too large, or <see cref="ScriptRead.NotServed"/>.</returns>
    internal ScriptRead Read(string key)
    {
        if (!Current().Served.TryGetValue(key, out ScriptEntry entry))
        {
            return ScriptRead.NotServed;
        }

        try
        {
            // File can change after scan (snapshot is up to RescanMs old): same size rules as scan.
            byte[] data = _readAllBytes(entry.FullPath);
            return data.Length == 0 ? new ScriptRead(null, entry, "empty file")
                : data.Length > ModScan.MaxBytes ? new ScriptRead(null, entry, "over 1 MiB")
                : new ScriptRead(data, entry, null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new ScriptRead(null, entry, e.Message);
        }
    }

    private ModSnapshot Current()
    {
        lock (_lock)
        {
            long now = _nowMs();
            if (_last != null && now - _scannedAtMs < RescanMs)
            {
                return _last;
            }

            ModSnapshot snapshot = ModScan.Scan(_root);
            if (!snapshot.SameAs(_last))
            {
                // Report first: if it throws, next request scans and reports again, so no file is served without its log line.
                _changed(snapshot);
                _last = snapshot;
            }

            _scannedAtMs = now;
            return _last;
        }
    }
}
