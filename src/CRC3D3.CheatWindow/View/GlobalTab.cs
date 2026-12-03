using CRC3D3.CheatWindow.Game;
using CRC3D3.CheatWindow.Game.Global;
using CRC3D3.CheatWindow.Model;
using UnityEngine;

namespace CRC3D3.CheatWindow.View;

/// <summary>Global tab: EC, prize points, Action Points, skill points, influence, town visitors, time.</summary>
/// <remarks>Values are read at tab open and after each write, never per frame.</remarks>
internal static class GlobalTab
{
    /// <summary>Feature name in plugin guard.</summary>
    public const string Feature = "Global";

    private const float LabelWidth = 120f;
    private const float FieldWidth = 150f;
    private const float SmallFieldWidth = 90f;
    private const int SlotsPerRow = 3;

    private static readonly GUILayoutOption[] _label = [GUILayout.Width(LabelWidth)];
    private static readonly GUILayoutOption[] _field = [GUILayout.Width(FieldWidth)];
    private static readonly GUILayoutOption[] _smallField = [GUILayout.Width(SmallFieldWidth)];

    private static readonly bool[] _slotAllowed = new bool[SlotJump.Slots.Count];

    private static GlobalSnapshot _snapshot;
    private static string _clock;
    private static string _busy;
    private static string _busyText;
    private static string _message;
    private static string _actionPoints;
    private static string _credits;
    private static string _prizePoints;
    private static string _skillPoints;
    private static string _influence;
    private static string _hot;
    private static string _relax;
    private static string _romantic;
    private static string _erotic;

    /// <summary>Adds tab to window.</summary>
    public static void Register() => MainWindow.AddTab(CheatTab.Global, Feature, Settings.Global, Read, Draw);

    /// <summary>Reads values into fields.</summary>
    private static void Read()
    {
        _snapshot = GlobalValues.Read();
        _busy = GameBusy.Reason();
        _busyText = _busy == null ? null : $"Writes off: {_busy}.";
        if (_snapshot == null) return;

        _credits = NumberText.Format(_snapshot.Credits);
        _prizePoints = NumberText.Format(_snapshot.PrizePoints);
        _skillPoints = NumberText.Format(_snapshot.SkillPoints);
        _influence = NumberText.Format(_snapshot.Influence);
        _hot = NumberText.Format(_snapshot.Hot);
        _relax = NumberText.Format(_snapshot.Relax);
        _romantic = NumberText.Format(_snapshot.Romantic);
        _erotic = NumberText.Format(_snapshot.Erotic);
        _actionPoints = $"{_snapshot.ActionPoints} / {_snapshot.MaxActionPoints}";
        _clock = TimeJump.ClockText();
        double now = TimeJump.NowHours();
        double dayEnd = TimeJump.DayEndHours();
        for (int i = 0; i < _slotAllowed.Length; i++) _slotAllowed[i] = SlotJump.IsAllowed(SlotJump.Slots[i].StartHour, now, dayEnd);
    }

    private static void Draw()
    {
        if (_snapshot == null)
        {
            GUILayout.Label("No save loaded.");
            return;
        }

        if (_busyText != null) GUILayout.Label(_busyText);

        GUI.enabled = _busy == null;
        if (NumberRow("EC", ref _credits)) Apply("EC", _credits, GlobalValues.MaxCredits, GlobalValues.SetCredits);
        if (NumberRow("Prize points", ref _prizePoints)) Apply("Prize points", _prizePoints, GlobalValues.MaxPrizePoints, GlobalValues.SetPrizePoints);
        if (ActionPointsRow()) Write(GlobalValues.FillActionPoints);
        if (NumberRow("Skill points", ref _skillPoints)) Apply("Skill points", _skillPoints, GlobalValues.MaxSkillPoints, GlobalValues.SetSkillPoints);
        if (NumberRow("Influence", ref _influence)) Apply("Influence", _influence, GlobalValues.MaxInfluence, GlobalValues.SetInfluence);
        if (VisitorRows()) ApplyVisitors();
        TimeRows();
        GUI.enabled = true;

        GUILayout.Label("An open shop or status screen shows a new value only at its next open.");
        if (_message != null) GUILayout.Label(_message);
    }

