using AwesomeAssertions;
using Xunit;

namespace CRC3D3.BugFixes.Tests;

/// <summary>Tests for play skill experience given to romance commands without any.</summary>
/// <remarks>Expected values are those of missionary sex and missionary petting in romance play table.</remarks>
public class SkillGrowthRuleTests
{
    [Theory]
    [InlineData("Insert")]
    [InlineData("InsertOption")]
    [InlineData("Petting")]
    [InlineData("Cunnni")]
    public void Fill_LoopType_GivesPerSec(string type) => Run(type, "ノーマル", 0f, 0f).Should().Be((true, 0f, 0.5f));

    [Theory]
    [InlineData("Insert")]
    [InlineData("InsertOption")]
    public void Fill_LoopTypeInLastStage_GivesPerSec(string type) => Run(type, "発展２", 0f, 0f).Should().Be((true, 0f, 0.5f));

    [Theory]
    [InlineData("Orgasim", "ノーマル", 30f)]
    [InlineData("EjectionIn", "ノーマル", 50f)]
    [InlineData("EjectionOut", "発展１", 50f)]
    [InlineData("BothOrgasmIn", "発展１", 80f)]
    [InlineData("BothOrgasmOut", "ノーマル", 80f)]
    [InlineData("Orgasim", "指愛撫", 30f)]
    [InlineData("EjectionIn", "", 50f)]
    [InlineData("BothOrgasmIn", null, 80f)]
    public void Fill_ClimaxType_GivesStartByType(string type, string group, float start) => Run(type, group, 0f, 0f).Should().Be((true, start, 0f));

    [Theory]
    [InlineData("Orgasim", "発展２")]
    [InlineData("EjectionIn", "発展２")]
    [InlineData("EjectionOut", "発展２")]
    [InlineData("BothOrgasmIn", "発展２")]
    [InlineData("BothOrgasmOut", " 発展２ ")]
    public void Fill_ClimaxInLastStage_Gives10(string type, string group) => Run(type, group, 0f, 0f).Should().Be((true, 10f, 0f));

    [Theory]
    [InlineData("Orgasim", "発展１２")]
    [InlineData("Orgasim", "発展2")]
    public void Fill_ClimaxInOtherGroup_GivesStartByType(string type, string group) => Run(type, group, 0f, 0f).Should().Be((true, 30f, 0f));

    [Theory]
    [InlineData("Stop")]
    [InlineData("Extract")]
    [InlineData("SexualPersonalityRelease")]
    [InlineData("None")]
    [InlineData("")]
    [InlineData(null)]
    public void Fill_TypeWithoutGrowth_KeepsZero(string type) => Run(type, "ノーマル", 0f, 0f).Should().Be((false, 0f, 0f));

    [Theory]
    [InlineData("BothOrgasmIn", "発展２", 80f, 0f)]
    [InlineData("Orgasim", "ノーマル", 0f, 0.2f)]
    [InlineData("Insert", "ノーマル", 0f, 1f)]
    [InlineData("InsertOption", "ノーマル", 5f, 0f)]
    [InlineData("EjectionIn", "ノーマル", -1f, 0f)]
    public void Fill_ValueSet_KeepsValues(string type, string group, float start, float perSec) =>
        Run(type, group, start, perSec).Should().Be((false, start, perSec));

    private static (bool Filled, float Start, float PerSec) Run(string type, string group, float start, float perSec)
    {
        bool filled = SkillGrowthRule.Fill(type, group, ref start, ref perSec);
        return (filled, start, perSec);
    }
}
