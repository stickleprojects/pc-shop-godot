using System;
using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>Reads the shop's data (R12): the file the project setting <see cref="DataPathSetting"/> names, parsed by <see cref="ShopData"/>.</summary>
public static class ShopLoader
{
    /// <summary>The project setting that holds the data file's path; a test sets it to a fixture before the scene loads.</summary>
    public const string DataPathSetting = "pc_shop/shop/data_path";

    /// <summary>The data file the game ships with, used when the setting is missing.</summary>
    public const string DefaultDataPath = "res://data/first_job.json";

    /// <summary>The path the data is read from now.</summary>
    public static string DataPath =>
        ProjectSettings.HasSetting(DataPathSetting) ? (string)ProjectSettings.GetSetting(DataPathSetting) : DefaultDataPath;

    /// <summary>Reads and checks the data file; throws, naming the file and the key, when it is missing or invalid, since the game cannot start without it.</summary>
    public static ShopData Load()
    {
        var path = DataPath;
        if (!Godot.FileAccess.FileExists(path))
        {
            throw new InvalidOperationException($"the shop data file '{path}' does not exist");
        }

        var parsed = ShopData.Parse(Godot.FileAccess.GetFileAsString(path));
        return parsed.IsValid ? parsed.Value : throw new InvalidOperationException($"the shop data file '{path}' is invalid: {parsed.Error}");
    }
}
