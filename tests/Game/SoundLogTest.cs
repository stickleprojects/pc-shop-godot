using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>R17 (AC21): every sound is logged whatever the audio state. Under headless Godot's dummy driver, with the Master bus muted, with its volume at zero and with the player's own volume at zero, each beep code and the click still write their log line and their log record; nothing is logged for a sound nobody asked for.</summary>
[TestSuite]
[RequireGodotRuntime]
public class SoundLogTest
{
    private static readonly int MasterBus = AudioServer.GetBusIndex("Master");

    private static void AssertEachSoundIsLogged(Bench bench)
    {
        var data = bench.Shop.Data;
        var sound = bench.Sound;
        var asked = new List<SoundCue>();
        var before = sound.Log.Entries.Count;

        void Ask(SoundCue cue, Action play)
        {
            play();
            asked.Add(cue);
            AssertThat(sound.LastLine).IsEqual(SoundLog.Line(cue));
        }

        Ask(data.CueFor(BeepKind.VideoFault), () => sound.PlayBeep(BeepKind.VideoFault));
        Ask(data.CueFor(BeepKind.GoodBoot), () => sound.PlayBeep(BeepKind.GoodBoot));
        Ask(data.CueFor(SoundIds.Click), sound.PlayClick);
        AssertThat(sound.Log.Entries.Count).IsEqual(before + asked.Count);
        AssertThat(sound.Log.Entries.Skip(before).Select(entry => entry.Cue).ToArray()).IsEqual(asked.ToArray());
    }

    [TestCase]
    public void Nothing_is_logged_until_a_sound_is_asked_for()
    {
        var runner = ISceneRunner.Load(MainScene);
        AssertThat(BenchOf(runner).Sound.Log.Entries.Count).IsEqual(0);
        AssertThat(BenchOf(runner).Sound.LastLine).IsEqual(string.Empty);
        runner.Dispose();
    }

    [TestCase]
    public void Every_sound_is_logged_with_no_audio_device_under_the_dummy_driver()
    {
        var runner = ISceneRunner.Load(MainScene);
        AssertThat(DisplayServer.GetName()).OverrideFailureMessage("this suite runs headless, with no audio device").IsEqual("headless");
        AssertEachSoundIsLogged(BenchOf(runner));
        runner.Dispose();
    }

    [TestCase]
    public void Every_sound_is_logged_with_the_master_bus_muted()
    {
        var runner = ISceneRunner.Load(MainScene);
        var was = AudioServer.IsBusMute(MasterBus);
        try
        {
            AudioServer.SetBusMute(MasterBus, true);
            AssertEachSoundIsLogged(BenchOf(runner));
        }
        finally
        {
            AudioServer.SetBusMute(MasterBus, was);
        }

        runner.Dispose();
    }

    [TestCase]
    public void Every_sound_is_logged_with_the_master_bus_volume_at_zero()
    {
        var runner = ISceneRunner.Load(MainScene);
        var was = AudioServer.GetBusVolumeLinear(MasterBus);
        try
        {
            AudioServer.SetBusVolumeLinear(MasterBus, 0);
            AssertEachSoundIsLogged(BenchOf(runner));
        }
        finally
        {
            AudioServer.SetBusVolumeLinear(MasterBus, was);
        }

        runner.Dispose();
    }

    [TestCase]
    public void Every_sound_is_logged_with_the_players_own_volume_at_zero()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        bench.Sound.Player.VolumeLinear = 0;
        AssertEachSoundIsLogged(bench);
        runner.Dispose();
    }

    [TestCase]
    public void A_player_that_was_never_set_up_refuses_to_play()
    {
        var player = new SoundPlayer();
        AssertThrown(() => player.PlayClick()).IsInstanceOf<InvalidOperationException>();
        player.Free();
    }
}
