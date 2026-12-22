using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// Change 0038: the Cable tool's steps in pictures (<c>reports/frames/cabletool_NN_*.png</c>), each with what the eye should see written in a text file beside it (<c>.txt</c>) and the measurable part of it asserted:
/// a picture is judged against its stated expectation, never just looked at. The clicks are the real mouse's; the rules are the core suites' and the scenario test's.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CableToolPicturesFramesTest
{
    // Chosen, not derived: the fewest pixels that must differ between two pictures for a cable or a mark to have appeared or gone (a lead is a few pixels wide and tens long).
    private const int LeastChange = 40;

    // Chosen, not derived: the view the pictures are taken from (from above and close, where the cables and the marks show), and how many cables are left in at the end (the board's two leads).
    private const double LookTilt = 50;
    private const int LookZoom = 2;
    private const int BoardLeadsLeft = 2;

    private sealed class Shots
    {
        public int Taken { get; set; }

        public Image? Last { get; set; }
    }

    private static async Task<Image> Shot(ISceneRunner runner, Shots shots, string name, string expectation)
    {
        await Settled(runner);
        shots.Taken++;
        var image = await Capture(runner);
        var file = $"cabletool_{shots.Taken:D2}_{name}";
        Save(image, file + ".png");
        File.WriteAllText(Path.Combine(ReportsDir, file + ".txt"), expectation + "\n");
        return image;
    }

    [TestCase]
    public async Task The_cable_tool_steps_are_pictured_each_with_its_stated_expectation()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        HideJobPanels(runner);
        await LookFrom(runner, 0, LookTilt, LookZoom);
        await ChooseCable(runner);
        var shots = new Shots();
        var chassis = BenchOf(runner).Shop.Machine.Chassis;

        var start = await Shot(runner, shots, "all_in", "Five cables plugged in at every end, none through a part or the case: the yellow drive lead, the off-white ribbons, and P8 (red) and P9 (black) as short leads at the supply's front edge. No yellow marks.");
        var p8 = chassis.Cables.Single(cable => cable.Id == "p8");
        await ClickCable(runner, p8);
        var removed = await Shot(runner, shots, "p8_removed", "P8 is gone whole, the supply end too; the P8 block on the board shows an orange-yellow mark; every other cable is as before. (The label on screen is the hover label of whatever the pointer is now over.)");
        AssertThat(Differing(start, removed)).OverrideFailureMessage("removing P8 changed the picture by too little").IsGreater(LeastChange);

        await ClickConnector(runner, p8.Plugs[1].Home!);
        var back = await Shot(runner, shots, "p8_back", "P8 is back, plugged in at both ends and routed round the parts, the mark gone: the picture is the first one again.");
        AssertThat(Differing(start, back)).OverrideFailureMessage("P8 back does not look as it did").IsLess(Differing(start, removed));

        await ClickCable(runner, chassis.Cables.Single(cable => cable.Id == "drive-power"));
        var noLead = await Shot(runner, shots, "drive_lead_removed", "The yellow drive lead is gone whole; the hard disk's and the floppy's power connectors each show a yellow mark; the two ribbons and the board leads are still in.");
        AssertThat(Differing(start, noLead)).OverrideFailureMessage("removing the drive lead changed the picture by too little").IsGreater(LeastChange);

        foreach (var id in new[] { "disk-ribbon", "floppy-ribbon" })
        {
            await ClickCable(runner, chassis.Cables.Single(cable => cable.Id == id));
        }

        await Shot(runner, shots, "all_drive_cables_removed", "Only the red P8 and the black P9 are left; the drives and the controller card show marks where their cables belong; nothing hangs in the air.");
        AssertThat(chassis.Cables.Count(cable => cable.IsPluggedAtEveryEnd)).IsEqual(BoardLeadsLeft);
    }
}
