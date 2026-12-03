using CRC.Database;
using CRC3D3.CheatWindow.Model;
using HarmonyLib;

namespace CRC3D3.CheatWindow.Game;

/// <summary>Bond requirement cap of romance spots and locations, applied after CRC3D3 loads its tables.</summary>
/// <remarks>
/// <para>Bond level stops at length of <see cref="CRC.Database.Cast.CastData.KizunaXPTable"/>, but some field events and romance locations ask
/// for higher level. Cap changes only these condition texts in memory; every other bond check sees real bond.</para>
/// <para>Romance play calls <see cref="CsvInstances.Initialize"/> again after first load, so cap runs only once.
/// CRC3D3 files and save stay unchanged. Setting change applies at next CRC3D3 start.</para>
/// </remarks>
[HarmonyPatch]
internal static class BondCapPatch
{
    /// <summary>Feature name in plugin guard.</summary>
    public const string Feature = "Bond cap";

    private static bool _applied;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(CsvInstances), nameof(CsvInstances.Initialize))]
    private static void AfterInitialize() => Plugin.Guard.Run(Feature, Apply);

    private static void Apply()
    {
        if (_applied) return;

        if (CsvInstances.Cast == null || CsvInstances.Field == null)
        {
            Plugin.Log.LogWarning("Bond cap: CRC3D3 tables not loaded, not applied");
            return;
        }

        _applied = true;
        if (!Settings.BondCap.Value)
        {
            Plugin.Log.LogInfo("Bond cap: off by setting");
            return;
        }

        int max = CsvInstances.Cast.KizunaXPTable.Length;
        int events = 0;
        foreach (Field.FieldEvent e in CsvInstances.Field.fieldEvents.AllDataMap.Values)
        {
            events += CapEvent($"event {e.id} {e.displayName}", ref e.availableCharaEvalScript, max);
            events += CapEvent($"event {e.id} {e.displayName}", ref e.availableEvalScript, max);
        }

        foreach (Field.FieldForcedEvent e in CsvInstances.Field.fieldForcedEvents.AllDataMap.Values)
        {
            events += CapEvent($"forced event {e.id}", ref e.availableCharaEvalScript, max);
            events += CapEvent($"forced event {e.id}", ref e.availableEvalScript, max);
        }

        int locations = 0;
        if (CsvInstances.RomanceLocationDatabase == null)
        {
            Plugin.Log.LogWarning("Bond cap: no romance location table, locations not capped");
        }
        else
        {
            foreach (RomanceLocationData location in CsvInstances.RomanceLocationDatabase.locations.AllDataMap.Values)
            {
                if (location.displayConditions == null) continue;

                foreach (RomanceCommandEnableConditionRecord record in location.displayConditions)
                {
                    string capped = record == null ? null : BondCap.CapToken(record.token, max);
                    if (capped == null || ReferenceEquals(capped, record.token)) continue;

                    Plugin.Log.LogInfo($"Bond cap: location {location.id} {location.uniqueName}: {record.token} -> {capped}");
                    record.token = capped;
                    locations++;
                }
            }
        }

        Plugin.Log.LogInfo($"Bond cap: highest bond level {max}, {events} event conditions and {locations} location conditions capped");
    }

    private static int CapEvent(string name, ref string script, int max)
    {
        string capped = BondCap.CapScript(script, max);
        if (capped == null || ReferenceEquals(capped, script)) return 0;

        Plugin.Log.LogInfo($"Bond cap: {name}: {script} -> {capped}");
        script = capped;
        return 1;
    }
}
