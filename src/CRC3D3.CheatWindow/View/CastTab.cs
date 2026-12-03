using CRC.Status;
using CRC3D3.CheatWindow.Game;
using CRC3D3.CheatWindow.Game.Cast;
using CRC3D3.CheatWindow.Model;
using UnityEngine;
using WfSystem;

namespace CRC3D3.CheatWindow.View;

/// <summary>Cast tab: pick cast member, then bond, heroine level, dating, Emotions, romance values.</summary>
/// <remarks>Values are read at tab open, at pick and after each write, never per frame.</remarks>
internal static class CastTab
{
    /// <summary>Feature name in plugin guard.</summary>
    public const string Feature = "Cast";

    private const float LabelWidth = 100f;
    private const float LevelWidth = 50f;
    private const float ExpWidth = 90f;
    private const float ListHeight = 160f;
    private const float PickWidth = 190f;
    private const int PicksPerRow = 3;
    private const float EmotionWidth = 60f;
    private const int FetishesPerRow = 2;
    private const int FieldsPerRow = 2;
    private const float NameWidth = 90f;

    private static readonly GUILayoutOption[] _label = [GUILayout.Width(LabelWidth)];
    private static readonly GUILayoutOption[] _levelField = [GUILayout.Width(LevelWidth)];
    private static readonly GUILayoutOption[] _expField = [GUILayout.Width(ExpWidth)];
    private static readonly GUILayoutOption[] _listOptions = [GUILayout.Height(ListHeight)];
    private static readonly GUILayoutOption[] _pickOptions = [GUILayout.Width(PickWidth)];
    private static readonly GUILayoutOption[] _emotionField = [GUILayout.Width(EmotionWidth)];
    private static readonly GUILayoutOption[] _nameOptions = [GUILayout.Width(NameWidth)];
    private static readonly string[] _emotionNames = ["hot", "relax", "romantic", "erotic"];
    private static readonly string[] _emotions = new string[4];
    private static readonly string[] _romanceLevels = new string[4];
    private static readonly bool[] _hasRomanceLevel = new bool[4];

    private static List<CastEntry> _entries = [];
    private static string _guid;
    private static string _currentGuid;
    private static CastSnapshot _snapshot;
    private static string _busy;
    private static string _busyText;
    private static string _message;
    private static bool _showOthers;
    private static Vector2 _othersScroll;
    private static string _bondLevel;
    private static string _bondExp;
    private static string _bondText;
    private static string _heroineLevel;
    private static string _heroineExp;
    private static string _heroineText;
    private static bool _canToggleDating;
    private static List<string> _fetishNames = [];
    private static string[] _fetishLabels = [];
    private static bool[] _fetishes = [];
    private static bool _romancePlay;

    /// <summary>Adds tab to window.</summary>
    public static void Register() => MainWindow.AddTab(CheatTab.Cast, Feature, Settings.Cast, Open, Draw);

    private static void Open()
    {
        _entries = CastList.Read();
        _currentGuid = CastList.CurrentGuid();
        if (_guid == null || _entries.All(e => e.Guid != _guid)) _guid = _currentGuid ?? _entries.FirstOrDefault()?.Guid;
        Read();
    }

    /// <summary>Reads values of picked cast member into fields.</summary>
    private static void Read()
    {
        _busy = GameBusy.Reason();
        _busyText = _busy == null ? null : $"Writes off: {_busy}.";
        _snapshot = _guid == null ? null : CastValues.Read(_guid);
        if (_snapshot == null) return;

        _canToggleDating = CastValues.CanToggleDating(_guid);
        _bondLevel = _snapshot.Bond.Level.ToString();
        _bondExp = _snapshot.Bond.Exp.ToString();
        _bondText = _snapshot.Bond.Span > 0 ? $"/ {_snapshot.Bond.Span} (+{_snapshot.BondToday} today)" : $"max (+{_snapshot.BondToday} today)";
        if (_snapshot.HeroineLevel != null)
        {
            _heroineLevel = _snapshot.HeroineLevel.Level.ToString();
            _heroineExp = _snapshot.HeroineLevel.Exp.ToString();
            _heroineText = _snapshot.HeroineLevel.Span > 0 ? $"/ {_snapshot.HeroineLevel.Span}" : "max";
        }

        ReadRomance();
    }

    private static void Draw()
    {
        if (_entries.Count == 0)
        {
            GUILayout.Label("No save loaded.");
            return;
        }

        DrawPicker();
        if (_snapshot == null)
        {
            GUILayout.Label("No data for this cast member.");
            return;
        }

        GUILayout.Label(_snapshot.Name);
        if (_busyText != null) GUILayout.Label(_busyText);

        GUI.enabled = _busy == null;
        DrawDating();
        if (LevelRow("Bond", ref _bondLevel, ref _bondExp, _bondText)) ApplyLevel("Bond", _bondLevel, _bondExp, CastValues.SetBond);
        if (_snapshot.HeroineLevel != null && LevelRow("Heroine Lv", ref _heroineLevel, ref _heroineExp, _heroineText))
        {
            ApplyLevel("Heroine level", _heroineLevel, _heroineExp, CastValues.SetHeroineLevel);
        }

        DrawRomance();
        GUI.enabled = true;
        if (_message != null) GUILayout.Label(_message);
    }

