using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// The engine's speed (0021-test-speed, R14): the fixed test job is loaded and played to the end through the core API
/// many times over, and the time it takes stays inside the limit in tests/time_limits.json (key <c>engine_speed</c>).
/// With a deliberate delay added to the work, the same check fails and says the time and the limit.
/// </summary>
public class EngineSpeedTests
{
    private const string LimitKey = "engine_speed";

    // How many times the job is played: enough that a slowdown in the core's rules shows as seconds, not microseconds.
    private const int Plays = 200000;

    // The cover's screws, all in when the job is handed back (as JobTests has them).
    private const int CoverScrews = 5;

    // The deliberate delay of the failing case, and how many plays it is added to. Their product is past any limit.
    private const int DelayedPlays = 3;
    private const double DelayPerPlaySeconds = 1000;

    // The time sources the case's work is timed with: a real one, and a fake one that the delay moves without sleeping.
    private static readonly double SecondsPerTick = 1.0 / Stopwatch.Frequency;

    private static string TestJobText() => File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "tests", "InEngine", "Fixtures", "test_job.json"));

    private static double LimitSeconds()
    {
        using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "tests", "time_limits.json")));
        var entries = file.RootElement.GetProperty(LimitKey);
        return entries[entries.GetArrayLength() - 1].GetProperty("limit_seconds").GetDouble();
    }

    // One whole job, as the player plays it: the card bought, the dead card out, the working one in, power on, handed back.
    private static void PlayOnce(ShopData data)
    {
        var shop = Shop.Open(data);
        shop.Job.Accept();
        Assert.Null(shop.Stock.TryTake());
        var machine = shop.Machine;
        const bool CoverOff = true;
        Assert.Null(machine.TryUnscrew(CoverOff));
        Assert.Null(machine.TryPull(CoverOff, out _));
        Assert.Null(machine.TryFit(shop.RestPlace.TryTake()!, CoverOff));
        Assert.Null(machine.TryScrew(CoverOff));
        machine.PowerOn();
        machine.Advance(machine.StartUpSeconds);
        var closed = new CaseClosure(true, CoverScrews, CoverScrews);
        Assert.Equal(HandBackResult.Paid, shop.Job.TryHandBack(HandBackFacts.From(machine, closed), shop.Wallet));
    }

    // Plays the job <paramref name="plays"/> times, calling <paramref name="delay"/> after each play, and returns the seconds taken
    // as the time source <paramref name="now"/> reads them.
    private static double Seconds(int plays, Action delay, Func<double> now)
    {
        var data = ShopData.Parse(TestJobText(), TestParts.Catalogue).Value;
        var started = now();
        for (var play = 0; play < plays; play++)
        {
            PlayOnce(data);
            delay();
        }

        return now() - started;
    }

    // The failure message a run over its limit gives: the time and the limit.
    private static string? OverTheLimit(double seconds, double limit) =>
        seconds > limit ? $"the engine speed test took {seconds:F2} s, over the limit of {limit:F2} s ({LimitKey}, tests/time_limits.json)" : null;

    [Fact]
    public void Playing_the_test_job_to_the_end_many_times_stays_inside_the_limit()
    {
        var started = Stopwatch.GetTimestamp();
        var seconds = Seconds(Plays, () => { }, () => (Stopwatch.GetTimestamp() - started) * SecondsPerTick);
        Assert.Null(OverTheLimit(seconds, LimitSeconds()));
    }

    [Fact]
    public void With_a_deliberate_delay_added_to_the_work_the_same_check_fails_and_gives_the_time_and_the_limit()
    {
        var fakeSeconds = 0.0;
        var seconds = Seconds(DelayedPlays, () => fakeSeconds += DelayPerPlaySeconds, () => fakeSeconds);
        var message = OverTheLimit(seconds, LimitSeconds());
        Assert.NotNull(message);
        Assert.Contains(seconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), message);
        Assert.Contains(LimitSeconds().ToString("F2", System.Globalization.CultureInfo.InvariantCulture), message);
    }
}
