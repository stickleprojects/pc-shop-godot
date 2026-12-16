using System;
using System.Collections.Generic;
using System.Linq;

namespace PcShop.Core;

/// <summary>
/// The first job's whole state in one place (R1, R7, R10): the data it came from, the player's money, the one stock item,
/// the rest place, the parts box, the job and the machine, which starts with the dead card fitted. The game layer builds one
/// from <see cref="ShopData"/> and hands the parts to the views that show them.
/// </summary>
public sealed class Shop
{
    // The size of the disk in the shipped start-up text ("Fixed disk 0 ... 40 MB"); M2 reads it from the data's drive list instead.
    private const int InterimDiskMegabytes = 40;

    private readonly Dictionary<HandBackProblem, ReplyPicker> _replies;

    private Shop(ShopData data)
    {
        Data = data;
        Wallet = new Wallet(data.StartMoney);
        RestPlace = new RestPlace();
        Box = new PartsBox();
        Stock = new Stock(data.Card.Name, data.Card.Price, Wallet, RestPlace);
        Job = new Job(data.Pay, data.Criteria);
        _replies = data.NotDoneReplies.ToDictionary(entry => entry.Key, entry => new ReplyPicker(entry.Value, new Random()));
        // Interim until the data names the power supply, drives and card (M2): the fan is the data's, the disk is the one the start-up text names.
        Machine = new Machine(new PowerSupply(data.Machine.FanId), Card.DeadVga, [new HardDisk(InterimDiskMegabytes)], data.Machine.StartUpSeconds);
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

    /// <summary>The machine the job brings, with its dead video card fitted.</summary>
    public Machine Machine { get; }

    /// <summary>A shop in its starting state: the job on offer, the money at its start, the machine as it comes in.</summary>
    public static Shop Open(ShopData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new Shop(data);
    }
}
