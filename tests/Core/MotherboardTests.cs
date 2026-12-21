using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PcShop.Core.Bios;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Bios;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

// Change 0032, step 3: the motherboard owns the ISA connectors, the sockets and POST; the machine only forwards (R14, AC17).
public class MotherboardTests
{
    private const BindingFlags Public = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    private const double StartUp = 1; // the shipped machine's start-up delay, in seconds
    private const double JustUnder = 0.999; // short of the delay
    private const int CardsOnShippedBoard = 2; // the graphics card and the drive controller card
    private const double SlowStartUp = 2;
    private const string OtherConnector = "slot.isa.2";
    private const string DriveControllerConnector = "slot.isa.3";

    private static Motherboard Shipped() => TestMachines.Open(ShopTests.Shipped()).Machine.Board();

    private static Motherboard Board(params (string Connector, IIsaCard Card)[] cards) =>
        new([TestMachines.CardConnector, OtherConnector], cards.ToDictionary(entry => entry.Connector, entry => entry.Card), new Dictionary<string, string?>(), 0) { Unit = TestMachines.NewUnit() };

    private static Machine WithDeadCard() => TestMachines.Of(Card.DeadVga, startUpSeconds: StartUp);

    private static Machine WithWorkingCard() => TestMachines.Of(Card.WorkingVga, startUpSeconds: StartUp);

    private static Machine Emptied()
    {
        var machine = WithDeadCard();
        machine.Unscrew();
        machine.TryPull(TestMachines.CardConnector, out _);
        return machine;
    }

    // AC17: what is on which connector, and what is in each socket.
    [Fact]
    public void The_shipped_board_has_its_connectors_with_the_card_on_each_and_its_sockets_with_their_parts() => AssertShipped(((IChassis)TestMachines.Open(ShopTests.Shipped()).Machine.Chassis).Motherboard!);

    // Asked through the interface, as the rules ask it.
    private static void AssertShipped(IMotherboard board)
    {
        Assert.Equal(["slot.isa.1", OtherConnector, DriveControllerConnector, "slot.isa.4", "slot.isa.5", "slot.isa.6"], board.IsaConnectors);
        Assert.True(Assert.IsType<Card>(board.CardIn(TestMachines.CardConnector)).LooksBurnt);
        Assert.IsType<DriveControllerCard>(board.CardIn(DriveControllerConnector));
        Assert.Equal(board.IsaConnectors.Count - CardsOnShippedBoard, board.IsaConnectors.Count(connector => board.CardIn(connector) is null));
        Assert.Equal(["slot.cpu", "slot.memory.1", "slot.memory.2", "slot.memory.3", "slot.memory.4"], board.Sockets);
        Assert.Equal("base/cpu/c386", board.PartIn("slot.cpu"));
        Assert.All(board.Sockets.Where(socket => socket.StartsWith("slot.memory", StringComparison.Ordinal)), socket => Assert.Equal("base/memory/simm1m", board.PartIn(socket)));
    }

    [Fact]
    public void An_empty_socket_has_no_part_and_a_socket_the_board_lacks_is_a_programming_error()
    {
        var board = new Motherboard([], new Dictionary<string, IIsaCard>(), new Dictionary<string, string?> { ["slot.cpu"] = null }, 0) { Unit = TestMachines.NewUnit() };

        Assert.Null(board.PartIn("slot.cpu"));
        Assert.Throws<ArgumentException>(() => board.PartIn("slot.memory.1"));
        Assert.Throws<ArgumentNullException>(() => board.PartIn(null!));
        Assert.Throws<ArgumentException>(() => board.CardIn("slot.isa.9"));
        Assert.Throws<ArgumentNullException>(() => board.CardIn(null!));
    }

