using System.Threading.Tasks;
using GdUnit4;
using PcShop.Core.Bios;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Jobs;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Workbench;

/// <summary>0021 R4, R13 (AC6): each start-state helper leaves the core and the views in the state a played-through test would have reached.</summary>
[TestSuite]
[RequireGodotRuntime]
public class StartAtTest
{
    [TestCase]
    public async Task CoverOff_leaves_the_cover_set_aside_and_every_screw_in_the_tray()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await StartAt.CoverOff(runner);
        var bench = BenchOf(runner);
        AssertThat(bench.CoverControl.State.IsAside).IsTrue();
        AssertThat(bench.CoverControl.Trip.Running).IsFalse();
        AssertThat(HudOf(runner).Tray.Tray.Count).IsEqual(Screws(runner).Count);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsFalse();
    }

    [TestCase]
    public async Task CardSwapped_fits_the_bought_working_card_paid_for_and_screwed_with_the_cover_still_off()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await StartAt.CardSwapped(runner);
        var bench = BenchOf(runner);
        var data = bench.Shop.Data;
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Fitted);
        AssertThat((bench.Shop.Machine.SlotCard() as Card)?.IsWorking).IsEqual(true);
        AssertThat(bench.Shop.RestPlace.Card).IsNull();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(HudOf(runner).Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price));
        AssertThat(bench.BracketScrew.State.IsOut).IsFalse();
        AssertThat(HudOf(runner).Tray.Tray.Count).IsEqual(Screws(runner).Count);
        AssertThat(bench.CoverControl.State.IsAside).IsTrue();
        AssertThat(bench.SlotCard.Visible).IsTrue();
        AssertThat(bench.RestCard.Visible).IsFalse();
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsFalse();
    }

    [TestCase]
    public async Task ControllerInBox_leaves_the_controller_card_in_the_box_with_its_screw_out_and_the_graphics_card_screwed_in()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await StartAt.ControllerInBox(runner);
        var bench = BenchOf(runner);
        AssertThat(bench.Shop.Machine.CardIn(ChassisStates.ControllerConnector)).IsNull();
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        AssertThat(bench.Shop.Machine.Chassis.Secure(ChassisStates.ControllerConnector)).IsNotNull();
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Fitted);
        AssertThat(bench.CoverControl.State.IsAside).IsTrue();
    }

    [TestCase]
    public async Task PoweredOn_after_the_swap_has_run_the_checks_and_shows_the_good_boot()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await StartAt.CardSwapped(runner);
        await StartAt.PoweredOn(runner);
        var bench = BenchOf(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
        AssertThat(bench.Shop.Machine.IsStartingUp).IsFalse();
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsTrue();
        AssertThat(bench.Sound.Log.Entries[^1].Cue).IsEqual(bench.Shop.Data.CueFor(BeepKind.GoodBoot));
        AssertThat(PowerLights.ColourOf(bench.Lights.PowerLed)).IsEqual(PowerLights.Green);
        AssertThat(bench.Sound.Fan.Playing).IsTrue();
    }

    [TestCase]
    public async Task PoweredOn_with_the_dead_card_has_run_the_checks_and_given_the_video_beep()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await StartAt.PoweredOn(runner);
        var bench = BenchOf(runner);
        AssertThat(bench.Shop.Machine.IsStartingUp).IsFalse();
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsFalse();
        AssertThat(bench.Sound.Log.Entries[^1].Cue).IsEqual(bench.Shop.Data.CueFor(BeepKind.VideoFault));
    }

    [TestCase]
    public async Task A_scene_loaded_with_no_data_file_named_runs_on_the_fixed_test_job()
    {
        using var runner = SceneRunners.Load(MainScene);
        AssertThat(ShopLoader.DataPath).IsEqual(ShopDataPath.TestJobFile);
        AssertThat(BenchOf(runner).Shop.Data.Customer).IsEqual(ShopDataPath.TestJob().Customer);
        await runner.SimulateFrames(1);
    }
}
