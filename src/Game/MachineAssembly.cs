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
    /// Fits every part of the job into its slot of <paramref name="caseBody"/>. Throws, naming the part and the slot, when the case's model has no point for a
    /// slot its data declares, when a part does not fit its slot or when its model has a slot point its data does not declare: the game cannot start without them.
    /// </summary>
    /// <param name="caseBody">The case's own node, whose model holds the slot points.</param>
    /// <param name="data">The job's data, which names the parts and their slots.</param>
    /// <returns>The parts' nodes, in the order of the job.</returns>
    public static IReadOnlyList<Node3D> Place(Node3D caseBody, ShopData data)
    {
        ArgumentNullException.ThrowIfNull(caseBody);
        ArgumentNullException.ThrowIfNull(data);
        var caseModel = data.CaseModel;
        Require(SlotPoints.MissingFromModel(data.Machine.CaseId, caseModel.Slots.Keys, PointNames(caseBody)));
        var placed = new List<Node3D>();
        foreach (var fitted in data.Parts.FittedParts)
        {
            Require(SlotFit.Refusal(caseModel.Slots[fitted.Slot], fitted.Part) is { } refusal ? $"{fitted.Part.Id}: {refusal}" : null);
            var node = Instantiate(fitted.Part);
            node.Name = fitted.Part.Id.Replace(PartId.Separator, '_');
            Require(SlotPoints.MissingFromData(fitted.Part.Id, [], PointNames(node)));
            var point = (Node3D)caseBody.FindChild(ModelNames.ToGodotName(fitted.Slot), true, false);
            point.AddChild(node);
            placed.Add(node);
        }

        return placed;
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
