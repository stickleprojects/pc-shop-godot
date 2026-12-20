using System.Collections.Generic;
using PcShop.Core.Parts;

namespace PcShop.Tests.Support;

/// <summary>
/// Every labelled part of the case and bench that is dressing (R3, AC7): named here by hand, not found by asking the hover rule,
/// so a test that walks it checks the rule instead of repeating it. A part added to a model must be added here, and a test fails until it is.
/// </summary>
public static class DressingParts
{
    /// <summary>One dressing part: its node's name in the scene and the name the game shows.</summary>
    /// <param name="Node">The node's name in the scene.</param>
    /// <param name="Label">The name the model gives it, which the hover shows.</param>
    public sealed record Part(string Node, string Label);

    /// <summary>The dressing parts, every one.</summary>
    public static readonly IReadOnlyList<Part> All = new[]
    {
        new Part("bay_525_upper", "Blank 5.25-inch cover"),
        new Part("bay_525_lower", "Blank 5.25-inch cover"),
        new Part("power_led", "Power LED"),
        new Part("hard_disk_led", "Hard disk LED"),
        new Part("key_lock", "Key lock"),
        new Part("reset_button", "Reset button"),
        new Part("turbo_button", "Turbo button"),
        new Part("front_vents", "Front vents"),
        new Part("psu_vents", "Power supply vents"),
        new Part("psu_sticker", "Rating sticker"),
        new Part("keyboard_socket", "Keyboard socket"),
        new Part("slot_covers", "Expansion slot covers"),
        new Part("card_connectors", "Card bracket connectors"),
        new Part("badge_386", "386 AT badge"),
        new Part("motherboard", "Motherboard"),
        new Part("isa_slot", "ISA slot"),
        new Part("cpu_socket", "CPU socket"),
        new Part("memory_sockets", "Memory sockets"),
        new Part("rom_chips", "ROM chips"),
        new Part("large_chip", "Support chip"),
        new Part("chip_column", "Support chips"),
        new Part("crystal", "Crystal"),
        new Part("capacitors_centre", "Capacitors"),
        new Part("capacitors_side", "More capacitors"),
        new Part("battery", "Battery"),
        new Part("keyboard_connector", "Keyboard connector"),
        new Part("power_connectors", "Power connectors"),
        new Part("speaker_header", "Speaker header"),
        new Part("cpu", "CPU"),
        new Part("memory", "Memory module"),
        new Part("power_supply", "Power supply"),
        new Part("power_supply_fan", "Power supply fan"),
        new Part("drive_cage", "Drive cage"),
        new Part("hard_disk", "Hard disk"),
        new Part("floppy_drive", "Floppy drive"),
        new Part("drive_controller_card", "Drive controller card"),
        new Part("power_cable", "Power cable"),
        new Part("monitor", "Monitor"),
        new Part("screen", "Screen"),
        new Part("monitor_light", "Monitor light"),
    };
}
