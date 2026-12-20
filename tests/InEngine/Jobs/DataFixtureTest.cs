using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Audio;
using PcShop.Core.Bios;
using PcShop.Core.Jobs;
using PcShop.Game.Audio;
using PcShop.Game.Jobs;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Jobs;

/// <summary>R12, R16 (AC16, AC20): a fixture that changes the money, pay, price, beep patterns, POST text and a caption is followed everywhere the game shows or sounds it.</summary>
[TestSuite]
[RequireGodotRuntime]
public class DataFixtureTest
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

    [TestCase]
    public void The_fixture_really_differs_from_the_shipped_data_in_every_value_the_test_changes()
    {
        var fixedJob = ShopDataPath.TestJob();
        using var alt = ShopDataPath.Use(ShopDataPath.AltShop);
        var data = ShopLoader.Load();
        AssertThat(data.StartMoney).IsNotEqual(fixedJob.StartMoney);
        AssertThat(data.Pay).IsNotEqual(fixedJob.Pay);
        // the stock's name and price are the part's own facts now (0019): another price is another part, which the swap test brings (M5)
        AssertThat(data.Beeps.VideoPattern).IsNotEqual(fixedJob.Beeps.VideoPattern);
        AssertThat(data.Beeps.GoodPattern).IsNotEqual(fixedJob.Beeps.GoodPattern);
        AssertThat(data.Beeps.Timings.LongMs).IsNotEqual(fixedJob.Beeps.Timings.LongMs);
        AssertThat(data.Post.Lines.SequenceEqual(fixedJob.Post.Lines)).IsFalse();
        AssertThat(data.Post.Prompt).IsNotEqual(fixedJob.Post.Prompt);
        AssertThat(data.CueFor(BeepKind.GoodBoot).Caption).IsNotEqual(fixedJob.CueFor(BeepKind.GoodBoot).Caption);
    }

    [TestCase]
    public async Task The_ticket_the_money_and_the_stock_follow_the_fixture_through_buying_and_handing_back()
    {
        using var alt = ShopDataPath.Use(ShopDataPath.AltShop);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var data = bench.Shop.Data;
        var hud = HudOf(runner);
        AssertThat(data.Customer).IsNotEqual(ShopDataPath.TestJob().Customer);
        AssertThat(hud.Ticket.Customer.Text).IsEqual(data.Customer);
        AssertThat(hud.Ticket.Pay.Text).IsEqual(ShopText.PayLine(data.Pay));
        AssertThat(hud.Stock.Item.Text).IsEqual(ShopText.StockLine(data.Card.Name, data.Card.Price));
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney));
        // the fixture's own list: shorter than the test job, with its own words
        AssertThat(hud.Ticket.Criteria.Select(line => line.Text).ToArray()).IsEqual(data.Criteria.Select(criterion => criterion.Words).ToArray());
        AssertThat(data.Criteria.Count).IsLess(ShopDataPath.TestJob().Criteria.Count);
        await StartAt.CardSwapped(runner);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price));
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        // the fixture asks only for the picture and the boot, so the cover is still off and the job pays
        await Click(runner, hud.Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price + data.Pay));
        AssertThat(hud.Ticket.Marks.All(mark => mark.Mark == CriterionMark.Met)).IsTrue();
    }

    [TestCase]
    public async Task The_dead_card_s_beep_follows_the_fixture_s_pattern_lengths_and_caption_in_the_sound_and_the_log()
    {
        using var alt = ShopDataPath.Use(ShopDataPath.AltShop);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var data = bench.Shop.Data;
        var cue = data.CueFor(BeepKind.VideoFault);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertThat(bench.Sound.Log.Entries.Count).IsEqual(1);
        AssertThat(bench.Sound.Log.Entries[0].Cue).IsEqual(cue);
        AssertThat(bench.Sound.LastLine).IsEqual(SoundLog.Line(cue));
        AssertTones(bench.Sound, data, BeepKind.VideoFault);
        AssertThat(HudOf(runner).Captions.Text.Text).IsEqual(cue.Caption);
    }

    [TestCase]
    public async Task A_good_boot_follows_the_fixture_s_pattern_the_weird_music_caption_exactly_and_the_fixture_s_post_screen()
    {
        using var alt = ShopDataPath.Use(ShopDataPath.AltShop);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var data = bench.Shop.Data;
        var cue = data.CueFor(BeepKind.GoodBoot);
        AssertThat(cue.Caption).IsEqual("♪ weird music ♪");
        FitWorkingCard(bench.Shop.Machine);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertThat(bench.Sound.Log.Entries.Count).IsEqual(1);
        AssertThat(bench.Sound.Log.Entries[0].Cue.Caption).IsEqual("♪ weird music ♪");
        AssertThat(bench.Sound.LastLine).IsEqual(SoundLog.Line(cue));
        AssertTones(bench.Sound, data, BeepKind.GoodBoot);
        AssertThat(HudOf(runner).Captions.Visible).IsTrue();
        AssertThat(HudOf(runner).Captions.Text.Text).IsEqual("♪ weird music ♪");

        var post = data.Post;
        var whole = post.CountSeconds + ((post.Lines.Count + 1) * post.LineSeconds);
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.EndsWith(post.Prompt, StringComparison.Ordinal), TestTimings.Beyond(whole), "the fixture's POST screen to reach its prompt");
        var rows = bench.MonitorDisplay.Text.Split('\n');
        AssertThat(rows[0]).StartsWith(post.MemoryLine.Split(PostScreen.KbPlaceholder)[0]);
        AssertThat(rows.Skip(1).ToArray()).IsEqual(post.Lines.Append(post.Prompt).ToArray());
    }
}
