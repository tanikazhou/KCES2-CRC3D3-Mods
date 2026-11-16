using BepInEx.Configuration;
using KCES2.Fusebox;
using TMPro;

namespace CRC3D3.TextFit;

/// <summary>One CRC3D3 text box with its limit, setting and fuse.</summary>
/// <remarks>Log: first fill and first change of box, and each text that does not fit (capped per box).</remarks>
internal sealed class Box
{
    private const int OverflowLogLimit = 20;

    private readonly string _description;
    private ConfigEntry<bool> _enabled;
    private bool _firstLogged;
    private bool _changeLogged;
    private int _overflowLogged;

    /// <summary>Initializes box.</summary>
    /// <param name="section">Config section, area of box.</param>
    /// <param name="key">Config key, box name.</param>
    /// <param name="limit">Limit for log lines, e.g. "2 lines".</param>
    /// <param name="description">Setting description.</param>
    internal Box(string section, string key, string limit, string description)
    {
        Section = section;
        Key = key;
        Limit = limit;
        Feature = section + "." + key;
        _description = description;
    }

    /// <summary>Source of log detail, read only when a log line is written.</summary>
    internal interface IDetail
    {
        /// <summary>Describes values before and after last fit.</summary>
        string Describe();
    }

    /// <summary>Config section.</summary>
    internal string Section { get; }

    /// <summary>Config key.</summary>
    internal string Key { get; }

    /// <summary>Limit for log lines.</summary>
    internal string Limit { get; }

    /// <summary>Fuse name.</summary>
    /// <remarks>Built once: hooks on every sprite assignment read it.</remarks>
    internal string Feature { get; }

    /// <summary>Indicates whether fit is on.</summary>
    internal bool IsOn => _enabled.Value;

    /// <summary>Binds on/off setting.</summary>
    internal void Bind(SettingList settings) => _enabled = settings.Bind(Section, Key, true, _description);

    /// <summary>Fits filled text of box to a line count.</summary>
    internal void Apply(TMP_Text text, int maxLines)
    {
        if (text != null)
        {
            Apply(text, () => LineFit.Fit(text, maxLines), () => LineFit.Restore(text));
        }
    }

    /// <summary>Runs text fit of box, or restore while setting is off.</summary>
    /// <param name="text">Text for log lines; its font size before and after fit is logged.</param>
    /// <param name="fit">Fit; returns <see langword="false"/> if text does not fit at smallest size.</param>
    /// <param name="restore">Sets prefab sizes again.</param>
    /// <remarks><see cref="Refit"/> runs fit again if text changes later.</remarks>
    internal void Apply(TMP_Text text, Func<bool> fit, Action restore) => Run(() =>
    {
        bool fits = fit();
        Refit.Track(text, () => Apply(text, fit, restore));
        float baseSize = LineFit.BaseSize(text);
        return new Result(text.fontSize < baseSize, fits, $"{baseSize} -> {text.fontSize} pt: \"{Short(text.text)}\"");
    }, restore);

    /// <summary>Runs fit of box, or restore while setting is off.</summary>
    /// <param name="fit">Fit; returns what it changed, for log lines.</param>
    /// <param name="restore">Sets prefab values again.</param>
    /// <remarks>Exception turns off only this box.</remarks>
    internal void Run(Func<Result> fit, Action restore)
    {
        if (Plugin.Guard.IsOff(Feature))
        {
            return;
        }

        try
        {
            if (!_enabled.Value)
            {
                restore();
                return;
            }

            Result result = fit();
            if (!_firstLogged)
            {
                _firstLogged = true;
                Plugin.Log.LogInfo($"{Feature}: first fill, {result.Describe()}");
            }

            if (!_changeLogged && result.Changed)
            {
                _changeLogged = true;
                Plugin.Log.LogInfo($"{Feature}: first change to fit {Limit}, {result.Describe()}");
            }

            if (!result.Fits && _overflowLogged < OverflowLogLimit)
            {
                _overflowLogged++;
                Plugin.Log.LogWarning($"{Feature}: does not fit {Limit}: {result.Describe()}");
            }
        }
        catch (Exception e)
        {
            Plugin.Guard.Fail(Feature, e);
        }
    }

    private static string Short(string value)
    {
        string line = value.Replace("\n", " | ");
        return line.Length <= 80 ? line : line.Substring(0, 80) + "...";
    }

    /// <summary>Outcome of one fit, for log lines.</summary>
    internal readonly struct Result
    {
        /// <summary>Initializes outcome with ready detail text.</summary>
        /// <param name="changed">Fit changed size or font size.</param>
        /// <param name="fits">Content fits limit.</param>
        /// <param name="detail">Values before and after, for log line.</param>
        public Result(bool changed, bool fits, string detail)
        {
            Changed = changed;
            Fits = fits;
            Detail = detail;
            Source = null;
        }

        /// <summary>Initializes outcome whose detail text is made only for a log line.</summary>
        /// <param name="changed">Fit changed size or font size.</param>
        /// <param name="fits">Content fits limit.</param>
        /// <param name="source">Source of detail text.</param>
        public Result(bool changed, bool fits, IDetail source)
        {
            Changed = changed;
            Fits = fits;
            Detail = null;
            Source = source;
        }

        /// <summary>Indicates whether fit changed size or font size.</summary>
        public bool Changed { get; }

        /// <summary>Indicates whether content fits limit.</summary>
        public bool Fits { get; }

        /// <summary>Values before and after, for log line, or <see langword="null"/> when <see cref="Source"/> gives it.</summary>
        public string Detail { get; }

        /// <summary>Source of detail text, or <see langword="null"/>.</summary>
        public IDetail Source { get; }

        /// <summary>Gets detail text for log line.</summary>
        public string Describe() => Detail ?? Source?.Describe() ?? string.Empty;
    }
}
