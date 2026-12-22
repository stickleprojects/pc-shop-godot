using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Domain.Cables;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;

namespace PcShop.Tests.Cables;

/// <summary>Change 0038, playtest plan E1 (Kieron, 22 Dec 2026: "we should have tooltips on the connectors"), by the real mouse: hovering a connector names it beside the pointer, with the Cable tool.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ConnectorTooltipTest
{
    // The drive power lead's plug at its far end (the floppy drive's), after the source and the hard disk's.
    private const int Last = 2;

    private static Cable CableById(ISceneRunner runner, string id) => BenchOf(runner).Shop.Machine.Chassis.Cables.Single(cable => cable.Id == id);

    private static async Task Hover(ISceneRunner runner, Vector2 at)
    {
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    private static string Shown(ISceneRunner runner) => HudOf(runner).LabelVisible ? HudOf(runner).LabelText.Text : string.Empty;

    // The label shown when the pointer rests where the connector is drawn.
    private static async Task<string> LabelOn(ISceneRunner runner, Connector connector)
    {
        var at = await ShowFrom(runner, () => PointAtConnector(runner, connector)) ?? throw new System.InvalidOperationException($"no view shows {connector.Id}");
        await Hover(runner, at);
        return Shown(runner);
    }

    [TestCase]
    public async Task E1_hovering_each_empty_connector_names_its_part_and_what_plugs_in_there()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        await ChooseCable(runner);
        foreach (var (id, plug, label) in new[]
        {
            ("p8", 1, "Board: P8"),
            ("p9", 1, "Board: P9"),
            ("drive-power", 1, "Hard disk: power"),
            ("drive-power", Last, "Floppy drive: power"),
            ("disk-ribbon", 1, "Hard disk: ribbon"),
            ("disk-ribbon", 0, "Controller card: hard disk ribbon"),
            ("floppy-ribbon", 1, "Floppy drive: ribbon"),
            ("floppy-ribbon", 0, "Controller card: floppy ribbon"),
            ("p8", 0, "Power supply: P8"),
        })
        {
            var cable = CableById(runner, id);
            if (cable.IsPluggedAtEveryEnd)
            {
                await ClickCable(runner, cable);
            }

            AssertThat(await LabelOn(runner, cable.Plugs[plug].Home!)).IsEqual(label);
        }
    }

    [TestCase]
    public async Task E1_hovering_the_supply_s_spare_outlet_reads_spare_drive_power()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        await ChooseCable(runner);
        var view = ViewOf(runner);
        var spare = BenchOf(runner).Shop.Machine.Chassis.PowerSupply!.Connectors.Single(connector => !connector.IsNeeded);
        var camera = () => CameraOf(runner);

        var at = await ShowFrom(runner, () =>
        {
            if (PointAtConnector(runner, spare) is not { } point)
            {
                return null;
            }

            var origin = camera().ProjectRayOrigin(point);
            var seen = PickerOf(runner).PickAt(point, out _, out var met);
            var surface = seen is null ? (float?)null : origin.DistanceTo(met);
            // a lead lying over the outlet is named instead: look from where none does
            return seen is not null && view.CableOf(seen) is not null || view.ConnectorLabel(origin, camera().ProjectRayNormal(point), surface, spare: true) is null ? null : point;
        }) ?? throw new System.InvalidOperationException("no view shows the spare outlet");
        await Hover(runner, at);

        AssertThat(Shown(runner)).IsEqual("Spare drive power");
    }

    [TestCase]
    public async Task E1_with_the_hand_an_empty_connector_is_not_named_as_no_cable_is()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        await ChooseCable(runner);
        var p8 = CableById(runner, "p8");
        await ClickCable(runner, p8);
        AssertThat(await LabelOn(runner, p8.Plugs[1].Home!)).IsEqual("Board: P8");

        await ChooseHand(runner);

        AssertThat(await LabelOn(runner, p8.Plugs[1].Home!)).IsNotEqual("Board: P8");
    }
}
