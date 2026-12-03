using CRC;

namespace CRC3D3.CheatWindow.Game.Input;

/// <summary>Exclusive CRC3D3 input layer while window is open: CRC3D3 layers below it get no key or mouse input.</summary>
/// <remarks>CRC3D3 <see cref="InputManager"/> gives input to top enabled layer; exclusive layer stops walk down layer list.</remarks>
internal sealed class InputBlock : IInputLayer
{
    private static readonly InputBlock _layer = new();

    private static bool _on;

    /// <inheritdoc/>
    public bool IsInputLayerExclusive { get; set; } = true;

    /// <inheritdoc/>
    public bool IsInputLayerEnabled { get; set; } = true;

    /// <summary>Adds or removes layer; no CRC3D3 input manager (title load) = no change.</summary>
    /// <param name="on"><see langword="true"/> adds layer on top.</param>
    public static void Set(bool on)
    {
        InputManager manager = GameMain.InputManager;
        if (on == _on) return;

        if (manager == null)
        {
            if (on) Plugin.Log.LogInfo("Input block: no CRC3D3 input manager, input not blocked");
            return;
        }

        manager.SetInputLayerActive(_layer, on);
        _on = on;
        Plugin.Log.LogInfo($"Input block {(on ? "on" : "off")}");
    }

    /// <inheritdoc/>
    /// <returns>Always <see langword="true"/>: input is used.</returns>
    public bool ProcessInput() => true;

    /// <inheritdoc/>
    /// <returns>Always <see langword="true"/>: right click is used.</returns>
    public bool OnRightClick(bool isPassThroughHit) => true;
}
