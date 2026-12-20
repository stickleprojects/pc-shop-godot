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
/// The parts box on the bench (R6 to R9): shows one card model for each part the box holds, lying in it at the place
/// <see cref="PartsBoxLayout"/> works out, and says whether the pointer's ray meets the box (a card let go over it is dropped in). The models are
/// made on demand, under the box, and kept for the next part; the picker reads their triangles when one is made.
/// </summary>
public partial class PartsBoxView : Node
{
    /// <summary>The name of the floor mesh in the box model: the inside's footprint.</summary>
    public const string FloorName = "parts_box_floor";

    private readonly List<Node3D> _models = new();
    private PartsBox? _contents;
    private Node3D? _box;
    private PartPicker? _picker;
    private Part? _cardPart;
    private Aabb _bounds;
    private Aabb _inside;
    private Basis _cardBasis;
    private Aabb? _cardBox;

    /// <summary>The box's own model, with its bounds as the models give them.</summary>
    public Node3D Box => _box!;

    /// <summary>The box's bounds in its own frame: every mesh of its own, walls and floor, with no part lying in it.</summary>
    public Aabb Bounds => _bounds;

    /// <summary>The inside of the box in its own frame: the floor up to the wall tops.</summary>
    public Aabb Inside => _inside;

    /// <summary>The card models lying in the box now, in the order of the parts in <see cref="PartsBox"/>.</summary>
    public IReadOnlyList<Node3D> Cards => _models.Take(_contents!.Count).ToList();

    /// <summary>Gives the view what it works with (the bench does this when it is ready).</summary>
    /// <param name="contents">The box's contents, which the view shows.</param>
    /// <param name="box">The box's model on the stage.</param>
    /// <param name="cardBasis">How a card lies on the bench (the rest place's turn), in the world: parts lie in the box the same way.</param>
    /// <param name="picker">The picker, asked to read a model made on demand.</param>
    /// <param name="cardPart">The graphics card part, which the box's cards are made from.</param>
    public void Setup(PartsBox contents, Node3D box, Basis cardBasis, PartPicker picker, Part cardPart)
    {
        _contents = contents;
        _box = box;
        _picker = picker;
        _cardPart = cardPart;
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
        var count = _contents!.Count;
        return _models.Take(count).Select((model, index) => (model, index))
            .Where(pair => pair.model == part || pair.model.IsAncestorOf(part))
            .Select(pair => pair.index)
            .DefaultIfEmpty(-1)
            .First();
    }

    /// <summary>Lays one model for each part, where the layout says, and hides the models left over.</summary>
    public void Refresh()
    {
        var count = _contents!.Count;
        while (_models.Count < count)
        {
            var model = NewModel();
            _models.Add(model);
            _picker?.Learn(model);
        }

        var cardBox = count > 0 ? CardBox() : default;
        for (var i = 0; i < _models.Count; i++)
        {
            var model = _models[i];
            model.Visible = i < count;
            if (i >= count)
            {
                continue;
            }

            model.Transform = new Transform3D(_cardBasis, PartsBoxLayout.Place(i, count, _inside, cardBox));
            if (CardView.ScorchOf(model) is { } scorch)
            {
                scorch.Visible = _contents.At(i) is IIsaCard { LooksBurnt: true };
            }
        }
    }

    private Node3D NewModel()
    {
        var model = BenchProps.NewCard(_cardPart!, $"BoxCard{_models.Count + 1}");
        _box!.AddChild(model);
        model.Visible = false;
        return model;
    }

    // The box a card model fills, lying as it does in the box and with its origin at the box's origin: one for every card, as the models are alike.
    private Aabb CardBox()
    {
        if (_cardBox is { } known)
        {
            return known;
        }

        var model = _models[0];
        model.Transform = new Transform3D(_cardBasis, Vector3.Zero);
        var meshes = model.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().ToList();
        var box = meshes.Select(InBoxFrame).Aggregate((all, next) => all.Merge(next));
        _cardBox = box;
        return box;
    }

    // The meshes of the box's own model: everything under it that is not a card lying in it.
    private IEnumerable<MeshInstance3D> Meshes() =>
        _box!.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Where(mesh => !_models.Any(model => model.IsAncestorOf(mesh)));

    private Aabb InBoxFrame(MeshInstance3D mesh) => _box!.GlobalTransform.AffineInverse() * mesh.GlobalTransform * mesh.GetAabb();
}
