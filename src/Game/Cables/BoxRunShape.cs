using System;
using Godot;
using PcShop.Core.Cables;

namespace PcShop.Game.Cables;

/// <summary>
/// The straight pair's drawing of a run (change 0038, R7): a box for each straight stretch of the route (<see cref="CablePieces"/>), none cutting a corner of it; the outline clusters the boxes of a cable beyond its limit (<c>Outlines.MaxBoxes</c>).
/// A thin lead is a pixel or two wide at 640 by 480, so beside each of its boxes goes an invisible, fatter box of the same run that takes the pointer; a ribbon, being wide, needs none.
/// </summary>
public sealed class BoxRunShape : ICableShape
{
    /// <summary>Half the width of the invisible box that takes the pointer for a thin lead, in metres.</summary>
    public const float PickRadius = 0.004f;

    /// <summary>The meta key that marks a mesh as one that only takes the pointer: it is never tinted when the cable is highlighted.</summary>
    public const string PickKey = "pick_only";

    /// <summary>A run is drawn this much longer than its stretch, so the boxes of a bend overlap and leave no gap.</summary>
    public const float Overlap = 1.05f;

    // The middle of a stretch is half way between its ends; a box is as wide across as twice its pick radius.
    private const float Half = 0.5f;
    private const float PickWidth = PickRadius * 2;

    // A stretch shorter than this is a duplicate sample, not a piece.
    private const float ShortestPiece = 0.0001f;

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
        var thin = drawing.Width < PickWidth && drawing.Thickness >= drawing.Width * Half;
        var pieces = thin ? CablePieces.Lead(drawing.Path) : CablePieces.Ribbon(drawing.Path, drawing.StartAcross, drawing.EndAcross);
        foreach (var piece in pieces)
        {
            var length = piece.From.DistanceTo(piece.To);
            if (length < ShortestPiece)
            {
                continue;
            }

            var placing = PlaceOf(piece);
            parent.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(drawing.Width, drawing.Thickness, length * Overlap), Material = drawing.Material },
                Transform = placing,
            });
            if (thin)
            {
                var pick = new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(PickWidth, PickWidth, length * Overlap), Material = PickMaterial },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    Transform = placing,
                };
                pick.SetMeta(PickKey, true);
                parent.AddChild(pick);
            }
        }
    }

    /// <summary>The place of a box for <paramref name="piece"/>: its middle, its length along the piece and its width along the piece's way across.</summary>
    public static Transform3D PlaceOf(CablePiece piece)
    {
        var along = (piece.To - piece.From).Normalized();
        var up = piece.Across.Cross(along).Normalized();
        return new Transform3D(new Basis(piece.Across, up, -along), (piece.From + piece.To) * Half);
    }
}
