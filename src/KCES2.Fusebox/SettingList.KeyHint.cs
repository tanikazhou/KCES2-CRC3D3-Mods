#nullable enable
using BepInEx.Configuration;

// ReSharper disable once CheckNamespace
namespace KCES2.Fusebox;

/// <summary>Binds with key hint tag; compiled with <see cref="KeyHint"/> only (opt-in <c>FuseboxKeyHint</c>).</summary>
/// <remarks><c>hint</c> is required here, so call without hint has one candidate: overload in main part.</remarks>
internal sealed partial class SettingList
{
    /// <summary>Binds setting that ConfigurationManager always shows, with key hint row.</summary>
    /// <param name="section">Config file section.</param>
    /// <param name="key">Config file key, PascalCase.</param>
    /// <param name="defaultValue">Default value.</param>
    /// <param name="description">Config file comment and tooltip.</param>
    /// <param name="hint">Key hint row for this setting.</param>
    /// <param name="acceptableValues">Allowed values, or <see langword="null"/>.</param>
    /// <param name="label">Shown name; <see langword="null"/> = made from <paramref name="key"/>.</param>
    /// <param name="attributes">Tag with more fields, one object per setting; list adds its own fields where caller left them null.</param>
    public ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string description, KeyHint hint,
        AcceptableValueBase? acceptableValues = null,
        string? label = null, ConfigurationManagerAttributes? attributes = null) =>
        Add(section, key, defaultValue, description, acceptableValues, label, attributes, hint, false);

    /// <summary>Binds setting that ConfigurationManager shows only with "Advanced settings" on, with key hint row.</summary>
    /// <param name="section">Config file section.</param>
    /// <param name="key">Config file key, PascalCase.</param>
    /// <param name="defaultValue">Default value.</param>
    /// <param name="description">Config file comment and tooltip.</param>
    /// <param name="hint">Key hint row for this setting.</param>
    /// <param name="acceptableValues">Allowed values, or <see langword="null"/>.</param>
    /// <param name="label">Shown name; <see langword="null"/> = made from <paramref name="key"/>.</param>
    /// <param name="attributes">Tag with more fields, one object per setting; list adds its own fields where caller left them null.</param>
    public ConfigEntry<T> BindAdvanced<T>(string section, string key, T defaultValue, string description, KeyHint hint,
        AcceptableValueBase? acceptableValues = null,
        string? label = null, ConfigurationManagerAttributes? attributes = null) =>
        Add(section, key, defaultValue, description, acceptableValues, label, attributes, hint, true);
}
