using System;
using System.Collections.Generic;
using System.IO;
using PcShop.Core.Audio;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using Xunit;
using PcShop.Tools;

namespace PcShop.Core.Tests;

public class FanLevelTests
{
    private const double Tolerance = 1e-9; // decibel sums of a few decimals
    private const double TodaysLevel = 0; // the fan file as it is
    private const double LoudVolume = 3;
    private const double ThickReduction = 5;
    private const double LimitAboveTodays = 3; // R7: about 3 dB louder than today at most

    // The fan level does not look at the case's slots.
    private static readonly IReadOnlyDictionary<string, string> NoSlots = new Dictionary<string, string>();

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("PcShop.sln not found above the test");
    }

    private static ShopData Shipped() => ShopData.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "src", "Game", "data", "first_job.json")), TestParts.Catalogue).Value;

    private static double RmsOf(string soundFile) =>
        Loudness.Rms(WavFile.Parse(File.ReadAllBytes(Path.Combine(RepoRoot(), "src", "Game", "assets", "sounds", soundFile))).Value.Samples);

    [Theory]
    [InlineData(2.5, 4.5)]
    [InlineData(0, 0)]
    [InlineData(6, 1.5)]
    public void With_the_cover_off_the_level_is_the_fans_volume_and_with_it_on_the_noise_reduction_is_taken_off(double volume, double reduction)
    {
        var fan = new FanModel(volume);
        var model = new CaseModel(reduction, NoSlots);
        Assert.Equal(volume, FanLevel.Decibels(fan, model, coverClosed: false), Tolerance);
        Assert.Equal(volume - reduction, FanLevel.Decibels(fan, model, coverClosed: true), Tolerance);
    }

    [Fact]
    public void Two_cases_with_one_fan_and_two_fans_in_one_case_each_give_their_own_level()
    {
        var loud = new FanModel(LoudVolume);
        var quiet = new FanModel(1);
        var thin = new CaseModel(1, NoSlots);
        var thick = new CaseModel(ThickReduction, NoSlots);
        Assert.NotEqual(FanLevel.Decibels(loud, thin, true), FanLevel.Decibels(loud, thick, true));
        Assert.NotEqual(FanLevel.Decibels(loud, thin, true), FanLevel.Decibels(quiet, thin, true));
        Assert.Equal(FanLevel.Decibels(loud, thin, false), FanLevel.Decibels(loud, thick, false));
    }

    [Fact]
    public void A_null_model_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => FanLevel.Decibels(null!, new CaseModel(0, NoSlots), true));
        Assert.Throws<ArgumentNullException>(() => FanLevel.Decibels(new FanModel(0), null!, true));
        Assert.Throws<ArgumentNullException>(() => FanLevel.Decibels(null!, true));
    }

    [Fact]
    public void The_shipped_cover_on_level_is_no_louder_than_today_and_the_cover_off_level_at_most_3_dB_above_it()
    {
        var data = Shipped();
        Assert.True(FanLevel.Decibels(data, coverClosed: true) <= TodaysLevel);
        Assert.True(FanLevel.Decibels(data, coverClosed: false) <= TodaysLevel + LimitAboveTodays);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_beep_stays_at_least_the_margin_above_the_fan_with_the_cover_on_and_off(bool coverClosed)
    {
        var beepOverFile = Loudness.Decibels(RmsOf("beep_tone.wav"), RmsOf("fan.wav"));
        var beepOverFan = beepOverFile - FanLevel.Decibels(Shipped(), coverClosed);
        Assert.True(beepOverFan >= ToneCheck.BeepOverWhirrDecibels, $"the beep is {beepOverFan:0.00} dB over the fan");
    }

    [Fact]
    public void The_shipped_cover_off_level_is_louder_than_cover_on_by_at_least_the_smallest_step()
    {
        var data = Shipped();
        Assert.True(FanLevel.Decibels(data, false) - FanLevel.Decibels(data, true) >= FanLevel.SmallestCoverStepDecibels);
    }
}
