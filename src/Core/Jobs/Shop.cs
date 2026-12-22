using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Boot;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Jobs;

/// <summary>
/// The first job's whole state in one place (R1, R7, R10): the data it came from, the player's money, the one stock item,
/// the rest place, the parts box, the job and the machine, built from the data's power supply, drives and board with its cards. The game layer builds one
/// from <see cref="ShopData"/> and hands the parts to the views that show them.
/// </summary>
public sealed class Shop
{
    private readonly Dictionary<HandBackProblem, ReplyPicker> _replies;

    private Shop(ShopData data, double coverTravel, int coverScrews, double holdSeconds, Cabling cabling)
    {
        Data = data;
        Wallet = new Wallet(data.StartMoney);
        RestPlace = new RestPlace();
        Box = new PartsBox();
        Stock = new Stock(data.Card.Name, data.Card.Price, Wallet, RestPlace, data.Parts.Ids);
        Job = new Job(data.Pay, data.Criteria);
        _replies = data.NotDoneReplies.ToDictionary(entry => entry.Key, entry => new ReplyPicker(entry.Value, new Random()));
        var supplyPart = data.Parts.SupplyPart;
        var boardPart = data.Parts.BoardPart;
        var casePart = data.Parts.CasePart;
        var ids = data.Parts.Ids;
        var supply = data.Parts.HasPowerSupply ? NewSupply(data, supplyPart, ids) : null;
        var board = data.Parts.Board is null ? null : new Motherboard(data.Parts.Board, data.Machine.StartUpSeconds) { Unit = ids.Next(), ModelId = boardPart?.Id ?? Motherboard.ModelOfShipped, Fits = boardPart?.Fits ?? Motherboard.SlotKind };
        // each machine has drives of its own: what is plugged in them is its own
        var chassis = new Chassis.Chassis(coverTravel, coverScrews, holdSeconds, supply, board, data.Parts.Bays is null ? [.. data.Parts.Drives.Select(drive => drive.Fresh())] : null, data.Parts.Bays is null ? [.. data.Parts.Floppies.Select(drive => drive.Fresh())] : null, data.Parts.Bays?.Select(bay => bay with { Part = FreshPart(bay.Part) }).ToList())
        {
            Unit = ids.Next(),
            ModelId = casePart?.Id ?? Chassis.Chassis.ModelOfShipped,
            Fits = casePart?.Fits ?? Chassis.Chassis.DeskTakes,
        };
        if (supplyPart is { Screws: > 0 } && supply is not null)
        {
            chassis.AddScrews(Chassis.Chassis.SupplyPlace, supplyPart.Screws);
        }

        if (boardPart is { Screws: > 0 } && board is not null)
        {
            chassis.AddScrews(Chassis.Chassis.BoardPlace, boardPart.Screws);
        }

        if (boardPart is not null)
        {
            chassis.AddInTheWay(Chassis.Chassis.BoardPlace, boardPart.WayKinds);
        }

        if (supplyPart is not null)
        {
            chassis.AddInTheWay(Chassis.Chassis.SupplyPlace, supplyPart.WayKinds);
        }

        foreach (var connector in data.Parts.Board?.Cards.Keys ?? [])
        {
            chassis.AddBracketScrew(connector);
        }

        foreach (var plan in data.Parts.Screws ?? [])
        {
            chassis.AddScrews(new Chassis.Place(plan.Takes, plan.Point, plan.Within), plan.Count);
        }

        if (cabling.CablesPresent)
        {
            chassis.Wire(cabling.Types, data.Machine.LooseCables);
        }

        Machine = new Machine(chassis);
        if (data.Machine.StartsApart)
        {
            TakeApart(holdSeconds);
        }
    }

