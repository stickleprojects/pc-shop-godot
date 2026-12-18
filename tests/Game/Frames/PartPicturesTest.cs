using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.CardHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// The pictures for the stereotype check (0026, AC27), made by <c>tools/part_pictures.sh PART_ID</c>: the part in place in the first job's machine, cover off,
/// the hover label and panels hidden, 640x480, from four views a player can reach, the part marked with the game's own highlight. It checks nothing: with
/// no <c>PART_PICTURES_ID</c> in the environment it ends at once, so <c>make frames</c> is not slowed by it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PartPicturesTest
{
    private const string PartVariable = "PART_PICTURES_ID";
    private const string OutVariable = "PART_PICTURES_OUT";

    // Chosen, not derived: the four views, each a turn of the case and a tilt of the eye (degrees) and a number of zoom steps in, all inside the player's limits
    // (the camera clamps the tilt and the zoom).
    private static readonly (double Turn, double Tilt, int ZoomSteps)[] Views =
    [
        (0, 0, 0),
        (40, 0, 0),
        (-40, 0, 0),
        (0, 25, 5),
    ];

    // Chosen, not derived: the views for a part that stands low on the board and hides behind the front panel and the drives from the level views
    // (the CPU, the memory): all four from above, each a turn and a tilt that are inside the player's limits. Chosen with PART_PICTURES_VIEWS=above.
    private static readonly (double Turn, double Tilt, int ZoomSteps)[] ViewsFromAbove =
    [
        (0, 25, 5),
        (30, 25, 4),
        (-30, 25, 4),
        (0, 40, 3),
    ];

    // Chosen, not derived: the views for the floppy drive, whose front is its face: three from the front (straight on, and turned to either side) and one from above
    // and the front. Chosen with PART_PICTURES_VIEWS=front.
    private static readonly (double Turn, double Tilt, int ZoomSteps)[] ViewsFromTheFront =
    [
        (0, 0, 3),
        (25, 0, 3),
        (-25, 0, 3),
        (0, 25, 4),
    ];

    // Chosen, not derived: the views for a card that stands on edge to the front of the case and shows its face only to the side (the drive controller card, as
    // the graphics card): turned well round to the side its parts face (a negative turn), from above and a little zoomed in. Chosen with PART_PICTURES_VIEWS=side.
    private static readonly (double Turn, double Tilt, int ZoomSteps)[] ViewsFromTheSide =
    [
        (-60, 40, 4),
        (-50, 35, 4),
        (-70, 45, 4),
        (-45, 30, 3),
    ];

    private const string SideViews = "side";
    private const string FrontViews = "front";
    private const string ViewsVariable = "PART_PICTURES_VIEWS";
    private const string AboveViews = "above";

    // Chosen, not derived: the number each view's file carries, in a shuffled order, so a name says nothing about the view or the part.
    private static readonly int[] FileNumbers = [3, 1, 4, 2];

    [TestCase]
    public async Task Pictures_of_the_part_in_place()
    {
        var id = System.Environment.GetEnvironmentVariable(PartVariable);
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        var outDir = System.Environment.GetEnvironmentVariable(OutVariable) ?? throw new InvalidOperationException($"{OutVariable} is not set");
        Directory.CreateDirectory(outDir);
        using var data = ShopDataPath.Use("res://data/first_job.json");
        using var runner = SceneRunners.Load(MainScene);
        BenchHelpers.HudOf(runner).Visible = false;
        HideMonitor(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await TakeCoverOff(runner);
        var part = Nodes.Find<Node3D>(runner, id);
        var camera = Nodes.Find<CameraRig>(runner, "Camera");
        var outlines = Nodes.Find<Outlines>(runner, "Outlines");
        outlines.SetHighlight(part);
        var mapping = new StringBuilder($"part {id}\n");
        var mode = System.Environment.GetEnvironmentVariable(ViewsVariable);
        var views = mode == AboveViews ? ViewsFromAbove : mode == FrontViews ? ViewsFromTheFront : mode == SideViews ? ViewsFromTheSide : Views;
        for (var i = 0; i < views.Length; i++)
        {
            var (turn, tilt, zoom) = views[i];
            var view = camera.View ?? throw new InvalidOperationException("the camera has no view");
            var elevation = view.Elevation;
            view.Turn(turn);
            view.Tilt(tilt);
            for (var z = 0; z < zoom; z++)
            {
                view.ZoomStep(true);
            }

            Apply(camera);
            await runner.SimulateFrames(TestFrames.CaptureFrames);
            outlines.SetHighlight(part);
            await runner.SimulateFrames(TestFrames.CaptureFrames);
            var frame = await Capture(runner);
            var name = $"view_{FileNumbers[i]}.png";
            frame.SavePng(Path.Combine(outDir, name));
            mapping.Append(CultureInfoLine(name, turn, tilt, zoom));
            // back to the start view for the next one
            for (var z = 0; z < zoom; z++)
            {
                view.ZoomStep(false);
            }

            view.Tilt(elevation - view.Elevation);
            view.Turn(-turn);
            Apply(camera);
        }

        File.WriteAllText(Path.Combine(outDir, "mapping.txt"), mapping.ToString());
    }

    // The rig puts the eye in place after its own input; this does the same after the view was moved here (its Apply is private, a view is not changed by hand in the game).
    private static void Apply(CameraRig camera) =>
        typeof(CameraRig).GetMethod("Apply", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(camera, null);

    private static string CultureInfoLine(string name, double turn, double tilt, int zoom) =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{name}: case turned {turn} degrees, eye tilted up {tilt} degrees, {zoom} zoom steps in\n");
}
