using CRC;

namespace CRC3D3.EscMenu.View;

/// <summary>Input layer of group panel: Esc and right click close panel only, not whole menu.</summary>
/// <remarks>
/// Game input manager calls last added layer first and stops after exclusive layer, so menu below gets no Esc while panel is open.
/// Layer is active only while panel is open.
/// </remarks>
internal sealed class PanelInputLayer : IInputLayer
{
    private readonly Action _close;

    /// <summary>Initializes layer.</summary>
    /// <param name="close">Closes panel.</param>
    public PanelInputLayer(Action close)
    {
        _close = close;
    }

    /// <inheritdoc/>
    public bool IsInputLayerExclusive { get; set; } = true;

    /// <inheritdoc/>
    public bool IsInputLayerEnabled { get; set; } = true;

    /// <inheritdoc/>
    public bool ProcessInput()
    {
        if (!InputManager.GetKeyDown(VirtualKeyCode.Cancel) && !InputManager.GetMouseButtonDown(MouseButtonType.Right)) return false;

        _close();
        return true;
    }

    /// <inheritdoc/>
    public bool OnRightClick(bool isPassThroughHit) => true;
}
