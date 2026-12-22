using System.Collections.Generic;
using Godot;

namespace PcShop.Core.Cables;

/// <summary>The answer of a router (change 0038): a route, or no route and the reason. It holds its own reason, so that two routings at once on two threads cannot mix them up.</summary>
public sealed record RouteResult
{
    private RouteResult(IReadOnlyList<Vector3>? path, string reason)
    {
        Path = path;
        Reason = reason;
    }

    /// <summary>The route as samples from the request's start to its end; null when there is none.</summary>
    public IReadOnlyList<Vector3>? Path { get; }

    /// <summary>Why there is no route; empty when there is one.</summary>
    public string Reason { get; }

    /// <summary>True when the route was found.</summary>
    public bool Found => Path is not null;

    /// <summary>A route.</summary>
    public static RouteResult Of(IReadOnlyList<Vector3> path) => new(path, "");

    /// <summary>No route, for <paramref name="reason"/>.</summary>
    public static RouteResult None(string reason) => new(null, reason);
}