    // A job that starts taken apart (R21): every part comes out through the chassis, in a sequence it allows (the cards, what is in the cage, the drives and the cage, the supply, the board,
    // the case), with its screws undone first, and goes into the bin with the place it was in. The cover is off first. The same take-out the player does, so no part is fitted or lost another way.
    private void TakeApart(double holdSeconds)
    {
        var chassis = Machine.Chassis;
        foreach (var screw in chassis.CoverScrews)
        {
            screw.Hold(holdSeconds);
        }

        chassis.DragCover(chassis.Cover.Travel);
        foreach (var cable in chassis.Cables)
        {
            chassis.RemoveCable(cable);
        }

        var fitted = chassis.FittedPlaces().ToList();
        var takeOutSequence = fitted.Where(place => place.Takes == Motherboard.IsaTakes)
            .Concat(fitted.Where(place => place.Within is not null))
            .Concat(fitted.Where(place => place.Within is null && place.Takes.StartsWith("drive", StringComparison.Ordinal)))
            .Concat(fitted.Where(place => place == Chassis.Chassis.SupplyPlace))
            .Concat(fitted.Where(place => place == Chassis.Chassis.BoardPlace))
            .Append(Chassis.Chassis.DeskPlace);
        foreach (var place in takeOutSequence)
        {
            foreach (var screw in ScrewsOf(chassis, place))
            {
                screw.Hold(holdSeconds);
            }

            var refusal = chassis.TakeOut(place, out var part);
            Box.Put(refusal is null ? part! : throw new InvalidOperationException($"the job starts taken apart, and a part will not come out of '{place.Point}': {refusal.Value.Reason()}"), place);
        }
    }

    private static IReadOnlyList<ScrewState> ScrewsOf(Chassis.Chassis chassis, Place place) =>
        place.Takes == Motherboard.IsaTakes ? [chassis.BracketScrew(place.Point)] : chassis.ScrewedPlaces.Contains(place) ? chassis.ScrewsOf(place) : [];

    // A drive, or a cage with its drives, with connectors of its own, all empty: two machines made from the same data share no plug (change 0038).
    private static IPart? FreshPart(IPart? part)
    {
        switch (part)
        {
            case HardDisk disk:
                return disk.Fresh();
            case FloppyDrive floppy:
                return floppy.Fresh();
            case DriveCage cage:
                var copy = new DriveCage(cage.Unit, cage.ModelId, cage.Fits, cage.Slots);
                foreach (var slot in cage.Slots.Where(slot => cage.In(slot.Point) is not null))
                {
                    copy.TryHold(slot.Point, FreshPart(cage.In(slot.Point))!);
                }

                return copy;
            default:
                return part;
        }
    }

    private static PowerSupply NewSupply(ShopData data, Part? part, UnitIds ids) =>
        new(data.Parts.FanId, pluggedIn: data.Machine.MainsPluggedIn, connectors: data.Parts.SupplyConnectors) { Unit = ids.Next(), ModelId = part?.Id ?? PowerSupply.ModelOfShipped, Fits = part?.Fits ?? PowerSupply.SlotKind };

    /// <summary>What the shop was built from.</summary>
    public ShopData Data { get; }

    /// <summary>The player's money.</summary>
    public Wallet Wallet { get; }

    /// <summary>The rest place on the bench.</summary>
    public RestPlace RestPlace { get; }

    /// <summary>The parts box on the bench: where a removed part goes.</summary>
    public PartsBox Box { get; }

    /// <summary>The stock panel's one item.</summary>
    public Stock Stock { get; }

    /// <summary>The one job on the ticket.</summary>
    public Job Job { get; }

    /// <summary>What the customer says now about a machine handed back with <paramref name="problem"/>.</summary>
    public string ReplyTo(HandBackProblem problem) => _replies[problem].Next();

    /// <summary>The machine the job brings, with the card the data fits.</summary>
    public Machine Machine { get; }

    /// <summary>
    /// A shop in its starting state: the job on offer, the money at its start, the machine as it comes in. What the models and the project setting say about the chassis
    /// comes in from the game: the cover's travel (<paramref name="coverTravel"/>, metres), how many screw points hold it (<paramref name="coverScrews"/>)
    /// and how long a screw is held to undo it (<paramref name="holdSeconds"/>). <paramref name="cabling"/> says whether the machine has cables at the hint level and which types
    /// (change 0038); left out, it has none and a fitted part counts as connected, as before.
    /// </summary>
    public static Shop Open(ShopData data, double coverTravel, int coverScrews, double holdSeconds, Cabling? cabling = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new Shop(data, coverTravel, coverScrews, holdSeconds, cabling ?? Cabling.None);
    }
}
