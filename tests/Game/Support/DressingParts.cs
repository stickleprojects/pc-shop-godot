using System.Collections.Generic;
using PcShop.Core;

namespace PcShop.Tests;

/// <summary>
/// Every labelled part of the case and bench that is dressing (R3, AC7): named here by hand, not found by asking the hover rule,
/// so a test that walks it checks the rule instead of repeating it. A part added to a model must be added here, and a test fails until it is.
/// </summary>
internal static class DressingParts
{
    /// <summary>One dressing part: its node's name in the scene, the name the game shows, and whether the cover must be off and the card out to see it.</summary>
    /// <param name="Node">The node's name in the scene.</param>
    /// <param name="Label">The name the model gives it, which the hover shows.</param>
    /// <param name="Inside">True when the part is inside the case, seen only with the cover off and the slot empty.</param>
    internal sealed record Part(string Node, string Label, bool Inside = false);

    /// <summary>The dressing parts, every one.</summary>
    public static readonly IReadOnlyList<Part> All = new[]
    {
        new Part("bay_525_upper", "5.25-inch drive bay"),
        new Part("bay_525_lower", "5.25-inch drive bay"),
        new Part("bay_35", "3.5-inch drive bay"),
        new Part("leds", "LEDs"),
        new Part("key_lock", "Key lock"),
        new Part("reset_button", "Reset button"),
        new Part("turbo_button", "Turbo button"),
        new Part("front_vents", "Front vents"),
        new Part("psu_fan_grille", "Power supply fan"),
        new Part("psu_vents", "Power supply vents"),
        new Part("psu_sticker", "Rating sticker"),
        new Part("keyboard_socket", "Keyboard socket"),
        new Part("slot_covers", "Expansion slot covers"),
        new Part("card_connectors", "Card bracket connectors"),
        new Part("badge_386", "386 AT badge"),
        new Part("isa_slot", "ISA slot", Inside: true),
        new Part("monitor", "Monitor"),
        new Part("screen", "Screen"),
    };
}
