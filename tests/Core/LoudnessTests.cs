using System;
using PcShop.Core.Audio;
using Xunit;

namespace PcShop.Core.Tests;

public class LoudnessTests
{
    private const short Level = 1000;
    private const double DoubledDecibels = 6.0206; // 20 * log10(2)
    private const double TenfoldDecibels = 20;
    private const short Doubled = 2000; // twice Level
    private const short Tenfold = 10000; // ten times Level
    private const double TenfoldRatio = 10; // what TenfoldDecibels stands for
    private const int FirstLoud = 2; // where the loud samples start in the stretch test
    private const int LoudCount = 2;
    private const int RoundedPlaces = 4; // DoubledDecibels is given to four places

    [Fact]
    public void A_constant_sound_has_its_level_as_RMS_and_peak()
    {
        short[] samples = [Level, -Level, Level, -Level];
        Assert.Equal(Level, Loudness.Rms(samples), TestValues.Precision);
        Assert.Equal(Level, Loudness.Peak(samples));
    }

    [Fact]
    public void No_samples_have_no_loudness()
    {
        Assert.Equal(0, Loudness.Rms([]));
        Assert.Equal(0, Loudness.Peak([]));
    }

    [Fact]
    public void RMS_of_a_stretch_reads_only_that_stretch()
    {
        short[] samples = [0, 0, Level, -Level, 0];
        Assert.Equal(Level, Loudness.Rms(samples, FirstLoud, LoudCount), TestValues.Precision);
        Assert.Equal(0, Loudness.Rms(samples, 1, 0));
    }

    [Fact]
    public void A_stretch_outside_the_samples_is_a_programming_error()
    {
        short[] samples = [Level, Level];
        Assert.Throws<ArgumentOutOfRangeException>(() => Loudness.Rms(samples, 1, samples.Length));
        Assert.Throws<ArgumentOutOfRangeException>(() => Loudness.Rms(samples, -1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Loudness.Rms(samples, 0, -1));
    }

    [Fact]
    public void Decibels_compare_two_levels_by_their_ratio()
    {
        Assert.Equal(DoubledDecibels, Loudness.Decibels(Doubled, Level), RoundedPlaces);
        Assert.Equal(TenfoldDecibels, Loudness.Decibels(Tenfold, Level), TestValues.Precision);
        Assert.Equal(-TenfoldDecibels, Loudness.Decibels(Level, Tenfold), TestValues.Precision);
        Assert.Equal(0, Loudness.Decibels(Level, Level), TestValues.Precision);
    }

    [Fact]
    public void Silence_is_never_NaN()
    {
        Assert.Equal(0, Loudness.Decibels(0, 0));
        Assert.Equal(double.NegativeInfinity, Loudness.Decibels(0, Level));
        Assert.Equal(double.PositiveInfinity, Loudness.Decibels(Level, 0));
    }

    [Fact]
    public void Ratio_undoes_Decibels()
    {
        Assert.Equal(TenfoldRatio, Loudness.Ratio(TenfoldDecibels), TestValues.Precision);
        Assert.Equal(Level, Loudness.Ratio(Loudness.Decibels(Level, 1)), TestValues.Precision);
    }

    [Fact]
    public void Missing_samples_are_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => Loudness.Rms(null!));
        Assert.Throws<ArgumentNullException>(() => Loudness.Rms(null!, 0, 0));
        Assert.Throws<ArgumentNullException>(() => Loudness.Peak(null!));
    }
}
