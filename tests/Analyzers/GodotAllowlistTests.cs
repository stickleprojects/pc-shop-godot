using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Xunit;

namespace PcShop.Analyzers.Tests;

/// <summary>PCS0005 (AC26, AC26a).</summary>
public class GodotAllowlistTests
{
    private const string Stub =
        "namespace Godot { public class Node { public static int Count; public void Free() { } } public static class GD { public static void Print(string s) { } public static T Load<T>() => default; } "
        + "public struct Vector3 { public static Vector3 Zero; public float Length() => 0; } public struct Aabb { } "
        + "namespace Collections { public class Array { } public class Array<T> { } } }\n";

    private static Task Run(string path, string body) =>
        Check.Run<GodotAllowlistAnalyzer>(path, "using Godot;\nclass C { " + body + " }\n" + Stub);

    [Fact]
    public void Severity_is_error_by_default_and_the_allowlist_has_sixteen_types()
    {
        var descriptor = Assert.Single(new GodotAllowlistAnalyzer().SupportedDiagnostics);
        Assert.Equal("PCS0005", descriptor.Id);
        Assert.Equal(DiagnosticSeverity.Error, descriptor.DefaultSeverity);
        Assert.Equal(16, GodotAllowlistAnalyzer.Allowed.Length);
    }

    [Fact]
    public Task Node_and_GD_are_flagged() =>
        Run("src/Core/A.cs", "void M() { {|PCS0005:Node|} n = null; {|PCS0005:GD|}.Print(\"x\"); }");

    [Fact]
    public Task A_qualified_name_is_flagged_on_the_type() =>
        Run("src/Core/A.cs", "void M() { Godot.{|PCS0005:Node|} n = null; var c = new Godot.Collections.{|PCS0005:Array|}(); }");

    [Fact]
    public Task A_generic_godot_type_is_flagged() =>
        Check.Run<GodotAllowlistAnalyzer>(
            "src/Core/A.cs",
            "using Godot.Collections;\nclass C { Godot.Collections.{|PCS0005:Array|}<int> a; {|PCS0005:Array|}<int> b; }\n" + Stub);

    [Fact]
    public Task A_generic_godot_method_is_reported_once_on_its_type_or_alone() =>
        Check.Run<GodotAllowlistAnalyzer>(
            "src/Core/A.cs",
            "using static Godot.{|PCS0005:GD|};\nclass C { int M() => Godot.{|PCS0005:GD|}.Load<int>() + {|PCS0005:Load|}<int>(); }\n" + Stub);

    [Fact]
    public Task A_member_of_a_forbidden_type_is_reported_once_on_the_type() =>
        Run("src/Core/A.cs", "int M() => Godot.{|PCS0005:Node|}.Count;");

    [Fact]
    public Task A_forbidden_member_reached_without_its_type_name_is_reported() =>
        Check.Run<GodotAllowlistAnalyzer>(
            "src/Core/A.cs",
            "using static Godot.{|PCS0005:GD|};\nclass C { void M(Godot.Vector3 v) { {|PCS0005:Print|}(\"x\"); } }\n" + Stub);

    [Fact]
    public Task Allowlisted_value_types_and_their_members_build() =>
        Run("src/Core/A.cs", "float M() { Vector3 v = Vector3.Zero; Aabb b = default; return v.Length(); }");

    [Fact]
    public Task Var_is_not_reported_for_a_forbidden_inferred_type() =>
        Run("src/Core/A.cs", "void M() { var n = new {|PCS0005:Node|}(); }");

    [Fact]
    public Task Each_of_the_sixteen_allowlisted_types_builds()
    {
        const string Types = "Vector2 Vector2I Vector3 Vector3I Vector4 Basis Quaternion Transform2D Transform3D Aabb Rect2 Rect2I Plane Color Colors Mathf";
        Assert.Equal(Types.Split(' '), GodotAllowlistAnalyzer.Allowed);
        var stub = "namespace Godot { " + string.Join(" ", Types.Split(' ').Select(t => "public class " + t + " { }")) + " }\n";
        var fields = string.Join(" ", Types.Split(' ').Select((t, i) => "Godot." + t + " f" + i + ";"));
        return Check.Run<GodotAllowlistAnalyzer>("src/Core/A.cs", "class C { " + fields + " }\n" + stub);
    }

    [Fact]
    public Task Files_outside_src_core_are_not_checked() =>
        Run("src/Game/A.cs", "void M() { Node n = null; GD.Print(\"x\"); }");

    [Fact]
    public Task The_domain_is_checked_like_the_core() =>
        Run("/repo/src/Domain/Parts/A.cs", "void M() { {|PCS0005:Node|} n = null; Vector3 v = Vector3.Zero; }");

    [Fact]
    public Task A_nested_path_under_src_core_is_checked() =>
        Run("/repo/src/Core/Deep/A.cs", "void M() { {|PCS0005:Node|} n = null; }");

    [Fact]
    public Task A_type_with_the_same_name_outside_the_godot_namespace_is_fine() =>
        Check.Run<GodotAllowlistAnalyzer>(
            "src/Core/A.cs",
            "namespace Mine.Godot { class Node { } }\nnamespace Other { class Godot { } class User { Mine.Godot.Node n; } }\n");
}
