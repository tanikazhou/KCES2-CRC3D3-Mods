using BepInEx;
using BepInEx.Configuration;
using CRC3D3.CustomScripts.Index;
using KCES2.Fusebox;
using WfSystem.ResourceManagement;

namespace CRC3D3.CustomScripts;

/// <summary>Serves .ks files of mod folders through CRC3D3 file system.</summary>
/// <remarks>
/// <para>
/// CRC3D3 reads every file through <see cref="NativeFileManager.fileSystem"/>, a <see cref="FileSystemHook"/>.
/// Its two callbacks are free: CRC3D3 never sets them. Hook keeps earlier callbacks and calls them for every request it does not serve.
/// </para>
/// <para>
/// CRC3D3 makes one <see cref="FileSystemHook"/> per process (<see cref="GameResource.InitializeAsync"/> has one caller), so hook is set once.
/// Native code calls callbacks, also from loader threads: they use no Unity API and no <see cref="FeatureGuard"/>, and catch every exception.
/// </para>
/// </remarks>
internal static class ScriptHook
{
    internal const string Feature = "ScriptHook";

    private static readonly object _logLock = new();
    private static readonly HashSet<string> _servedLogged = new(StringComparer.OrdinalIgnoreCase);
    private static ConfigEntry<bool> _enabled;
    private static volatile bool _serving;
    private static ScriptIndex _index;
    private static AFileSystemBase _base;
    private static Func<AFileSystemBase, string, bool> _prevExists;
    private static Func<AFileSystemBase, string, AFileBase> _prevGet;

    /// <summary>Root folder of mod folders.</summary>
    internal static string Root => Path.Combine(Paths.BepInExRootPath, "CustomScripts");

    internal static void Bind(SettingList settings)
    {
        _enabled = settings.Bind(
            "Scripts",
            "Enabled",
            true,
            "Serve .ks files from the mod folders in BepInEx/CustomScripts/. Off: the game uses only its own scripts.");
        _serving = _enabled.Value;
        _enabled.SettingChanged += static (_, _) =>
        {
            _serving = _enabled.Value;
            Plugin.Log.LogInfo("CustomScripts: scripts " + (_serving ? "served" : "not served") + " (setting changed)");
        };
    }

    /// <summary>Sets callbacks on CRC3D3 file system.</summary>
    /// <returns><see langword="true"/> when hook is set; <see langword="false"/> when file system does not exist yet.</returns>
    /// <remarks>Scan + report run before callbacks are set, so failed scan leaves CRC3D3 file system as it was.</remarks>
    internal static bool TryInstall()
    {
        FileSystemHook fs = GameResource.NativeFileManager.fileSystem;
        if (fs == null)
        {
            return false;
        }

        _base = fs.baseSystem;
        _index = new ScriptIndex(Root, OnChanged);
        _index.Refresh();

        _prevExists = fs.callbackIsExistentFile;
        _prevGet = fs.callbackGetFile;
        fs.callbackIsExistentFile = OnExists;
        fs.callbackGetFile = OnGet;
        Plugin.Log.LogInfo("CustomScripts: hook installed, folder " + RelativeToGame(Root));
        return true;
    }

    private static void OnChanged(ModSnapshot snapshot)
    {
        foreach (ReportLine line in ScanReport.Build(snapshot, static key => _base.IsExistentFile(key)))
        {
            switch (line.Level)
            {
                case ReportLevel.Error:
                    Plugin.Log.LogError(line.Text);
                    break;
                case ReportLevel.Warning:
                    Plugin.Log.LogWarning(line.Text);
                    break;
                default:
                    Plugin.Log.LogInfo(line.Text);
                    break;
            }
        }
    }

    private static bool OnExists(AFileSystemBase baseSystem, string path)
    {
        try
        {
            string key = _serving ? ScriptKey.FromRequest(path) : null;
            if (key != null && _index.Has(key))
            {
                return true;
            }
        }
        catch (Exception e)
        {
            Plugin.Log.LogError("CustomScripts: exists check failed for " + path + ": " + e.Message);
        }

        return _prevExists != null ? _prevExists(baseSystem, path) : baseSystem.IsExistentFile(path);
    }

    private static AFileBase OnGet(AFileSystemBase baseSystem, string path)
    {
        try
        {
            string key = _serving ? ScriptKey.FromRequest(path) : null;
            if (key != null)
            {
                ScriptRead read = _index.Read(key);
                if (read.Data != null)
                {
                    LogServed(read.Entry, read.Data.Length);
                    return WfFile.CreateFromManaged(read.Data);
                }

                if (read.Error != null)
                {
                    Plugin.Log.LogError("CustomScripts: cannot read " + key + " from " + read.Entry.ModId + ": " + read.Error + "; serving the game file");
                }
            }
        }
        catch (Exception e)
        {
            Plugin.Log.LogError("CustomScripts: read failed for " + path + ": " + e.Message);
        }

        return _prevGet != null ? _prevGet(baseSystem, path) : baseSystem.FileOpen(path);
    }

    /// <summary>Logs served file once per key and mod.</summary>
    private static void LogServed(ScriptEntry entry, int bytes)
    {
        lock (_logLock)
        {
            if (!_servedLogged.Add(entry.ModId + "/" + entry.Key))
            {
                return;
            }
        }

        Plugin.Log.LogInfo("CustomScripts: served " + entry.Key + " from " + entry.ModId + ", " + bytes + " bytes");
    }

    private static string RelativeToGame(string path)
    {
        string game = Paths.GameRootPath;
        return path.StartsWith(game, StringComparison.OrdinalIgnoreCase) ? path.Substring(game.Length).TrimStart('\\', '/') : path;
    }
}
