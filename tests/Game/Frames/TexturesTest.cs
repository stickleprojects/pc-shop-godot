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
}
