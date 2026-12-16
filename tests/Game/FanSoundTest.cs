using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>
/// The fan's whirr (R5): it loops while the power is on, stops when the power goes off and while the game is paused with Esc, and plays again
/// when the game resumes. It is ambience: it raises no caption and writes no log line. Run under the dummy audio driver, so nothing is heard:
/// the player's own state is what is read.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class FanSoundTest
{
    // Chosen, not derived: a first slide of the cover, in metres, far short of the end of its rails.
    private const double SlideMetres = 0.001;

    private static async Task PressEsc(ISceneRunner runner)
    {
        runner.SimulateKeyPress(Key.Escape);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    [TestCase]
    public async Task The_fan_plays_after_power_on_and_stops_after_power_off()
    {
        using var runner = SceneRunners.Load(MainScene);
        var sound = BenchOf(runner).Sound;
        AssertThat(sound.Fan.Playing).OverrideFailureMessage("silent at first").IsFalse();
        await ClickPowerSwitch(runner);
        AssertThat(sound.Fan.Playing).OverrideFailureMessage("after power-on").IsTrue();
        await ClickPowerSwitch(runner);
        AssertThat(sound.Fan.Playing).OverrideFailureMessage("after power-off").IsFalse();
    }

    [TestCase]
    public async Task Esc_stops_the_whirr_and_a_second_Esc_starts_it_again_while_the_power_is_on()
    {
        using var runner = SceneRunners.Load(MainScene);
        var tree = runner.Scene().GetTree();
        var sound = BenchOf(runner).Sound;
        try
        {
            await ClickPowerSwitch(runner);
            AssertThat(sound.Fan.Playing).IsTrue();
            await PressEsc(runner);
            AssertThat(tree.Paused).OverrideFailureMessage("Esc pauses the game").IsTrue();
            AssertThat(sound.Fan.Playing).OverrideFailureMessage("paused").IsFalse();
            await PressEsc(runner);
            AssertThat(tree.Paused).IsFalse();
            AssertThat(sound.Fan.Playing).OverrideFailureMessage("resumed").IsTrue();
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task Pausing_with_the_power_off_leaves_the_fan_silent_after_the_resume()
    {
        using var runner = SceneRunners.Load(MainScene);
        var tree = runner.Scene().GetTree();
        var sound = BenchOf(runner).Sound;
        try
        {
            await PressEsc(runner);
            await PressEsc(runner);
            AssertThat(sound.Fan.Playing).IsFalse();
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task A_beep_and_a_click_leave_the_whirr_playing()
    {
        using var runner = SceneRunners.Load(MainScene);
        var sound = BenchOf(runner).Sound;
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertThat(sound.Log.Entries.Count).OverrideFailureMessage("the power-on beep").IsEqual(1);
        AssertThat(sound.Fan.Playing).OverrideFailureMessage("after the beep").IsTrue();
        sound.PlayClick();
        AssertThat(sound.Fan.Playing).OverrideFailureMessage("after the click").IsTrue();
    }

    [TestCase]
    public async Task The_whirr_raises_no_caption_and_adds_no_log_entry_of_its_own()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var captions = HudOf(runner).Captions;
        bench.Sound.SetFan(true);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(bench.Sound.Fan.Playing).IsTrue();
        AssertThat(captions.Visible).OverrideFailureMessage("no caption").IsFalse();
        AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("no log entry").IsEqual(0);
        AssertThat(bench.Sound.LastLine).IsEqual(string.Empty);
        bench.Sound.SetFan(false);
        AssertThat(bench.Sound.Fan.Playing).IsFalse();
    }

    [TestCase]
    public async Task Power_on_logs_only_the_beep_and_shows_only_its_caption()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertThat(bench.Sound.Log.Entries.Count).IsEqual(1);
        AssertThat(bench.Sound.Log.Entries[0].Cue.Id).IsEqual(SoundIds.BeepVideo);
        AssertThat(HudOf(runner).Captions.Text.Text).OverrideFailureMessage("the beep's caption, not a fan's").IsEqual(bench.Sound.Log.Entries[0].Cue.Caption);
    }

    [TestCase]
    public void The_whirr_asked_for_twice_is_not_started_again()
    {
        using var runner = SceneRunners.Load(MainScene);
        var sound = BenchOf(runner).Sound;
        sound.SetFan(true);
        var first = sound.Fan.GetPlaybackPosition();
        sound.SetFan(true);
        AssertThat(sound.Fan.GetPlaybackPosition()).OverrideFailureMessage("the loop was not restarted").IsGreaterEqual(first);
        sound.SetFan(false);
        sound.SetFan(false);
        AssertThat(sound.Fan.Playing).IsFalse();
    }

    [TestCase]
    public async Task The_fan_level_follows_the_cover_the_moment_it_moves_and_the_whirr_is_never_restarted()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var sound = bench.Sound;
        var cover = bench.CoverControl.State;
        var data = bench.Shop.Data;
        var closed = (float)FanLevel.Decibels(data, coverClosed: true);
        var open = (float)FanLevel.Decibels(data, coverClosed: false);
        AssertThat(open).OverrideFailureMessage("the data must give a cover-off level different from the cover-on one").IsNotEqual(closed);
        await ClickPowerSwitch(runner);
        AssertThat(cover.IsClosed).IsTrue();
        AssertThat(sound.Fan.VolumeDb).OverrideFailureMessage("cover on").IsEqualApprox(closed, Tolerances.Computed);
        await Wait.Until(runner, () => sound.Fan.GetPlaybackPosition() > 0, TestTimings.Slack, "the whirr to be under way");

        // the first slide, however small, is cover off: the level is Core's at once
        var before = sound.Fan.GetPlaybackPosition();
        cover.Drag(SlideMetres, locked: false);
        AssertThat(cover.IsClosed).IsFalse();
        AssertThat(sound.Fan.VolumeDb).OverrideFailureMessage("cover sliding").IsEqualApprox(open, Tolerances.Computed);
        AssertThat(sound.Fan.GetPlaybackPosition()).OverrideFailureMessage("the whirr was restarted by the slide").IsGreaterEqual(before);
        cover.Drag(cover.Travel, locked: false);
        AssertThat(cover.IsOff).IsTrue();
        AssertThat(sound.Fan.VolumeDb).OverrideFailureMessage("cover off").IsEqualApprox(open, Tolerances.Computed);

        // back on: still loud until it is closed, then quiet again
        before = sound.Fan.GetPlaybackPosition();
        cover.Drag(SlideMetres - cover.Travel, locked: false);
        AssertThat(sound.Fan.VolumeDb).OverrideFailureMessage("cover not yet closed").IsEqualApprox(open, Tolerances.Computed);
        cover.Drag(-cover.Travel, locked: false);
        AssertThat(cover.IsClosed).IsTrue();
        AssertThat(sound.Fan.VolumeDb).OverrideFailureMessage("cover on again").IsEqualApprox(closed, Tolerances.Computed);
        AssertThat(sound.Fan.Playing).IsTrue();
        AssertThat(sound.Fan.GetPlaybackPosition()).OverrideFailureMessage("the whirr was restarted by the cover").IsGreaterEqual(before);
    }

    [TestCase]
    public void The_fan_level_is_set_at_the_start_from_the_data_with_the_cover_on()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        AssertThat(bench.Sound.Fan.VolumeDb).IsEqualApprox((float)FanLevel.Decibels(bench.Shop.Data, coverClosed: true), Tolerances.Computed);
    }
}
