using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Audio;
using PcShop.Core.Bios;
using PcShop.Game.Audio;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Audio;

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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        AssertThat(BenchOf(runner).Sound.Log.Entries.Count).IsEqual(0);
        AssertThat(BenchOf(runner).Sound.LastLine).IsEqual(string.Empty);
    }

    [TestCase]
    public void Every_sound_is_logged_with_no_audio_device_under_the_dummy_driver()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        AssertThat(DisplayServer.GetName()).OverrideFailureMessage("this suite runs headless, with no audio device").IsEqual("headless");
        AssertEachSoundIsLogged(BenchOf(runner));
    }

    [TestCase]
    public void Every_sound_is_logged_with_the_master_bus_muted()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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

    }

    [TestCase]
    public void Every_sound_is_logged_with_the_master_bus_volume_at_zero()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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

    }

    [TestCase]
    public void Every_sound_is_logged_with_the_players_own_volume_at_zero()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        bench.Sound.Player.VolumeLinear = 0;
        AssertEachSoundIsLogged(bench);
    }

    [TestCase]
    public void A_player_that_was_never_set_up_refuses_to_play()
    {
        var player = new SoundPlayer();
        AssertThrown(() => player.PlayClick()).IsInstanceOf<InvalidOperationException>();
        player.Free();
    }
}
