using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC11 (the pixels): the textured parts are not flat colour; close up, each one shows more than one colour.</summary>
[TestSuite]
[RequireGodotRuntime]
public class TexturesTest
{
    private static readonly Vector2 Start = new(320, 240);
    private static readonly Vector2I FrameSize = new(640, 480);
    private const double DegreesPerPixel = 0.4;
    private const float HalfTurn = 180f;
    private const int WheelSteps = 4;

    // Turns the case so that the face the part is on (the front or the back) looks at the eye, and zooms right in.
    private static async Task FacePart(ISceneRunner runner, MeshInstance3D part)
    {
        var bench = BenchOf(runner);
        var caseCentre = MeshBox(bench.CaseBody).GetCenter();
        var outward = MeshBox(part).GetCenter() - caseCentre;
        var turn = outward.Z > 0 ? 0f : HalfTurn;
        var pixels = (float)(turn / DegreesPerPixel);
        runner.SetMousePosition(Start);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseMove(Start + new Vector2(pixels, 0));
        await runner.AwaitInputProcessed();
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        for (var step = 0; step < WheelSteps; step++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
            runner.SimulateMouseButtonRelease(MouseButton.WheelUp);
        }

        await runner.AwaitInputProcessed();
    }

    private static async Task<int> ColoursOnPart(MeshInstance3D part, ISceneRunner runner, string name)
    {
        await FacePart(runner, part);
        var frame = await Capture(runner);
        Save(frame, $"texture_{name}.png");
        var area = Inset(ScreenRect(CameraOf(runner), MeshBox(part), FrameSize), 0.2);
        return Colours(frame, area).Count;
    }

    [TestCase("front_vents")]
    [TestCase("slot_covers")]
    [TestCase("psu_sticker")]
    public async Task Textured_case_parts_show_more_than_one_colour(string name)
    {
        var runner = ISceneRunner.Load(MainScene);
        var part = (MeshInstance3D)BenchOf(runner).CaseBody.FindChild(name, true, false);
        var colours = await ColoursOnPart(part, runner, name);
        AssertThat(colours).OverrideFailureMessage($"{name} shows {colours} colour").IsGreater(1);
    }

    [TestCase]
    public async Task A_screw_head_shows_more_than_one_colour()
    {
        var runner = ISceneRunner.Load(MainScene);
        var screw = (Node3D)BenchOf(runner).GetTree().GetNodesInGroup(Bench.ScrewGroup)[0];
        var head = (MeshInstance3D)screw.FindChildren("*", "MeshInstance3D", true, false)[0];
        var colours = await ColoursOnPart(head, runner, "screw_head");
        AssertThat(colours).OverrideFailureMessage($"the screw head shows {colours} colour").IsGreater(1);
    }

    // Orientation (the textures once came out turned a quarter): how often the picture crosses its own average
    // lightness walking along each row, and along each column, of the part's area. Stripes that run up and
    // down are crossed often along a row and hardly at all along a column, and the other way round.
    private static (double AlongRows, double AlongColumns) Crossings(Image frame, Rect2I area)
    {
        var mean = 0.0;
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                mean += Luminance(frame.GetPixel(x, y));
            }
        }

        mean /= area.Size.X * area.Size.Y;
        int Count(bool rows)
        {
            var total = 0;
            var lines = rows ? area.Size.Y : area.Size.X;
            var length = rows ? area.Size.X : area.Size.Y;
            for (var line = 0; line < lines; line++)
            {
                var before = false;
                for (var step = 0; step < length; step++)
                {
                    var pixel = rows ? frame.GetPixel(area.Position.X + step, area.Position.Y + line) : frame.GetPixel(area.Position.X + line, area.Position.Y + step);
                    var above = Luminance(pixel) > mean;
                    if (step > 0 && above != before)
                    {
                        total++;
                    }

                    before = above;
                }
            }

            return total;
        }

        return ((double)Count(true) / area.Size.Y, (double)Count(false) / area.Size.X);
    }

    [TestCase]
    public async Task The_vent_slots_run_up_and_down()
    {
        var runner = ISceneRunner.Load(MainScene);
        var part = (MeshInstance3D)BenchOf(runner).CaseBody.FindChild("front_vents", true, false);
        await FacePart(runner, part);
        var frame = await Capture(runner);
        var (alongRows, alongColumns) = Crossings(frame, Inset(ScreenRect(CameraOf(runner), MeshBox(part), FrameSize), 0.2));
        AssertThat(alongRows).OverrideFailureMessage($"vent slots cross {alongRows:0.0} times a row and {alongColumns:0.0} a column: they lie on their side").IsGreater(alongColumns * 2);
    }

    [TestCase]
    public async Task The_slot_cover_ribs_run_across()
    {
        var runner = ISceneRunner.Load(MainScene);
        var part = (MeshInstance3D)BenchOf(runner).CaseBody.FindChild("slot_covers", true, false);
        await FacePart(runner, part);
        var frame = await Capture(runner);
        // the upper left of the first cover: clear of the gaps between the covers and of the white tab
        var all = ScreenRect(CameraOf(runner), MeshBox(part), FrameSize);
        var first = new Rect2I(all.Position.X + (all.Size.X / 20), all.Position.Y + (all.Size.Y / 10), all.Size.X / 5, all.Size.Y * 4 / 10);
        var (alongRows, alongColumns) = Crossings(frame, first);
        AssertThat(alongColumns).OverrideFailureMessage($"slot cover ribs cross {alongRows:0.0} times a row and {alongColumns:0.0} a column: they stand on end").IsGreater(alongRows * 2);
    }

    [TestCase]
    public async Task The_rating_sticker_reads_the_right_way_up()
    {
        var runner = ISceneRunner.Load(MainScene);
        var part = (MeshInstance3D)BenchOf(runner).CaseBody.FindChild("psu_sticker", true, false);
        await FacePart(runner, part);
        var frame = await Capture(runner);
        var area = ScreenRect(CameraOf(runner), MeshBox(part), FrameSize);
        // the red heading bars are at the top left of the sticker, and the lines of text are below them
        double sumX = 0, sumY = 0;
        var red = 0;
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                var c = frame.GetPixel(x, y);
                if (c.R8 > 120 && c.R8 > c.G8 * 2 && c.R8 > c.B8 * 2)
                {
                    sumX += x;
                    sumY += y;
                    red++;
                }
            }
        }

        AssertThat(red).OverrideFailureMessage("no red heading is visible on the sticker").IsGreater(3);
        AssertThat(sumY / red).OverrideFailureMessage("the sticker's heading is not in its top half").IsLess(area.GetCenter().Y);
        AssertThat(sumX / red).OverrideFailureMessage("the sticker's heading is not in its left half").IsLess(area.GetCenter().X);
    }
}
