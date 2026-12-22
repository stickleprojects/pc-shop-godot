using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Audio;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Game.Audio;
using PcShop.Game.Bios;
using PcShop.Game.Boot;
using PcShop.Game.Cables;
using PcShop.Game.Peripherals;
using PcShop.Game.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Jobs;
using PcShop.Game.Parts;
using PcShop.Domain.Chassis;
using PcShop.Controller;
using ChassisPlace = PcShop.Core.Chassis.Place;

namespace PcShop.Game.Workbench;

/// <summary>
/// The main scene's root: puts the case on the bench, fits its cover and five screws from the named
/// points in the models, and gives the camera the limits the case model carries.
/// </summary>
public partial class Bench : Node3D
{
    /// <summary>The line printed once the main scene is set up: the release smoke test waits for it.</summary>
    public const string ReadyLine = "PcShop: main scene ready";

    private const string ScrewPointPrefix = "screw.M3.";
    private const string FixPrefix = "screw.fix.";
    private const string DiskPrefix = "screw.disk.";
    private const string CoverBackgroundName = "place.cover_background";
    private const string ScrewPath = "res://assets/props/screw/model.glb";

    // How far from the eye, as a fraction of the way to the case, the screw lands (it lands nearer than the case).
    private const float TrayDepthFraction = 0.6f;

    private Node3D? _turntable;
    private Node3D? _stage;
    private Node3D[]? _pickRoots;
    private MachineAssembly? _assembly;
    private IReadOnlyList<Node3D> _fittedParts = [];
    private Part? _cardPart;
    private CameraRig? _camera;
    private Node3D? _monitor;
    private Node3D? _powerCable;
    private Node3D? _slotCard;
    private Node3D? _restCard;
    private Node3D? _partsBox;
    private readonly Dictionary<string, Node3D> _carriedCards = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ScrewView> _bracketScrews = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<ScrewView>> _fixingScrews = new(StringComparer.Ordinal);
    private int _fixingScrewCount;
    private Dictionary<string, Part> _cardParts = new();
    private IReadOnlyDictionary<string, IReadOnlyList<BenchProps.StayingPart>> _staying = new Dictionary<string, IReadOnlyList<BenchProps.StayingPart>>();
    private PartPicker? _picker;
    private bool _movedIn;
    private readonly List<ScrewView> _screws = new();

    /// <summary>The group the cover is in.</summary>
    public const string CoverGroup = "cover";

    /// <summary>The group the screws are in.</summary>
    public const string ScrewGroup = "screws";

    /// <summary>The node that turns the case about its vertical axis.</summary>
    public Node3D Turntable => _turntable!;

    /// <summary>The fixed part of the bench's props: what is put down off the turntable (the cover in the background) is a child of this, so turning the case leaves it still.</summary>
    public Node3D Stage => _stage!;

    /// <summary>
    /// True when the bench accepts the job as soon as it is ready, so the machine is on the bench from the start. The game's own
    /// scene leaves it false (it starts at the ticket); the test scene <c>accepted_bench.tscn</c> sets it, so the suites that
    /// work on the case need not click Accept first.
    /// </summary>
    [Export]
    public bool AcceptOnReady { get; set; }

    /// <summary>The cable settings and the types of cable the shop was opened with (change 0038): at the default hint level the machine has none.</summary>
    public Cabling Cabling { get; private set; } = Cabling.None;

    /// <summary>The cables drawn in the machine, or null at a hint level without cables.</summary>
    public CableView? Cables => GetNodeOrNull<CableView>("CableView");

    /// <summary>The mouse on the cables, or null at a hint level without cables.</summary>
    public CableMouse? CableClicks => GetNodeOrNull<CableMouse>("CableMouse");

    /// <summary>The first job's state: the money, the stock, the job and the machine.</summary>
    public Shop Shop { get; private set; } = null!;

    /// <summary>The monitor on the bench, hidden until the job is accepted.</summary>
    public Node3D Monitor => _monitor!;

    /// <summary>The coiled mains cable lying on the bench (0017), shown once the job is accepted while it is out of the machine. It is on the stage, not the turntable, so it stays put when the case turns.</summary>
    public Node3D PowerCable => _powerCable!;

    /// <summary>The mains cable: the coil, the plug at the back and the clicks on them.</summary>
    public MainsCable Mains => GetNode<MainsCable>("MainsCable");

