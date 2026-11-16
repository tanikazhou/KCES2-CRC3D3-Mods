using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CRC3D3.EscMenu.View;

/// <summary>Makes Esc menu rows from game row, so they look and sound like game rows with every UI skin.</summary>
internal static class RowCloner
{
    /// <summary>Clones game row under parent.</summary>
    /// <param name="template">Game row (<c>List/Belongings</c>).</param>
    /// <param name="parent">Row list.</param>
    /// <param name="name">GameObject name.</param>
    /// <param name="onClick">Click handler.</param>
    /// <param name="text">Text component of new row, for <see cref="SetLabel"/>.</param>
    /// <returns>New row.</returns>
    /// <remarks>
    /// Removes localization (it would write game text back), runtime listeners and persistent listeners of game row.
    /// Game rebinds listeners only on buttons of its own row array, so clone keeps only <paramref name="onClick"/>.
    /// </remarks>
    public static GameObject Clone(Transform template, Transform parent, string name, UnityAction onClick, out TextMeshProUGUI text)
    {
        GameObject row = Object.Instantiate(template.gameObject, parent, false);
        row.name = name;
        foreach (I2.Loc.Localize localize in row.GetComponentsInChildren<I2.Loc.Localize>(true)) Object.Destroy(localize);

        Button button = row.GetComponentInChildren<Button>(true);
        button.onClick.RemoveAllListeners();
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++) button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);

        button.onClick.AddListener(onClick);
        text = row.GetComponentInChildren<TextMeshProUGUI>(true);
        return row;
    }

    /// <summary>Sets row text.</summary>
    /// <param name="text">Text component from <see cref="Clone"/>.</param>
    /// <param name="label">Text.</param>
    /// <remarks>Same text is not set again, so text hooks of other plugins see only changes.</remarks>
    public static void SetLabel(TextMeshProUGUI text, string label)
    {
        if (text.text != label) text.text = label;
    }
}
