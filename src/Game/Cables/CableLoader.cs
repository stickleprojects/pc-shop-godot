using System;
using Godot;
using PcShop.Core.Cables;
using PcShop.Core.Config;
using PcShop.Core.Parts;

namespace PcShop.Game.Cables;

/// <summary>Reads the cable settings and the types of cable (change 0038, R9): the files the project setting names, or the shipped ones. A bad file stops the game here, naming the file and the key.</summary>
public static class CableLoader
{
    /// <summary>The project setting that holds the cable settings file's path; a test sets it to a fixture before the scene loads.</summary>
    public const string SettingsPathSetting = "pc_shop/shop/cable_settings_path";

    /// <summary>The folder the shipped data files are in.</summary>
    public const string DataFolder = "res://data";

    /// <summary>The path the cable settings are read from now.</summary>
    public static string SettingsPath =>
        ProjectSettings.HasSetting(SettingsPathSetting) ? (string)ProjectSettings.GetSetting(SettingsPathSetting) : $"{DataFolder}/{CableSettings.FileName}";

    /// <summary>The settings and the types of cable: what <see cref="PcShop.Core.Jobs.Shop.Open"/> needs to give the machine its cables at the career's <paramref name="hintLevel"/>.</summary>
    public static Cabling Load(int hintLevel)
    {
        var settings = Read(SettingsPath, CableSettings.Parse);
        // the types are only read when the machine has cables: the default level needs none of them
        return settings.CablesPresentAt(hintLevel) ? new Cabling(settings, Read($"{DataFolder}/{CablesConfig.FileName}", CablesConfig.Parse), hintLevel) : Cabling.None with { Settings = settings, HintLevel = hintLevel };
    }

    private static T Read<T>(string path, Func<string, ModelDataResult<T>> parse)
    {
        if (!Godot.FileAccess.FileExists(path))
        {
            throw new InvalidOperationException($"the cable data file '{path}' does not exist");
        }

        var parsed = parse(Godot.FileAccess.GetFileAsString(path));
        return parsed.IsValid ? parsed.Value : throw new InvalidOperationException($"the cable data file '{path}' is invalid: {parsed.Error}");
    }
}