    /// <summary>Passes the game's time to the machine.</summary>
    public MachineClock Clock => GetNode<MachineClock>("MachineClock");

    /// <summary>What the monitor's screen shows.</summary>
    public MonitorView MonitorDisplay => GetNode<MonitorView>("MonitorView");

    /// <summary>The case LEDs, which follow the machine's power state.</summary>
    public PowerLights Lights => GetNode<PowerLights>("PowerLights");

    /// <summary>The node that plays, logs and captions every sound.</summary>
    public SoundPlayer Sound => GetNode<SoundPlayer>("SoundPlayer");

    /// <summary>The power switch's click handling.</summary>
    public PowerSwitch Power => GetNode<PowerSwitch>("PowerSwitch");

    /// <summary>The graphics card in the case's slot.</summary>
    public Node3D SlotCard => _slotCard!;

    /// <summary>The card the job fits in the connector <paramref name="connector"/> (<c>slot.isa.3</c>), whichever card it is.</summary>
    public Node3D SlotCardAt(string connector) => _assembly!.Cards.Single(card => card.Connector == connector).Node;

    /// <summary>The card model on the bench's rest place; visible while a card rests there.</summary>
    public Node3D RestCard => _restCard!;

    /// <summary>The parts box on the bench: where a removed part goes.</summary>
    public Node3D PartsBox => _partsBox!;

    /// <summary>The view of the parts box's contents: the card models lying in it.</summary>
    public PartsBoxView BoxView => GetNode<PartsBoxView>("PartsBoxView");

    /// <summary>The graphics card's model the player has lifted and moves about; visible only while that card is carried.</summary>
    public Node3D CarriedCard => CarriedCardOf(_cardPart!.Id);

    /// <summary>The model of the card of the part <paramref name="modelId"/> that the player has lifted; visible only while a card of that model is carried.</summary>
    public Node3D CarriedCardOf(string modelId) => _carriedCards[modelId];

    /// <summary>The cards: lifting, carrying and dropping.</summary>
    public CardView Cards => GetNode<CardView>("CardView");

    /// <summary>The hints of the machine view: the slots lit for the part in hand and the slot the pointer is over (change 0036, R19).</summary>
    public SlotHints SlotHints => GetNode<SlotHints>("SlotHints");

    /// <summary>The view of the graphics card's bracket screw (its state and its fall to the tray).</summary>
    public ScrewView BracketScrew => BracketScrewAt(Shop.Data.Parts.CardConnector!);

    /// <summary>The view of the bracket screw of the card in the connector <paramref name="connector"/>.</summary>
    public ScrewView BracketScrewAt(string connector) => _bracketScrews[connector];

    /// <summary>How many bracket screws the bench draws and the screwdriver can turn: one for each card whose model has the point <c>screw.bracket</c>. The tray counts them with the cover's.</summary>
    public int BracketScrewCount => _assembly!.Cards.Count(card => BenchProps.HasBracketScrew(card.Node));

    /// <summary>The view of the screws that hold the part at <paramref name="place"/> (the cage, the disk in it, the floppy drive), in the order of the chassis's screws of that place.</summary>
    public IReadOnlyList<ScrewView> FixingScrewsAt(ChassisPlace place) => _fixingScrews[PcShop.Core.Chassis.Chassis.KeyOf(place)];

    // Every part the player can lift out of the machine: the cards, the drives and the cage, the supply and the board, and the case itself.
    private IReadOnlyList<SeatedCard> SeatedParts => [.. _assembly!.Cards, .. _assembly.Drives, .. _assembly.FixedParts, _assembly.OnDesk];

    /// <summary>How many screws hold the cage, the drives, the supply and the board: the parts' own <c>screws</c>. The tray counts them with the cover's and the brackets'.</summary>
    public int FixingScrewCount => _fixingScrewCount;

    /// <summary>How the player turned each part in the hand view, kept by the part's id (change 0036, R8).</summary>
    public PartTurns Turns { get; } = new();

    /// <summary>The roots the picker looks under: the turntable and the stage.</summary>
    public Node3D[] PickRoots => _pickRoots ??= new[] { _turntable!, _stage! };

    /// <summary>The parts the job names, each in its slot (the power supply, its fan in the power supply's slot, the hard disk): from their own folders, each before the parts in its own slots, in the job's order.</summary>
    public IReadOnlyList<Node3D> FittedParts => _fittedParts;

