using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using PcShop.Core.Cables;

namespace PcShop.Core.Tests;

/// <summary>
/// The stand-in worlds of the router and checker suites (change 0038, router_scenarios.json): boxes for the parts, ends with the way each plug points, and radii. The machines
/// are stand-ins of the first job's machine and of the stress machine (a second hard disk, a graphics card with two power leads) with the real parts' sizes; the real parts' places are the game's,
/// and the in-engine suites check those.
/// </summary>
internal sealed class RouterWorld
{
    private const string FileName = "router_scenarios.json";

    private RouterWorld(Aabb bounds, IReadOnlyList<Aabb> parts, IReadOnlyList<Wire> cables)
    {
        Bounds = bounds;
        Parts = parts;
        Cables = cables;
    }

    /// <summary>One cable to lay: its name, its two ends, the way each plug points and its radius.</summary>
    internal sealed record Wire(string Name, Vector3 From, Vector3 FromNormal, Vector3 To, Vector3 ToNormal, float Radius);

    /// <summary>The inside of the case.</summary>
    public Aabb Bounds { get; }

    /// <summary>The boxes of the parts.</summary>
    public IReadOnlyList<Aabb> Parts { get; }

    /// <summary>The cables to lay, in the order they are laid.</summary>
    public IReadOnlyList<Wire> Cables { get; }

    /// <summary>The scenario called <paramref name="name"/>; one that <c>extends</c> another has the other's parts and cables first.</summary>
    public static RouterWorld Load(string name)
    {
        using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "tests", "Core", "Cables", FileName)));
        var bounds = BoxOf(file.RootElement.GetProperty("case"));
        var parts = new List<Aabb>();
        var cables = new List<Wire>();
        Collect(file.RootElement.GetProperty("scenarios"), name, parts, cables);
        return new RouterWorld(bounds, parts, cables);
    }

    /// <summary>The request to lay <paramref name="wire"/> among <paramref name="laid"/>.</summary>
    public CableRequest Request(Wire wire, IReadOnlyList<LaidCable> laid)
    {
        ArgumentNullException.ThrowIfNull(wire);
        return new CableRequest(wire.From, wire.FromNormal, wire.To, wire.ToNormal, wire.Radius, Parts, laid, Bounds);
    }

    /// <summary>The work of laying the cables called <paramref name="names"/>, in that order, with none laid before: a job for each, of one run (two plugs).</summary>
    public CableWork Work(params string[] names) => new(
        [.. names.Select(name => Cables.Single(wire => wire.Name == name)).Select(wire => new CableJob(wire.Name, [new CableLeg(wire.From, wire.FromNormal, wire.To, wire.ToNormal)], wire.Radius))],
        Parts,
        [],
        Bounds);

    /// <summary>The request for the cable called <paramref name="name"/> with none laid.</summary>
    public CableRequest Alone(string name) => Request(Cables.Single(wire => wire.Name == name), []);

    /// <summary>Lays every cable one after another with <paramref name="router"/>, each round the ones laid before; throws naming the cable that has no route.</summary>
    public List<LaidCable> LayAll(ICableRouter router)
    {
        ArgumentNullException.ThrowIfNull(router);
        var laid = new List<LaidCable>();
        foreach (var wire in Cables)
        {
            var result = router.Route(Request(wire, laid));
            laid.Add(new LaidCable(result.Path ?? throw new InvalidOperationException($"no route for '{wire.Name}': {result.Reason}"), wire.Radius));
        }

        return laid;
    }

    private static void Collect(JsonElement scenarios, string name, List<Aabb> parts, List<Wire> cables)
    {
        var scenario = scenarios.GetProperty(name);
        if (scenario.TryGetProperty("extends", out var parent))
        {
            Collect(scenarios, parent.GetString()!, parts, cables);
        }

        parts.AddRange(scenario.GetProperty("parts").EnumerateArray().Select(BoxOf));
        cables.AddRange(scenario.GetProperty("cables").EnumerateArray().Select(wire => new Wire(
            wire.GetProperty("name").GetString()!,
            PointOf(wire.GetProperty("from")),
            PointOf(wire.GetProperty("fromNormal")),
            PointOf(wire.GetProperty("to")),
            PointOf(wire.GetProperty("toNormal")),
            wire.GetProperty("radius").GetSingle())));
    }

    private static Aabb BoxOf(JsonElement box) => new(PointOf(box.GetProperty("position")), PointOf(box.GetProperty("size")));

    private static Vector3 PointOf(JsonElement numbers)
    {
        var values = numbers.EnumerateArray().Select(number => number.GetSingle()).ToArray();
        return new Vector3(values[0], values[1], values[^1]);
    }
}
