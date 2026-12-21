namespace PcShop.Core.Cables;

/// <summary>
/// Lays one cable (change 0038, R8): round the parts and the cables already laid, which never move, so that laying a cable never changes another. An implementation holds no node and no
/// state between calls, so it can run off the main thread; the same request gives the same route there as on the main thread.
/// </summary>
public interface ICableRouter
{
    /// <summary>The route for <paramref name="request"/>, or no route with the reason.</summary>
    RouteResult Route(CableRequest request);
}
