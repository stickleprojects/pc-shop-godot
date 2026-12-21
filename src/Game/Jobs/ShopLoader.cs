using System;
using System.Collections.Generic;
using Godot;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;

namespace PcShop.Game.Jobs;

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

    /// <summary>
    /// The project setting that lists the folders the parts are read from (an array of paths, each holding <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;</c> folders); a test adds a library
    /// beside the shipped one by setting it before the scene loads. Missing, it is <see cref="PartsRoot"/> alone.
    /// </summary>
    public const string PartsPathsSetting = "pc_shop/shop/parts_paths";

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

    /// <summary>The project setting that holds the career settings file's path; a test sets it to a fixture before the scene loads.</summary>
    public const string CareerSettingsPathSetting = "pc_shop/career/settings_path";

    /// <summary>The career settings file the game ships with, used when the setting is missing.</summary>
    public const string DefaultCareerSettingsPath = "res://data/" + CareerSettings.FileName;

    /// <summary>Reads and checks the career settings (change 0036, R20); throws, naming the file and the key, when the file is missing or invalid, since the game cannot start without it.</summary>
    public static CareerSettings LoadCareerSettings()
    {
        var path = ProjectSettings.HasSetting(CareerSettingsPathSetting) ? (string)ProjectSettings.GetSetting(CareerSettingsPathSetting) : DefaultCareerSettingsPath;
        if (!Godot.FileAccess.FileExists(path))
        {
            throw new InvalidOperationException($"the career settings file '{path}' does not exist");
        }

        var parsed = CareerSettings.Parse(Godot.FileAccess.GetFileAsString(path));
        return parsed.IsValid ? parsed.Value : throw new InvalidOperationException($"the career settings file '{path}' is invalid: {parsed.Error}");
    }

    /// <summary>The folders the parts are read from now.</summary>
    public static IReadOnlyList<string> PartsPaths =>
        ProjectSettings.HasSetting(PartsPathsSetting) ? ProjectSettings.GetSetting(PartsPathsSetting).AsStringArray() : [PartsRoot];

    /// <summary>
    /// The folder of the part with <paramref name="id"/>: the one of <see cref="PartsPaths"/> that has its <c>part.json</c>. A part in none is given the first folder, so that its missing
    /// files are reported by name; a part in two throws, naming it (<see cref="PartFolders"/>).
    /// </summary>
    public static string FolderOf(string id)
    {
        var found = PartFolders.Find(id, PartsPaths, folder => Godot.FileAccess.FileExists($"{folder}/{PartFile}"));
        return found.IsValid ? found.Value ?? $"{PartsPaths[0].TrimEnd('/')}/{id}" : throw new InvalidOperationException(found.Error);
    }

    /// <summary>A catalogue that reads every part from its <c>part.json</c> under <see cref="PartsPaths"/>, made afresh each time.</summary>
    public static PartCatalogue Catalogue() => new(ReadPart);

    /// <summary>A part's data text: the <c>part.json</c> in the part's folder, or null when it has none.</summary>
    public static string? ReadPart(string id)
    {
        var path = $"{FolderOf(id)}/{PartFile}";
        return Godot.FileAccess.FileExists(path) ? Godot.FileAccess.GetFileAsString(path) : null;
    }
}
