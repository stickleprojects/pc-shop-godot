using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;

namespace PcShop.Tests;

/// <summary>R16 (AC20): every sound the game can ask for has a caption, so a sound added later without one fails here.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CaptionsCoverageTest
{
    private static IEnumerable<string> SoundIdConstants() =>
        typeof(SoundIds).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!);

    [TestCase]
    public void Every_sound_id_the_code_defines_is_in_the_list_the_data_must_cover()
    {
        AssertThat(SoundIdConstants().OrderBy(id => id).ToArray()).IsEqual(SoundIds.All.OrderBy(id => id).ToArray());
    }

    [TestCase]
    public void Every_sound_id_the_code_defines_has_a_caption_in_the_shipped_data()
    {
        var data = ShopLoader.Load();
        foreach (var id in SoundIdConstants())
        {
            AssertThat(data.CueFor(id).Caption.Trim()).OverrideFailureMessage($"the sound '{id}' has no caption").IsNotEmpty();
        }
    }

    [TestCase]
    public void Every_sound_in_the_shipped_data_is_one_the_code_knows_and_has_a_caption()
    {
        using var document = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(ShopLoader.DefaultDataPath));
        var sounds = document.RootElement.GetProperty("sounds").EnumerateObject().ToList();
        AssertThat(sounds.Count).IsGreater(0);
        foreach (var sound in sounds)
        {
            AssertThat(SoundIds.All.Contains(sound.Name)).OverrideFailureMessage($"the data has the sound '{sound.Name}', which the code does not ask for").IsTrue();
            AssertThat(sound.Value.GetProperty("caption").GetString()?.Trim() ?? string.Empty).OverrideFailureMessage($"the sound '{sound.Name}' has no caption").IsNotEmpty();
        }
    }

    [TestCase]
    public void The_beep_codes_each_have_a_sound_id_with_a_caption()
    {
        var data = ShopLoader.Load();
        foreach (var kind in System.Enum.GetValues<BeepKind>())
        {
            AssertThat(data.CueFor(kind).Caption.Trim()).IsNotEmpty();
        }
    }
}
