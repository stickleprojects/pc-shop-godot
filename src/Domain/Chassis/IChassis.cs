namespace PcShop.Domain.Chassis;

/// <summary>
/// The case as the rules see it (change 0032): it owns the cover and its screws, the card bracket screws among them, and answers what they
/// allow. It is called a chassis because <c>case</c> is a keyword.
/// </summary>
public interface IChassis
{
    /// <summary>True while at least one cover screw is in, which holds the cover on. A bracket screw does not.</summary>
    bool CoverLocked { get; }

    /// <summary>True when the cover is fully on the case.</summary>
    bool CoverClosed { get; }

    /// <summary>How many of the cover's screws are in.</summary>
    int CoverScrewsIn { get; }

    /// <summary>How many cover screws the case has.</summary>
    int CoverScrewCount { get; }

    /// <summary>True while every screw of the case is in, the bracket screws included.</summary>
    bool AllScrewsIn { get; }

    /// <summary>Whether the inside can be reached: only with the cover off. Null when it can, else why not.</summary>
    Refusal? Reach();

    /// <summary>Whether the card at <paramref name="connector"/> is screwed in: null when it is, else why not.</summary>
    Refusal? Secure(string connector);
}
