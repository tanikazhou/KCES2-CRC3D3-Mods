using BepInEx.Logging;

namespace CRC3D3.EscMenu.Discovery;

/// <summary>Menu row found in static field of one plugin.</summary>
internal sealed class FoundRow
{
    private readonly RowFields _fields;
    private readonly ManualLogSource _log;
    private readonly string _where;
    private bool _warned;

    /// <summary>Initializes found row.</summary>
    /// <param name="pluginGuid">GUID of plugin that declares row.</param>
    /// <param name="where">Plugin GUID and field name, for log.</param>
    /// <param name="row">Row object of plugin.</param>
    /// <param name="fields">Fields of row class.</param>
    /// <param name="index">Discovery order over all plugins.</param>
    /// <param name="log">Log for row without label or action.</param>
    public FoundRow(string pluginGuid, string where, object row, RowFields fields, int index, ManualLogSource log)
    {
        PluginGuid = pluginGuid;
        _where = where;
        Row = row;
        _fields = fields;
        Index = index;
        _log = log;
    }

    /// <summary>Gets GUID of plugin that declares row.</summary>
    public string PluginGuid { get; }

    /// <summary>Gets row object of plugin.</summary>
    public object Row { get; }

    /// <summary>Gets discovery order over all plugins, for stable sort.</summary>
    public int Index { get; }

    /// <summary>Gets or sets a value indicating whether row action threw; row then stays hidden for session.</summary>
    public bool Broken { get; set; }

    /// <summary>Reads current values.</summary>
    /// <returns>Values of this read.</returns>
    /// <remarks>
    /// <para>Reflection with boxing: call at menu open and after row runs, never per frame.</para>
    /// <para>Row shows when <c>Active</c> is set, <c>Failed</c> is not, label and action are set, and row is not broken.
    /// Missing field = default. Row without label or action logs one warning per session.</para>
    /// </remarks>
    public RowState Read()
    {
        string label = _fields.Label?.GetValue(Row) as string;
        string group = _fields.Group?.GetValue(Row) as string;
        int order = _fields.Order == null ? 0 : (int)_fields.Order.GetValue(Row);
        bool active = _fields.Active == null || (bool)_fields.Active.GetValue(Row);
        bool failed = _fields.Failed != null && (bool)_fields.Failed.GetValue(Row);
        bool keepOpen = _fields.KeepOpen != null && (bool)_fields.KeepOpen.GetValue(Row);
        bool complete = !string.IsNullOrEmpty(label) && GetRun() != null;
        if (!complete && !_warned)
        {
            _warned = true;
            _log.LogWarning($"Esc menu: {_where}: row \"{label}\" not shown, it needs Label and Run");
        }

        return new RowState(label, string.IsNullOrEmpty(group) ? null : group, order, active && !failed && complete && !Broken, keepOpen);
    }

    /// <summary>Gets current row action.</summary>
    /// <returns>Action, or <see langword="null"/>.</returns>
    public Action GetRun() => _fields.Run?.GetValue(Row) as Action;
}