    /// <summary>Draws dating check box for main heroines, read-only line for other cast.</summary>
    private static void DrawDating()
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label("Dating", _label);
        if (_canToggleDating)
        {
            if (GUILayout.Toggle(_snapshot.IsDating, _snapshot.IsDating ? "yes" : "no") != _snapshot.IsDating) ToggleDating(!_snapshot.IsDating);
        }
        else
        {
            GUILayout.Label(_snapshot.IsDating ? "yes (read only)" : "no (read only)");
        }

        GUILayout.EndHorizontal();
        if (_canToggleDating) GUILayout.Label("The status and result screens show the first dating heroine as the partner.");
    }

    private static void ToggleDating(bool dating)
    {
        string guid = _guid;
        Write(() => CastValues.SetDating(guid, dating));
    }

    /// <summary>Draws Current button, main heroine buttons and other cast list.</summary>
    private static void DrawPicker()
    {
        GUILayout.BeginHorizontal();
        GUI.enabled = _currentGuid != null;
        if (GUILayout.Button("Current", _pickOptions)) Pick(_currentGuid);
        GUI.enabled = true;
        int inRow = 1;
        foreach (CastEntry entry in _entries)
        {
            if (!entry.IsMainHeroine) continue;

            if (inRow == PicksPerRow)
            {
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                inRow = 0;
            }

            if (GUILayout.Toggle(entry.Guid == _guid, entry.Name, GUI.skin.button, _pickOptions) && entry.Guid != _guid) Pick(entry.Guid);
            inRow++;
        }

        GUILayout.EndHorizontal();
        if (GUILayout.Toggle(_showOthers, "Other cast") != _showOthers) MainWindow.Defer(ToggleOthers);
        if (!_showOthers) return;

        _othersScroll = GUILayout.BeginScrollView(_othersScroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, _listOptions);
        foreach (CastEntry entry in _entries)
        {
            if (!entry.IsMainHeroine && GUILayout.Toggle(entry.Guid == _guid, entry.Name, GUI.skin.button) && entry.Guid != _guid) Pick(entry.Guid);
        }

        GUILayout.EndScrollView();
    }

    /// <summary>Opens or closes other cast list; deferred, as list adds controls.</summary>
    private static void ToggleOthers() => _showOthers = !_showOthers;

    private static void Pick(string guid) => MainWindow.Defer(() => PickNow(guid));

    private static void PickNow(string guid)
    {
        _guid = guid;
        _message = null;
        Read();
        Plugin.Log.LogInfo($"Cast pick: {_snapshot?.Name ?? guid}");
    }

    /// <summary>Draws label, level field, EXP field, span text and Set button.</summary>
    /// <returns><see langword="true"/> on Set click.</returns>
    private static bool LevelRow(string label, ref string level, ref string exp, string span)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, _label);
        GUILayout.Label("Lv");
        level = GUILayout.TextField(level, _levelField);
        GUILayout.Label("EXP");
        exp = GUILayout.TextField(exp, _expField);
        GUILayout.Label(span);
        bool clicked = GUILayout.Button("Set");
        GUILayout.EndHorizontal();
        return clicked;
    }

    private static void ApplyLevel(string target, string levelText, string expText, Action<string, int, long> write)
    {
        if (!NumberText.TryParse(levelText, 0, 999, out long level, out string reason)
            || !NumberText.TryParse(expText, 0, long.MaxValue, out long exp, out reason))
        {
            Refuse(target, $"{levelText} {expText}", reason);
            return;
        }

        string guid = _guid;
        Write(() => write(guid, (int)level, exp));
    }

    /// <summary>Writes at next layout event, if CRC3D3 is not busy then; then reads values again.</summary>
    private static void Write(Action write) => MainWindow.Defer(() => WriteNow(write));

    private static void WriteNow(Action write)
    {
        string busy = GameBusy.Reason();
        if (busy != null)
        {
            _message = $"Not set: {busy}.";
            Plugin.Log.LogInfo($"Cast write refused: {busy}");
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

    private static void ReadRomance()
    {
        int[] emotions = CastValues.ReadEmotions(_guid);
        for (int i = 0; i < _emotions.Length; i++) _emotions[i] = emotions[i].ToString();

        MaidStatus status = CastList.Find(_guid);
        ExpSystem[] levels = RomanceValues.Levels(status);
        for (int i = 0; i < levels.Length; i++)
        {
            _hasRomanceLevel[i] = levels[i] != null;
            _romanceLevels[i] = levels[i] == null ? string.Empty : levels[i].level.ToString();
        }

        _romancePlay = RomanceValues.IsSessionActive();
        if (_fetishNames.Count == 0)
        {
            _fetishNames = RomanceValues.FetishNames();
            _fetishLabels = [.. _fetishNames.Select(Names.Display)];
        }

        if (_fetishes.Length != _fetishNames.Count) _fetishes = new bool[_fetishNames.Count];
        for (int i = 0; i < _fetishNames.Count; i++) _fetishes[i] = RomanceValues.IsUnlocked(status, _fetishNames[i]);
    }

    private static void DrawRomance()
    {
        bool writable = GUI.enabled;
        DrawEmotions();

        GUI.enabled = writable && !_romancePlay;
        if (_romancePlay) GUILayout.Label("Romance play: use the romance screen for these values.");
        DrawRomanceLevels();
        DrawFetishes();
        GUI.enabled = writable;
    }

    private static void DrawEmotions()
    {
        for (int i = 0; i < _emotions.Length; i++)
        {
            if (i % FieldsPerRow == 0)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(i == 0 ? "Emotions" : string.Empty, _label);
            }

            GUILayout.Label(_emotionNames[i], _nameOptions);
            _emotions[i] = GUILayout.TextField(_emotions[i], _emotionField);
            if (i % FieldsPerRow == FieldsPerRow - 1 || i == _emotions.Length - 1) GUILayout.EndHorizontal();
        }

        GUILayout.BeginHorizontal();
        GUILayout.Label(string.Empty, _label);
        bool set = GUILayout.Button("Set");
        bool add = GUILayout.Button("Add as gain (bond)");
        GUILayout.EndHorizontal();
        if (set || add) ApplyEmotions(add);
    }

    private static void DrawRomanceLevels()
    {
        int shown = 0;
        for (int i = 0; i < _romanceLevels.Length; i++)
        {
            if (!_hasRomanceLevel[i]) continue;

            if (shown % FieldsPerRow == 0)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(shown == 0 ? "Romance Lv" : string.Empty, _label);
            }

            GUILayout.Label(RomanceValues.LevelNames[i], _nameOptions);
            _romanceLevels[i] = GUILayout.TextField(_romanceLevels[i], _levelField);
            shown++;
            if (shown % FieldsPerRow == 0) GUILayout.EndHorizontal();
        }

        if (shown % FieldsPerRow != 0) GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        GUILayout.Label(string.Empty, _label);
        bool set = GUILayout.Button("Set romance levels");
        GUILayout.EndHorizontal();
        if (set) ApplyRomanceLevels();
    }

    private static void DrawFetishes()
    {
        GUILayout.Label("Fetishes (check = unlocked)");
        for (int i = 0; i < _fetishNames.Count; i++)
        {
            if (i % FetishesPerRow == 0) GUILayout.BeginHorizontal();
            bool picked = GUILayout.Toggle(_fetishes[i], _fetishLabels[i]);
            if (picked != _fetishes[i]) ApplyFetish(_fetishNames[i], picked);
            if (i % FetishesPerRow == FetishesPerRow - 1 || i == _fetishNames.Count - 1) GUILayout.EndHorizontal();
        }
    }

    private static void ApplyEmotions(bool asGain)
    {
        long[] values = new long[_emotions.Length];
        for (int i = 0; i < values.Length; i++)
        {
            if (!NumberText.TryParse(_emotions[i], 0, EmotionDelta.Max, out values[i], out string reason))
            {
                Refuse("Emotions", string.Join(" ", _emotions), reason);
                return;
            }
        }

        string guid = _guid;
        Write(asGain ? () => CastValues.AddEmotions(guid, values) : () => CastValues.SetEmotions(guid, values));
    }

    private static void ApplyRomanceLevels()
    {
        long[] levels = new long[_romanceLevels.Length];
        for (int i = 0; i < levels.Length; i++)
        {
            if (_hasRomanceLevel[i] && !NumberText.TryParse(_romanceLevels[i], 0, 999, out levels[i], out string reason))
            {
                Refuse("Romance levels", string.Join(" ", _romanceLevels), reason);
                return;
            }
        }

        string guid = _guid;
        Write(() => WriteRomanceLevels(guid, levels));
    }

    private static void WriteRomanceLevels(string guid, long[] levels)
    {
        if (RomanceValues.IsSessionActive()) return;

        for (int i = 0; i < levels.Length; i++)
        {
            if (_hasRomanceLevel[i]) RomanceValues.SetLevel(guid, i, (int)levels[i]);
        }
    }

    private static void ApplyFetish(string name, bool unlocked)
    {
        string guid = _guid;
        Write(() =>
        {
            if (!RomanceValues.IsSessionActive()) RomanceValues.SetFetish(guid, name, unlocked);
        });
    }
}
