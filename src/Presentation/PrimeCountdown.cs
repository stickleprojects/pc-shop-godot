namespace PcShop.Presentation;

/// <summary>
/// The load frames of the part picker: for the first few frames every mesh is drawn with the highlight
/// overlay, so the shader programs compile while the scene is loading (the Compatibility renderer builds a
/// program in the first frame that draws it), not on the first hover. This counts those frames. A
/// countdown that has not begun is done.
/// </summary>
public sealed class PrimeCountdown
{
    /// <summary>How many frames the highlight overlay is drawn on every mesh: enough that every shader program has been compiled by a frame that drew it before the first hover.</summary>
    public const int Frames = 3;

    private int _left;

    /// <summary>True when no priming frames are left (or none were begun).</summary>
    public bool IsDone => _left <= 0;

    /// <summary>How many priming frames are left.</summary>
    public int Left => _left;

    /// <summary>Starts counting <see cref="Frames"/> frames.</summary>
    public void Begin() => _left = Frames;

    /// <summary>
    /// Counts one frame. True when this frame was the last, so the overlay must come off now. Does nothing
    /// (false) when the countdown is done.
    /// </summary>
    public bool Tick()
    {
        if (IsDone)
        {
            return false;
        }

        _left--;
        return IsDone;
    }

    /// <summary>Ends the countdown early (a pick was asked for before the frames ran out).</summary>
    public void Finish() => _left = 0;
}
