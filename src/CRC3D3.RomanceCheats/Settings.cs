using BepInEx.Configuration;
using KCES2.Fusebox;

namespace CRC3D3.RomanceCheats;

/// <summary>Plugin settings.</summary>
internal static class Settings
{
    /// <summary>Gets switch that adds clock pause button to romance play.</summary>
    public static ConfigEntry<bool> PauseButton { get; private set; }

    /// <summary>Gets switch that makes romance play bars set value on click.</summary>
    public static ConfigEntry<bool> BarClicks { get; private set; }

    /// <summary>Binds all settings.</summary>
    public static void Bind(SettingList list)
    {
        PauseButton = list.Bind(
            "Pause button",
            "Enabled",
            true,
            "Adds a button to the Time Left panel of romance play that stops and starts the Time Left clock.");
        BarClicks = list.Bind("Bar clicks", "Enabled", true, "A click or drag on a romance play bar sets its value. Also level steps on Lv texts and Love Token hearts. Applies at the next romance scene.");
    }
}
