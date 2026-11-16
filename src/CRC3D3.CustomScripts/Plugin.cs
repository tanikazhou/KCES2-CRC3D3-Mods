using BepInEx;
using BepInEx.Logging;
using KCES2.Fusebox;
using UnityEngine.SceneManagement;

namespace CRC3D3.CustomScripts;

/// <summary>Serves .ks files from mod folders to CRC3D3.</summary>
[BepInPlugin(Guid, "CRC3D3 Custom Scripts", Version)]
[BepInProcess("CRC 3D 3.exe")]
public class Plugin : BaseUnityPlugin
{
    /// <summary>Plugin GUID.</summary>
    // ReSharper disable once MemberCanBePrivate.Global
    public const string Guid = "crc3d3.customscripts";

    /// <summary>Plugin version.</summary>
    // ReSharper disable once MemberCanBePrivate.Global
    public const string Version = "0.1.0";

    internal static ManualLogSource Log;

    internal static FeatureGuard Guard;

    /// <remarks>CRC3D3 file system does not exist yet at plugin start, so hook waits for scene load.</remarks>
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) =>
        Guard.Run(ScriptHook.Feature, static () =>
        {
            if (ScriptHook.TryInstall())
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
            }
        });

    private void Awake()
    {
        Log = Logger;
        Guard = new FeatureGuard(Log);
        var settings = new SettingList(Config);

        Guard.Start(ScriptHook.Feature, () =>
        {
            ScriptHook.Bind(settings);
            Directory.CreateDirectory(ScriptHook.Root);
            SceneManager.sceneLoaded += OnSceneLoaded;
        });
    }

    private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;
}
