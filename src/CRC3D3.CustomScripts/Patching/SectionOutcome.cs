namespace CRC3D3.CustomScripts.Patching;

/// <summary>Outcome of one patch section on its script.</summary>
internal enum SectionOutcome
{
    Applied,
    AlreadyFixed,
    NotApplied,
    MissingTarget,
}
