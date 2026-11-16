using System.Reflection;
using BepInEx.Logging;

namespace CRC3D3.EscMenu.Discovery;

/// <summary>Finds menu rows in static fields of one plugin class.</summary>
/// <remarks>
/// Row field = static field declared on plugin class, of array type whose element class is named <see cref="RowTypeName"/>,
/// from any assembly, with any name and access. No type reference to declaring plugins.
/// </remarks>
internal static class RowReader
{
    /// <summary>Class name of menu row.</summary>
    public const string RowTypeName = "MenuRow";

    /// <summary>Adds menu rows of plugin class to list.</summary>
    /// <param name="pluginGuid">GUID of plugin.</param>
    /// <param name="pluginType">Main plugin class.</param>
    /// <param name="log">Log for skipped fields and rows.</param>
    /// <param name="into">List that gets found rows, in field and array order.</param>
    /// <remarks>Main thread only. Null array or row class with wrong field type is skipped with one warning; null element is skipped.</remarks>
    public static void Read(string pluginGuid, Type pluginType, ManualLogSource log, List<FoundRow> into)
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (FieldInfo field in pluginType.GetFields(flags))
        {
            Type element = field.FieldType.IsArray ? field.FieldType.GetElementType() : null;
            if (element?.Name != RowTypeName)
            {
                continue;
            }

            string where = $"{pluginGuid} {field.Name}";
            if (field.GetValue(null) is not Array rows)
            {
                log.LogWarning($"Esc menu: {where}: field is null, no rows");
                continue;
            }

            var fields = RowFields.For(element, out string error);
            if (fields == null)
            {
                log.LogWarning($"Esc menu: {where}: rows skipped, {error}");
                continue;
            }

            foreach (object row in rows)
            {
                if (row != null)
                {
                    into.Add(new FoundRow(pluginGuid, where, row, fields, into.Count, log));
                }
            }
        }
    }
}