    [Fact]
    public void A_board_is_built_from_the_slots_of_its_part_and_what_is_fitted_in_them()
    {
        var part = new Part("base/motherboard/test", "Test board", "motherboard", new Dictionary<string, double>(), [new PartSlot("slot.isa.1", Motherboard.IsaTakes), new PartSlot("slot.cpu", "cpu-socket")]);
        var vga = new Part("base/graphics-card/vga16", "VGA", "isa", new Dictionary<string, double>(), [], Words: new Dictionary<string, string> { [PartKinds.CardKindFact] = CardKinds.VgaId });
        var card = new FittedPart(vga, "slot.isa.1", [], []);
        var cpu = new FittedPart(Plain("base/cpu/c386", "cpu-socket"), "slot.cpu", [], []);

        var board = Motherboard.From(new FittedPart(part, "slot.motherboard", [card, cpu], []), SlowStartUp, new UnitIds());

        Assert.Equal(["slot.isa.1"], board.IsaConnectors);
        Assert.Equal(["slot.cpu"], board.Sockets);
        Assert.Equal("base/cpu/c386", board.PartIn("slot.cpu"));
        Assert.Equal(SlowStartUp, board.StartUpSeconds);
        Assert.Throws<InvalidOperationException>(() => Motherboard.From(new FittedPart(part, "slot.motherboard", [new FittedPart(Plain("base/mystery/x", "isa"), "slot.isa.1", [], [])], []), 0, new UnitIds()));
        Assert.Throws<ArgumentNullException>(() => Motherboard.From(null!, 0, new UnitIds()));
    }

