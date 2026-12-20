namespace PcShop.Core.Jobs;

/// <summary>What the ticket shows beside a criterion: the result of the last press of Hand back, never a live one.</summary>
public enum CriterionMark
{
    /// <summary>Hand back has not been pressed yet: an empty box.</summary>
    NotChecked,

    /// <summary>Met at the last press: a tick.</summary>
    Met,

    /// <summary>Not met at the last press: a cross.</summary>
    NotMet,
}