    /// <summary>The machine as the job built it: the case, its cover, and the parts in their slots.</summary>
    public MachineAssembly Assembly => _assembly!;

    /// <summary>The case's own node (the Blender root of the case's model), which carries its extras.</summary>
    public Node3D CaseBody => _assembly!.CaseBody;

    public override void _Ready()
    {
        var benchModel = GetNode<Node3D>("BenchModel");
        _turntable = GetNode<Node3D>("Turntable");
        _stage = GetNode<Node3D>("Stage");
        _camera = GetNode<CameraRig>("Camera");

        var origin = (Node3D)benchModel.FindChild(ModelNames.ToGodotName("case_origin"), true, false);
        _turntable.GlobalPosition = origin.GlobalPosition;

        var data = ShopLoader.Load();
        // the parts stand in the case before the view is set up from it, as the disk always was part of its bounds
        _assembly = MachineAssembly.Place(_turntable, data);
        _fittedParts = _assembly.Parts;
        _cardPart = data.Parts.CardPart; // the assembly above has refused a job without one
        _cardParts = CardPartsOf(data, SeatedParts);
        _staying = StayingOf(data.Parts.Build);
        _fixingScrewCount = FixingScrewsOf(data);
        var cover = AttachCover();
        var screws = AttachScrews();
        var hud = GetNode<Hud>("Hud");
        ApplyModelData();
        // the game starts zoomed out, with the parts box in view; the move in begins when the job is accepted (a test scene that accepts at once starts at the start view)
        if (!AcceptOnReady)
        {
            _camera.StartWide();
        }

        SetUpShop(benchModel, hud, data, cover, screws);

        var outlines = GetNode<Outlines>("Outlines");
        outlines.Watch(_camera, () => _camera.Dragging);
        var picker = GetNode<PartPicker>("PartPicker");
        picker.Setup(this, _camera, hud, outlines);
        _picker = picker;
        var screwdriver = GetNode<Screwdriver>("Screwdriver");
        screwdriver.Setup(picker, hud);
        SetUpCover(cover, benchModel, picker, hud);
        SetUpFanLevel();
        Power.Setup(picker, hud, Shop.Machine.Chassis);
        Mains.Setup(picker, hud);
        SetUpCards(picker, hud, screwdriver);
        SetUpCables(picker, hud);
        // The release smoke test (tools/release/smoke.sh) starts the exported game and passes only when it sees this line.
        GD.Print(ReadyLine);
    }

    // The fan is as loud as its model and its case make it, with the cover on or off; it changes as soon as the cover starts to slide.
    private void SetUpFanLevel()
    {
        void Apply() => Sound.SetFanLevel(FanLevel.Decibels(Shop.Data, CoverControl.State.IsClosed));
        CoverControl.State.Changed += Apply;
        Apply();
    }

    // The cables (change 0038), only when the machine has any at this hint level. The mouse is added last, so it sees the input before the other nodes of the bench.
    private void SetUpCables(PartPicker picker, Hud hud)
    {
        if (Shop.Machine.Chassis.Cables.Count == 0)
        {
            return;
        }

        hud.Toolbar.CableButton.Visible = true; // the Cable tool is on the bar only where the machine has cables
        var view = new CableView { Name = "CableView" };
        AddChild(view);
        view.Setup(_turntable!, _assembly!, Shop, Cabling.Types, picker, new BoxRunShape());
        picker.Cables = view;
        var mouse = new CableMouse { Name = "CableMouse" };
        AddChild(mouse);
        mouse.Setup(view, picker, hud);
    }

    // The cards. The bracket screw is the chassis's own, so turning it is all there is to it.
    private void SetUpCards(PartPicker picker, Hud hud, Screwdriver screwdriver)
    {
        var boxView = new PartsBoxView { Name = "PartsBoxView" };
        AddChild(boxView);
        boxView.Setup(Shop.Box, _partsBox!, _restCard!.GlobalBasis, picker, _cardParts, _staying);
        Cards.CardModelMade += (connector, node) => ScrewCardModel(connector, node, hud);
        Cards.Setup(Shop, SeatedParts, _assembly!.CaseSlots, _restCard!, boxView, _carriedCards, picker, _camera!, hud, _assembly.IsaPoints, modelId => _cardParts.TryGetValue(modelId, out var part) ? BenchProps.NewCard(part, "SlotCard") : null);
        var handView = GetNode<HandView>("HandView");
        handView.Setup(this, picker, hud, Cards);
        var hintLevel = ShopLoader.LoadCareerSettings().HintLevel;
        hud.BinList.Setup(Shop, hintLevel);
        var slotHints = new SlotHints { Name = "SlotHints" };
        AddChild(slotHints);
        slotHints.Setup(Shop, Cards, _camera!, GetNode<Outlines>("Outlines"), hud, handView, hintLevel);
        hud.BinList.PartChosen += handView.TakeFromBin;
        // a card's bracket and screw can be reached only with the cover off: the screwdriver asks before it touches them
        screwdriver.Reach = part => CardGuard.Reach(_assembly.Cards.Concat(_assembly.Drives).Concat(_assembly.FixedParts).Any(card => card.Node.Visible && (part == card.Node || card.Node.IsAncestorOf(part))), Shop.Machine.Chassis);
    }

