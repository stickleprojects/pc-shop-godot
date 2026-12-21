using System;
using Godot;
using PcShop.Core.Jobs;
using PcShop.Game.Jobs;

namespace PcShop.Tests.Support;

/// <summary>Points the game at another data file for the life of a test: the setting is read when the scene loads, and put back on disposal.</summary>
public sealed class ShopDataPath : IDisposable
{
    /// <summary>The fixture whose money is below the card's price (AC15a).</summary>
    public const string PoorShop = "res://Fixtures/poor_shop.json";

    /// <summary>The fixture that changes every value the data holds (AC16).</summary>
    public const string AltShop = "res://Fixtures/alt_shop.json";

    /// <summary>The fixed copy of the first job every in-engine test runs on, except the first-job test (0021 R5).</summary>
    public const string TestJobFile = "res://Fixtures/test_job.json";

    /// <summary>The test job with the mains cable unplugged (0032).</summary>
    public const string UnpluggedJob = "res://Fixtures/unplugged_job.json";

    /// <summary>The test job whose drive power lead arrives removed (<c>machine.unplugged</c>, change 0038): the player puts it back with the Cable tool.</summary>
    public const string CableMissingJob = "res://Fixtures/cable_missing_job.json";

    /// <summary>The test job that starts taken apart (change 0036, R21): the desk empty and every part in the bin, with no fault in it, so that the machine rebuilt from the bin starts up.</summary>
    public const string ApartJob = "res://Fixtures/apart_job.json";

    private readonly bool _had;
    private readonly Variant _before;

    private ShopDataPath(string path)
    {
        _had = ProjectSettings.HasSetting(ShopLoader.DataPathSetting);
        _before = _had ? ProjectSettings.GetSetting(ShopLoader.DataPathSetting) : default;
        ProjectSettings.SetSetting(ShopLoader.DataPathSetting, path);
    }

    /// <summary>The fixed test job, parsed afresh from disk: what the game's values must equal in a test that does not name another file.</summary>
    /// <returns>The shop data as the test job gives it.</returns>
    public static ShopData TestJob()
    {
        var parsed = ShopData.Parse(Godot.FileAccess.GetFileAsString(TestJobFile), ShopLoader.Catalogue());
        return parsed.IsValid ? parsed.Value : throw new InvalidOperationException(parsed.Error);
    }

    /// <summary>
    /// Points the game at the fixed test job when no test has named a data file: the setting is read when the scene loads.
    /// A file a test has named with <see cref="Use"/> stays.
    /// </summary>
    public static void EnsureTestJob()
    {
        if (!ProjectSettings.HasSetting(ShopLoader.DataPathSetting))
        {
            ProjectSettings.SetSetting(ShopLoader.DataPathSetting, TestJobFile);
        }
    }

    /// <summary>Uses <paramref name="path"/> until the returned value is disposed.</summary>
    public static ShopDataPath Use(string path) => new(path);

    /// <summary>Puts the setting back as it was.</summary>
    public void Dispose() => ProjectSettings.SetSetting(ShopLoader.DataPathSetting, _had ? _before : default);
}
