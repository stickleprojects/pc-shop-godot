using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>The look as the scene is built (R5 to R9): window size, colour modes, lights, textures and outlines. The pixels are checked by the frame suites.</summary>
[TestSuite]
[RequireGodotRuntime]
public class LookTest
{
    private static readonly Vector2 Start = new(320, 240);

    private static RetroLook LookOf(ISceneRunner runner) => (RetroLook)runner.FindChild("RetroLook");

    private static Outlines OutlinesOf(ISceneRunner runner) => (Outlines)runner.FindChild("Outlines");

    [TestCase]
    public void The_window_cannot_be_made_smaller_than_1280x960()
    {
        var runner = ISceneRunner.Load(MainScene);
        AssertThat(runner.Scene().GetWindow().MinSize).IsEqual(new Vector2I(1280, 960));
        AssertThat(RetroLook.MinimumWindowSize()).IsEqual(new Vector2I(1280, 960));
    }

    [TestCase]
    public void The_renderer_is_Compatibility()
    {
        AssertThat((string)ProjectSettings.GetSetting("rendering/renderer/rendering_method")).IsEqual("gl_compatibility");
    }

    [TestCase]
    public void Both_colour_modes_are_available_by_one_setting()
    {
        var runner = ISceneRunner.Load(MainScene);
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
        var runner = ISceneRunner.Load(MainScene);
        AssertThat(LookOf(runner).Layer).IsGreater(((CanvasLayer)runner.FindChild("PauseMenu")).Layer);
    }

    [TestCase]
    public void One_key_light_casts_shadows_and_one_fill_light_does_not()
    {
        var runner = ISceneRunner.Load(MainScene);
        var lights = runner.Scene().FindChildren("*", "Light3D", true, false).Cast<Light3D>().ToList();
        AssertThat(lights.Count).IsEqual(2);
        AssertThat(lights.Count(l => l.ShadowEnabled)).IsEqual(1);
        AssertThat(((Light3D)runner.FindChild("KeyLight")).ShadowEnabled).IsTrue();
        AssertThat(((Light3D)runner.FindChild("FillLight")).ShadowEnabled).IsFalse();
    }

    [TestCase]
    public void Every_part_of_the_case_cover_and_screws_has_the_outline_pass()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        var meshes = bench.Turntable.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().ToList();
        AssertThat(meshes.Count).IsGreater(5);
        foreach (var mesh in meshes)
        {
            AssertThat(mesh.MaterialOverlay).OverrideFailureMessage($"{mesh.Name} has no outline pass").IsNotNull();
            AssertThat(((ShaderMaterial)mesh.MaterialOverlay).Shader.ResourcePath).IsEqual("res://shaders/outline.gdshader");
        }
    }

    [TestCase]
    public async Task Outlines_are_off_during_a_drag_and_back_after_it()
    {
        var runner = ISceneRunner.Load(MainScene);
        var outlines = OutlinesOf(runner);
        await runner.SimulateFrames(2);
        AssertThat(outlines.Visible).IsTrue();

        runner.SetMousePosition(Start);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseMove(Start + new Vector2(20, 0));
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
        AssertThat(CameraOf(runner).Dragging).IsTrue();
        AssertThat(outlines.Visible).IsFalse();

        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
        AssertThat(outlines.Visible).IsTrue();
    }

    [TestCase]
    public void The_parts_the_look_checks_carry_a_texture()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        foreach (var name in new[] { "front_vents", "slot_covers", "psu_sticker" })
        {
            AssertThat(HasTexture((MeshInstance3D)bench.CaseBody.FindChild(name, true, false))).OverrideFailureMessage($"{name} has no texture").IsTrue();
        }

        var screw = (MeshInstance3D)bench.GetTree().GetNodesInGroup(Bench.ScrewGroup)[0].FindChildren("*", "MeshInstance3D", true, false)[0];
        AssertThat(HasTexture(screw)).OverrideFailureMessage("the screw head has no texture").IsTrue();
    }

    [TestCase]
    public void The_textured_parts_map_their_texture_over_the_face_not_to_one_texel()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        var parts = new List<MeshInstance3D>
        {
            (MeshInstance3D)bench.CaseBody.FindChild("front_vents", true, false),
            (MeshInstance3D)bench.CaseBody.FindChild("slot_covers", true, false),
            (MeshInstance3D)bench.CaseBody.FindChild("psu_sticker", true, false),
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

            AssertThat(high.X - low.X).OverrideFailureMessage($"{part.Name}: the texture's u coordinates are all {low.X}").IsGreater(0.5f);
            AssertThat(high.Y - low.Y).OverrideFailureMessage($"{part.Name}: the texture's v coordinates are all {low.Y}").IsGreater(0.5f);
        }
    }

    [TestCase]
    public void The_palette_lookup_texture_holds_only_colours_of_the_palette()
    {
        // assets/palette/palette_lut.png is made from palette.gpl by tools/make_palette_lut.py: a stale one fails here
        var palette = Frames.FrameHelpers.LoadPalette();
        var lut = Image.LoadFromFile("res://assets/palette/palette_lut.png");
        AssertThat(lut.GetSize()).IsEqual(new Vector2I(1024, 32));
        var seen = new HashSet<int>();
        for (var y = 0; y < lut.GetHeight(); y++)
        {
            for (var x = 0; x < lut.GetWidth(); x++)
            {
                var c = lut.GetPixel(x, y);
                if (seen.Add(Frames.FrameHelpers.Pack(c)))
                {
                    AssertThat(palette.Contains((byte)c.R8, (byte)c.G8, (byte)c.B8)).OverrideFailureMessage($"{c.R8},{c.G8},{c.B8} in the lookup texture is not in palette.gpl").IsTrue();
                }
            }
        }

        AssertThat(seen.Count).IsGreater(100);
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
