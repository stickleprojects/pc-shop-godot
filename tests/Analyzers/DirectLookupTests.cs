using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Xunit;

namespace PcShop.Analyzers.Tests;

/// <summary>PCS0003 (AC23).</summary>
public class DirectLookupTests
{
    private const string GodotStub =
        "namespace Godot { public class Node { public string Name => \"\"; public Node FindChild(string p) => null; public Node[] FindChildren(string p) => null; "
        + "public Node GetNode(string p) => null; public T GetNode<T>(string p) where T : Node => null; "
        + "public Node GetNodeOrNull(string p) => null; public T GetNodeOrNull<T>(string p) where T : Node => null; "
        + "public Node GetParent() => null; } "
        + "public class Node3D : Node { } public class Resource { } "
        + "public class SceneTree { public Node[] GetNodesInGroup(string g) => null; } }\n"
        + "namespace Mine { public class Tree { public object FindChild(string p) => null; } public interface ISceneRunner { object FindChild(string p); } }\n"
        + "namespace GdUnit4 { public interface ISceneRunner { Godot.Node FindChild(string name, bool recursive = true, bool owned = false); Godot.Node Scene(); } }\n";

    private const string ViewStub =
        "#nullable enable\nnamespace Mine { " + "public class View : Godot.Node { public static View? Of(Godot.Node n) => null; public static Godot.Node3D? Found(Godot.Node n) => null; public static Godot.Node Sure(Godot.Node n) => n; public static Godot.Resource? Res() => null; public static string? Text() => null; public static int? Number() => null; } " + "}\n#nullable restore\n";

    private static Task Run(string path, string body) =>
        Check.Run<DirectLookupAnalyzer>(
            path,
            "class T { void M(Godot.Node n, Godot.SceneTree t, Mine.Tree m, GdUnit4.ISceneRunner runner, Mine.ISceneRunner other) { " + body + " } }\n" + GodotStub + ViewStub);

    [Fact]
    public void Severity_is_error_by_default()
    {
        var descriptor = Assert.Single(new DirectLookupAnalyzer().SupportedDiagnostics);
        Assert.Equal("PCS0003", descriptor.Id);
        Assert.Equal(DiagnosticSeverity.Error, descriptor.DefaultSeverity);
        Assert.Contains("Nodes.Find", descriptor.MessageFormat.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public Task Every_lookup_in_a_test_file_is_flagged() =>
        Run(
            "tests/InEngine/CameraTest.cs",
            "{|PCS0003:n.FindChild(\"a\")|}; {|PCS0003:n.FindChildren(\"a\")|}; {|PCS0003:n.GetNode(\"a\")|}; {|PCS0003:n.GetNode<Godot.Node>(\"a\")|}; "
            + "{|PCS0003:n.GetNodeOrNull(\"a\")|}; {|PCS0003:n.GetNodeOrNull<Godot.Node>(\"a\")|}; {|PCS0003:t.GetNodesInGroup(\"g\")|};");

    [Fact]
    public Task A_lookup_in_the_game_tests_project_is_flagged() =>
        Run("/repo/tests/InEngine/Display/X.cs", "{|PCS0003:n.GetNode(\"a\")|};");

    [Fact]
    public Task The_scene_runners_FindChild_is_flagged() =>
        Run("tests/InEngine/CameraTest.cs", "{|PCS0003:runner.FindChild(\"a\")|}; {|PCS0003:runner.FindChild(\"a\", false, true)|};");

    [Fact]
    public Task Other_scene_runner_methods_are_not_flagged() =>
        Run("tests/InEngine/X.cs", "runner.Scene();");

    [Fact]
    public Task The_scene_runners_FindChild_is_allowed_in_the_lookup_helper() =>
        Run("/repo/tests/InEngine/Support/Nodes.cs", "runner.FindChild(\"a\");");

    [Fact]
    public Task The_scene_runners_FindChild_is_allowed_in_game_code() =>
        Run("src/Game/Workbench/Bench.cs", "runner.FindChild(\"a\");");

    [Fact]
    public Task A_lookalike_scene_runner_in_another_namespace_is_not_flagged() =>
        Run("tests/InEngine/X.cs", "other.FindChild(\"a\");");

    [Fact]
    public Task A_lookup_in_a_nested_tests_folder_is_flagged() =>
        Run("/repo/tests/Core/Deep/X.cs", "{|PCS0003:n.FindChild(\"a\")|};");

    [Fact]
    public Task Other_node_methods_are_not_flagged() =>
        Run("tests/InEngine/X.cs", "n.GetParent();");

    [Fact]
    public Task A_lookup_by_a_type_outside_godot_is_not_flagged() =>
        Run("tests/InEngine/X.cs", "m.FindChild(\"a\");");

    [Fact]
    public Task Game_code_may_look_nodes_up() =>
        Run("src/Game/Workbench/Bench.cs", "n.FindChild(\"a\"); n.GetNode(\"b\");");

    [Fact]
    public Task The_lookup_helper_itself_is_allowed() =>
        Run("/repo/tests/InEngine/Support/Nodes.cs", "n.FindChild(\"a\"); n.GetNode<Godot.Node>(\"b\");");

    // The null-forgiving operator after a call that may return a node hides which lookup failed.
    [Fact]
    public Task A_bang_after_a_call_returning_a_nullable_node_is_flagged() =>
        Run("tests/InEngine/X.cs", "var a = {|PCS0003:Mine.View.Of(n)!|}; var b = {|PCS0003:Mine.View.Found(n)!|}.Name; var c = {|PCS0003:(Mine.View.Of(n))!|};");

    [Fact]
    public Task A_bang_after_a_godot_lookup_is_reported_once_as_the_lookup() =>
        Run("tests/InEngine/X.cs", "var a = {|PCS0003:n.FindChild(\"a\")|}!;");

    [Fact]
    public Task A_call_returning_a_nullable_node_without_a_bang_is_not_flagged() =>
        Run("tests/InEngine/X.cs", "var a = Mine.View.Of(n); var b = Mine.View.Sure(n)!;");

    [Fact]
    public Task A_bang_after_a_call_returning_something_other_than_a_node_is_not_flagged() =>
        Run("tests/InEngine/X.cs", "var a = Mine.View.Res()!; var b = Mine.View.Text()!; var c = Mine.View.Number()!;");

    [Fact]
    public Task A_bang_after_a_nullable_node_call_is_allowed_in_the_lookup_helper() =>
        Run("/repo/tests/InEngine/Support/Nodes.cs", "var a = Mine.View.Of(n)!;");

    [Fact]
    public Task A_bang_after_a_nullable_node_call_is_allowed_in_game_code() =>
        Run("src/Game/Workbench/Bench.cs", "var a = Mine.View.Of(n)!;");
}
