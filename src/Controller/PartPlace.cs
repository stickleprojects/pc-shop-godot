namespace PcShop.Controller;

/// <summary>Where a part is when the hand picks it up (0018): the place it goes back to when it is put down.</summary>
public enum PartPlace
{
    /// <summary>Seated in its slot in the machine.</summary>
    Fitted,

    /// <summary>Loose on the bench.</summary>
    Bench,

    /// <summary>Loose in the parts box.</summary>
    Box,
}
