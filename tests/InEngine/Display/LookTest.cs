using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Config;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Display;

/// <summary>The look as the scene is built (R5 to R9): window size, colour modes, lights, textures and outlines. The pixels are checked by the frame suites.</summary>
[TestSuite]
[RequireGodotRuntime]
public class LookTest
{
    // The lookup texture is built from this many steps per colour channel (tools/make_palette_lut.py): slices of that
    // many pixels square, laid side by side.
    private const int LutSteps = 32;

    // Chosen, not derived: the fewest distinct colours the lookup texture must hold to be a lookup and not a flat fill.
    private const int MinLutColours = 100;

    // The key light and the fill light.
    private const int LightsInScene = 2;

    // The bench and the hand view (0018).
    private const int LitWorlds = 2;

    // The least a part's texture coordinates must spread across the texture, so it is mapped over the face and not to one texel.
    private const float MinUvSpread = 0.5f;

    // Chosen, not derived: how far the pointer moves while the button is held, in pixels.
    private const float HeldMovePixels = 20;

    private static RetroLook LookOf(ISceneRunner runner) => Nodes.Find<RetroLook>(runner, "RetroLook");

    private static Outlines OutlinesOf(ISceneRunner runner) => Nodes.Find<Outlines>(runner, "Outlines");

    [TestCase]
    public void The_window_cannot_be_made_smaller_than_the_frame()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        AssertThat(runner.Scene().GetWindow().MinSize).IsEqual(TestFrames.Size);
        AssertThat(GameWindow.MinimumWindowSize()).IsEqual(TestFrames.Size);
    }

    [TestCase]
    public void The_renderer_is_Compatibility()
    {
        AssertThat((string)ProjectSettings.GetSetting("rendering/renderer/rendering_method")).IsEqual("gl_compatibility");
    }

    [TestCase]
    public void Both_colour_modes_are_available_by_one_setting()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var look = LookOf(runner);
        var original = (string)ProjectSettings.GetSetting(LookSettings.ModeSetting);
        try
        {
            foreach (var mode in new[] { ColourMode.Palette, ColourMode.Posterise })
            {
                ProjectSettings.SetSetting(LookSettings.ModeSetting, LookSettings.ModeName(mode));
                look.Apply();
                AssertThat(look.Current!.Mode).IsEqual(mode);
            }
        }
        finally
        {
            ProjectSettings.SetSetting(LookSettings.ModeSetting, original);
        }
    }

    [TestCase]
    public void The_settings_name_a_valid_mode_and_level_count()
    {
        var parsed = LookSettings.Parse(
            (string)ProjectSettings.GetSetting(LookSettings.ModeSetting),
            (long)ProjectSettings.GetSetting(LookSettings.LevelsSetting));
        AssertThat(parsed.IsValid).OverrideFailureMessage(parsed.Error ?? "settings are valid").IsTrue();
    }

    [TestCase]
    public void The_post_process_layer_is_above_the_pause_menu()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        AssertThat(LookOf(runner).Layer).IsGreater(Nodes.Find<CanvasLayer>(runner, "PauseMenu").Layer);
    }

    [TestCase]
    public void One_key_light_casts_shadows_and_one_fill_light_does_not()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        // the bench, and the hand view's own small world with its copies of the bench's lights: each is lit by the same pair
        var worlds = Nodes.FindAll<Light3D>(runner.Scene(), "*").GroupBy(light => light.GetWorld3D()).ToList();
        AssertThat(worlds.Count).IsEqual(LitWorlds);
        foreach (var lights in worlds)
        {
            AssertThat(lights.Count()).IsEqual(LightsInScene);
            AssertThat(lights.Count(l => l.ShadowEnabled)).IsEqual(1);
        }

        AssertThat(Nodes.Find<Light3D>(runner, "KeyLight").ShadowEnabled).IsTrue();
        AssertThat(Nodes.Find<Light3D>(runner, "FillLight").ShadowEnabled).IsFalse();
    }

    [TestCase]
    public void The_camera_carries_the_full_screen_outline_pass()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var quad = OutlinesOf(runner).Quad;
        AssertThat(quad).IsNotNull();
        AssertThat(quad!.GetParent()).IsEqual(CameraOf(runner));
        AssertThat(((ShaderMaterial)quad.MaterialOverride).Shader.ResourcePath).IsEqual("res://shaders/outline.gdshader");
    }

    [TestCase]
    public async Task Outlines_are_off_during_a_drag_and_back_after_it()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var outlines = OutlinesOf(runner);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(outlines.Visible).IsTrue();

        runner.SetMousePosition(BenchPoints.EmptyBench);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseMove(BenchPoints.EmptyBench + new Vector2(HeldMovePixels, 0));
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(CameraOf(runner).Dragging).IsTrue();
        AssertThat(outlines.Visible).IsFalse();

        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(outlines.Visible).IsTrue();
    }

    [TestCase]
    public void The_parts_the_look_checks_carry_a_texture()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        foreach (var name in new[] { "front_vents", "slot_covers", "psu_sticker" })
        {
            AssertThat(HasTexture(Nodes.Find<MeshInstance3D>(bench.CaseBody, name))).OverrideFailureMessage($"{name} has no texture").IsTrue();
        }

        var screw = Nodes.FindAll<MeshInstance3D>(Nodes.InGroup<Node3D>(bench, Bench.ScrewGroup)[0], "*")[0];
        AssertThat(HasTexture(screw)).OverrideFailureMessage("the screw head has no texture").IsTrue();
    }

    [TestCase]
    public void The_textured_parts_map_their_texture_over_the_face_not_to_one_texel()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var parts = new List<MeshInstance3D>
        {
            Nodes.Find<MeshInstance3D>(bench.CaseBody, "front_vents"),
            Nodes.Find<MeshInstance3D>(bench.CaseBody, "slot_covers"),
            Nodes.Find<MeshInstance3D>(bench.CaseBody, "psu_sticker"),
        };
        foreach (var part in parts)
        {
            var uv = part.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var low = new Vector2(float.MaxValue, float.MaxValue);
            var high = new Vector2(float.MinValue, float.MinValue);
            foreach (var point in uv)
            {
                low = new Vector2(Mathf.Min(low.X, point.X), Mathf.Min(low.Y, point.Y));
                high = new Vector2(Mathf.Max(high.X, point.X), Mathf.Max(high.Y, point.Y));
            }

            AssertThat(high.X - low.X).OverrideFailureMessage($"{part.Name}: the texture's u coordinates are all {low.X}").IsGreater(MinUvSpread);
            AssertThat(high.Y - low.Y).OverrideFailureMessage($"{part.Name}: the texture's v coordinates are all {low.Y}").IsGreater(MinUvSpread);
        }
    }

    [TestCase]
    public void The_palette_lookup_texture_holds_only_colours_of_the_palette()
    {
        // assets/palette/palette_lut.png is made from palette.gpl by tools/make_palette_lut.py: a stale one fails here
        var palette = FrameHelpers.LoadPalette();
        var lut = Image.LoadFromFile("res://assets/palette/palette_lut.png");
        AssertThat(lut.GetSize()).IsEqual(new Vector2I(LutSteps * LutSteps, LutSteps));
        var seen = new HashSet<int>();
        for (var y = 0; y < lut.GetHeight(); y++)
        {
            for (var x = 0; x < lut.GetWidth(); x++)
            {
                var c = lut.GetPixel(x, y);
                if (seen.Add(FrameHelpers.Pack(c)))
                {
                    AssertThat(palette.Contains((byte)c.R8, (byte)c.G8, (byte)c.B8)).OverrideFailureMessage($"{c.R8},{c.G8},{c.B8} in the lookup texture is not in palette.gpl").IsTrue();
                }
            }
        }

        AssertThat(seen.Count).IsGreater(MinLutColours);
    }

    private static bool HasTexture(MeshInstance3D mesh)
    {
        for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
        {
            if (mesh.GetActiveMaterial(surface) is BaseMaterial3D { AlbedoTexture: not null })
            {
                return true;
            }
        }

        return false;
    }
}
