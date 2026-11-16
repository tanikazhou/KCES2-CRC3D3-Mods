using CRC3D3.EscMenu.Discovery;

namespace CRC3D3.EscMenu.Layout;

/// <summary>Order of plugin rows and group rows in Esc menu, from one read of all rows.</summary>
/// <remarks>
/// <para>Only shown rows count. Rows sort by order, then by read index. Group names match ordinal.</para>
/// <para>Group row takes place of its first row (lowest order, then lowest index); group without shown row has no entry.</para>
/// </remarks>
internal sealed class MenuPlan
{
    private static readonly int[] _none = [];

    private readonly Dictionary<string, int[]> _groups;

    private MenuPlan(IReadOnlyList<MainEntry> main, Dictionary<string, int[]> groups)
    {
        Main = main;
        _groups = groups;
    }

    /// <summary>Gets entries of main list, in show order.</summary>
    public IReadOnlyList<MainEntry> Main { get; }

    /// <summary>Builds plan from one read of all rows.</summary>
    /// <param name="rows">Row values, in discovery order.</param>
    /// <returns>Plan.</returns>
    public static MenuPlan Build(IReadOnlyList<RowState> rows)
    {
        int[] sorted = [.. Enumerable.Range(0, rows.Count).Where(i => rows[i].Shown).OrderBy(i => rows[i].Order).ThenBy(static i => i)];

        var groups = new Dictionary<string, int[]>(StringComparer.Ordinal);
        var main = new List<MainEntry>();
        foreach (int i in sorted)
        {
            string group = rows[i].Group;
            if (group == null)
            {
                main.Add(new MainEntry(rows[i].Label, null, i));
            }
            else if (!groups.ContainsKey(group))
            {
                groups[group] = [.. sorted.Where(j => string.Equals(rows[j].Group, group, StringComparison.Ordinal))];
                main.Add(new MainEntry(group, group, -1));
            }
        }

        return new MenuPlan(main, groups);
    }

    /// <summary>Gets rows of group, in show order.</summary>
    /// <param name="group">Group name.</param>
    /// <returns>Indexes into read list; empty for unknown group or group without shown row.</returns>
    public IReadOnlyList<int> GroupRows(string group) => group != null && _groups.TryGetValue(group, out int[] rows) ? rows : _none;
}
