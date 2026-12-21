using System;
using Godot;
using PcShop.Game.Cables;

namespace PcShop.Tests.Support;

/// <summary>Gives the game cables for the life of a test (change 0038): the cable settings (threshold, routing) and the career's hint level are read when the scene loads, the level from the fixture career at level 1, below the threshold, and are put back on disposal.</summary>
public sealed class CableLevel : IDisposable
{
    /// <summary>The cable settings (the threshold is 5; the level is the career's).</summary>
    public const string CablesOn = "res://Fixtures/cable_settings_on.json";

    private readonly CareerSettingsPath _career = CareerSettingsPath.Use(CareerSettingsPath.LevelOne);
    private readonly bool _had;
    private readonly Variant _before;

    private CableLevel()
    {
        _had = ProjectSettings.HasSetting(CableLoader.SettingsPathSetting);
        _before = _had ? ProjectSettings.GetSetting(CableLoader.SettingsPathSetting) : default;
        ProjectSettings.SetSetting(CableLoader.SettingsPathSetting, CablesOn);
    }

    /// <summary>Uses the settings that give the machine cables until the returned value is disposed.</summary>
    public static CableLevel On() => new();

    /// <summary>Puts the setting back as it was.</summary>
    public void Dispose()
    {
        ProjectSettings.SetSetting(CableLoader.SettingsPathSetting, _had ? _before : default);
        _career.Dispose();
    }
}
