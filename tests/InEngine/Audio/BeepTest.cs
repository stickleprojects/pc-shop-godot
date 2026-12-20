using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Audio;
using PcShop.Core.Bios;
using PcShop.Core.Jobs;
using PcShop.Game.Audio;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Audio;

/// <summary>R5, R9, R16 (AC6, AC10, AC20): powering on sounds POST's beep code, captioned and logged, and the monitor shows the POST screen only when the machine boots.</summary>
[TestSuite]
[RequireGodotRuntime]
public class BeepTest
{
    private static void AssertTones(SoundPlayer sound, ShopData data, BeepKind kind)
    {
        var heard = TonesPlayed(sound);
        var wanted = ToneSeconds(data, kind);
        AssertThat(heard.Count).IsEqual(wanted.Length);
        for (var i = 0; i < wanted.Length; i++)
        {
            AssertThat(heard[i].Seconds).IsEqualApprox(wanted[i], Tolerances.ToneLength);
        }
    }

    private static void AssertLogged(SoundPlayer sound, SoundCue cue)
    {
        AssertThat(sound.Log.Entries.Count).IsEqual(1);
        AssertThat(sound.Log.Entries[0].Cue).IsEqual(cue);
        AssertThat(sound.LastLine).IsEqual(SoundLog.Line(cue));
    }

    [TestCase]
    public async Task The_dead_card_gives_a_blank_monitor_and_the_video_code_logged_captioned_and_with_the_data_s_tone_lengths()
    {
        TestClock.AssertNormal();
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var data = bench.Shop.Data;
        var cue = data.CueFor(BeepKind.VideoFault);
        AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("a sound was logged before any was asked for").IsEqual(0);
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
        FinishStartUp(runner);
        AssertLogged(bench.Sound, cue);
        AssertTones(bench.Sound, data, BeepKind.VideoFault);
        AssertThat(HudOf(runner).Captions.Visible).IsTrue();
        AssertThat(HudOf(runner).Captions.Text.Text).IsEqual(cue.Caption);
        AssertThat(bench.Sound.Player.Playing).IsTrue();
        // the screen stays blank for as long as the whole POST screen would take
        var post = data.Post;
        var wholeScreen = post.CountSeconds + ((post.Lines.Count + 1) * post.LineSeconds);
        await Wait.ForGameSeconds(runner, wholeScreen, "the time a POST screen would take");
        AssertThat(bench.MonitorDisplay.Text).IsEqual(string.Empty);
    }

    [TestCase]
    public async Task The_working_card_boots_the_screen_in_order_with_one_short_beep()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var data = bench.Shop.Data;
        var cue = data.CueFor(BeepKind.GoodBoot);
        FitWorkingCard(bench.Shop.Machine);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertLogged(bench.Sound, cue);
        AssertTones(bench.Sound, data, BeepKind.GoodBoot);
        AssertThat(HudOf(runner).Captions.Text.Text).IsEqual(cue.Caption);

        var seen = new System.Collections.Generic.List<string>();
        var post = data.Post;
        var whole = post.CountSeconds + ((post.Lines.Count + 1) * post.LineSeconds);
        await Wait.Until(
            runner,
            () =>
            {
                var text = bench.MonitorDisplay.Text;
                if (text.Length > 0 && (seen.Count == 0 || seen[^1] != text))
                {
                    seen.Add(text);
                }

                return text.EndsWith(post.Prompt, System.StringComparison.Ordinal);
            },
            TestTimings.Beyond(whole),
            "the POST screen to reach its prompt");
        var countedBy = post.MemoryLine.Split(PostScreen.KbPlaceholder)[0];
        AssertThat(seen[0].Split('\n')[0]).OverrideFailureMessage("the screen did not start with the memory count").StartsWith(countedBy);
        AssertThat(seen[0].Contains(post.Lines[0])).IsFalse();
        AssertThat(seen[^1].Split('\n').Skip(1).ToArray()).IsEqual(post.Lines.Append(post.Prompt).ToArray());
    }

    [TestCase]
    public async Task With_captions_off_in_the_pause_menu_a_beep_still_logs_but_shows_no_caption()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var tree = runner.Scene().GetTree();
        try
        {
            var toggle = Nodes.Find<CheckButton>(runner, "CaptionsToggle");
            AssertThat(bench.Sound.Captions.Enabled).OverrideFailureMessage("captions are off in a fresh game").IsTrue();
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            AssertThat(toggle.ButtonPressed).IsTrue();
            await Click(runner, toggle);
            AssertThat(bench.Sound.Captions.Enabled).IsFalse();
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();

            await ClickPowerSwitch(runner);
            FinishStartUp(runner);
            AssertLogged(bench.Sound, bench.Shop.Data.CueFor(BeepKind.VideoFault));
            AssertThat(HudOf(runner).Captions.Visible).IsFalse();
            AssertThat(HudOf(runner).Captions.Text.Text).IsEqual(string.Empty);
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task The_caption_goes_after_its_time()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var captions = HudOf(runner).Captions;
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertThat(captions.Visible).IsTrue();
        await Wait.Until(runner, () => !captions.Visible, TestTimings.Beyond(MessageState.ShowSeconds), "the caption to go");
    }

    [TestCase]
    public async Task Switching_off_sounds_nothing()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsFalse();
        AssertThat(bench.Sound.Log.Entries.Count).IsEqual(1);
    }
}
