using System;
using Godot;
using PcShop.Game;

namespace PcShop.Tests.Support;

/// <summary>Points the game at other parts folders for the life of a test (0019 M5): the setting is read when the scene loads, and put back on disposal.</summary>
public sealed class PartsPaths : IDisposable
{
    /// <summary>The second library, which only tests use: four parts that differ from the shipped ones, in <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;</c> folders.</summary>
    public const string TestLibraryRoot = "res://tests/Game/Fixtures/parts";

    /// <summary>The job that names the test library's motherboard, power supply, fan and hard disk.</summary>
    public const string SwapJobFile = "res://tests/Game/Fixtures/swap_job.json";

    /// <summary>The job whose power supply has two fan slots, the first holding a fan that has a slot named like the second (0019 review: a slot is found among its own part's points).</summary>
    public const string TwinJobFile = "res://tests/Game/Fixtures/twin_job.json";

    private readonly bool _had;
    private readonly Variant _before;

    private PartsPaths(string[] folders)
    {
        _had = ProjectSettings.HasSetting(ShopLoader.PartsPathsSetting);
        _before = _had ? ProjectSettings.GetSetting(ShopLoader.PartsPathsSetting) : default;
        ProjectSettings.SetSetting(ShopLoader.PartsPathsSetting, folders);
    }

    /// <summary>The shipped parts and the test library, until the returned value is disposed.</summary>
    public static PartsPaths WithTestLibrary() => new([ShopLoader.PartsRoot, TestLibraryRoot]);

    /// <summary>Uses <paramref name="folders"/> until the returned value is disposed.</summary>
    public static PartsPaths Use(params string[] folders) => new(folders);

    /// <summary>Puts the setting back as it was.</summary>
    public void Dispose() => ProjectSettings.SetSetting(ShopLoader.PartsPathsSetting, _had ? _before : default);
}
