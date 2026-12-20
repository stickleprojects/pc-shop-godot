using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Core.Audio;
using PcShop.Game;
using PcShop.Game.Audio;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CoverHelpers;

namespace PcShop.Tests.Audio;

/// <summary>
/// The fan's whirr (R5): it loops while the power is on, stops when the power goes off and while the game is paused with Esc, and plays again
/// when the game resumes. It is ambience: it raises no caption and writes no log line. Run under the dummy audio driver, so nothing is heard:
/// the player's own state is what is read.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class FanSoundTest
{
    // Chosen, not derived: a first slide of the cover, in metres, well short of the end of its rails.
    private const double FirstSlideMetres = 0.05;

    // Chosen, not derived: a pull back towards the case, in metres, more than the cover ever lies from it, so that it ends closed.
    private const double PullBackMetres = 1.0;

    // Chosen, not derived: the fan level the shipped data gives with the cover off (R14), written out so the test does not compute it: the fan model adds 2.5 dB.
    private const float CoverOffDb = 2.5f;

    // Chosen, not derived: the level with the cover on (R14): the case takes 4.5 dB off the 2.5, which leaves minus 2.
    private const float CoverOnDb = -2.0f;

    private static async Task PressEsc(ISceneRunner runner)
    {
        runner.SimulateKeyPress(Key.Escape);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    [TestCase]
    public async Task The_fan_plays_after_power_on_and_stops_after_power_off()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var sound = BenchOf(runner).Sound;
        sound.SetFan(true);
        var first = sound.Fan.GetPlaybackPosition();
        sound.SetFan(true);
        AssertThat(sound.Fan.GetPlaybackPosition()).OverrideFailureMessage("the loop was not restarted").IsGreaterEqual(first);
        sound.SetFan(false);
        sound.SetFan(false);
        AssertThat(sound.Fan.Playing).IsFalse();
    }

    // The whirr's identity: Godot makes a new stream playback object every time a stream is started, so the same instance id means it was never
    // restarted. Unlike the playback position, it does not wrap when fan.wav loops, so it holds however long the test takes.
    private static ulong PlaybackOf(SoundPlayer sound) => sound.Fan.GetStreamPlayback()?.GetInstanceId() ?? 0;

    // Takes hold of the cover where it lies in the background and clicks it, as a player does, and waits for it to come back beside the case.
    private static async Task FetchCoverBack(ISceneRunner runner)
    {
        var cover = CoverOf(runner);
        await ZoomOutFully(runner);
        var at = PointOn(runner, cover.Cover) ?? throw new System.InvalidOperationException("the cover in the background cannot be seen");
        await Drag(runner, MouseButton.Left, at, at);
        await Wait.Until(runner, () => !cover.Trip.Running, CoverTripTimeout, "the cover to come back");
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    // The whirr is under way: its playback position moves on from where it is (to a higher one, or round the loop to a lower one).
    private static async Task WhirrMovesOn(ISceneRunner runner, SoundPlayer sound)
    {
        var position = sound.Fan.GetPlaybackPosition();
        await Wait.Until(runner, () => sound.Fan.GetPlaybackPosition() != position, TestTimings.Slack, "the whirr's playback position to move on");
    }

    [TestCase]
    public async Task The_fan_level_follows_the_cover_the_moment_it_moves_and_the_whirr_is_never_restarted()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var sound = bench.Sound;
        var cover = CoverOf(runner);
        var data = bench.Shop.Data;
        var closed = (float)FanLevel.Decibels(data, coverClosed: true);
        var open = (float)FanLevel.Decibels(data, coverClosed: false);
        AssertThat(open).OverrideFailureMessage("the data must give a cover-off level different from the cover-on one").IsNotEqual(closed);
        await TakeScrewsOut(runner);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertThat(cover.State.IsClosed).IsTrue();
        AssertThat(sound.Fan.Playing).IsTrue();
        AssertThat(sound.Fan.VolumeDb).OverrideFailureMessage("cover on").IsEqualApprox(closed, Tolerances.Computed);
        var playback = PlaybackOf(sound);
        AssertThat(playback).OverrideFailureMessage("the whirr has a playback").IsNotEqual(0UL);

        // a first slide with the mouse, part way: the cover is no longer closed, so the fan is loud
        var at = await ShowPart(runner, cover.Cover) ?? throw new System.InvalidOperationException("no view shows the cover");
        await DragCover(runner, at, FirstSlideMetres);
        AssertThat(cover.State.IsClosed).IsFalse();
        AssertThat(cover.State.IsOff).IsFalse();
        AssertThat(sound.Fan.VolumeDb).OverrideFailureMessage("cover part way").IsEqualApprox(open, Tolerances.Computed);
        AssertThat(PlaybackOf(sound)).OverrideFailureMessage("restarted by the first slide").IsEqual(playback);
        await WhirrMovesOn(runner, sound);

        // all the way off, and to the background
        await DragCoverOff(runner);
        AssertThat(cover.State.IsOff).IsTrue();
        AssertThat(sound.Fan.VolumeDb).OverrideFailureMessage("cover off").IsEqualApprox(open, Tolerances.Computed);
        AssertThat(PlaybackOf(sound)).OverrideFailureMessage("restarted by taking the cover off").IsEqual(playback);
        await WhirrMovesOn(runner, sound);

        // back beside the case and still not closed: loud; dragged on until it closes: quiet again
        await FetchCoverBack(runner);
        AssertThat(cover.State.IsClosed).IsFalse();
        AssertThat(sound.Fan.VolumeDb).OverrideFailureMessage("cover fetched but not closed").IsEqualApprox(open, Tolerances.Computed);
        var aside = await ShowPart(runner, cover.Cover) ?? throw new System.InvalidOperationException("no view shows the cover");
        await DragCover(runner, aside, -PullBackMetres);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(cover.State.IsClosed).IsTrue();
        AssertThat(sound.Fan.VolumeDb).OverrideFailureMessage("cover on again").IsEqualApprox(closed, Tolerances.Computed);
        AssertThat(sound.Fan.Playing).IsTrue();
        AssertThat(PlaybackOf(sound)).OverrideFailureMessage("restarted by putting the cover back").IsEqual(playback);
        await WhirrMovesOn(runner, sound);
    }

    [TestCase]
    public void The_fan_level_is_set_at_the_start_from_the_data_with_the_cover_on()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        AssertThat(bench.Sound.Fan.VolumeDb).IsEqualApprox((float)FanLevel.Decibels(bench.Shop.Data, coverClosed: true), Tolerances.Computed);
    }

    // R14: the level, written out. The data's fan adds 2.5 dB and the case takes 4.5 dB off with the cover on, so -2 dB shut and +2.5 dB open.
    [TestCase]
    public void The_fan_level_is_plus_2_5_db_with_the_cover_off_and_minus_2_db_with_it_on()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var data = BenchOf(runner).Shop.Data;
        AssertThat((float)FanLevel.Decibels(data, coverClosed: false)).IsEqualApprox(CoverOffDb, Tolerances.Computed);
        AssertThat((float)FanLevel.Decibels(data, coverClosed: true)).IsEqualApprox(CoverOnDb, Tolerances.Computed);
    }
}
