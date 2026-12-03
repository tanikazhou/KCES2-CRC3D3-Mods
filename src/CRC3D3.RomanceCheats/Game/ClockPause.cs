using CRC;
using CRC3D3.RomanceCheats.Model;
using CRCRomanceSystem;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CRC3D3.RomanceCheats.Game;

/// <summary>Pause/play button in Time Left panel: stops play clock only.</summary>
/// <remarks>
/// <para>Pause holds play clock scale at 0 and never changes <see cref="RomancePlayTimeScaleState"/>: <see cref="PlayController"/> multiplies
/// stat ticks by <see cref="RomancePlayTimeController.PlayTimeScale"/>, so commands still raise stats. CRC3D3 pause sets that scale to 0.</para>
/// <para>Each CRC3D3 scale change (speed buttons, holds such as <c>AwayFromMain</c>) calls <see cref="PlayTimeManager.SetTimeScale"/>, then raises
/// <see cref="RomancePlayTimeScaleState.OnEffectiveScaleChanged"/>; handler sets clock scale back to 0 while paused.</para>
/// <para>Button is clone of Command Options pause button, direct child of Time Left panel. Attach skips modes without play clock:
/// <see cref="ClockPanelController"/> hides its children only in its <c>OnEnable</c>, before attach.
/// Clone gets no CRC3D3 click handler: <see cref="ButtonBase"/> delegates are not serialized.</para>
/// </remarks>
internal static class ClockPause
{
    /// <summary>Feature name in plugin guard.</summary>
    public const string Feature = "Pause button";

    private const string ButtonName = "RomanceCheats.PauseButton";

    /// <remarks>Command Options button is 68 px; Time Left label row is about 40 px high.</remarks>
    private const float Scale = 0.42f;

    private static readonly Vector2 _corner = new(1f, 1f);
    private static readonly Vector2 _offset = new(-8f, -8f);

    private static bool _paused;

    /// <summary>Scale state with own handler; <see langword="null"/> if none.</summary>
    private static RomancePlayTimeScaleState _scaleState;

    /// <summary>Button of current romance scene; <see langword="null"/> if none.</summary>
    private static ButtonBase _button;

    /// <summary>Adds release handler.</summary>
    public static void Init() => SceneHooks.Released += OnReleased;

    /// <summary>Adds button to Time Left panel, or finds it after position change.</summary>
    public static void Attach(Panels panels)
    {
        if (!Settings.PauseButton.Value) return;

        if (panels.Clock == null || panels.CommandOption == null || panels.CommandOption.PauseButton == null)
        {
            Plugin.Log.LogWarning("Pause button not added: Time Left or Command Options panel missing");
            return;
        }

        SceneRomanceSystemController scene = SceneRomanceSystemController.Instance;
        if (scene != null && !scene.ModeSessionPolicy.AdvancesPlayClock)
        {
            Plugin.Log.LogInfo("Pause button not added: romance mode without play clock");
            return;
        }

        Transform parent = panels.Clock.transform;
        Transform existing = parent.Find(ButtonName);
        _button = existing != null ? existing.GetComponent<ButtonBase>() : Create(panels.CommandOption.PauseButton, parent);
        _button.IsSelected = _paused;
        if (existing == null) Plugin.Log.LogInfo($"Pause button added to Time Left panel, paused {_paused}");

        RomancePlayTimeController playTime = Romance.PlayTime();
        if (playTime == null)
        {
            Plugin.Log.LogWarning("Pause button: no play time controller, pause not kept on speed change");
            return;
        }

        if (ReferenceEquals(playTime.ScaleState, _scaleState)) return;

        _scaleState = playTime.ScaleState;
        _scaleState.OnEffectiveScaleChanged += OnScaleChanged;
    }

    private static ButtonBase Create(ButtonBase source, Transform parent)
    {
        GameObject clone = Object.Instantiate(source.gameObject, parent, false);
        clone.name = ButtonName;
        var rect = (RectTransform)clone.transform;
        rect.anchorMin = _corner;
        rect.anchorMax = _corner;
        rect.pivot = _corner;
        rect.anchoredPosition = _offset;
        rect.localScale = new Vector3(Scale, Scale, 1f);
        rect.SetAsLastSibling();
        ButtonBase button = clone.GetComponent<ButtonBase>();
        button.OnLeftClick = Toggle;
        return button;
    }

    private static void Toggle() => Plugin.Guard.Run(Feature, static () =>
    {
        RomancePlayTimeController playTime = Romance.PlayTime();
        if (!Romance.TryClock(out PlayTimeManager manager, out GameClockManager clock))
        {
            Plugin.Log.LogWarning("Pause button: no play clock");
            return;
        }

        SetPause(!_paused, playTime, manager, clock);
    });

    /// <remarks>Runs only on scale changes, not per frame.</remarks>
    private static void OnScaleChanged()
    {
        if (!_paused) return;

        Plugin.Guard.Run(Feature, static () =>
        {
            if (!Romance.TryClock(out _, out GameClockManager clock))
            {
                Plugin.Log.LogWarning("Pause not kept: no play clock");
                return;
            }

            clock.TimeScale = 0d;
            Plugin.Log.LogInfo($"Pause kept: CRC3D3 scale {_scaleState?.EffectiveScale} -> clock scale {clock.TimeScale}");
        });
    }

    private static void SetPause(bool on, RomancePlayTimeController playTime, PlayTimeManager manager, GameClockManager clock)
    {
        _paused = on;
        if (on) clock.TimeScale = 0d;
        else manager.SetTimeScale(playTime.PlayTimeScale);
        if (_button != null) _button.IsSelected = on;
        Plugin.Log.LogInfo($"Pause {(on ? "on" : "off")}: clock scale {clock.TimeScale}, Time Left {TimeText.Format(manager.RemainingTime)}");
    }

    /// <remarks>Runs at romance scene destroy too: scene objects can be destroyed, so only own state resets then.</remarks>
    private static void OnReleased()
    {
        _button = null;
        _scaleState?.OnEffectiveScaleChanged -= OnScaleChanged;
        _scaleState = null;
        if (!_paused) return;

        _paused = false;
        RomancePlayTimeController playTime = Romance.PlayTime();
        if (playTime == null || !Romance.TryClock(out PlayTimeManager manager, out GameClockManager clock))
        {
            Plugin.Log.LogInfo("Pause off at release: play clock gone");
            return;
        }

        manager.SetTimeScale(playTime.PlayTimeScale);
        Plugin.Log.LogInfo($"Pause off at release: clock scale {clock.TimeScale}");
    }
}
