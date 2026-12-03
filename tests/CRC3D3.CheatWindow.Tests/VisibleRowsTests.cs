using AwesomeAssertions;
using CRC3D3.CheatWindow.Model;
using Xunit;

namespace CRC3D3.CheatWindow.Tests;

/// <summary>Tests of <see cref="VisibleRows"/> range of drawn list rows.</summary>
public class VisibleRowsTests
{
    [Fact]
    public void For_Top_StartsAtZero() => VisibleRows.For(0f, 24f, 360f, 1000).Should().Be((0, 17));

    [Fact]
    public void For_Middle_StartsAtScrolledRow() => VisibleRows.For(240f, 24f, 360f, 1000).Should().Be((10, 27));

    [Fact]
    public void For_End_ClampsLast() => VisibleRows.For(23640f, 24f, 360f, 1000).Should().Be((985, 1000));

    [Fact]
    public void For_ScrollPastEnd_ClampsFirst() => VisibleRows.For(99999f, 24f, 360f, 10).Should().Be((10, 10));

    [Fact]
    public void For_Empty_IsZero() => VisibleRows.For(0f, 24f, 360f, 0).Should().Be((0, 0));
}