    /// <summary>Draws label, number field and Set button.</summary>
    /// <returns><see langword="true"/> on Set click.</returns>
    private static bool NumberRow(string label, ref string text)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, _label);
        text = GUILayout.TextField(text, _field);
        bool clicked = GUILayout.Button("Set");
        GUILayout.EndHorizontal();
        return clicked;
    }

    private static bool ActionPointsRow()
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label("Action Points", _label);
        GUILayout.Label(_actionPoints, _field);
        bool clicked = GUILayout.Button("Set to max");
        GUILayout.EndHorizontal();
        return clicked;
    }

    private static bool VisitorRows()
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label("Town visitors", _label);
        GUILayout.Label("hot");
        _hot = GUILayout.TextField(_hot, _smallField);
        GUILayout.Label("relax");
        _relax = GUILayout.TextField(_relax, _smallField);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        GUILayout.Label(string.Empty, _label);
        GUILayout.Label("romantic");
        _romantic = GUILayout.TextField(_romantic, _smallField);
        GUILayout.Label("erotic");
        _erotic = GUILayout.TextField(_erotic, _smallField);
        bool clicked = GUILayout.Button("Set");
        GUILayout.EndHorizontal();
        return clicked;
    }

    /// <summary>Draws clock line and one button per slot; only later slots before day end are enabled.</summary>
    /// <remarks>Click jumps at once: window closes, CRC3D3 slot change event takes screen.</remarks>
    private static void TimeRows()
    {
        bool writable = GUI.enabled;
        GUILayout.BeginHorizontal();
        GUILayout.Label("Time", _label);
        GUILayout.Label(_clock);
        GUILayout.EndHorizontal();
        for (int i = 0; i < _slotAllowed.Length; i++)
        {
            if (i % SlotsPerRow == 0) GUILayout.BeginHorizontal();
            GUI.enabled = writable && _slotAllowed[i];
            if (GUILayout.Button(SlotJump.Slots[i].Name)) Jump(SlotJump.Slots[i].StartHour);
            if (i % SlotsPerRow == SlotsPerRow - 1 || i == _slotAllowed.Length - 1) GUILayout.EndHorizontal();
        }

        GUI.enabled = writable;
    }

    private static void Jump(int startHour) => MainWindow.Defer(() => TimeJump.Jump(startHour));

    /// <summary>Parses field and writes; refused text logs reason and field shows CRC3D3 value again.</summary>
    private static void Apply(string target, string text, long max, Action<long> write)
    {
        if (!NumberText.TryParse(text, 0, max, out long value, out string reason))
        {
            Refuse(target, text, reason);
            return;
        }

        Write(() => write(value));
    }

    private static void ApplyVisitors()
    {
        long max = GlobalValues.MaxVisitors;
        if (!NumberText.TryParse(_hot, 0, max, out long hot, out string reason)
            || !NumberText.TryParse(_relax, 0, max, out long relax, out reason)
            || !NumberText.TryParse(_romantic, 0, max, out long romantic, out reason)
            || !NumberText.TryParse(_erotic, 0, max, out long erotic, out reason))
        {
            Refuse("Town visitors", $"{_hot} {_relax} {_romantic} {_erotic}", reason);
            return;
        }

        Write(() => GlobalValues.SetVisitors(hot, relax, romantic, erotic));
    }

    /// <summary>Writes at next layout event, if CRC3D3 is not busy then; then reads all values again.</summary>
    private static void Write(Action write) => MainWindow.Defer(() => WriteNow(write));

    private static void WriteNow(Action write)
    {
        string busy = GameBusy.Reason();
        if (busy != null)
        {
            _message = $"Not set: {busy}.";
            Plugin.Log.LogInfo($"Global write refused: {busy}");
        }
        else
        {
            write();
            _message = null;
        }

        Read();
    }

    private static void Refuse(string target, string text, string reason) => MainWindow.Defer(() => RefuseNow(target, text, reason));

    private static void RefuseNow(string target, string text, string reason)
    {
        _message = $"{target} not set: {reason}.";
        Plugin.Log.LogInfo($"{ChangeLine.For(target, $"\"{text}\"", null)} ({reason})");
        Read();
    }
}
