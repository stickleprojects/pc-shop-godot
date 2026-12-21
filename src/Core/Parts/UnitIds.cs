using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>Hands out the hidden ids of the parts of one shop (<see cref="UnitId"/>): a counter, so a test that starts it at a known number gets known ids.</summary>
public sealed class UnitIds
{
    private int _last;

    /// <summary>An allocator whose first id is <paramref name="first"/>.</summary>
    public UnitIds(int first = 1)
    {
        _last = first - 1;
    }

    /// <summary>A new id, never given before by this allocator.</summary>
    public UnitId Next() => new(++_last);
}