    [Fact]
    public void A_mistake_by_the_caller_is_loud()
    {
        var none = new Dictionary<string, IIsaCard>();
        var noSockets = new Dictionary<string, string?>();

        Assert.Throws<ArgumentException>(() => new Motherboard(["a", "a"], none, noSockets, 0) { Unit = TestMachines.NewUnit() });
        Assert.Throws<ArgumentException>(() => new Motherboard(["a"], new Dictionary<string, IIsaCard> { ["b"] = Card.WorkingVga }, noSockets, 0) { Unit = TestMachines.NewUnit() });
        Assert.Throws<ArgumentOutOfRangeException>(() => new Motherboard(["a"], none, noSockets, -1) { Unit = TestMachines.NewUnit() });
        Assert.Throws<ArgumentOutOfRangeException>(() => new Motherboard(["a"], none, noSockets, double.NaN) { Unit = TestMachines.NewUnit() });
        Assert.Throws<ArgumentNullException>(() => new Motherboard(null!, none, noSockets, 0) { Unit = TestMachines.NewUnit() });
        Assert.Throws<ArgumentNullException>(() => new Motherboard(["a"], null!, noSockets, 0) { Unit = TestMachines.NewUnit() });
        Assert.Throws<ArgumentNullException>(() => new Motherboard(["a"], none, null!, 0) { Unit = TestMachines.NewUnit() });
        Assert.Throws<ArgumentOutOfRangeException>(() => WithWorkingCard().Advance(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => WithWorkingCard().Advance(double.PositiveInfinity));
    }

    // AC17: POST runs when the board has power, and not when it has none.
    [Fact]
    public void POST_runs_once_the_start_up_delay_is_over_and_only_with_power()
    {
        var machine = WithWorkingCard();
        var board = machine.Board();
        var checks = new List<PostResult>();
        board.Checked += checks.Add;

        board.Advance(StartUp);
        Assert.False(board.HasPower);
        Assert.False(board.IsStartingUp);
        Assert.Empty(checks);

        machine.PowerOn();
        Assert.True(board.HasPower);
        Assert.True(board.IsStartingUp);
        board.Advance(JustUnder);
        Assert.Empty(checks);
        board.Advance(StartUp - JustUnder);
        Assert.Single(checks);
        Assert.True(checks[0].Boots);
        Assert.False(board.IsStartingUp);
        board.Advance(StartUp);
        Assert.Single(checks);

        machine.PowerOff();
        Assert.False(board.HasPower);
        board.Advance(StartUp);
        Assert.Single(checks);
    }

    [Fact]
    public void A_board_that_is_in_no_chassis_has_no_power_and_nothing_to_start_from()
    {
        var board = Board((TestMachines.CardConnector, Card.WorkingVga));

        Assert.False(board.HasPower);
        Assert.Null(board.Post().StartsFrom);
        Assert.True(board.Post().Boots);
    }

    [Fact]
    public void A_board_is_fitted_in_one_chassis_only()
    {
        var board = Board((TestMachines.CardConnector, Card.WorkingVga));
        _ = new Chassis.Chassis(1, 0, 1, new PcShop.Core.Boot.PowerSupply(TestMachines.ShippedFanId) { Unit = TestMachines.NewUnit() }, board, TestMachines.OneDisk) { Unit = TestMachines.NewUnit() };

        Assert.Throws<InvalidOperationException>(() => new Chassis.Chassis(1, 0, 1, new PcShop.Core.Boot.PowerSupply(TestMachines.ShippedFanId) { Unit = TestMachines.NewUnit() }, board, TestMachines.OneDisk) { Unit = TestMachines.NewUnit() });
    }

    [Fact]
    public void A_dead_card_fails_POST_with_the_video_code()
    {
        var result = WithDeadCard().Board().Post();
        Assert.False(result.Boots);
        Assert.Equal(BeepKind.VideoFault, result.Beep);
    }

    [Fact]
    public void A_working_card_boots_with_the_good_boot_code()
    {
        var result = WithWorkingCard().Board().Post();
        Assert.True(result.Boots);
        Assert.Equal(BeepKind.GoodBoot, result.Beep);
    }

    [Fact]
    public void No_card_at_all_fails_with_the_video_code()
    {
        var result = Emptied().Board().Post();
        Assert.False(result.Boots);
        Assert.Equal(BeepKind.VideoFault, result.Beep);
    }

    [Fact]
    public void A_working_card_seated_but_not_screwed_boots_with_a_picture()
    {
        var machine = Emptied();
        machine.TryFit(TestMachines.CardConnector, Card.WorkingVga);
        var result = machine.Board().Post();
        Assert.True(result.Boots);
        Assert.True(result.ShowsPicture);
        Assert.Equal(BeepKind.GoodBoot, result.Beep);
        machine.Screw();
        Assert.Equal(result, machine.Board().Post());
    }

    [Fact]
    public void A_repaired_machine_starts_from_the_first_hard_disk_of_its_chassis()
    {
        var machine = WithWorkingCard();

        Assert.Equal(new PostResult(null, true, BeepKind.GoodBoot, TestMachines.OneDisk[0]), machine.Board().Post());
        Assert.Same(TestMachines.OneDisk[0], machine.Chassis.HardDisks[0]);
    }

    [Fact]
    public void The_board_answers_each_stage_and_refuses_a_stage_it_does_not_know()
    {
        var board = WithDeadCard().Board();
        Assert.Equal(StageAnswer.Healthy, board.AnswerAt(PostStage.Power));
        Assert.Equal(StageAnswer.Healthy, board.AnswerAt(PostStage.Cpu));
        Assert.Equal(StageAnswer.Healthy, board.AnswerAt(PostStage.Memory));
        Assert.Equal(StageAnswer.Dead, board.AnswerAt(PostStage.Video));
        Assert.Equal(StageAnswer.Healthy, board.AnswerAt(PostStage.Drives));
        Assert.Throws<ArgumentOutOfRangeException>(() => board.AnswerAt((PostStage)(-1)));
    }

    [Fact]
    public void A_card_that_answers_no_stage_leaves_the_video_to_the_other_cards()
    {
        var controller = new DriveControllerCard { Unit = TestMachines.NewUnit() };

        Assert.Equal(StageAnswer.Dead, Board((OtherConnector, controller)).AnswerAt(PostStage.Video));
        Assert.Equal(StageAnswer.Healthy, Board((TestMachines.CardConnector, Card.WorkingVga), (OtherConnector, controller)).AnswerAt(PostStage.Video));
        Assert.Equal(StageAnswer.Dead, Board((TestMachines.CardConnector, Card.DeadVga), (OtherConnector, controller)).AnswerAt(PostStage.Video));
        Assert.False(Board((TestMachines.CardConnector, Card.DeadVga), (OtherConnector, Card.WorkingVga)).AnswerAt(PostStage.Video).Passes); // one dead card stops the checks
        Assert.Equal(StageAnswer.Healthy, Board((OtherConnector, controller)).AnswerAt(PostStage.Cpu));
    }

    [Fact]
    public void A_card_seated_on_another_connector_does_not_disturb_the_first_and_is_refused_where_one_is_already()
    {
        var machine = TestMachines.Open(ShopTests.Shipped()).Machine;
        machine.OpenChassis();
        var changes = 0;
        machine.Changed += () => changes++;

        Assert.Null(machine.TryFit(OtherConnector, Card.WorkingVga));
        Assert.Equal(1, changes);
        Assert.True(machine.CardIn(TestMachines.CardConnector)!.LooksBurnt);
        Assert.Same(Card.WorkingVga, machine.CardIn(OtherConnector));
        Assert.Equal(Refusal.SlotTaken, machine.TryFit(DriveControllerConnector, Card.WorkingVga));
        Assert.Equal(Refusal.SlotEmpty, machine.TryPull("slot.isa.4", out _));
    }

    // AC6 for the board: its guards cannot be passed by.
    [Fact]
    public void The_board_does_not_give_out_its_connectors_and_only_the_core_can_seat_or_remove()
    {
        Assert.DoesNotContain(typeof(Motherboard).GetProperties(Public), property => property.PropertyType == typeof(IsaSlot));
        Assert.DoesNotContain(typeof(Motherboard).GetMethods(Public), method => method.ReturnType == typeof(IsaSlot) || method.Name is "TrySeat" or "TryRemove");
        Assert.DoesNotContain(typeof(Motherboard).GetFields(Public), field => field.FieldType == typeof(IsaSlot));
    }

    // AC17: the machine exposes neither the connector nor the POST order.
    [Fact]
    public void The_machine_exposes_neither_a_connector_nor_the_POST_order_nor_a_drive()
    {
        var members = typeof(Machine).GetMembers(Public);
        var named = new[] { "Post", "AnswerAt", "CardConnector", "Drives", "StartUpSeconds", "Slot" };
        Assert.DoesNotContain(members, member => named.Contains(member.Name));

        var types = members.SelectMany(TypesInSignature).ToList();
        Assert.DoesNotContain(types, type => type == typeof(PostStage) || type == typeof(IsaSlot) || type == typeof(HardDisk) || type == typeof(FloppyDrive) || type == typeof(StageAnswer));
    }

    // AC18: the chassis holds the drives, and the machine none.
    [Fact]
    public void The_chassis_holds_the_hard_disks_and_the_floppy_drives()
    {
        var shop = TestMachines.Open(ShopTests.Shipped());
        var chassis = shop.Machine.Chassis;

        Assert.Equal(shop.Data.Parts.Drives, chassis.HardDisks);
        Assert.Equal(shop.Data.Parts.Floppies, chassis.FloppyDrives);
        Assert.NotEmpty(chassis.FloppyDrives);
        Assert.Empty(TestMachines.ClosedChassis().FloppyDrives);
    }

    [Fact]
    public void A_chassis_asks_nothing_of_its_parts_but_a_machine_needs_a_chassis()
    {
        Assert.Null(new Chassis.Chassis(1, 0, 1, null, null, null) { Unit = TestMachines.NewUnit() }.Motherboard);
        Assert.Throws<ArgumentNullException>(() => new Machine(null!));
    }

    private static IEnumerable<Type> TypesInSignature(MemberInfo member) => member switch
    {
        PropertyInfo property => [property.PropertyType],
        MethodInfo method => method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType),
        FieldInfo field => [field.FieldType],
        EventInfo @event => [@event.EventHandlerType!, .. @event.EventHandlerType!.GetGenericArguments()],
        _ => [],
    };
}
