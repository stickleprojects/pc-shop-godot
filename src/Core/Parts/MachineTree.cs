using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>
/// The machine as it stands now, as the tree of parts the machine check reads (change 0036, AC19): the case with what is fitted in it, read from the chassis, the board, the
/// supply and the cage, which own the places. Nothing is stored; each call reads them again, so a machine rebuilt by hand is checked as it was rebuilt.
/// </summary>
public static class MachineTree
{
    /// <summary>The tree of <paramref name="chassis"/>'s fitted parts, each looked up in <paramref name="catalogue"/> by its model id; null when the case is not on the desk.</summary>
    /// <exception cref="InvalidOperationException">A fitted part's model is not in the catalogue.</exception>
    public static FittedPart? Of(Chassis.Chassis chassis, PartCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(chassis);
        ArgumentNullException.ThrowIfNull(catalogue);
        if (!chassis.IsOnDesk)
        {
            return null;
        }

        Part Find(string id) => catalogue.Find(id) is { IsValid: true } found ? found.Value : throw new InvalidOperationException($"the catalogue has no part '{id}'");
        FittedPart Node(string id, string slot, params FittedPart[] inside) => new(Find(id), slot, inside, []);

        var top = new List<FittedPart>();
        if (chassis.Motherboard is { } board)
        {
            var onBoard = board.Sockets.Where(socket => board.PartIn(socket) is not null).Select(socket => Node(board.PartIn(socket)!, socket))
                .Concat(board.IsaConnectors.Where(point => board.CardIn(point) is not null).Select(point => Node(board.CardIn(point)!.ModelId, point)));
            top.Add(Node(board.ModelId, Chassis.Chassis.BoardPoint, [.. onBoard]));
        }

        if (chassis.PowerSupply is { } supply)
        {
            top.Add(supply.FanId is null ? Node(supply.ModelId, Chassis.Chassis.SupplyPoint) : Node(supply.ModelId, Chassis.Chassis.SupplyPoint, Node(supply.FanId, Chassis.Chassis.FanPoint)));
        }

        foreach (var place in chassis.FittedPlaces().Where(place => place.Within is null && place.Takes.StartsWith("drive", StringComparison.Ordinal)))
        {
            var part = chassis.PartAt(place)!;
            var inside = part is DriveCage cage ? cage.Slots.Where(slot => cage.In(slot.Point) is not null).Select(slot => Node(cage.In(slot.Point)!.ModelId, slot.Point)).ToArray() : [];
            top.Add(Node(part.ModelId, place.Point, inside));
        }

        return new FittedPart(Find(chassis.ModelId), string.Empty, top, []);
    }
}
