using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Xunit;

namespace PcShop.Analyzers.Tests;

/// <summary>PCS0004 (AC7).</summary>
public class UndocumentedHelperTests
{
    private const string Support = "tests/InEngine/Support/Helper.cs";

    [Fact]
    public void Severity_is_error_by_default()
    {
        var descriptor = Assert.Single(new UndocumentedHelperAnalyzer().SupportedDiagnostics);
        Assert.Equal("PCS0004", descriptor.Id);
        Assert.Equal(DiagnosticSeverity.Error, descriptor.DefaultSeverity);
    }

    [Fact]
    public Task Every_kind_of_undocumented_non_private_member_is_flagged() =>
        Check.Run<UndocumentedHelperAnalyzer>(
            Support,
            "/// <summary>Documented.</summary>\n"
            + "public class Helper\n{\n}\n"
            + "internal class {|PCS0004:Wait|}\n{\n"
            + "    public static void {|PCS0004:Until|}() { }\n"
            + "    public const int {|PCS0004:Limit|} = 5, {|PCS0004:Other|} = 6;\n"
            + "    public static int {|PCS0004:Count|} { get; set; }\n"
            + "    public static event System.Action {|PCS0004:Happened|};\n"
            + "    public static event System.Action {|PCS0004:Custom|} { add { } remove { } }\n"
            + "    public int {|PCS0004:this|}[int i] => i;\n"
            + "    public {|PCS0004:Wait|}(int a) { }\n"
            + "    protected internal void {|PCS0004:Both|}() { }\n"
            + "}\n"
            + "public interface {|PCS0004:IThing|} { }\n"
            + "public struct {|PCS0004:Point|} { }\n"
            + "public enum {|PCS0004:Mode|} { {|PCS0004:A|}, {|PCS0004:B|} }\n"
            + "public delegate void {|PCS0004:Done|}();\n"
            + "public record {|PCS0004:Rec|}(int A);\n"
            + "public record struct {|PCS0004:RecS|}(int A);\n");

    [Fact]
    public Task Documented_members_in_every_comment_form_pass() =>
        Check.Run<UndocumentedHelperAnalyzer>(
            Support,
            "/// <summary>A.</summary>\npublic static class A\n{\n"
            + "    /// <summary>B.</summary>\n    public static void B() { }\n"
            + "    /** <summary>C.</summary> */\n    public static void C() { }\n"
            + "    /// <inheritdoc/>\n    public static int D = 5;\n"
            + "}\n");

    [Fact]
    public Task Private_members_and_members_of_private_types_need_no_docs() =>
        Check.Run<UndocumentedHelperAnalyzer>(
            Support,
            "/// <summary>A.</summary>\npublic static class A\n{\n"
            + "    private static void P() { }\n"
            + "    static int hidden;\n"
            + "    private class Inner { public void M() { } public int F; }\n"
            + "    // a plain comment is no doc\n"
            + "    private static void Q() { }\n}\n");

    [Fact]
    public Task A_plain_comment_does_not_count_as_documentation() =>
        Check.Run<UndocumentedHelperAnalyzer>(
            Support,
            "/// <summary>A.</summary>\npublic static class A\n{\n    // not a doc\n    public static void {|PCS0004:B|}() { }\n    /* nor this */\n    public static void {|PCS0004:C|}() { }\n}\n");

    [Fact]
    public Task Files_outside_the_support_folder_are_not_checked() =>
        Check.Run<UndocumentedHelperAnalyzer>("tests/InEngine/CameraTest.cs", "public class T { public void M() { } }\n");

    [Fact]
    public Task Nested_support_folders_are_checked() =>
        Check.Run<UndocumentedHelperAnalyzer>("/repo/tests/InEngine/Support/Deep/X.cs", "public class {|PCS0004:T|} { }\n");

    [Fact]
    public Task The_game_tests_projects_support_folder_is_checked() =>
        Check.Run<UndocumentedHelperAnalyzer>("/repo/tests/InEngine/Support/X.cs", "public class {|PCS0004:T|} { }\n");

    [Fact]
    public Task Compiler_made_members_are_not_flagged() =>
        Check.Run<UndocumentedHelperAnalyzer>(
            Support,
            "/// <summary>Doc.</summary>\npublic class T { }\n");
}
