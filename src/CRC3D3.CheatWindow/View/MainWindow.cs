using BepInEx.Configuration;
using CRC3D3.CheatWindow.Game.Input;
using UnityEngine;

namespace CRC3D3.CheatWindow.View;

/// <summary>Cheat IMGUI window: tab list, open and close, drawing.</summary>
/// <remarks>
/// <para>Component enabled only while window is open: no <c>OnGUI</c> call while closed. <see cref="WindowKey"/> opens and closes it.</para>
/// <para>Tab list is fixed at open: tab switches and failed tabs apply at next open, so controls never change between IMGUI events of one frame.</para>
/// </remarks>
internal sealed class MainWindow : MonoBehaviour
{
    /// <summary>Feature name in plugin guard.</summary>
    public const string Feature = "Window";

    private const int WindowId = 0x43484554;
    private const float Width = 640f;
    private const float MaxScrollHeight = 600f;
    private const float ScreenMargin = 160f;

    private static readonly List<Tab> _tabs = [];
    private static readonly List<Tab> _shown = [];
    private static readonly GUILayoutOption[] _windowOptions = [GUILayout.Width(Width)];
    private static readonly GUI.WindowFunction _drawWindow = DrawWindow;

    private static MainWindow _instance;
    private static GUIContent[] _labels = [];
    private static GUILayoutOption[] _scrollOptions;
    private static Rect _rect = new(40f, 80f, Width, 10f);
    private static Vector2 _scroll;
    private static int _current;
    private static string _title;
    private static Action _deferred;
    private static CursorLockMode _lockBefore;
    private static bool _rotateBefore;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
    }

    /// <summary>Indicates whether window is open.</summary>
    public static bool IsOpen => _instance != null && _instance.enabled;

    /// <summary>Creates hidden host object with key watch and disabled window.</summary>
    public static void Init()
    {
        // CRC3D3 destroys visible persistent objects at start; hidden ones stay.
        var host = new GameObject("CRC3D3 CheatWindow") { hideFlags = HideFlags.HideAndDontSave };
        DontDestroyOnLoad(host);
        _instance = host.AddComponent<MainWindow>();
        _instance.enabled = false;
        host.AddComponent<WindowKey>();
    }

    /// <summary>Adds tab; toolbar shows tabs in order of <paramref name="tab"/>.</summary>
    /// <param name="tab">Tab.</param>
    /// <param name="feature">Guard feature of tab; failed tab drops out at next open.</param>
    /// <param name="setting">Switch that shows tab.</param>
    /// <param name="onOpen">Reads CRC3D3 values; runs at window open and when tab becomes current.</param>
    /// <param name="draw">Draws tab rows with <see cref="GUILayout"/>, inside window scroll view.</param>
    public static void AddTab(CheatTab tab, string feature, ConfigEntry<bool> setting, Action onOpen, Action draw)
    {
        _tabs.Add(new Tab(tab, feature, setting, onOpen, draw));
        _tabs.Sort((a, b) => a.Id.CompareTo(b.Id));
    }

    /// <summary>Runs action at start of next layout event of window, before any control is drawn.</summary>
    /// <param name="action">State change of click (pick, write); runs in guard of current tab. Newer call replaces older one not run yet.</param>
    /// <remarks>
    /// IMGUI must draw same controls in layout event and in event after it. A click changes state in middle of drawing; deferred change keeps
    /// controls of that event as they were laid out.
    /// </remarks>
    public static void Defer(Action action) => _deferred = action;

    /// <summary>Opens window if closed, else closes it.</summary>
    public static void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    /// <summary>Closes window and gives input back to CRC3D3.</summary>
    public static void Close()
    {
        if (!IsOpen) return;

        _instance.enabled = false;
        _deferred = null;
        ClickBlocker.SetActive(false);
        InputBlock.Set(false);
        RestoreCursor();
        Plugin.Log.LogInfo("Window closed");
    }

    private static void Open()
    {
        _title = $"Cheats ({Settings.Key.Value})";
        _shown.Clear();
        foreach (Tab tab in _tabs)
        {
            if (tab.Setting.Value && !Plugin.Guard.IsOff(tab.Feature)) _shown.Add(tab);
        }

        _labels = [.. _shown.Select(t => new GUIContent(t.Id.ToString()))];
        _current = Mathf.Clamp(_current, 0, Math.Max(0, _shown.Count - 1));
        _scrollOptions = [GUILayout.Height(Mathf.Min(MaxScrollHeight, Screen.height - ScreenMargin))];
        _instance.enabled = true;
        ClickBlocker.SetActive(true);
        InputBlock.Set(true);
        UnlockCursor();
        Plugin.Log.LogInfo($"Window opened: {_shown.Count} tabs");
        if (_shown.Count > 0) RunOpen(_shown[_current]);
    }

    /// <summary>Unlocks cursor as CRC3D3 F1 does, so window is clickable in mouse operation mode.</summary>
    /// <remarks>F1 runs in CRC3D3 input layer, which window blocks; camera turns to click-to-rotate, as after F1.</remarks>
    private static void UnlockCursor()
    {
        _lockBefore = Cursor.lockState;
        CameraMain camera = GameMain.MainCamera;
        _rotateBefore = camera != null && camera.clickToRotate;
        if (_lockBefore != CursorLockMode.Locked) return;

        Cursor.lockState = CursorLockMode.None;
        if (camera != null) camera.clickToRotate = true;
        Plugin.Log.LogInfo("Cursor unlocked for window");
    }

    /// <summary>Locks cursor again if window unlocked it.</summary>
    private static void RestoreCursor()
    {
        if (_lockBefore != CursorLockMode.Locked) return;

        Cursor.lockState = CursorLockMode.Locked;
        CameraMain camera = GameMain.MainCamera;
        if (camera != null) camera.clickToRotate = _rotateBefore;
        _lockBefore = CursorLockMode.None;
        Plugin.Log.LogInfo("Cursor locked again");
    }

    private static void RunOpen(Tab tab)
    {
        try
        {
            tab.OnOpen();
        }
        catch (Exception e)
        {
            Plugin.Guard.Fail(tab.Feature, e);
        }
    }

    /// <summary>Draws toolbar and current tab.</summary>
    /// <remarks>
    /// IMGUI calls window function from native code, after <c>OnGUI</c> returns: own catch, else exception repeats each event.
    /// <see cref="ExitGUIException"/> is control flow and passes. A failed tab turns its feature off and closes window.
    /// </remarks>
    private static void DrawWindow(int id)
    {
        if (_shown.Count == 0)
        {
            GUILayout.Label("No tab: all tab switches are off or failed.");
            GUI.DragWindow();
            return;
        }

        Tab tab = _shown[_current];
        if (Event.current.type == EventType.Layout && _deferred != null) RunDeferred(tab);
        if (!IsOpen) return;

        int picked = GUILayout.Toolbar(_current, _labels);
        _scroll = GUILayout.BeginScrollView(_scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, _scrollOptions);
        bool wrap = GUI.skin.label.wordWrap;
        GUI.skin.label.wordWrap = false;
        try
        {
            tab.Draw();
        }
        catch (Exception e) when (e is not ExitGUIException)
        {
            Plugin.Guard.Fail(tab.Feature, e);
            Close();
            return;
        }
        finally
        {
            // Shared skin: other IMGUI windows (ConfigurationManager) keep their wrap.
            GUI.skin.label.wordWrap = wrap;
        }

        GUILayout.EndScrollView();
        GUI.DragWindow();
        if (picked == _current) return;

        _current = picked;
        _scroll = Vector2.zero;
        Plugin.Log.LogInfo($"Tab {_shown[_current].Id}");
        RunOpen(_shown[_current]);
    }

    private static void RunDeferred(Tab tab)
    {
        Action action = _deferred;
        _deferred = null;
        try
        {
            action();
        }
        catch (Exception e)
        {
            Plugin.Guard.Fail(tab.Feature, e);
            Close();
        }
    }

    private void OnGUI()
    {
        try
        {
            _rect = GUILayout.Window(WindowId, _rect, _drawWindow, _title, _windowOptions);
            if (Event.current.type == EventType.Repaint) ClickBlocker.Cover(_rect);
        }
        catch (Exception e) when (e is not ExitGUIException)
        {
            Close();
            Plugin.Guard.Fail(Feature, e);
        }
    }

    /// <summary>One registered tab.</summary>
    private sealed class Tab
    {
        /// <summary>Initializes a new instance of the <see cref="Tab"/> class.</summary>
        public Tab(CheatTab id, string feature, ConfigEntry<bool> setting, Action onOpen, Action draw)
        {
            Id = id;
            Feature = feature;
            Setting = setting;
            OnOpen = onOpen;
            Draw = draw;
        }

        public CheatTab Id { get; }

        public string Feature { get; }

        public ConfigEntry<bool> Setting { get; }

        public Action OnOpen { get; }

        public Action Draw { get; }
    }
}
