using System;
using System.Collections.Generic;
using Godot;

namespace PcShop.Core.Cables;

/// <summary>One straight stretch a cable is drawn as (change 0038): a box from <paramref name="From"/> to <paramref name="To"/> whose width runs along <paramref name="Across"/> (a unit vector at right angles to the stretch).</summary>
public readonly record struct CablePiece(Vector3 From, Vector3 To, Vector3 Across);

/// <summary>What a laid cable is drawn as: the straight stretches the game turns into boxes. Plain geometry on Godot's value types, so that the rules a drawn cable must keep are tested here.</summary>
public static class CablePieces
{
    private const float SteepRun = 0.95f;
    private const int FewestSamplesPerPiece = 2;
    private const float PiecesOfLead = 7f;
    private const float PiecesOfRibbon = 12f;

    /// <summary>The way across a plug block pointing along <paramref name="normal"/> (out of its connector): the block's width, which a ribbon leaves the plug across.</summary>
    public static Vector3 PlugAcross(Vector3 normal) => Basis.LookingAt(-normal, Math.Abs(normal.Y) > SteepRun ? Vector3.Right : Vector3.Up).X;

    /// <summary>The pieces of a round lead along <paramref name="path"/>.</summary>
    public static IReadOnlyList<CablePiece> Lead(IReadOnlyList<Vector3> path) => Chunked(path, PiecesOfLead);

    /// <summary>The pieces of a flat ribbon along <paramref name="path"/>, whose ends lie across <paramref name="startAcross"/> and <paramref name="endAcross"/>.</summary>
    public static IReadOnlyList<CablePiece> Ribbon(IReadOnlyList<Vector3> path, Vector3 startAcross, Vector3 endAcross) => Chunked(path, PiecesOfRibbon);

    private static List<CablePiece> Chunked(IReadOnlyList<Vector3> path, float pieces)
    {
        ArgumentNullException.ThrowIfNull(path);
        var result = new List<CablePiece>();
        var every = Math.Max(FewestSamplesPerPiece, Mathf.CeilToInt(path.Count / pieces));
        for (var index = 0; index + every < path.Count + every - 1; index += every)
        {
            var from = path[index];
            var to = path[Math.Min(index + every, path.Count - 1)];
            if (from.DistanceTo(to) > 0)
            {
                var along = (to - from).Normalized();
                result.Add(new CablePiece(from, to, Basis.LookingAt(along, Math.Abs(along.Y) > SteepRun ? Vector3.Right : Vector3.Up).X));
            }
        }

        return result;
    }
}
