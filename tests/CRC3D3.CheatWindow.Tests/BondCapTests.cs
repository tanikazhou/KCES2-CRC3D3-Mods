using AwesomeAssertions;
using CRC3D3.CheatWindow.Model;
using Xunit;

namespace CRC3D3.CheatWindow.Tests;

/// <summary>Tests of <see cref="BondCap"/> condition rewrite.</summary>
public class BondCapTests
{
    private const string Spot = "GetManFlag('ロマンス解禁') && GetMaidStatus('maid:0', '絆:レベル') >= 12";

    [Fact]
    public void CapScript_AboveMax_LowersToMax() =>
        BondCap.CapScript(Spot, 9).Should().Be("GetManFlag('ロマンス解禁') && GetMaidStatus('maid:0', '絆:レベル') >= 9");

    [Fact]
    public void CapScript_AtOrBelowMax_Unchanged() => BondCap.CapScript(Spot.Replace("12", "7"), 9).Should().Be(Spot.Replace("12", "7"));

    [Fact]
    public void CapScript_NoBond_Unchanged() => BondCap.CapScript("GetManFlag('ロマンス解禁')", 9).Should().Be("GetManFlag('ロマンス解禁')");

    [Fact]
    public void CapScript_Null_ReturnsNull() => BondCap.CapScript(null, 9).Should().BeNull();

    [Fact]
    public void CapScript_TwoChecks_LowersBoth() =>
        BondCap.CapScript("GetMaidStatus('maid:0', '絆:レベル') >= 24 || GetMaidStatus('maid:0', '絆:レベル')>=10", 9)
            .Should().Be("GetMaidStatus('maid:0', '絆:レベル') >= 9 || GetMaidStatus('maid:0', '絆:レベル')>=9");

    [Fact]
    public void CapToken_AboveMax_LowersToMax() => BondCap.CapToken("絆レベル|10", 9).Should().Be("絆レベル|9");

    [Fact]
    public void CapToken_AtMax_Unchanged() => BondCap.CapToken("絆レベル|9", 9).Should().Be("絆レベル|9");

    [Fact]
    public void CapToken_OtherCondition_Unchanged() => BondCap.CapToken("秘部|160", 9).Should().Be("秘部|160");
}
