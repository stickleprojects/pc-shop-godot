using System;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace PcShop.Tests;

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

    /// <summary>Runs <paramref name="act"/>, which must throw an <see cref="InvalidOperationException"/>, and returns its message.</summary>
    private static string MessageThrownBy(Action act)
    {
        try
        {
            act();
        }
        catch (InvalidOperationException e)
        {
            return e.Message;
        }

        return "(nothing was thrown)";
    }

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
        var root = AutoFree(Tree(out var camera))!;

        AssertThat(Nodes.Find<Camera3D>(root, "Eye")).IsSame(camera);
    }

    /// <summary>Find throws naming the node the type and the root when it is missing.</summary>
    [TestCase]
    public void Find_throws_naming_the_node_the_type_and_the_root_when_it_is_missing()
    {
        var root = AutoFree(Tree(out _))!;

        var thrown = MessageThrownBy(() => Nodes.Find<Camera3D>(root, "Nowhere"));

        AssertThat(thrown).Contains("Nowhere").Contains("Camera3D").Contains(RootName);
    }

    /// <summary>Find throws naming both types when the node is of the wrong type.</summary>
    [TestCase]
    public void Find_throws_naming_both_types_when_the_node_is_of_the_wrong_type()
    {
        var root = AutoFree(Tree(out _))!;

        var thrown = MessageThrownBy(() => Nodes.Find<MeshInstance3D>(root, "Eye"));

        AssertThat(thrown).Contains("Eye").Contains("Camera3D").Contains("MeshInstance3D").Contains(RootName);
    }

    /// <summary>Find through a runner returns the node and throws for a missing one.</summary>
    [TestCase]
    public void Find_through_a_runner_returns_the_node_and_throws_for_a_missing_one()
    {
        var runner = ISceneRunner.Load(BenchHelpers.MainScene);

        AssertThat(Nodes.Find<Camera3D>(runner, "Camera")).IsNotNull();
        var thrown = MessageThrownBy(() => Nodes.Find<Node3D>(runner, "NoSuchNode"));
        AssertThat(thrown).Contains("NoSuchNode").Contains("Node3D");
    }

    /// <summary>Findall returns the matches of the type and leaves out the other types.</summary>
    [TestCase]
    public void FindAll_returns_the_matches_of_the_type_and_leaves_out_the_other_types()
    {
        var root = AutoFree(Tree(out _))!;

        var parts = Nodes.FindAll<MeshInstance3D>(root, "Part_*");

        AssertThat(parts.Count).IsEqual(MeshParts);
    }

    /// <summary>Findall throws when fewer than asked for are found.</summary>
    [TestCase]
    public void FindAll_throws_when_fewer_than_asked_for_are_found()
    {
        var root = AutoFree(Tree(out _))!;

        var thrown = MessageThrownBy(() => Nodes.FindAll<MeshInstance3D>(root, "Part_*", atLeast: TooManyMeshParts));

        AssertThat(thrown).Contains("Part_*").Contains("MeshInstance3D").Contains(RootName);
    }

    /// <summary>Findall with none wanted returns an empty list.</summary>
    [TestCase]
    public void FindAll_with_none_wanted_returns_an_empty_list()
    {
        var root = AutoFree(Tree(out _))!;

        AssertThat(Nodes.FindAll<MeshInstance3D>(root, "Missing_*", atLeast: 0).Count).IsEqual(0);
    }

    /// <summary>Ingroup returns the members of the type and throws when there are too few.</summary>
    [TestCase]
    public void InGroup_returns_the_members_of_the_type_and_throws_when_there_are_too_few()
    {
        var runner = ISceneRunner.Load(BenchHelpers.MainScene);
        var scene = runner.Scene();
        var marked = new Node3D { Name = "InGroupMember" };
        scene.AddChild(marked);
        marked.AddToGroup("nodes_test_group");

        try
        {
            AssertThat(Nodes.InGroup<Node3D>(scene, "nodes_test_group")).Contains(marked);
            var thrown = MessageThrownBy(() => Nodes.InGroup<Camera3D>(scene, "nodes_test_group"));
            AssertThat(thrown).Contains("nodes_test_group").Contains("Camera3D");
        }
        finally
        {
            marked.QueueFree();
        }
    }
}
