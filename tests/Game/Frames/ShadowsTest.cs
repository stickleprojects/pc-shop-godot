using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC10 (the pixels): the case throws a shadow on the bench, and parts throw shadows on the case.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ShadowsTest
{
    // A shadow must make a spot this much darker than the same spot without shadows, relative to
    // how much the shadows change the lit surface beside it (with the key light's shadows on, the
    // Compatibility renderer lights a surface differently from with them off: all of the lit
    // surfaces change by about the same factor, so the check compares the change at the spot with
    // the change at a lit spot).
    private const double DarkerBy = 0.85;
    private const int BrightEnough = 100;
    private const int ShadedPixelsOnTheCase = 30;
    private const int BenchStrip = 40;
    private const int ShadedBenchPixels = 50;
    private static readonly Vector2I FrameSize = new(640, 480);

    private static async Task<(Image On, Image Off)> FramesWithAndWithoutShadows(ISceneRunner runner)
    {
        var key = (Light3D)runner.FindChild("KeyLight");
        key.ShadowEnabled = true;
        var on = await Capture(runner);
        key.ShadowEnabled = false;
        var off = await Capture(runner);
        key.ShadowEnabled = true;
        Save(on, "shadows_on.png");
        Save(off, "shadows_off.png");
        return (on, off);
    }

    private static double Ratio(Image on, Image off, Vector2I pixel) =>
        Luminance(on.GetPixelv(pixel)) / Math.Max(1.0, Luminance(off.GetPixelv(pixel)));

    private static Vector2I Pixel(Vector2 position) => new((int)position.X, (int)position.Y);

    [TestCase]
    public async Task The_case_throws_a_shadow_on_the_bench()
    {
        var runner = ISceneRunner.Load(MainScene);
        var (on, off) = await FramesWithAndWithoutShadows(runner);
        var camera = CameraOf(runner);
        var box = ScreenRect(camera, MeshBox(BenchOf(runner).CaseBody), FrameSize);

        // the bench beside the case, on the side the key light throws the shadow to, below the case's top
        var side = new Rect2I(Mathf.Max(0, box.Position.X - BenchStrip), box.Position.Y + (box.Size.Y / 2), Mathf.Min(BenchStrip, box.Position.X), box.Size.Y / 2);
        AssertThat(side.Size.X).OverrideFailureMessage($"no bench is in view beside the case ({box})").IsGreater(0);
        var darker = CountDarker(on, off, side, 0);
        AssertThat(darker).OverrideFailureMessage($"only {darker} pixels of the bench beside the case are in its shadow").IsGreater(ShadedBenchPixels);
    }

    // How many pixels in the area (bright enough without shadows to judge) are darker, by the shadows, than the area's typical pixel.
    private static int CountDarker(Image on, Image off, Rect2I area, int brightEnough)
    {
        var ratios = new List<double>();
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                if (Luminance(off.GetPixel(x, y)) > brightEnough)
                {
                    ratios.Add(Ratio(on, off, new Vector2I(x, y)));
                }
            }
        }

        ratios.Sort();
        var lit = ratios[ratios.Count / 2];
        return ratios.Count(r => r < lit * DarkerBy);
    }

    [TestCase]
    public async Task Parts_throw_shadows_on_the_case()
    {
        var runner = ISceneRunner.Load(MainScene);
        var (on, off) = await FramesWithAndWithoutShadows(runner);
        var camera = CameraOf(runner);
        var box = MeshBox(BenchOf(runner).CaseBody);

        // the case's front face: only the case's own parts can shade it
        var front = new Aabb(new Vector3(box.Position.X, box.Position.Y, box.End.Z), new Vector3(box.Size.X, box.Size.Y, 0f));
        var area = Inset(ScreenRect(camera, front, FrameSize), 0.02);

        var darker = CountDarker(on, off, area, BrightEnough);
        AssertThat(darker).OverrideFailureMessage($"only {darker} bright pixels of the case's front are in shadow").IsGreater(ShadedPixelsOnTheCase);
    }
}
