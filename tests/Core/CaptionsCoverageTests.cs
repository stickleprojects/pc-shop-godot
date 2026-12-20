using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using PcShop.Core.Audio;
using PcShop.Core.Bios;
using PcShop.Core.Jobs;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>R16 (AC20): every sound the game can ask for has a caption in the shipped data, so a sound added later without one fails here. Moved from the in-engine suite, which now runs on the test job (0021).</summary>
public class CaptionsCoverageTests
{
    private static string ShippedText()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        return File.ReadAllText(Path.Combine(dir?.FullName ?? throw new InvalidOperationException("PcShop.sln not found above the test"), "src", "Game", "data", "first_job.json"));
    }

    private static ShopData Shipped() => ShopData.Parse(ShippedText(), TestParts.Catalogue).Value;

    private static IEnumerable<string> SoundIdConstants() =>
        typeof(SoundIds).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!);

    [Fact]
    public void Every_sound_id_the_code_defines_is_in_the_list_the_data_must_cover()
    {
        Assert.Equal(SoundIds.All.OrderBy(id => id).ToArray(), SoundIdConstants().OrderBy(id => id).ToArray());
    }

    [Fact]
    public void Every_sound_id_the_code_defines_has_a_caption_in_the_shipped_data()
    {
        var data = Shipped();
        foreach (var id in SoundIdConstants())
        {
            Assert.False(string.IsNullOrWhiteSpace(data.CueFor(id).Caption), $"the sound '{id}' has no caption");
        }
    }

    [Fact]
    public void Every_sound_in_the_shipped_data_is_one_the_code_knows_and_has_a_caption()
    {
        using var document = JsonDocument.Parse(ShippedText());
        var sounds = document.RootElement.GetProperty("sounds").EnumerateObject().ToList();
        Assert.NotEmpty(sounds);
        foreach (var sound in sounds)
        {
            Assert.True(SoundIds.All.Contains(sound.Name), $"the data has the sound '{sound.Name}', which the code does not ask for");
            Assert.False(string.IsNullOrWhiteSpace(sound.Value.GetProperty("caption").GetString()), $"the sound '{sound.Name}' has no caption");
        }
    }

    [Fact]
    public void The_beep_codes_each_have_a_sound_id_with_a_caption()
    {
        var data = Shipped();
        foreach (var kind in Enum.GetValues<BeepKind>())
        {
            Assert.False(string.IsNullOrWhiteSpace(data.CueFor(kind).Caption));
        }
    }
}