    // The part of each card model the job fits (and the one the stock sells): what a model of a card in the box or in the hand is made from.
    private static Dictionary<string, Part> CardPartsOf(ShopData data, IReadOnlyList<SeatedCard> cards)
    {
        var parts = new Dictionary<string, Part>(StringComparer.Ordinal);
        void Collect(FittedPart fitted)
        {
            if (cards.Any(card => card.ModelId == fitted.Part.Id))
            {
                parts[fitted.Part.Id] = fitted.Part;
            }

            foreach (var inside in fitted.Parts)
            {
                Collect(inside);
            }
        }

        Collect(data.Parts.Build);
        return parts;
    }

    // The parts that stay on what they are fitted to when it comes out (the processor and the memory on the board, the fan on the supply), for each model that has any: they are drawn on its model in the box and the hand.
    private static Dictionary<string, IReadOnlyList<BenchProps.StayingPart>> StayingOf(FittedPart build)
    {
        var staying = new Dictionary<string, IReadOnlyList<BenchProps.StayingPart>>(StringComparer.Ordinal);
        void Collect(FittedPart holder)
        {
            var stays = holder.Parts.Where(inside => inside.Part.Kind is PartKinds.CpuKindId or PartKinds.MemoryKindId or FanModel.KindId).Select(inside => new BenchProps.StayingPart(inside.Slot, inside.Part)).ToList();
            if (stays.Count > 0)
            {
                staying[holder.Part.Id] = stays;
            }

            foreach (var inside in holder.Parts)
            {
                Collect(inside);
            }
        }

        Collect(build);
        return staying;
    }

    // How many screws hold the parts the data lists (the cage, the drives, the supply and the board): what the tray has to count.
    private static int FixingScrewsOf(ShopData data) =>
        (data.Parts.Screws?.Sum(plan => plan.Count) ?? 0)
        + (data.Parts.HasPowerSupply ? data.Parts.SupplyPart?.Screws ?? 0 : 0)
        + (data.Parts.Board is not null ? data.Parts.BoardPart?.Screws ?? 0 : 0);

    // The screws that hold the supply, the board, the cage, the disk in it and the floppy drive: one screw model at each of the part's own points, on the chassis's screw of its place. The model must have as many
    // points as the part's data has screws, else the game stops here and says so.
    private void SetUpFixingScrews(Hud hud, PcShop.Core.Chassis.Chassis chassis)
    {
        foreach (var drive in _assembly!.Drives.Concat(_assembly.FixedParts))
        {
            if (!chassis.ScrewedPlaces.Contains(drive.Place))
            {
                continue;
            }

            // the disk's screws are drawn on its cage's model, the cage's and the floppy drive's on their own
            var holder = drive.Place.Within is { } within ? _assembly.Drives.First(other => other.Place.Point == within).Node : drive.Node;
            var nodes = BenchProps.FitFixingScrews(holder, drive.Place.Within is null ? FixPrefix : DiskPrefix);
            var states = chassis.ScrewsOf(drive.Place);
            if (nodes.Count != states.Count)
            {
                throw new InvalidOperationException($"{drive.ModelId}: its data has {states.Count} screws and its model has {nodes.Count} screw points");
            }

            _fixingScrews[PcShop.Core.Chassis.Chassis.KeyOf(drive.Place)] = [.. nodes.Select((node, index) => NewScrewView(node, hud, states[index]))];
        }
    }

