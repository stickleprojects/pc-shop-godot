using System;
using Godot;

namespace PcShop.Game.Cables;

/// <summary>
/// The straight pair's drawing of a run (change 0038, R7): a few boxes along the centre line, each as long as a stretch of the samples, so a cable stays inside the outline's box limit (<c>Outlines.MaxBoxes</c>).
/// A thin lead is a pixel or two wide at 640 by 480, so beside each of its boxes goes an invisible, fatter box of the same run that takes the pointer; a ribbon, being wide, needs none.
/// </summary>
public sealed class BoxRunShape : ICableShape
{
    /// <summary>How many boxes a lead is drawn in, about: few enough that a hover outlines the cable and not what lies near it.</summary>
    public const float PiecesOfLead = 7f;

    /// <summary>How many boxes a ribbon is drawn in, about.</summary>
    public const float PiecesOfRibbon = 12f;

    /// <summary>Half the width of the invisible box that takes the pointer for a thin lead, in metres.</summary>
    public const float PickRadius = 0.004f;

    /// <summary>A run is drawn this much longer than its stretch, so the boxes of a bend overlap and leave no gap.</summary>
    public const float Overlap = 1.05f;

    // The middle of a stretch is half way between its ends; a box is as wide across as twice its pick radius.
    private const float Half = 0.5f;
    private const float PickWidth = PickRadius * 2;

    // A stretch shorter than this is a duplicate sample, not a piece.
    private const float ShortestPiece = 0.0001f;

    // A run that points nearly straight up or down has no sideways to turn about: its boxes are turned about the side instead.
    private const float SteepRun = 0.95f;

    // The boxes of every run pair, one run's pieces being at least this many samples long.
    private const int FewestSamplesPerPiece = 2;

    private static readonly StandardMaterial3D PickMaterial = new()
    {
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        AlbedoColor = new Color(1, 1, 1, 0),
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
    };

    /// <inheritdoc />
    public void Build(Node3D parent, CableDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(drawing);
        var path = drawing.Path;
        var thin = drawing.Width < PickWidth && drawing.Thickness >= drawing.Width * Half;
        var every = Mathf.Max(FewestSamplesPerPiece, Mathf.CeilToInt(path.Count / (thin ? PiecesOfLead : PiecesOfRibbon)));
        for (var index = 0; index + every < path.Count + every - 1; index += every)
        {
            var from = path[index];
            var to = path[Mathf.Min(index + every, path.Count - 1)];
            var length = from.DistanceTo(to);
            if (length < ShortestPiece)
            {
                continue;
            }

            var placing = PlaceOf(from, to);
            parent.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(drawing.Width, drawing.Thickness, length * Overlap), Material = drawing.Material },
                Transform = placing,
            });
            if (thin)
            {
                parent.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(PickWidth, PickWidth, length * Overlap), Material = PickMaterial },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    Transform = placing,
                });
            }
        }
    }

    /// <summary>The place of a box along the run from <paramref name="from"/> to <paramref name="to"/>: its middle, with its length along the run.</summary>
    public static Transform3D PlaceOf(Vector3 from, Vector3 to)
    {
        var along = (to - from).Normalized();
        var up = Mathf.Abs(along.Y) > SteepRun ? Vector3.Right : Vector3.Up;
        return new Transform3D(Basis.LookingAt(along, up), (from + to) * Half);
    }
}
