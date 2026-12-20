using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC11 (the pixels): the textured parts are not flat colour; close up, each one shows more than one colour.</summary>
[TestSuite]
[RequireGodotRuntime]
public class TexturesTest
{
    // Chosen, not derived: wheel presses towards the case once the part's face looks at the eye, so the part covers
    // enough of the frame to show its texture.
    private const int WheelSteps = 4;

    // Chosen, not derived: the share of a part's rectangle on screen trimmed off each side, so only the part's own
    // face is looked at, not its edges or what is round it.
    private const double PartInset = 0.2;

    // Chosen, not derived: how many times as often a stripe pattern must be crossed going across the stripes as going
    // along them, for the stripes to have a clear direction rather than noise.
    private const double StripeRatio = 2;

    // Chosen, not derived: a heading pixel's red channel is at least this (0 to 255), and this many times its green
    // and its blue, so it is red, not orange, pink or white.
    private const int RedEnough = 120;
    private const int RedDominance = 2;

    // Chosen, not derived: more red pixels than a stray few, so the heading is really seen.
    private const int FewestHeadingPixels = 3;

    // Chosen, not derived: the upper left of the first slot cover that is still a ribbed cover, as shares of the covers'
    // rectangle on screen (position and size): clear of the gaps between the covers. The card's bracket fills the opening
    // to its left, so it starts after that.
    private static readonly Rect2 RibbedCover = new(0.4f, 0.1f, 0.2f, 0.4f);

    // Turns the case so that the face the part is on (the front or the back) looks at the eye, and zooms in.
    private static async Task FacePart(ISceneRunner runner, MeshInstance3D part)
    {
        var bench = BenchOf(runner);
        var caseCentre = MeshBox(bench.CaseBody).GetCenter();
        var outward = MeshBox(part).GetCenter() - caseCentre;
        // a part on the back needs half a turn to face the eye
        var turn = outward.Z > 0 ? 0f : CircleDegrees * TestFrames.Middle;
        await TurnBy(runner, turn);
        for (var step = 0; step < WheelSteps; step++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
            runner.SimulateMouseButtonRelease(MouseButton.WheelUp);
        }

        await runner.AwaitInputProcessed();
    }

    private static MeshInstance3D CasePart(ISceneRunner runner, string name) => Nodes.Find<MeshInstance3D>(BenchOf(runner).CaseBody, name);

    private static async Task<int> ColoursOnPart(MeshInstance3D part, ISceneRunner runner, string name)
    {
        await FacePart(runner, part);
        var frame = await Capture(runner);
        Save(frame, $"texture_{name}.png");
        var area = Inset(ScreenRect(CameraOf(runner), MeshBox(part), TestFrames.Size), PartInset);
        return Colours(frame, area).Count;
    }

    [TestCase("front_vents")]
    [TestCase("slot_covers")]
    [TestCase("psu_sticker")]
    public async Task Textured_case_parts_show_more_than_one_colour(string name)
    {
        using var runner = SceneRunners.Load(MainScene);
        var part = CasePart(runner, name);
        var colours = await ColoursOnPart(part, runner, name);
        AssertThat(colours).OverrideFailureMessage($"{name} shows {colours} colour").IsGreater(1);
    }

    [TestCase]
    public async Task A_screw_head_shows_more_than_one_colour()
    {
        using var runner = SceneRunners.Load(MainScene);
        var screw = Screws(runner)[0];
        var head = Nodes.FindAll<MeshInstance3D>(screw, "*")[0];
        var colours = await ColoursOnPart(head, runner, "screw_head");
        AssertThat(colours).OverrideFailureMessage($"the screw head shows {colours} colour").IsGreater(1);
    }

    // Orientation (the textures once came out turned a quarter): how often the picture crosses its own average
    // lightness walking along each row, and along each column, of the part's area. Stripes that run up and
    // down are crossed often along a row and hardly at all along a column, and the other way round.
    private static (double AlongRows, double AlongColumns) Crossings(Image frame, Rect2I area)
    {
        // the area's width and height divide the counts below
        AssertThat(area.Size.X > 0 && area.Size.Y > 0).OverrideFailureMessage($"the part's area on screen is empty ({area}): it is out of view").IsTrue();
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
        using var runner = SceneRunners.Load(MainScene);
        var part = CasePart(runner, "front_vents");
        await FacePart(runner, part);
        var frame = await Capture(runner);
        var (alongRows, alongColumns) = Crossings(frame, Inset(ScreenRect(CameraOf(runner), MeshBox(part), TestFrames.Size), PartInset));
        AssertThat(alongRows).OverrideFailureMessage($"vent slots cross {alongRows:0.0} times a row and {alongColumns:0.0} a column: they lie on their side").IsGreater(alongColumns * StripeRatio);
    }

    [TestCase]
    public async Task The_slot_cover_ribs_run_across()
    {
        using var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        var part = CasePart(runner, "slot_covers");
        await FacePart(runner, part);
        var frame = await Capture(runner);
        var all = ScreenRect(CameraOf(runner), MeshBox(part), TestFrames.Size);
        var first = new Rect2I(
            all.Position.X + (int)(all.Size.X * RibbedCover.Position.X),
            all.Position.Y + (int)(all.Size.Y * RibbedCover.Position.Y),
            (int)(all.Size.X * RibbedCover.Size.X),
            (int)(all.Size.Y * RibbedCover.Size.Y));
        var (alongRows, alongColumns) = Crossings(frame, first);
        AssertThat(alongColumns).OverrideFailureMessage($"slot cover ribs cross {alongRows:0.0} times a row and {alongColumns:0.0} a column: they stand on end").IsGreater(alongRows * StripeRatio);
    }

    [TestCase]
    public async Task The_rating_sticker_reads_the_right_way_up()
    {
        using var runner = SceneRunners.Load(MainScene);
        var part = CasePart(runner, "psu_sticker");
        await FacePart(runner, part);
        var frame = await Capture(runner);
        var area = ScreenRect(CameraOf(runner), MeshBox(part), TestFrames.Size);
        // the red heading bars are at the top left of the sticker, and the lines of text are below them
        double sumX = 0, sumY = 0;
        var red = 0;
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                var c = frame.GetPixel(x, y);
                if (c.R8 > RedEnough && c.R8 > c.G8 * RedDominance && c.R8 > c.B8 * RedDominance)
                {
                    sumX += x;
                    sumY += y;
                    red++;
                }
            }
        }

        // this also keeps the divisions below off zero
        AssertThat(red).OverrideFailureMessage("no red heading is visible on the sticker").IsGreater(FewestHeadingPixels);
        AssertThat(sumY / red).OverrideFailureMessage("the sticker's heading is not in its top half").IsLess(area.GetCenter().Y);
        AssertThat(sumX / red).OverrideFailureMessage("the sticker's heading is not in its left half").IsLess(area.GetCenter().X);
    }
}
