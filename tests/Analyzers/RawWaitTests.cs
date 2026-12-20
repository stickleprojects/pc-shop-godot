using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Xunit;

namespace PcShop.Analyzers.Tests;

/// <summary>PCS0002 (AC3).</summary>
public class RawWaitTests
{
    private const string Runner =
        "namespace GdUnit4 { public interface ISceneRunner { System.Threading.Tasks.Task AwaitMillis(uint ms); } }\n"
        + "class Fake : GdUnit4.ISceneRunner { public System.Threading.Tasks.Task AwaitMillis(uint ms) => System.Threading.Tasks.Task.CompletedTask; }\n";

    private static Task Run(string path, string call) =>
        Check.Run<RawWaitAnalyzer>(
            path,
            "using System.Threading.Tasks;\nclass T { async Task M(GdUnit4.ISceneRunner r, Fake f) { " + call + " } void Other(Fake f) { f.Unrelated(); } }\n"
            + "static class Ext { public static void Unrelated(this Fake f) { } }\n" + Runner);

    [Fact]
    public void Severity_is_error_by_default()
    {
        var descriptor = Assert.Single(new RawWaitAnalyzer().SupportedDiagnostics);
        Assert.Equal("PCS0002", descriptor.Id);
        Assert.Equal(DiagnosticSeverity.Error, descriptor.DefaultSeverity);
    }

    [Fact]
    public Task A_call_in_a_test_file_is_flagged() =>
        Run("tests/InEngine/Chassis/ScrewsTest.cs", "await {|PCS0002:r.AwaitMillis(350)|};");

    [Fact]
    public Task A_call_on_an_implementing_class_is_flagged() =>
        Run("tests/InEngine/Chassis/ScrewsTest.cs", "await {|PCS0002:f.AwaitMillis(350)|};");

    [Fact]
    public Task The_wait_helper_itself_is_allowed() =>
        Run("/repo/tests/InEngine/Support/Wait.cs", "await r.AwaitMillis(40); await f.AwaitMillis(40);");

    [Fact]
    public Task The_helper_exemption_is_only_that_file() =>
        Run("tests/InEngine/Support/Nodes.cs", "await {|PCS0002:r.AwaitMillis(40)|};");

    [Fact]
    public Task A_method_of_another_name_or_type_is_not_flagged() =>
        Check.Run<RawWaitAnalyzer>(
            "tests/InEngine/X.cs",
            "class Other { public void AwaitMillis(uint ms) { } public void Delay(uint ms) { } }\n"
            + "class T { void M(Other o) { o.AwaitMillis(1); o.Delay(2); } }\n");

    [Fact]
    public void The_message_names_the_helper()
    {
        var descriptor = Assert.Single(new RawWaitAnalyzer().SupportedDiagnostics);
        Assert.Contains("Wait.Until", descriptor.MessageFormat.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
