using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// Puts the parts the job names into the machine's case: each part's model is loaded from its own folder and stands at the slot point it is
/// fitted to, with the slot point's own transform. Core decides what fits where (<see cref="SlotFit"/>) and whether a model has the slots its data says
/// (<see cref="SlotPoints"/>); this class only asks and places. It holds nothing about a part: each time the main scene starts, it builds the machine
/// again from what the data says.
/// </summary>
public static class MachineAssembly
{
    /// <summary>The model file in a part's folder.</summary>
    public const string ModelFile = "model.glb";

    /// <summary>The path of a part's model.</summary>
    public static string ModelPath(string partId) => $"{ShopLoader.PartsRoot}/{partId}/{ModelFile}";

    /// <summary>
    /// Fits every part of the job into its slot of <paramref name="caseBody"/>, and the parts in each part's own slots into it, the same way at every depth.
    /// Throws, naming the part and the slot, when the case's model has no point for a slot its data declares, when a part does not fit its slot, when a part's
    /// model lacks a slot its data lists or has a slot point its data does not list: the game cannot start without them.
    /// </summary>
    /// <param name="caseBody">The case's own node, whose model holds the slot points.</param>
    /// <param name="data">The job's data, which names the parts and their slots.</param>
    /// <returns>The parts' nodes, each before the parts in its own slots, in the order of the job.</returns>
    public static IReadOnlyList<Node3D> Place(Node3D caseBody, ShopData data)
    {
        ArgumentNullException.ThrowIfNull(caseBody);
        ArgumentNullException.ThrowIfNull(data);
        var caseModel = data.CaseModel;
        var casePart = data.Parts.Build.Part;
        var slots = casePart.Slots.Select(slot => slot.Point).ToList();
        Require(SlotPoints.MissingFromModel(casePart.Id, slots, PointNames(caseBody)));
        var placed = new List<Node3D>();
        Fit(caseBody, caseModel.Slots, data.Parts.Build.Parts, placed);
        return placed;
    }

    // The one place a part is put in a slot: asks SlotFit whether the slot takes it, loads its model, checks the model against the part's data and stands it at
    // the slot's point; then does the same for the parts in the part's own slots, with the part's node as the owner.
    private static void Fit(Node3D owner, IReadOnlyDictionary<string, string> takes, IEnumerable<FittedPart> parts, List<Node3D> placed)
    {
        foreach (var fitted in parts)
        {
            var part = fitted.Part;
            Require(Refusal(takes, fitted));
            var node = Instantiate(part);
            node.Name = part.Id.Replace(PartId.Separator, '_');
            var slots = part.Slots.Select(slot => slot.Point).ToList();
            Require(SlotPoints.MissingFromModel(part.Id, slots, PointNames(node)) ?? SlotPoints.MissingFromData(part.Id, slots, PointNames(node)));
            var point = owner.FindChild(ModelNames.ToGodotName(fitted.Slot), true, false) as Node3D
                ?? throw new InvalidOperationException($"{part.Id}: the model it goes in has no point '{fitted.Slot}'");
            point.AddChild(node);
            placed.Add(node);
            Fit(node, part.Slots.ToDictionary(slot => slot.Point, slot => slot.Takes), fitted.Parts, placed);
        }
    }

    // Why the part does not go in its slot, or null when it does: the owner has no such slot, or the slot does not take it.
    private static string? Refusal(IReadOnlyDictionary<string, string> takes, FittedPart fitted)
    {
        if (!takes.TryGetValue(fitted.Slot, out var kind))
        {
            return $"{fitted.Part.Id}: there is no slot '{fitted.Slot}' to put it in";
        }

        return SlotFit.Refusal(kind, fitted.Part) is { } refusal ? $"{fitted.Part.Id}: {refusal}" : null;
    }

    // The part's model, loaded from its folder; an id with no model is an error that names the part.
    private static Node3D Instantiate(Part part)
    {
        var path = ModelPath(part.Id);
        var scene = ResourceLoader.Exists(path) ? GD.Load<PackedScene>(path) : null;
        return scene?.Instantiate<Node3D>() ?? throw new InvalidOperationException($"{part.Id}: there is no model at '{path}'");
    }

    // The names of every node under a model: the slot points among them are the ones that start with the slot prefix.
    private static IEnumerable<string> PointNames(Node root) =>
        root.FindChildren("*", string.Empty, true, false).Select(node => node.Name.ToString());

    private static void Require(string? problem)
    {
        if (problem is not null)
        {
            throw new InvalidOperationException(problem);
        }
    }
}
