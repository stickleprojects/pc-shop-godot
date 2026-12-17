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

    /// <summary>
    /// Where the parts are: one folder for each part, <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;</c>, with its <c>part.json</c> and <c>model.glb</c>. The part files are
    /// opened here and nowhere else, and the models in <see cref="MachineAssembly"/>, so that later a part can be read from elsewhere.
    /// </summary>
    public const string PartsRoot = "res://assets/parts";

    /// <summary>The file a part's data is read from.</summary>
    public const string PartFile = "part.json";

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

        var parsed = ShopData.Parse(Godot.FileAccess.GetFileAsString(path), Catalogue());
        return parsed.IsValid ? parsed.Value : throw new InvalidOperationException($"the shop data file '{path}' is invalid: {parsed.Error}");
    }

    /// <summary>A catalogue that reads every part from its <c>part.json</c> under <see cref="PartsRoot"/>, made afresh each time.</summary>
    public static PartCatalogue Catalogue() => new(ReadPart);

    // A part's data text: the part.json in the part's folder, or null when it has none.
    private static string? ReadPart(string id)
    {
        var path = $"{PartsRoot}/{id}/{PartFile}";
        return Godot.FileAccess.FileExists(path) ? Godot.FileAccess.GetFileAsString(path) : null;
    }
}
