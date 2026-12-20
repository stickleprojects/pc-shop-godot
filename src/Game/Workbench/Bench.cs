using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Audio;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Game.Audio;
using PcShop.Game.Bios;
using PcShop.Game.Boot;
using PcShop.Game.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Jobs;
using PcShop.Game.Parts;
using PcShop.Domain.Chassis;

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
    private Node3D? _carriedCard;
    private Node3D? _bracketScrew;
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

    /// <summary>The first job's state: the money, the stock, the job and the machine.</summary>
    public Shop Shop { get; private set; } = null!;

    /// <summary>The monitor on the bench, hidden until the job is accepted.</summary>
    public Node3D Monitor => _monitor!;

    /// <summary>The loose mains cable lying on the bench (0017), hidden until the job is accepted. It is on the stage, not the turntable, so it stays put when the case turns.</summary>
    public Node3D PowerCable => _powerCable!;

    /// <summary>What the monitor's screen shows.</summary>
    public MonitorView MonitorDisplay => GetNode<MonitorView>("MonitorView");

    /// <summary>The case LEDs and the monitor light, which follow the machine's power state.</summary>
    public PowerLights Lights => GetNode<PowerLights>("PowerLights");

    /// <summary>The node that plays, logs and captions every sound.</summary>
    public SoundPlayer Sound => GetNode<SoundPlayer>("SoundPlayer");

    /// <summary>The power switch's click handling.</summary>
    public PowerSwitch Power => GetNode<PowerSwitch>("PowerSwitch");

    /// <summary>The card in the case's slot.</summary>
    public Node3D SlotCard => _slotCard!;

    /// <summary>The card model on the bench's rest place; visible while a card rests there.</summary>
    public Node3D RestCard => _restCard!;

    /// <summary>The parts box on the bench: where a removed part goes.</summary>
    public Node3D PartsBox => _partsBox!;

    /// <summary>The view of the parts box's contents: the card models lying in it.</summary>
    public PartsBoxView BoxView => GetNode<PartsBoxView>("PartsBoxView");

    /// <summary>The card model the player has lifted and moves about; visible only while one is carried.</summary>
    public Node3D CarriedCard => _carriedCard!;

    /// <summary>The cards: lifting, carrying and dropping.</summary>
    public CardView Cards => GetNode<CardView>("CardView");

    /// <summary>The view of the card's bracket screw (its state and its fall to the tray).</summary>
    public ScrewView BracketScrew => ScrewView.Of(_bracketScrew!)!;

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
        _cardPart = data.Parts.CardPart;
        var cover = AttachCover();
        var screws = AttachScrews();
        var hud = GetNode<Hud>("Hud");
        hud.Tray.Setup(screws + Machine.BracketScrews);
        ApplyModelData();
        // the game starts zoomed out, with the parts box in view; the move in begins when the job is accepted (a test scene that accepts at once starts at the start view)
        if (!AcceptOnReady)
        {
            _camera.StartWide();
        }

        SetUpShop(benchModel, hud, data);

        var outlines = GetNode<Outlines>("Outlines");
        outlines.Watch(_camera, () => _camera.Dragging);
        var picker = GetNode<PartPicker>("PartPicker");
        picker.Setup(this, _camera, hud, outlines);
        _picker = picker;
        var screwdriver = GetNode<Screwdriver>("Screwdriver");
        screwdriver.Setup(picker, hud);
        SetUpCover(cover, benchModel, picker, hud);
        SetUpFanLevel();
        Power.Setup(picker, hud, Shop.Machine, Sound, MonitorDisplay);
        SetUpCards(picker, hud, screwdriver);
        // The release smoke test (tools/release/smoke.sh) starts the exported game and passes only when it sees this line.
        GD.Print(ReadyLine);
    }

    // The fan is as loud as its model and its case make it, with the cover on or off; it changes as soon as the cover starts to slide.
    private void SetUpFanLevel()
    {
        if (CoverControl.State is null)
        {
            return; // the cover could not be set up, which is already reported
        }

        void Apply() => Sound.SetFanLevel(FanLevel.Decibels(Shop.Data, CoverControl.State.IsClosed));
        CoverControl.State.Changed += Apply;
        Apply();
    }

    // The cards and the bracket screw. The bracket screw is in step with the slot: undoing it unscrews the slot's card, doing it up screws it.
    private void SetUpCards(PartPicker picker, Hud hud, Screwdriver screwdriver)
    {
        var coverOff = () => CoverControl.State.IsOff;
        var boxView = new PartsBoxView { Name = "PartsBoxView" };
        AddChild(boxView);
        boxView.Setup(Shop.Box, _partsBox!, _restCard!.GlobalBasis, picker, _cardPart!);
        Cards.Setup(Shop, _slotCard!, _restCard!, boxView, _carriedCard!, (Node3D)_slotCard!.GetParent(), picker, _camera!, hud, coverOff);
        GetNode<HandView>("HandView").Setup(this, picker, hud, Cards);
        // the card's bracket and screw can be reached only with the cover off: the screwdriver asks before it touches them
        screwdriver.Reach = part => CardGuard.Reach(_slotCard!.Visible && (part == _slotCard || _slotCard.IsAncestorOf(part)), coverOff());
    }

    private static void ShowRefusal(Hud hud, Refusal? refusal)
    {
        if (refusal is { } reason)
        {
            hud.Message.ShowRefusal(reason);
        }
    }

    // How the case is closed up at this moment, for a hand back: asked at the press, because the cover is set up after the ticket.
    public CaseClosure CaseClosureNow() =>
        new(CoverControl.State is { IsClosed: true }, CoverControl.ScrewsIn(), _screws.Count);

    // The ticket decides what is on the bench: the case and the monitor are hidden, and so left out of picking, until the job is accepted.
    private void SetUpShop(Node3D benchModel, Hud hud, ShopData data)
    {
        Shop = Shop.Open(data);
        hud.Setup(Shop, CaseClosureNow);
        _slotCard = _assembly!.Card;
        _bracketScrew = BenchProps.FitBracketScrew(_slotCard);
        _carriedCard = BenchProps.PlaceCarriedCard(_stage!, _cardPart!);
        // made here, before the picker reads every mesh's triangles: the screw's hole is a mesh too
        var bracket = NewScrewView(_bracketScrew, hud, HoldSeconds());
        bracket.State.Removed += () => ShowRefusal(hud, Shop.Machine.TryUnscrew(CoverControl.State.IsOff));
        bracket.State.Refitted += () => ShowRefusal(hud, Shop.Machine.TryScrew(CoverControl.State.IsOff));
        _monitor = BenchProps.PlaceMonitor(benchModel, _stage!);
        _powerCable = BenchProps.PlacePowerCable(benchModel, _stage!);
        _restCard = BenchProps.PlaceRestCard(benchModel, _stage!, _cardPart!);
        _partsBox = BenchProps.PlacePartsBox(benchModel, _stage!);
        Sound.Setup(Shop.Data, hud.Captions);
        GetNode<PauseMenu>("PauseMenu").Setup(Sound.Captions);
        MonitorDisplay.Setup(_monitor, Shop.Data.Post);
        Lights.Setup(CaseBody, _monitor, Shop.Machine, Sound, MonitorDisplay);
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
        _powerCable!.Visible = accepted;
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

    // The cover's travel is the model's data (cover.travel), and where it rests in the background is the bench's named point.
    private void SetUpCover(Node3D cover, Node3D benchModel, PartPicker picker, Hud hud)
    {
        var view = GetNode<CoverView>("CoverView");
        var travel = ReadTravel(cover);
        if (!travel.IsValid)
        {
            GD.PushError($"cover: {travel.Error}");
            return;
        }

        var place = (Node3D)benchModel.FindChild(ModelNames.ToGodotName(CoverBackgroundName), true, false);
        view.ScrewsIn = () => _screws.Count(s => !s.State.IsOut); // the one count of cover screws that are in: the lock and the hand back both use it
        view.Setup(CaseBody, cover, travel.Value, place, _stage!, picker, _camera!, hud, Sound);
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

    // One screw at every named screw point on the case (screw.M3.01, ...); returns how many.
    private int AttachScrews()
    {
        var screw = GD.Load<PackedScene>(ScrewPath);
        var prefix = ModelNames.ToGodotName(ScrewPointPrefix);
        var hud = GetNode<Hud>("Hud");
        var hold = HoldSeconds();
        var count = 0;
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
            _screws.Add(NewScrewView(instance, hud, hold));
            count++;
        }

        return count;
    }

    // A screw's view: undoing it drops it into the tray, doing it up takes one from the tray. The cover's screws and the card's bracket screw are alike in this.
    private ScrewView NewScrewView(Node3D instance, Hud hud, double hold)
    {
        var view = new ScrewView();
        instance.AddChild(view);
        view.Setup(instance, new ScrewState(hold));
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
