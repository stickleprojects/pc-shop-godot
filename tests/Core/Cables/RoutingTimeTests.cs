using System.Diagnostics;
using System.IO;
using System.Text.Json;
using PcShop.Core.Cables;
using Xunit;
using Xunit.Abstractions;

namespace PcShop.Core.Tests;

/// <summary>Routing runs off the main thread, but it must still be quick enough to finish while the player looks: the worst case stays inside the limit in tests/time_limits.json (key <c>cable_routing</c>).</summary>
[Collection(TimingSuites.Name)]
public class RoutingTimeTests(ITestOutputHelper output)
{
    private const string LimitKey = "cable_routing";

    private static double LimitSeconds()
    {
        using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "tests", "time_limits.json")));
        var entries = file.RootElement.GetProperty(LimitKey);
        return entries[entries.GetArrayLength() - 1].GetProperty("limit_seconds").GetDouble();
    }

    [Fact]
    public void The_stress_machine_is_laid_whole_inside_the_limit_and_a_boxed_in_plug_is_given_up_inside_it()
    {
        var router = new GridRouter();
        var stress = RouterWorld.Load("stress");
        var boxedIn = RouterWorld.Load("boxed-in");

        // warm up the JIT first, so that the time is the routing's
        stress.LayAll(router);
        var clock = Stopwatch.StartNew();
        stress.LayAll(router);
        var laying = clock.Elapsed.TotalSeconds;

        // the worst case: a plug nothing can reach makes the search widen to the whole case before it gives up
        clock.Restart();
        var result = router.Route(boxedIn.Alone(boxedIn.Cables[0].Name));
        var givingUp = clock.Elapsed.TotalSeconds;

        output.WriteLine($"laying the stress machine: {laying:0.000} s; giving up on a boxed-in plug: {givingUp:0.000} s");
        Assert.False(result.Found);
        Assert.True(laying < LimitSeconds(), $"laying the stress machine took {laying:0.000} s; the limit is {LimitSeconds()} s");
        Assert.True(givingUp < LimitSeconds(), $"giving up on a boxed-in plug took {givingUp:0.000} s; the limit is {LimitSeconds()} s");
        Assert.Contains(stress.Cables, wire => wire.Name.Contains("graphics", System.StringComparison.Ordinal));
    }
}
