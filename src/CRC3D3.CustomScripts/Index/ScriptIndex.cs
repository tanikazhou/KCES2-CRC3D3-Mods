namespace CRC3D3.CustomScripts.Index;

/// <summary>Current served scripts of mod folders.</summary>
/// <remarks>
/// Each call scans root again, so new, edited and removed files count at next request.
/// Callers run on any thread: one lock covers scan, compare, report and store, so change is reported once.
/// </remarks>
internal sealed class ScriptIndex
{
    private readonly object _lock = new();
    private readonly string _root;
    private readonly Action<ModSnapshot> _changed;
    private readonly Func<string, byte[]> _readAllBytes;
    private ModSnapshot _last;

    /// <summary>Initializes a new instance of the <see cref="ScriptIndex"/> class.</summary>
    /// <param name="root">Root folder of mod folders.</param>
    /// <param name="changed">Called with new snapshot at first scan and at each change; runs inside lock.</param>
    internal ScriptIndex(string root, Action<ModSnapshot> changed)
        : this(root, changed, File.ReadAllBytes)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ScriptIndex"/> class.</summary>
    /// <param name="root">Root folder of mod folders.</param>
    /// <param name="changed">Called with new snapshot at first scan and at each change; runs inside lock.</param>
    /// <param name="readAllBytes">Reads file; tests replace it to fail between scan and read.</param>
    internal ScriptIndex(string root, Action<ModSnapshot> changed, Func<string, byte[]> readAllBytes)
    {
        _root = root;
        _changed = changed;
        _readAllBytes = readAllBytes;
    }

    /// <summary>Scans root and reports change.</summary>
    internal void Refresh() => Current();

    /// <summary>Determines whether a mod serves key, after new scan.</summary>
    internal bool Has(string key) => Current().Served.ContainsKey(key);

    /// <summary>Reads served file of key, after new scan.</summary>
    /// <returns>Bytes, or error with entry when read fails, or <see cref="ScriptRead.NotServed"/>.</returns>
    internal ScriptRead Read(string key)
    {
        if (!Current().Served.TryGetValue(key, out ScriptEntry entry))
        {
            return ScriptRead.NotServed;
        }

        try
        {
            return new ScriptRead(_readAllBytes(entry.FullPath), entry, null);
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
            ModSnapshot snapshot = ModScan.Scan(_root);
            if (snapshot.SameAs(_last))
            {
                return _last;
            }

            // Report first: if it throws, next request reports again, so no file is served without its log line.
            _changed(snapshot);
            _last = snapshot;
            return snapshot;
        }
    }
}
