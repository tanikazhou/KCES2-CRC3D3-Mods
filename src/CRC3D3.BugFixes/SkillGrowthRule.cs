namespace CRC3D3.BugFixes;

/// <summary>Play skill experience of romance command, by command type of missionary play.</summary>
/// <remarks>
/// Values come from missionary sex and missionary petting: loop commands give experience per second, climax commands once at start.
/// Climax of <c>発展２</c> trigger group gives less at start. Stop, extract and sex personality release give none.
/// </remarks>
internal static class SkillGrowthRule
{
    /// <summary>Experience per second of loop command.</summary>
    internal const float LoopPerSec = 0.5f;

    /// <summary>Experience at start of climax command in <c>発展２</c> trigger group.</summary>
    internal const float LastStageClimax = 10f;

    private const string LastStageGroup = "発展２";

    /// <summary>Fills play skill experience of command that has none.</summary>
    /// <param name="commandType">Command type name as in table, e.g. <c>Orgasim</c>.</param>
    /// <param name="group">Trigger group of command; spaces around it are ignored.</param>
    /// <param name="onStart">Experience at command start.</param>
    /// <param name="perSec">Experience per second.</param>
    /// <returns><see langword="true"/> if values were filled; <see langword="false"/> if command has values already or its type gives none.</returns>
    internal static bool Fill(string commandType, string group, ref float onStart, ref float perSec)
    {
        if (onStart != 0f || perSec != 0f) return false;

        switch (commandType)
        {
            case "Insert":
            case "InsertOption":
            case "Petting":
            case "Cunnni":
                perSec = LoopPerSec;
                return true;
            case "Orgasim":
                onStart = Climax(group, 30f);
                return true;
            case "EjectionIn":
            case "EjectionOut":
                onStart = Climax(group, 50f);
                return true;
            case "BothOrgasmIn":
            case "BothOrgasmOut":
                onStart = Climax(group, 80f);
                return true;
            default:
                return false;
        }
    }

    private static float Climax(string group, float value) => group?.Trim() == LastStageGroup ? LastStageClimax : value;
}
