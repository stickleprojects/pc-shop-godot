using System;
using PcShop.Domain.Boot;
using PcShop.Domain.Parts;

namespace PcShop.Core.Boot;

/// <summary>The machine's power supply (change 0032): it has the mains inlet, gives power while the cable is in it, and its fan turns or does not. It is a part with a hidden id (change 0036), held in the case by screws, and its fan stays on it.</summary>
public sealed class PowerSupply : IPowerSupply, IPart
{
    /// <summary>The kind of part that is a power supply, as the part ids name it (<c>base/power-supply/abc1</c>).</summary>
    public const string KindId = "power-supply";

    /// <summary>The kind of slot a power supply fits, as its data names it.</summary>
    public const string SlotKind = "power-supply";

    /// <summary>The model of the power supply the game ships.</summary>
    public const string ModelOfShipped = "base/power-supply/abc1";

    /// <summary>A supply with the fan part <paramref name="fanId"/> in it (<c>base/fan/f80</c>; null for a supply with no fan, whose fan never turns), its cable in (<paramref name="pluggedIn"/>) or not.</summary>
    public PowerSupply(string? fanId, bool fanWorks = true, bool pluggedIn = true)
    {
        if (fanId is not null)
        {
            ArgumentException.ThrowIfNullOrEmpty(fanId);
        }

        FanId = fanId;
        FanWorks = fanId is not null && fanWorks;
        IsPluggedIn = pluggedIn;
    }

    /// <inheritdoc/>
    public required UnitId Unit { get; init; }

    /// <inheritdoc/>
    public string ModelId { get; init; } = ModelOfShipped;

    /// <inheritdoc/>
    public string? Fits { get; init; } = SlotKind;

    /// <summary>Raised after the cable goes in or comes out.</summary>
    public event Action? Changed;

    /// <summary>Which fan the power supply has: the id of the fan part fitted in it, or null for none.</summary>
    public string? FanId { get; }

    /// <summary>True when the fan turns. Always true in the shop's machine for now; nothing breaks it yet.</summary>
    public bool FanWorks { get; }

    /// <inheritdoc/>
    public bool IsPluggedIn { get; private set; }

    /// <inheritdoc/>
    public bool HasPower => IsPluggedIn;

    /// <inheritdoc/>
    public void PlugIn() => SetPluggedIn(true);

    /// <inheritdoc/>
    public void Unplug() => SetPluggedIn(false);

    private void SetPluggedIn(bool pluggedIn)
    {
        if (IsPluggedIn == pluggedIn)
        {
            return;
        }

        IsPluggedIn = pluggedIn;
        Changed?.Invoke();
    }
}