    // The ticket decides what is on the bench: the case and the monitor are hidden, and so left out of picking, until the job is accepted.
    private void SetUpShop(Node3D benchModel, Hud hud, ShopData data, Node3D cover, List<Node3D> screws)
    {
        // the cover's travel is the model's data (cover.travel); a missing or bad value stops the game here, naming it
        var travel = ReadTravel(cover).Value;

        var hold = HoldSeconds();
        Cabling = CableLoader.Load(ShopLoader.LoadCareerSettings().HintLevel);
        Shop = Shop.Open(data, travel, screws.Count, hold, Cabling);
        var chassis = Shop.Machine.Chassis;
        hud.Setup(Shop);
        _slotCard = _assembly!.Card;
        foreach (var card in SeatedParts)
        {
            // each part model has a model of itself to carry about, made here with the rest, before the picker reads every mesh's triangles; a cage is carried with its disk
            var part = _cardParts[card.ModelId];
            var inside = part.Kind == DriveCage.KindId ? _cardParts.Values.FirstOrDefault(other => other.Kind == HardDisk.KindId) : null;
            _carriedCards[card.ModelId] = BenchProps.PlaceCarriedCard(_stage!, part, inside, _staying.GetValueOrDefault(card.ModelId));
        }

        // made here, before the picker reads every mesh's triangles: the screw's hole is a mesh too
        for (var index = 0; index < screws.Count; index++)
        {
            _screws.Add(NewScrewView(screws[index], hud, chassis.CoverScrews[index]));
        }

        foreach (var card in _assembly.Cards)
        {
            if (BenchProps.FitBracketScrew(card.Node) is { } screw)
            {
                _bracketScrews[card.Connector] = NewScrewView(screw, hud, chassis.BracketScrew(card.Connector));
            }
        }

        SetUpFixingScrews(hud, chassis);
        _monitor = BenchProps.PlaceMonitor(benchModel, _stage!);
        _powerCable = BenchProps.PlacePowerCable(benchModel, _stage!);
        Mains.Watch(chassis, _powerCable, BenchProps.PlacePluggedCable(CaseBody, _turntable!));
        _restCard = BenchProps.PlaceRestCard(benchModel, _stage!, _cardPart!);
        _partsBox = BenchProps.PlacePartsBox(benchModel, _stage!);
        Sound.Setup(Shop.Data, hud.Captions);
        GetNode<PauseMenu>("PauseMenu").Setup(Sound.Captions);
        MonitorDisplay.Setup(_monitor, Shop.Data.Post, Shop.Machine);
        Lights.Setup(CaseBody, Shop.Machine, Sound, Shop.Data.Post);
        Clock.Setup(Shop.Machine);
        GetNode<PostBeep>("PostBeep").Setup(Shop.Machine, Sound);
        Shop.Job.Changed += ShowMachine;
        ShowMachine();
        if (AcceptOnReady)
        {
            Shop.Job.Accept();
        }
    }

    // Shows the case and the monitor once the job is accepted; the picker primes its overlay on them as it did on the case at load.
    // The view moves in once, when the job goes from offered to accepted (never for a scene that accepts at once).
    private void ShowMachine()
    {
        var accepted = Shop.Job.State != JobState.Offered;
        _turntable!.Visible = accepted;
        _monitor!.Visible = accepted;
        Mains.ShowJob(accepted);
        if (accepted)
        {
            _picker?.Reprime();
            if (!_movedIn && !AcceptOnReady)
            {
                _camera!.MoveIn();
            }

            _movedIn = true;
        }
    }

    /// <summary>The state and view of the cover.</summary>
    public CoverView CoverControl => GetNode<CoverView>("CoverView");

    // Where the cover rests in the background is the bench's named point.
    private void SetUpCover(Node3D cover, Node3D benchModel, PartPicker picker, Hud hud)
    {
        var view = GetNode<CoverView>("CoverView");
        var place = (Node3D)benchModel.FindChild(ModelNames.ToGodotName(CoverBackgroundName), true, false);
        view.Setup(CaseBody, cover, Shop.Machine.Chassis, place, _stage!, picker, _camera!, hud, Sound);
        foreach (var screw in _screws)
        {
            screw.CoverClosed = () => view.State.IsClosed;
        }
    }

    // cover.travel is on the cover model's own node (the Blender root), which is the instance's child or the instance.
    private static ModelDataResult<double> ReadTravel(Node3D cover)
    {
        var result = ModelData.ParseCoverTravel(ModelExtras.Of(cover));
        if (result.IsValid)
        {
            return result;
        }

        foreach (var child in cover.FindChildren("*", "Node3D", true, false))
        {
            var found = ModelData.ParseCoverTravel(ModelExtras.Of(child));
            if (found.IsValid)
            {
                return found;
            }
        }

        return result;
    }

