using KCES2.Fusebox;
using UnityEngine;

namespace CRC3D3.CheatWindow.View;

/// <summary>Window key watch; always enabled.</summary>
/// <remarks>Own component: window component, with its <c>OnGUI</c>, stays disabled while window is closed.</remarks>
internal sealed class WindowKey : MonoBehaviour
{
    /// <summary>Initializes a new instance of the <see cref="WindowKey"/> class.</summary>
    public WindowKey()
    {
    }

    private void Update()
    {
        try
        {
            if (KeyInput.IsDownEitherSide(Settings.Key.Value)) MainWindow.Toggle();
        }
        catch (Exception e)
        {
            enabled = false;
            Plugin.Guard.Fail(MainWindow.Feature, e);
        }
    }
}
