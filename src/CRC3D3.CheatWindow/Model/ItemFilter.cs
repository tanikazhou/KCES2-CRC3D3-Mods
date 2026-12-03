namespace CRC3D3.CheatWindow.Model;

/// <summary>Search over item list: name contains query (any case), or id equals query.</summary>
/// <remarks>Keeps last query and its result: same query returns same list, so window draws without new list per frame.</remarks>
internal sealed class ItemFilter
{
    private readonly IReadOnlyList<ItemRow> _rows;
    private string _query;
    private IReadOnlyList<ItemRow> _result;

    /// <summary>Initializes a new instance of the <see cref="ItemFilter"/> class.</summary>
    /// <param name="rows">All items of one category.</param>
    public ItemFilter(IReadOnlyList<ItemRow> rows)
    {
        _rows = rows;
    }

    /// <summary>Gets items that match query.</summary>
    /// <param name="query">Search text; empty or spaces = all items.</param>
    public IReadOnlyList<ItemRow> Apply(string query)
    {
        query = (query ?? string.Empty).Trim();
        if (_result != null && query == _query) return _result;

        _query = query;
        _result = query.Length == 0 ? _rows
            : [.. _rows.Where(r => r.IdText == query || r.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)];
        return _result;
    }
}
