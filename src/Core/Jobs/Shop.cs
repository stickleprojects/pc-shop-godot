using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Boot;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;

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
        Stock = new Stock(data.Card.Name, data.Card.Price, Wallet, RestPlace);
        Job = new Job(data.Pay, data.Criteria);
        _replies = data.NotDoneReplies.ToDictionary(entry => entry.Key, entry => new ReplyPicker(entry.Value, new Random()));
        var supply = data.Parts.HasPowerSupply ? new PowerSupply(data.Parts.FanId, pluggedIn: data.Machine.MainsPluggedIn, connectors: data.Parts.SupplyConnectors) : null;
        var board = data.Parts.Board is null ? null : new Motherboard(data.Parts.Board, data.Machine.StartUpSeconds);
        // each machine has drives of its own: what is plugged in them is its own
        var chassis = new Chassis.Chassis(coverTravel, coverScrews, holdSeconds, supply, board, [.. data.Parts.Drives.Select(drive => drive.Fresh())], [.. data.Parts.Floppies.Select(drive => drive.Fresh())]);
        if (cabling.Settings.CablesPresent)
        {
            chassis.Wire(cabling.Types, data.Machine.LooseCables);
        }

        if (board is not null && data.Parts.CardConnector is { } connector)
        {
            chassis.AddBracketScrew(connector);
        }
        Machine = new Machine(chassis);
    }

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