    /// <summary>Reads the case model's view limits again and gives them to the camera.</summary>
    public void ApplyModelData()
    {
        var parsed = ModelData.ParseView(ModelExtras.Of(CaseBody));
        if (!parsed.IsValid)
        {
            GD.PushError($"{CaseBody.Name}: {parsed.Error}");
            return;
        }

        _camera!.Configure(_turntable!, CaseCentre(), parsed.Value);
    }

    // On the turntable's axis, half way up the case body: what the camera looks at.
    private Vector3 CaseCentre()
    {
        var boxes = CaseBody.FindChildren("*", "MeshInstance3D", true, false)
            .Cast<MeshInstance3D>()
            .Select(mesh => mesh.GlobalTransform * mesh.GetAabb());
        return CaseBounds.Centre(_turntable!.GlobalPosition, boxes);
    }

    private Node3D AttachCover()
    {
        var cover = _assembly!.Cover;
        cover.AddToGroup(CoverGroup);
        return cover;
    }

    // One screw at every named screw point on the case (screw.M3.01, ...); returns their nodes, which get their views once the chassis exists.
    private List<Node3D> AttachScrews()
    {
        var screw = GD.Load<PackedScene>(ScrewPath);
        var prefix = ModelNames.ToGodotName(ScrewPointPrefix);
        var attached = new List<Node3D>();
        foreach (var node in CaseBody.FindChildren(prefix + "*", "Node3D", true, false))
        {
            // the whole machine hangs under the case's body: only the case model's own points are cover screws, not a point of a part fitted in it
            if (_assembly!.Parts.Any(part => part.IsAncestorOf(node)))
            {
                continue;
            }

            var instance = screw.Instantiate<Node3D>();
            instance.Name = "Screw";
            instance.AddToGroup(ScrewGroup);
            node.AddChild(instance);
            attached.Add(instance);
        }

        return attached;
    }

    // A model of a card made for a connector the job had no such card in gets the bracket screw of that connector, the chassis's own (change 0036, R6): a card in a connector the machine had none in
    // comes with a screw that is out until it is screwed in. A connector whose screw already has a view (another model of card there) gets a second view that follows the state.
    private void ScrewCardModel(string connector, Node3D node, Hud hud)
    {
        if (BenchProps.FitBracketScrew(node) is not { } screw)
        {
            return;
        }

        var state = Shop.Machine.Chassis.BracketScrew(connector);
        ScrewView view;
        if (_bracketScrews.TryGetValue(connector, out var first) && first.State == state)
        {
            view = new ScrewView { FollowsState = true };
            screw.AddChild(view);
            view.Setup(screw, state);
        }
        else
        {
            view = NewScrewView(screw, hud, state);
            _bracketScrews[connector] = view;
        }

        view.Apply();
    }

    // A screw's view on the chassis's own screw: undoing it drops it into the tray, doing it up takes one from the tray. The cover's screws and the card's bracket screw are alike in this.
    private ScrewView NewScrewView(Node3D instance, Hud hud, ScrewState state)
    {
        var view = new ScrewView();
        instance.AddChild(view);
        view.Setup(instance, state);
        view.DropTarget = () => TrayPoint(hud);
        view.State.Removed += view.StartDrop;
        view.Landed += () => hud.Tray.Tray.Add();
        view.State.Refitted += () => hud.Tray.Tray.TryTake();
        return view;
    }

    // Where a screw lands: the middle of the tray on screen, a little in front of the case (the screw is never seen to pass through it).
    private Vector3 TrayPoint(Hud hud) =>
        _camera!.ProjectPosition(hud.Tray.GetGlobalRect().GetCenter(), _camera.GlobalPosition.DistanceTo(_camera.Target) * TrayDepthFraction);

    // How long a full hold takes: the project setting, or the default when it is missing or out of range. Public so a test reads the same value.
    public static double HoldSeconds()
    {
        double? setting = ProjectSettings.HasSetting(ScrewState.HoldSetting) ? (double)ProjectSettings.GetSetting(ScrewState.HoldSetting) : null;
        var (seconds, error) = ScrewState.HoldOrDefault(setting);
        if (error is not null)
        {
            GD.PushError(error);
        }

        return seconds;
    }
}
