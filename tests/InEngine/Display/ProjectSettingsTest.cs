using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Display;

/// <summary>The retro look: the game draws at 640x480 and scales up by any factor, crisp.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ProjectSettingsTest
{
    // The retro look's frame: what the project must be set to, so it is written here and not read from the settings.
    private const int RetroWidth = 640;
    private const int RetroHeight = 480;

    [TestCase]
    public void Internal_resolution_is_640x480()
    {
        AssertThat((int)ProjectSettings.GetSetting("display/window/size/viewport_width")).IsEqual(RetroWidth);
        AssertThat((int)ProjectSettings.GetSetting("display/window/size/viewport_height")).IsEqual(RetroHeight);
    }

    [TestCase]
    public void Scales_up_crisp_by_any_factor_keeping_the_shape()
    {
        AssertThat((string)ProjectSettings.GetSetting("display/window/stretch/mode")).IsEqual("viewport");
        AssertThat((string)ProjectSettings.GetSetting("display/window/stretch/scale_mode")).IsEqual("fractional");
        AssertThat((string)ProjectSettings.GetSetting("display/window/stretch/aspect")).IsEqual("keep");
        AssertThat((bool)ProjectSettings.GetSetting("display/window/dpi/allow_hidpi")).IsTrue();
        // 0 is nearest-neighbour filtering: no blur when scaled up
        AssertThat((int)ProjectSettings.GetSetting("rendering/textures/canvas_textures/default_texture_filter")).IsEqual(0);
    }

    [TestCase]
    public void Main_scene_loads()
    {
        var scene = GD.Load<PackedScene>((string)ProjectSettings.GetSetting("application/run/main_scene"));
        AssertThat(scene).IsNotNull();
        var main = scene.Instantiate();
        AssertThat(main).IsNotNull();
        main.Free();
    }
}
