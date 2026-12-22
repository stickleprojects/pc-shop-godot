using System;
using Godot;
using PcShop.Game.Cables;

namespace PcShop.Tests.Support;

/// <summary>Gives the game cables for the life of a test (change 0038): the cable settings (threshold, routing) and the career's hint level are read when the scene loads, the level from the fixture career at level 1, below the threshold, and are put back on disposal.</summary>
public sealed class CableLevel : IDisposable
{
    /// <summary>The cable settings (the threshold is 5; the level is the career's).</summary>
    public const string CablesOn = "res://Fixtures/cable_settings_on.json";

    /// <summary>The cable settings with a threshold of 1: no hint level has cables (for a test of the hints at level 1, which would otherwise have the cables a low level brings).</summary>
    public const string CablesOff = "res://Fixtures/cable_settings_off.json";

    private readonly CareerSettingsPath? _career;
    private readonly bool _had;
    private readonly Variant _before;

    private CableLevel(string settings, bool career)
    {
        _career = career ? CareerSettingsPath.Use(CareerSettingsPath.LevelOne) : null;
        _had = ProjectSettings.HasSetting(CableLoader.SettingsPathSetting);
        _before = _had ? ProjectSettings.GetSetting(CableLoader.SettingsPathSetting) : default;
        ProjectSettings.SetSetting(CableLoader.SettingsPathSetting, settings);
    }

    /// <summary>Uses the settings that give the machine cables until the returned value is disposed.</summary>
    public static CableLevel On() => new(CablesOn, career: true);

    /// <summary>Uses cable settings under which no hint level has cables until the returned value is disposed.</summary>
    public static CableLevel Off() => new(CablesOff, career: false);

    /// <summary>Puts the setting back as it was.</summary>
    public void Dispose()
    {
        ProjectSettings.SetSetting(CableLoader.SettingsPathSetting, _had ? _before : default);
        _career?.Dispose();
    }
}
