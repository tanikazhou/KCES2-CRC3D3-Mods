using CRCRomanceSystem;
using Object = UnityEngine.Object;

namespace CRC3D3.RomanceCheats.Game;

/// <summary>CRC3D3 romance panels at one main phase start.</summary>
/// <remarks>
/// Status, sensitivity and token panels come from <see cref="RomanceSystemPanelManager"/>. Clock and command option panels have no owner
/// reference in CRC3D3, so find runs once per main start, never per frame.
/// </remarks>
internal sealed class Panels
{
    private Panels()
    {
    }

    /// <summary>Gets Time Left panel; <see langword="null"/> if not found.</summary>
    public ClockPanelController Clock { get; private set; }

    /// <summary>Gets Command Options panel; <see langword="null"/> if not found.</summary>
    public CommandOptionPanelControl CommandOption { get; private set; }

    /// <summary>Gets Status panel; <see langword="null"/> if not found.</summary>
    public StatusPanelControl Status { get; private set; }

    /// <summary>Gets Heroine Body Sensitivity panel; <see langword="null"/> if not found.</summary>
    public BodySensitivityPanelControl Sensitivity { get; private set; }

    /// <summary>Gets Love Token panel; <see langword="null"/> if not found.</summary>
    public RomanceTokenPanelControl Tokens { get; private set; }

    /// <summary>Finds romance panels of active scene; logs each missing one.</summary>
    public static Panels Find()
    {
        SceneRomanceSystemController scene = SceneRomanceSystemController.Instance;
        RomanceSystemPanelManager manager = scene == null ? null : scene.RomanceSystemPanelManager;
        var panels = new Panels
        {
            Clock = Object.FindObjectOfType<ClockPanelController>(true),
            CommandOption = Object.FindObjectOfType<CommandOptionPanelControl>(true),
            Status = manager == null ? null : manager.StatusPanel,
            Sensitivity = manager == null ? null : manager.BodySensitivityPanel,
            Tokens = manager == null ? null : manager.RomanceTokenPanel,
        };
        Missing(panels.Clock, "Time Left panel");
        Missing(panels.CommandOption, "Command Options panel");
        Missing(panels.Status, "Status panel");
        Missing(panels.Sensitivity, "Sensitivity panel");
        Missing(panels.Tokens, "Love Token panel");
        return panels;
    }

    private static void Missing(Object panel, string name)
    {
        if (panel == null) Plugin.Log.LogWarning($"{name} not found");
    }
}
