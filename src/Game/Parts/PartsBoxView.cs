using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Controller;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;
using PcShop.Game.Workbench;
using PcShop.Presentation;

namespace PcShop.Game.Parts;

/// <summary>
/// The parts box on the bench (R6 to R9): shows one model for each part the box holds (the model of that part's own kind, whichever card it is), lying in it at the place
/// <see cref="PartsBoxLayout"/> works out, and says whether the pointer's ray meets the box (a card let go over it is dropped in). The models are
/// made on demand, under the box, and kept for the next part of their model; the picker reads their triangles when one is made.
/// </summary>
public partial class PartsBoxView : Node
{
    /// <summary>The name of the floor mesh in the box model: the inside's footprint.</summary>
    public const string FloorName = "parts_box_floor";

    /// <summary>The share of the box's floor a part wider or deeper than the box is shrunk to, so a motherboard or a case lies in it whole (change 0036).</summary>
    public const float LargePartShare = 0.9f;

    // Every model made, with the model id it is of; the first of them are the ones lying in the box now.
    private readonly List<(string ModelId, Node3D Node)> _made = new();
    private readonly List<Node3D> _lying = new();
    private readonly Dictionary<string, Aabb> _partBoxes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> _shrinks = new(StringComparer.Ordinal);
    private PartsBox? _contents;
    private Node3D? _box;
    private PartPicker? _picker;
    private IReadOnlyDictionary<string, Part> _partsByModel = new Dictionary<string, Part>();
    private IReadOnlyDictionary<string, IReadOnlyList<BenchProps.StayingPart>> _staying = new Dictionary<string, IReadOnlyList<BenchProps.StayingPart>>();
    private Aabb _bounds;
    private Aabb _inside;
    private Basis _cardBasis;

    /// <summary>The box's own model, with its bounds as the models give them.</summary>
    public Node3D Box => _box!;

    /// <summary>The box's bounds in its own frame: every mesh of its own, walls and floor, with no part lying in it.</summary>
    public Aabb Bounds => _bounds;

    /// <summary>The inside of the box in its own frame: the floor up to the wall tops.</summary>
    public Aabb Inside => _inside;

    /// <summary>The models lying in the box now, in the order of the parts in <see cref="PartsBox"/>.</summary>
    public IReadOnlyList<Node3D> Cards => _lying.ToList();

    /// <summary>Gives the view what it works with (the bench does this when it is ready).</summary>
    /// <param name="contents">The box's contents, which the view shows.</param>
    /// <param name="box">The box's model on the stage.</param>
    /// <param name="cardBasis">How a card lies on the bench (the rest place's turn), in the world: parts lie in the box the same way.</param>
    /// <param name="picker">The picker, asked to read a model made on demand.</param>
    /// <param name="partsByModel">The part of each model id a part in the box can be of, which its model is made from.</param>
    /// <param name="staying">For each model id, the parts that stay on it (the processor and the memory on the board, the fan on the supply), drawn on its model in the box.</param>
    public void Setup(PartsBox contents, Node3D box, Basis cardBasis, PartPicker picker, IReadOnlyDictionary<string, Part> partsByModel, IReadOnlyDictionary<string, IReadOnlyList<BenchProps.StayingPart>> staying)
    {
        _staying = staying;
        _contents = contents;
        _box = box;
        _picker = picker;
        _partsByModel = partsByModel;
        _cardBasis = box.GlobalBasis.Inverse() * cardBasis.Orthonormalized();
        var meshes = Meshes().ToList();
        var floor = meshes.FirstOrDefault(mesh => mesh.Name == FloorName)
            ?? throw new InvalidOperationException($"the parts box model has no floor mesh '{FloorName}'");
        _bounds = meshes.Select(InBoxFrame).Aggregate((all, next) => all.Merge(next));
        _inside = PartsBoxLayout.Inside(InBoxFrame(floor), _bounds.End.Y);
        contents.Changed += Refresh;
        Refresh();
    }

