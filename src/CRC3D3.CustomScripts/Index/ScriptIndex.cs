using System.Diagnostics;
using CRC3D3.CustomScripts.Patching;

namespace CRC3D3.CustomScripts.Index;

/// <summary>Current served scripts of mod folders.</summary>
/// <remarks>
/// Call scans root again when last scan is <see cref="RescanMs"/> old or more, so new, edited and removed files count within that time.
/// CRC3D3 asks for many scripts within one second (e.g. at day end), and each scan reads folder entries + file sizes.
/// Callers run on any thread: one lock covers scan, compare, patch evaluation, report build and store, so change is reported once.
/// Only thread that found change writes its lines, after lock: another thread can serve new file just before its line is written.
/// Patched bytes are made at change, so request without change reads no file for patched key; copies are read at each request.
/// </remarks>
internal sealed class ScriptIndex
{
    /// <summary>Min time between two scans, in ms.</summary>
    internal const long RescanMs = 1000;

    private readonly object _lock = new();
    private readonly string _root;
    private readonly Func<ModSnapshot, PatchResult> _patch;
    private readonly Func<ModSnapshot, PatchResult, IReadOnlyList<ReportLine>> _report;
    private readonly Action<IReadOnlyList<ReportLine>> _write;
    private readonly Func<string, byte[]> _readAllBytes;
    private readonly Func<long> _nowMs;
    private ModSnapshot _last;
    private PatchResult _patches = PatchResult.Empty;
    private long _scannedAtMs;

    /// <summary>Initializes a new instance of the <see cref="ScriptIndex"/> class.</summary>
    /// <param name="root">Root folder of mod folders.</param>
    /// <param name="patch">Applies patch files of new snapshot; runs inside lock.</param>
    /// <param name="report">Builds log lines of new snapshot + patch result at first scan and at each change; runs inside lock.</param>
    /// <param name="write">Writes log lines of one change; runs after lock is released.</param>
    internal ScriptIndex(
        string root,
        Func<ModSnapshot, PatchResult> patch,
        Func<ModSnapshot, PatchResult, IReadOnlyList<ReportLine>> report,
        Action<IReadOnlyList<ReportLine>> write)
        : this(root, patch, report, write, File.ReadAllBytes, Stopwatch.StartNew())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ScriptIndex"/> class.</summary>
    /// <param name="root">Root folder of mod folders.</param>
    /// <param name="patch">Applies patch files of new snapshot; runs inside lock.</param>
    /// <param name="report">Builds log lines of new snapshot + patch result at first scan and at each change; runs inside lock.</param>
    /// <param name="write">Writes log lines of one change; runs after lock is released.</param>
    /// <param name="readAllBytes">Reads served copy; tests replace it to fail between scan and read.</param>
    /// <param name="nowMs">Current time in ms; tests replace it to move time.</param>
    internal ScriptIndex(
        string root,
        Func<ModSnapshot, PatchResult> patch,
        Func<ModSnapshot, PatchResult, IReadOnlyList<ReportLine>> report,
        Action<IReadOnlyList<ReportLine>> write,
        Func<string, byte[]> readAllBytes,
        Func<long> nowMs)
    {
        _root = root;
        _patch = patch;
        _report = report;
        _write = write;
        _readAllBytes = readAllBytes;
        _nowMs = nowMs;
    }

    private ScriptIndex(
        string root,
        Func<ModSnapshot, PatchResult> patch,
        Func<ModSnapshot, PatchResult, IReadOnlyList<ReportLine>> report,
        Action<IReadOnlyList<ReportLine>> write,
        Func<string, byte[]> readAllBytes,
        Stopwatch clock)
        : this(root, patch, report, write, readAllBytes, () => clock.ElapsedMilliseconds)
    {
    }

    /// <summary>Scans root, if due, and reports change.</summary>
    internal void Refresh() => Current(out _);

    /// <summary>Determines whether a mod serves key.</summary>
    internal bool Has(string key) => Current(out _).Served.ContainsKey(key);

    /// <summary>Reads served file of key.</summary>
    /// <returns>
    /// Patched bytes from cache; else copy bytes, or error with entry when read fails or file is now empty or too large;
    /// else <see cref="ScriptRead.NotServed"/>.
    /// </returns>
    internal ScriptRead Read(string key)
    {
        ModSnapshot snapshot = Current(out PatchResult patches);
        if (patches.Scripts.TryGetValue(key, out PatchedScript patched))
        {
            return new ScriptRead(patched.Data, patched.Copy, null, patched);
        }

        if (!snapshot.Served.TryGetValue(key, out ScriptEntry entry))
        {
            return ScriptRead.NotServed;
        }

        try
        {
            // File can change after scan (snapshot is up to RescanMs old): same size rules as scan.
            byte[] data = _readAllBytes(entry.FullPath);
            return data.Length == 0 ? new ScriptRead(null, entry, "empty file", null)
                : data.Length > ModScan.MaxBytes ? new ScriptRead(null, entry, "over 1 MiB", null)
                : new ScriptRead(data, entry, null, null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new ScriptRead(null, entry, e.Message, null);
        }
    }

    private ModSnapshot Current(out PatchResult patches)
    {
        IReadOnlyList<ReportLine> lines = null;
        ModSnapshot current;
        lock (_lock)
        {
            long now = _nowMs();
            if (_last != null && now - _scannedAtMs < RescanMs)
            {
                patches = _patches;
                return _last;
            }

            ModSnapshot snapshot = ModScan.Scan(_root);
            _scannedAtMs = now;
            if (!snapshot.SameAs(_last))
            {
                // Report first: if it throws, next scan reports again (max once per RescanMs), so no file is served without its log line.
                PatchResult result = _patch(snapshot);
                lines = _report(snapshot, result);
                _last = snapshot;
                _patches = result;
            }

            patches = _patches;
            current = _last;
        }

        // Disk writes of log stay outside lock, so other script requests do not wait for them.
        if (lines != null)
        {
            _write(lines);
        }

        return current;
    }
}
