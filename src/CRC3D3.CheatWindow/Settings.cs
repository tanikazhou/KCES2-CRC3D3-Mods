using BepInEx.Configuration;
using KCES2.Fusebox;
using UnityEngine;

namespace CRC3D3.CheatWindow;

/// <summary>Plugin settings.</summary>
internal static class Settings
{
    private const string Window = "Window";

    /// <summary>Key that opens and closes window.</summary>
    public static ConfigEntry<KeyboardShortcut> Key { get; private set; }

    /// <summary>Switch of Global tab.</summary>
    public static ConfigEntry<bool> Global { get; private set; }

    /// <summary>Switch of Cast tab.</summary>
    public static ConfigEntry<bool> Cast { get; private set; }

    /// <summary>Switch that caps romance bond requirements at highest bond level.</summary>
    public static ConfigEntry<bool> BondCap { get; private set; }

    /// <summary>Switch of Inventory tab.</summary>
    public static ConfigEntry<bool> Inventory { get; private set; }

    /// <summary>Binds all settings.</summary>
    public static void Bind(SettingList list)
    {
        Key = list.Bind(Window, "Key", new KeyboardShortcut(KeyCode.F8), "Opens and closes the cheat window.");
        Global = list.Bind(Window, "Global tab", true, "Shows the Global tab of the cheat window. Applies at the next window open.");
        Cast = list.Bind(Window, "Cast tab", true, "Shows the Cast tab of the cheat window. Applies at the next window open.");
        Inventory = list.Bind(Window, "Inventory tab", true, "Shows the Inventory tab of the cheat window. Applies at the next window open.");
        BondCap = list.Bind(
            "Romance",
            "Cap bond requirements",
            true,
            "Lowers the bond level that romance spots and locations ask for to the highest bond level of CRC3D3. Applies at the next CRC3D3 start.");
    }
}
