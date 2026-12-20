using System;
using GdUnit4;
using Godot;
using PcShop.Game.Chassis;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Support;

/// <summary>AC22 (R17): <see cref="Nodes"/> returns the node when it is there, and throws naming the node, its type and where it looked when it is missing or of the wrong type.</summary>
[TestSuite]
[RequireGodotRuntime]
public class NodesTest
{
    private const string RootName = "NodesTestRoot";

    // The names, starting with Part_, of the meshes Tree() builds; it also builds a Part_ Node3D that is no mesh.
    private static readonly string[] MeshPartNames = ["Part_a", "Part_c"];

    private const string NonMeshPartName = "Part_b";

    // The meshes the tree has, counted from the names it is built from.
    private static int MeshParts => MeshPartNames.Length;

    // One more than the tree has: asking for this many must fail.
    private static int TooManyMeshParts => MeshParts + 1;

    // How the lookups name where they looked, for a root built by Tree() (it is not in a tree).
    private static string Where(string rootName) => $"'{rootName}' (not in a tree)";

    private static Node3D Tree(out Camera3D camera)
    {
        var root = new Node3D { Name = RootName };
        var middle = new Node3D { Name = "Middle" };
        camera = new Camera3D { Name = "Eye" };
        root.AddChild(middle);
        middle.AddChild(camera);
        middle.AddChild(new Node3D { Name = NonMeshPartName });
        foreach (var name in MeshPartNames)
        {
            middle.AddChild(new MeshInstance3D { Name = name });
        }
        return root;
    }

    /// <summary>Find returns the node when it is present.</summary>
    [TestCase]
    public void Find_returns_the_node_when_it_is_present()
    {
        var root = Tree(out var camera);
        AutoFree(root);

        AssertThat(Nodes.Find<Camera3D>(root, "Eye")).IsSame(camera);
    }

    /// <summary>Find throws naming the node the type and the root when it is missing.</summary>
    [TestCase]
    public void Find_throws_naming_the_node_the_type_and_the_root_when_it_is_missing()
    {
        var root = Tree(out _);
        AutoFree(root);

        AssertThrown(() => Nodes.Find<Camera3D>(root, "Nowhere"))
            .IsInstanceOf<InvalidOperationException>()
            .HasMessage($"no node named 'Nowhere' (Camera3D wanted) in {Where(RootName)}");
    }

    /// <summary>Find throws naming both types when the node is of the wrong type.</summary>
    [TestCase]
    public void Find_throws_naming_both_types_when_the_node_is_of_the_wrong_type()
    {
        var root = Tree(out _);
        AutoFree(root);

        AssertThrown(() => Nodes.Find<MeshInstance3D>(root, "Eye"))
            .IsInstanceOf<InvalidOperationException>()
            .HasMessage($"the node 'Eye' in {Where(RootName)} is a Camera3D, not a MeshInstance3D");
    }

    /// <summary>Find through a runner returns the node and throws for a missing one.</summary>
    [TestCase]
    public void Find_through_a_runner_returns_the_node_and_throws_for_a_missing_one()
    {
        using var runner = SceneRunners.Load(BenchHelpers.MainScene);

        AssertThat(Nodes.Find<Camera3D>(runner, "Camera")).IsNotNull();
        AssertThrown(() => Nodes.Find<Node3D>(runner, "NoSuchNode"))
            .IsInstanceOf<InvalidOperationException>()
            .HasMessage($"no node named 'NoSuchNode' (Node3D wanted) in the scene '{runner.Scene().Name}'");
    }

    /// <summary>The screw view helpers return the view of a screw and of its hole, and throw naming the node when there is none.</summary>
    [TestCase]
    public void The_screw_view_helpers_return_the_view_and_throw_naming_the_node_when_there_is_none()
    {
        using var runner = SceneRunners.Load(BenchHelpers.MainScene);
        var screw = BenchHelpers.Screws(runner)[0];
        var bare = new Node3D { Name = "Bare" };
        var notHole = new Node3D { Name = "NotAHole" };
        AutoFree(bare);
        AutoFree(notHole);

        AssertThat(Nodes.ScrewViewOf(screw)).IsSame(ScrewView.Of(screw));
        AssertThrown(() => Nodes.ScrewViewOf(bare))
            .IsInstanceOf<InvalidOperationException>()
            .HasMessage($"no ScrewView node named '{ScrewView.NodeName}' under the node 'Bare' in {Where("Bare")}");
        AssertThrown(() => Nodes.ScrewViewOfHole(notHole))
            .IsInstanceOf<InvalidOperationException>()
            .HasMessage($"the node 'NotAHole' in {Where("NotAHole")} is not a screw hole in the group '{ScrewView.HoleGroup}', or its screw has no ScrewView");
    }

    /// <summary>Findall returns the matches of the type and leaves out the other types.</summary>
    [TestCase]
    public void FindAll_returns_the_matches_of_the_type_and_leaves_out_the_other_types()
    {
        var root = Tree(out _);
        AutoFree(root);

        var parts = Nodes.FindAll<MeshInstance3D>(root, "Part_*");

        AssertThat(parts.Count).IsEqual(MeshParts);
    }

    /// <summary>Findall throws when fewer than asked for are found.</summary>
    [TestCase]
    public void FindAll_throws_when_fewer_than_asked_for_are_found()
    {
        var root = Tree(out _);
        AutoFree(root);

        // the name pattern also matches the Part_ node that is no mesh
        var matched = MeshParts + 1;
        AssertThrown(() => Nodes.FindAll<MeshInstance3D>(root, "Part_*", atLeast: TooManyMeshParts))
            .IsInstanceOf<InvalidOperationException>()
            .HasMessage($"wanted at least {TooManyMeshParts} MeshInstance3D node(s) named 'Part_*' in {Where(RootName)}, found {MeshParts} ({matched} matched the name)");
    }

    /// <summary>Findall with none wanted returns an empty list.</summary>
    [TestCase]
    public void FindAll_with_none_wanted_returns_an_empty_list()
    {
        var root = Tree(out _);
        AutoFree(root);

        AssertThat(Nodes.FindAll<MeshInstance3D>(root, "Missing_*", atLeast: 0).Count).IsEqual(0);
    }

    /// <summary>Ingroup returns the members of the type and throws when there are too few.</summary>
    [TestCase]
    public void InGroup_returns_the_members_of_the_type_and_throws_when_there_are_too_few()
    {
        using var runner = SceneRunners.Load(BenchHelpers.MainScene);
        var scene = runner.Scene();
        var marked = new Node3D { Name = "InGroupMember" };
        scene.AddChild(marked);
        marked.AddToGroup("nodes_test_group");

        try
        {
            AssertThat(Nodes.InGroup<Node3D>(scene, "nodes_test_group")).Contains(marked);
            AssertThrown(() => Nodes.InGroup<Camera3D>(scene, "nodes_test_group"))
                .IsInstanceOf<InvalidOperationException>()
                .HasMessage("wanted at least 1 Camera3D node(s) in group 'nodes_test_group', found 0 (1 in the group)");
        }
        finally
        {
            marked.QueueFree();
        }
    }
}
