using AwesomeAssertions;
using CRC3D3.CheatWindow.Model;
using Xunit;

namespace CRC3D3.CheatWindow.Tests;

/// <summary>Tests of <see cref="ItemFilter"/> search.</summary>
public class ItemFilterTests
{
    private static readonly ItemRow[] _rows = [new(1, "Swimsuit - Frill (White)"), new(2, "Swimsuit - Frill (Black)"), new(3, "Maid Dress")];

    [Fact]
    public void Apply_Empty_ReturnsAll() => new ItemFilter(_rows).Apply(string.Empty).Should().HaveCount(3);

    [Fact]
    public void Apply_LowerCaseQuery_MatchesIgnoringCase() => new ItemFilter(_rows).Apply("frill").Select(r => r.Id).Should().Equal(1, 2);

    [Fact]
    public void Apply_IdQuery_FindsRow() => new ItemFilter(_rows).Apply("3").Select(r => r.Id).Should().Equal(3);

    [Fact]
    public void Apply_SameQuery_SameList()
    {
        var filter = new ItemFilter(_rows);
        filter.Apply("swim").Should().BeSameAs(filter.Apply("swim"));
    }
}
