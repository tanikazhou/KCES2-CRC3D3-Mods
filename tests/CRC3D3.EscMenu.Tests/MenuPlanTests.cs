using AwesomeAssertions;
using CRC3D3.EscMenu.Discovery;
using CRC3D3.EscMenu.Layout;
using Xunit;

namespace CRC3D3.EscMenu.Tests;

/// <summary>Tests of <see cref="MenuPlan"/>: main list order, groups by name, hidden rows.</summary>
public class MenuPlanTests
{
    [Fact]
    public void Build_TopLevelAndGroups_SortedByOrderThenIndex()
    {
        var plan = MenuPlan.Build([
            Row("Late", order: 300),
            Row("Slot", "Cheats", 100),
            Row("Early", order: 50),
            Row("Tie", order: 300),
        ]);

        plan.Main.Select(static e => e.Label).Should().Equal("Early", "Cheats", "Late", "Tie");
        plan.Main[1].Group.Should().Be("Cheats");
        plan.Main[1].RowIndex.Should().Be(-1);
        plan.Main[2].Group.Should().BeNull();
        plan.Main[2].RowIndex.Should().Be(0);
    }

    [Fact]
    public void Build_SameGroupFromTwoPlugins_OneEntry()
    {
        var plan = MenuPlan.Build([
            Row("End the day", "Cheats", 110),
            Row("Other", order: 5),
            Row("Stop time", "Cheats", 10),
            Row("Next time slot", "Cheats", 100),
        ]);

        plan.Main.Where(static e => e.Group == "Cheats").Should().ContainSingle();
        plan.GroupRows("Cheats").Should().Equal(2, 3, 0);
    }

    [Fact]
    public void Build_GroupOrder_IsLowestShownRow()
    {
        var plan = MenuPlan.Build([
            Row("Hidden", "Cheats", 1, shown: false),
            Row("Mid", order: 50),
            Row("Shown", "Cheats", 100),
        ]);

        plan.Main.Select(static e => e.Label).Should().Equal("Mid", "Cheats");
        plan.GroupRows("Cheats").Should().Equal(2);
    }

    [Fact]
    public void Build_GroupAllHidden_NoEntry()
    {
        var plan = MenuPlan.Build([
            Row("A", "Cheats", 1, shown: false),
            Row("B", "Cheats", 2, shown: false),
            Row("Top", order: 3, shown: false),
        ]);

        plan.Main.Should().BeEmpty();
        plan.GroupRows("Cheats").Should().BeEmpty();
    }

    [Fact]
    public void Build_GroupNamesOrdinal()
    {
        var plan = MenuPlan.Build([Row("A", "Cheats", 1), Row("B", "cheats", 2)]);

        plan.Main.Select(static e => e.Label).Should().Equal("Cheats", "cheats");
    }

    [Fact]
    public void GroupRows_UnknownGroup_Empty() => MenuPlan.Build([Row("A", order: 1)]).GroupRows("Cheats").Should().BeEmpty();

    private static RowState Row(string label, string group = null, int order = 0, bool shown = true) =>
        new(label, group, order, shown, false);
}
