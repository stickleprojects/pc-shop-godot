using System;
using Godot;
using PcShop.Core;
using PcShop.Game;

namespace PcShop.Tests;

/// <summary>Points the game at another data file for the life of a test: the setting is read when the scene loads, and put back on disposal.</summary>
internal sealed class ShopDataPath : IDisposable
{
    /// <summary>The fixture whose money is below the card's price (AC15a).</summary>
    public const string PoorShop = "res://tests/Game/Fixtures/poor_shop.json";

    /// <summary>The fixture that changes every value the data holds (AC16).</summary>
    public const string AltShop = "res://tests/Game/Fixtures/alt_shop.json";

    private readonly bool _had;
    private readonly Variant _before;

    private ShopDataPath(string path)
    {
        _had = ProjectSettings.HasSetting(ShopLoader.DataPathSetting);
        _before = _had ? ProjectSettings.GetSetting(ShopLoader.DataPathSetting) : default;
        ProjectSettings.SetSetting(ShopLoader.DataPathSetting, path);
    }

    /// <summary>The shipped data file, parsed afresh from disk: what the game's values must equal, whatever the running game holds.</summary>
    /// <returns>The shop data as <c>data/first_job.json</c> gives it.</returns>
    public static ShopData Shipped()
    {
        var parsed = ShopData.Parse(Godot.FileAccess.GetFileAsString(ShopLoader.DefaultDataPath), ShopLoader.Catalogue());
        return parsed.IsValid ? parsed.Value : throw new InvalidOperationException(parsed.Error);
    }

    /// <summary>Uses <paramref name="path"/> until the returned value is disposed.</summary>
    public static ShopDataPath Use(string path) => new(path);

    /// <summary>Puts the setting back as it was.</summary>
    public void Dispose() => ProjectSettings.SetSetting(ShopLoader.DataPathSetting, _had ? _before : default);
}
