using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC8 (the pixels of the lettering) and R7 (where it can be seen): at the whole-bench view, the dead card lying in the parts box is drawn: its area shows more than one colour, and the board's green among them. The frame goes to reports/frames/. A frame suite: it draws, so it runs only under make frames.</summary>
[TestSuite]
[RequireGodotRuntime]
public class PartsBoxFramesTest
{
    // Chosen, not derived: the fewest board-coloured pixels in the card's area that show the board is drawn, not a stray pixel or two.
    private const int BoardPixels = 20;

    // The halfway point between the darkest and the lightest pixel of the lettering.
    private const double Half = 0.5;

    [TestCase]
    public async Task A_card_lying_in_the_box_is_drawn_with_the_boards_green()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bench = BenchOf(runner);
        bench.Shop.Box.Put(Card.DeadVga);
        await Wait.Until(runner, () => PickerOf(runner).Primed, TestTimings.Slack, "the picker to prime the card in the box");
        await ShowWholeBench(runner);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var frame = await Capture(runner);
        Save(frame, "parts_box_dead_card.png");

        var area = ScreenRect(CameraOf(runner), MeshBox(bench.BoxView.Cards[0]), TestFrames.Size);
        AssertThat(area.Size.X > 0 && area.Size.Y > 0).OverrideFailureMessage("the card in the box is not in frame").IsTrue();
        AssertThat(Colours(frame, area).Count).IsGreater(1);
        var green = 0;
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                var c = frame.GetPixel(x, y);
                green += c.G > c.R && c.G > c.B ? 1 : 0;
            }
        }

        AssertThat(green).OverrideFailureMessage("the card's board is not drawn in its green").IsGreater(BoardPixels);
    }

    // The frame position of a point on the plate's front, in texels (the plate's top left corner is 0, 0): the camera's own projection of the real mesh.
    private static Vector2 OnPlate(Camera3D camera, Aabb plate, double column, double row)
    {
        var front = camera.GlobalPosition.Z > plate.GetCenter().Z ? plate.End.Z : plate.Position.Z;
        return camera.UnprojectPosition(new Vector3(
            plate.Position.X + ((float)column / PartsLettering.Columns * plate.Size.X),
            plate.Position.Y + ((1f - ((float)row / PartsLettering.Rows)) * plate.Size.Y),
            front));
    }

    [TestCase]
    public async Task The_lettering_reads_PARTS_in_the_640x480_frame_at_the_start_view_with_tall_letters_and_enough_contrast()
    {
        using var runner = SceneRunners.Load(GameScene);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(BenchOf(runner).Shop.Job.State).IsEqual(JobState.Offered);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        var frame = await Capture(runner);
        Save(frame, "parts_box_lettering.png");
        AssertThat(frame.GetSize()).IsEqual(TestFrames.Size);

        var camera = CameraOf(runner);
        var plate = OwnBox(Nodes.Find<MeshInstance3D>(BenchOf(runner).PartsBox, PartsLettering.MeshName));
        var letters = PartsLettering.Block;
        var topLeft = OnPlate(camera, plate, letters.Position.X, letters.Position.Y);
        var bottomRight = OnPlate(camera, plate, letters.End.X, letters.End.Y);
        var block = new Rect2I((int)Mathf.Round(topLeft.X), (int)Mathf.Round(topLeft.Y), (int)Mathf.Round(bottomRight.X - topLeft.X), (int)Mathf.Round(bottomRight.Y - topLeft.Y));
        AssertThat(new Rect2I(Vector2I.Zero, frame.GetSize()).Encloses(block)).OverrideFailureMessage($"the lettering ({block}) is not wholly in the picture").IsTrue();

        // contrast and height, from the pixels of the lettering in the frame
        var text = MeasureText(frame, block);
        AssertThat(text.Contrast).OverrideFailureMessage($"the lettering's contrast is {text.Contrast:F2}:1, under {MinimumTextContrast}:1").IsGreaterEqual(MinimumTextContrast);
        AssertThat(text.TallestGlyph).OverrideFailureMessage($"the tallest letter is {text.TallestGlyph} px high in {block}, under {Tolerances.MinGlyphHeight}").IsGreaterEqual(Tolerances.MinGlyphHeight);

        // each letter's points: dark where the letter has ink, light where it has none
        var lum = Enumerable.Range(block.Position.Y, block.Size.Y).SelectMany(y => Enumerable.Range(block.Position.X, block.Size.X).Select(x => Luminance(frame.GetPixel(x, y)))).ToList();
        var middle = (lum.Min() + lum.Max()) * Half;
        var wrong = new List<string>();
        foreach (var (letter, texel, ink) in PartsLettering.Points())
        {
            var at = OnPlate(camera, plate, texel.X, texel.Y);
            var dark = Luminance(frame.GetPixel((int)at.X, (int)at.Y)) < middle;
            if (dark != ink)
            {
                wrong.Add($"{letter} at texel {texel}");
            }
        }

        AssertThat(wrong.Count).OverrideFailureMessage($"points that read back wrong: {string.Join("; ", wrong)}").IsEqual(0);
    }
}
