using System;
using Godot;
using PcShop.Game.Jobs;

namespace PcShop.Tests.Support;

/// <summary>Points the game at another career settings file for the life of a test: the setting is read when the scene loads, and put back on disposal.</summary>
public sealed class CareerSettingsPath : IDisposable
{
    /// <summary>The career at hint level 1: no hint at all (change 0036, R20).</summary>
    public const string LevelOne = "res://Fixtures/career_level1.json";

    private readonly bool _had;
    private readonly Variant _before;

    private CareerSettingsPath(string path)
    {
        _had = ProjectSettings.HasSetting(ShopLoader.CareerSettingsPathSetting);
        _before = _had ? ProjectSettings.GetSetting(ShopLoader.CareerSettingsPathSetting) : default;
        ProjectSettings.SetSetting(ShopLoader.CareerSettingsPathSetting, path);
    }

    /// <summary>Uses <paramref name="path"/> until the returned value is disposed.</summary>
    public static CareerSettingsPath Use(string path) => new(path);

    /// <summary>Puts the setting back as it was.</summary>
    public void Dispose() => ProjectSettings.SetSetting(ShopLoader.CareerSettingsPathSetting, _had ? _before : default);
}