    /// <summary>True when the ray from <paramref name="origin"/> along <paramref name="direction"/> (in the world) meets the box.</summary>
    public bool HitsRay(Vector3 origin, Vector3 direction)
    {
        var inverse = _box!.GlobalTransform.AffineInverse();
        return RayBox.Hits(inverse * origin, inverse.Basis * direction, _bounds);
    }

    /// <summary>Which part of the box <paramref name="part"/> (a picked node) is, or -1 when it is none of the cards lying in it.</summary>
    public int IndexOf(Node part)
    {
        return _lying.Select((model, index) => (model, index))
            .Where(pair => pair.model == part || pair.model.IsAncestorOf(part))
            .Select(pair => pair.index)
            .DefaultIfEmpty(-1)
            .First();
    }

    /// <summary>Lays one model for each part, where the layout says, and hides the models left over.</summary>
    public void Refresh()
    {
        var count = _contents!.Count;
        var free = _made.ToList();
        _lying.Clear();
        for (var i = 0; i < count; i++)
        {
            var part = _contents.At(i);
            var found = free.FindIndex(made => made.ModelId == part.ModelId);
            if (found < 0)
            {
                var model = NewModel(part.ModelId);
                _made.Add((part.ModelId, model));
                _picker?.Learn(model);
                free.Add((part.ModelId, model));
                found = free.Count - 1;
            }

            _lying.Add(free[found].Node);
            free.RemoveAt(found);
        }

        foreach (var (_, node) in free)
        {
            node.Visible = false;
        }

        for (var i = 0; i < count; i++)
        {
            var model = _lying[i];
            model.Visible = true;
            var modelId = _contents.At(i).ModelId;
            var lying = PartBox(modelId, model);
            var shrink = _shrinks[modelId];
            model.Transform = new Transform3D(_cardBasis.Scaled(Vector3.One * shrink), PartsBoxLayout.Place(i, count, _inside, new Aabb(lying.Position * shrink, lying.Size * shrink)));
            if (CardView.ScorchOf(model) is { } scorch)
            {
                scorch.Visible = _contents.At(i) is IIsaCard { LooksBurnt: true };
            }

            PartLook.ShowHeld(model, _contents.At(i));
        }
    }

    private Node3D NewModel(string modelId)
    {
        var part = _partsByModel.TryGetValue(modelId, out var known) ? known : throw new InvalidOperationException($"the parts box cannot show a part of the model '{modelId}'");
        var inside = part.Kind == DriveCage.KindId ? _partsByModel.Values.FirstOrDefault(other => other.Kind == HardDisk.KindId) : null;
        var model = BenchProps.NewCard(part, $"BoxPart{_made.Count + 1}", inside, _staying.GetValueOrDefault(modelId));
        _box!.AddChild(model);
        model.Visible = false;
        return model;
    }

    // The box a model fills, lying as it does in the box, full size, and with its origin at the box's origin: the same for every part of one model; a part larger than the box's floor is drawn shrunk (_shrinks).
    private Aabb PartBox(string modelId, Node3D model)
    {
        if (_partBoxes.TryGetValue(modelId, out var known))
        {
            return known;
        }

        model.Transform = new Transform3D(_cardBasis, Vector3.Zero);
        var meshes = model.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().ToList();
        var box = meshes.Select(InBoxFrame).Aggregate((all, next) => all.Merge(next));
        _partBoxes[modelId] = box;
        _shrinks[modelId] = Math.Min(1f, LargePartShare * Math.Min(_inside.Size.X / box.Size.X, _inside.Size.Z / box.Size.Z));
        return box;
    }

    // The meshes of the box's own model: everything under it that is not a card lying in it.
    private IEnumerable<MeshInstance3D> Meshes() =>
        _box!.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Where(mesh => !_made.Any(made => made.Node.IsAncestorOf(mesh)));

    private Aabb InBoxFrame(MeshInstance3D mesh) => _box!.GlobalTransform.AffineInverse() * mesh.GlobalTransform * mesh.GetAabb();
}
