using AwesomeAssertions;
using BepInEx.Logging;
using CRC3D3.EscMenu.Discovery;
using KCES2.Fusebox.Tests.Support;
using Xunit;
using BadRow = CRC3D3.EscMenu.Tests.Rows.Bad.MenuRow;
using GoodRow = CRC3D3.EscMenu.Tests.Rows.Good.MenuRow;
using OtherRow = CRC3D3.EscMenu.Tests.Rows.Other.MenuRow;

namespace CRC3D3.EscMenu.Tests;

// Plugin classes hold row fields that only reflection reads.
#pragma warning disable CS0649

/// <summary>Tests of <see cref="RowReader"/> and <see cref="FoundRow"/>: rows found by field and class name, shown-row rules.</summary>
/// <remarks>Each test has its own plugin class, because row fields are static.</remarks>
public class RowReaderTests : IDisposable
{
    private static readonly Action _noop = static () => { };

    private readonly LogCapture _log = new();
    private readonly List<FoundRow> _found = [];

    public void Dispose() => _log.Dispose();

    [Fact]
    public void Read_FindsStaticArrayFields_AnyNameAnyAccess()
    {
        Read(typeof(PluginAnyAccess));

        _found.Select(static f => f.Read().Label).Should().BeEquivalentTo("A1", "A2", "B1");
        _found.Select(static f => f.Index).Should().BeEquivalentTo([0, 1, 2]);
        _found.Should().OnlyContain(static f => f.PluginGuid == "test.plugin");
        _log.Lines.Should().BeEmpty("null element is skipped without warning");
    }

    [Fact]
    public void Read_IgnoresInstanceListAndSingleFields()
    {
        Read(typeof(PluginOtherShapes));

        _found.Should().BeEmpty();
        _log.Lines.Should().BeEmpty();
    }

    [Fact]
    public void Read_NullArray_WarnsOnce()
    {
        Read(typeof(PluginNullArray));

        _found.Should().BeEmpty();
        _log.Of(LogLevel.Warning).Should().ContainSingle().Which.Should().Contain("test.plugin").And.Contain("Missing");
    }

    [Fact]
    public void Read_WrongFieldType_SkipsClassWarnsOnce()
    {
        Read(typeof(PluginBadClass));

        _found.Should().ContainSingle().Which.Read().Label.Should().Be("Good");
        _log.Of(LogLevel.Warning).Should().ContainSingle().Which.Should().Contain("Order");
    }

    [Fact]
    public void State_MissingFields_Defaults()
    {
        Read(typeof(PluginOldClass));

        RowState state = _found.Should().ContainSingle().Subject.Read();
        state.Shown.Should().BeTrue("missing Active reads as true");
        state.KeepOpen.Should().BeFalse();
        state.Order.Should().Be(0);
        state.Group.Should().BeNull();
    }

    [Fact]
    public void State_ReadsCurrentValues()
    {
        Read(typeof(PluginToggle));
        FoundRow row = _found.Should().ContainSingle().Subject;

        PluginToggle.Row.Label = "Start time";
        PluginToggle.Row.Group = "Cheats";
        PluginToggle.Row.Order = 7;
        PluginToggle.Row.KeepOpen = true;

        RowState state = row.Read();
        state.Label.Should().Be("Start time");
        state.Group.Should().Be("Cheats");
        state.Order.Should().Be(7);
        state.KeepOpen.Should().BeTrue();
    }

    [Theory]
    [InlineData("active")]
    [InlineData("failed")]
    [InlineData("broken")]
    public void State_HiddenByStateOrFailure(string cause)
    {
        var row = new GoodRow { Label = "X", Run = static () => { } };
        FoundRow found = Find(row);

        switch (cause)
        {
            case "active": row.Active = false; break;
            case "failed": row.Failed = true; break;
            default: found.Broken = true; break;
        }

        found.Read().Shown.Should().BeFalse();
        _log.Lines.Should().BeEmpty();
    }

    [Fact]
    public void State_EmptyLabelOrNullRun_NotShown_WarnsOncePerRow()
    {
        FoundRow noLabel = Find(new GoodRow { Label = "", Run = static () => { } });
        FoundRow noRun = Find(new GoodRow { Label = "X" });

        noLabel.Read().Shown.Should().BeFalse();
        noLabel.Read().Shown.Should().BeFalse();
        noRun.Read().Shown.Should().BeFalse();
        noRun.Read().Shown.Should().BeFalse();

        _log.Of(LogLevel.Warning).Should().HaveCount(2);
    }

    [Fact]
    public void GetRun_ReturnsCurrentAction()
    {
        int calls = 0;
        FoundRow found = Find(new GoodRow { Label = "X", Run = () => calls++ });

        found.GetRun()!.Invoke();

        calls.Should().Be(1);
    }

    private void Read(Type pluginType) => RowReader.Read("test.plugin", pluginType, _log.Source, _found);

    private FoundRow Find(GoodRow row)
    {
        PluginSingle.Rows = [row];
        _found.Clear();
        Read(typeof(PluginSingle));
        return _found.Should().ContainSingle().Subject;
    }

    private static class PluginAnyAccess
    {
        public static readonly GoodRow[] B = [new() { Label = "B1", Run = _noop }];

        private static readonly GoodRow[] _a = [new() { Label = "A1", Run = _noop }, null, new() { Label = "A2", Run = _noop }];
    }

    private static class PluginNullArray
    {
        public static GoodRow[] Missing;
    }

    private static class PluginBadClass
    {
        public static BadRow[] Bad = [new() { Label = "Bad1" }, new() { Label = "Bad2" }];

        public static GoodRow[] Good = [new() { Label = "Good", Run = _noop }];
    }

    private static class PluginOldClass
    {
        public static OtherRow[] Rows = [new() { Label = "Old", Run = static () => { } }];
    }

    private static class PluginToggle
    {
        public static readonly GoodRow Row = new() { Label = "Stop time", Run = static () => { } };

        public static GoodRow[] Rows = [Row];
    }

    private static class PluginSingle
    {
        public static GoodRow[] Rows;
    }

    private sealed class PluginOtherShapes
    {
        public static List<GoodRow> List = [new() { Label = "L" }];

        public static GoodRow Single = new() { Label = "S" };

        public GoodRow[] Instance = [new() { Label = "I" }];
    }
}
