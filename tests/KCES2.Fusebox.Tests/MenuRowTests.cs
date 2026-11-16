using System.Reflection;
using AwesomeAssertions;
using KCES2.Fusebox.Tests.Support;
using Xunit;

namespace KCES2.Fusebox.Tests;

/// <summary>Tests of <see cref="MenuRow"/> defaults, name contract with Esc menu readers, and guard marking.</summary>
/// <remarks>Readers find row class and fields by name; rename silently breaks every row.</remarks>
public class MenuRowTests : IDisposable
{
    /// <summary>Field names and types that Esc menu readers look for.</summary>
    private static readonly Dictionary<string, Type> _contract = new()
    {
        ["Label"] = typeof(string),
        ["Group"] = typeof(string),
        ["Order"] = typeof(int),
        ["Active"] = typeof(bool),
        ["Failed"] = typeof(bool),
        ["KeepOpen"] = typeof(bool),
        ["Run"] = typeof(Action),
    };

    private readonly LogCapture _log = new();

    public void Dispose() => _log.Dispose();

    [Fact]
    public void ClassName_IsWhatReadersLookFor() => nameof(MenuRow).Should().Be("MenuRow");

    [Fact]
    public void PublicFields_MatchContractNamesAndTypes() =>
        typeof(MenuRow)
            .GetFields(BindingFlags.Instance | BindingFlags.Public)
            .ToDictionary(static f => f.Name, static f => f.FieldType)
            .Should().BeEquivalentTo(_contract);

    [Fact]
    public void Defaults_ActiveTopLevelCloseThenRun()
    {
        var row = new MenuRow();

        row.Active.Should().BeTrue();
        row.Failed.Should().BeFalse();
        row.KeepOpen.Should().BeFalse();
        row.Label.Should().BeNull();
        row.Group.Should().BeNull();
        row.Run.Should().BeNull();
        row.Order.Should().Be(0);
    }

    [Fact]
    public void Guard_FeatureOff_SetsFailedOnly()
    {
        var row = new MenuRow { Label = "X" };

        new FeatureGuard(_log.Source).Start("A", static () => throw new InvalidOperationException("boom"), [row]);

        row.Failed.Should().BeTrue();
        row.Active.Should().BeTrue("plugin owns Active; guard writes only Failed");
        row.Label.Should().Be("X");
    }
}
