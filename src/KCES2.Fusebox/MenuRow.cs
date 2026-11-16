#nullable enable

// ReSharper disable once CheckNamespace
namespace KCES2.Fusebox;

// Plugin sets only fields it needs; Esc menu plugin reads all by reflection.
#pragma warning disable CS0649

/// <summary>Row that plugin adds to game Esc menu.</summary>
/// <remarks>
/// <para>Opt-in: plugin project sets <c>FuseboxMenuRow</c> to <c>true</c>.</para>
/// <para>Esc menu plugin finds rows in static fields of type <c>MenuRow[]</c> on main plugin class (any field name, any access),
/// by class name and public instance field names. Class name, field names and field types must stay. New fields can come later:
/// reader treats missing field as default. Assign field before first menu open, e.g. in its initializer.</para>
/// <para>No reference to Esc menu plugin: without it installed, rows have no effect and plugin runs normally.
/// Class stays internal, one copy per plugin, so plugins do not conflict.</para>
/// <para>Plugin writes <see cref="Label"/> and <see cref="Active"/> on main thread. Reader reads rows at each menu open and after
/// each <see cref="KeepOpen"/> row runs, so no change signal is needed. Only <see cref="FeatureGuard"/> writes <see cref="Failed"/>.</para>
/// <para>Wrap body of <see cref="Run"/> in plugin's own <see cref="FeatureGuard.Run"/>. Keep rows out of class with static fields of
/// game types, and make <see cref="Run"/> a lambda: <see cref="FeatureGuard"/> rule for Awake bodies applies to that class.</para>
/// </remarks>
/// <example>
/// <code>
/// internal static class ClockRows
/// {
///     internal static readonly MenuRow NextSlot = new()
///     {
///         Group = "Cheats", Order = 100, Label = "Next time slot", Run = () =&gt; ClockMenu.RunNextTimeSlot(),
///     };
///     internal static readonly MenuRow[] All = [NextSlot];
/// }
///
/// // Main plugin class:
/// internal static readonly MenuRow[] EscMenuRows = ClockRows.All;
/// // Awake:
/// Guard.Start(ClockMenu.Feature, () =&gt; ClockMenu.Bind(settings), [.. ClockRows.All]);
/// </code>
/// </example>
internal sealed class MenuRow : IGuardedTag
{
    /// <summary>Row text, English; <see langword="null"/> or empty = row not shown.</summary>
    public string? Label;

    /// <summary>Group name, also text of group row; <see langword="null"/> or empty = top-level row.</summary>
    /// <remarks>Ordinal match: same name from two plugins is one group.</remarks>
    public string? Group;

    /// <summary>Sort key of row, lowest first.</summary>
    public int Order;

    /// <summary>Indicates whether plugin state and plugin setting allow row now.</summary>
    /// <remarks>Plugin writes it; <see cref="Failed"/> hides row whatever this holds.</remarks>
    public bool Active = true;

    /// <summary>Indicates whether feature of row failed and is off for session.</summary>
    /// <remarks>Written only by <see cref="FeatureGuard"/>, possibly on loader thread.</remarks>
    public bool Failed;

    /// <summary>Indicates whether menu stays open while <see cref="Run"/> runs.</summary>
    /// <remarks><see langword="false"/> = menu closes, then <see cref="Run"/> runs after close completes.</remarks>
    public bool KeepOpen;

    /// <summary>Row action; <see langword="null"/> = row not shown.</summary>
    public Action? Run;

    /// <summary>Hides row of stopped feature: sets <see cref="Failed"/> only.</summary>
    void IGuardedTag.MarkFailed() => Failed = true;
}
