using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Audio;
using PcShop.Core.Parts;
using PcShop.Game.Boot;
using PcShop.Game.Chassis;
using PcShop.Game.Jobs;
using PcShop.Game.Parts;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Parts;

/// <summary>
/// 0019 AC6, M5: a second library of four parts (a motherboard, a power supply, its fan and a hard disk, each unlike the shipped one) is a machine that needs only new folders and a
/// job, with no change under <c>src/</c>. It exists in tests only. The parts' node names and their models' own labels differ from the shipped parts', so what the game does with them
/// shows that it does not depend on either: the hover name is the part's <c>part.json</c> name, the fan's level is the new fan's, and the start-up text and the disk light follow the new
/// disk. The rules themselves (names, folders, fitting) are tested in core; this shows that the nodes and the mouse get there.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PartSwapTest
{
    private const string BoardId = "test/motherboard/mb-blue";
    private const string SupplyId = "test/power-supply/psu-red";
    private const string FanId = "test/fan/fan-gold";
    private const string DiskId = "test/hard-disk/hd-120";
    private const string ShippedDiskId = "base/hard-disk/hd40";

    // Chosen, not derived: what each test part's part.json says, and what its model calls its own node (not the shipped parts' node names).
    private static readonly (string Id, string Node, string Name)[] TestParts =
    {
        (BoardId, "blue_board", "Blue board"),
        (SupplyId, "supply_unit", "Red supply"),
        (FanId, "fan_unit", "Gold fan"),
        (DiskId, "disk_drive", "Gold disk"),
    };

    // What the test models themselves are labelled: not the names in the part files, so a hover that shows the file's name did not read the model's.
    private const string ModelLabel = "Label in the model";

    // Chosen, not derived: the new fan's level with the cover off (its own 6 dB) and on (the case takes 4.5 dB off), written out so the test does not compute it.
    private const float CoverOffDb = 6.0f;
    private const float CoverOnDb = 1.5f;

    // Chosen, not derived: the parts the job fits (the board, the supply, its fan, the disk and the card), and the new disk's size, which the start-up text shows in place of the shipped 40.
    private const int FittedCount = 11; // the six it fitted before, and the processor and four memory modules
    private const int NewDiskMegabytes = 120;
    private const string NewDiskLine = "Fixed disk 0 ... 120 MB";
    private const string ShippedDiskLine = "Fixed disk 0 ... 40 MB";

    private static Node3D Fitted(ISceneRunner runner, string id) =>
        BenchOf(runner).FittedParts.Single(node => node.SceneFilePath == MachineAssembly.ModelPath(id));

    private static async Task MoveTo(ISceneRunner runner, Vector2 at)
    {
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    private static ISceneRunner LoadSwapped() => SceneRunners.Load(MainScene, TestClock.Fast);

    [TestCase]
    public async Task The_four_test_parts_stand_in_their_slots_from_their_own_folders_and_the_shipped_four_are_not_there()
    {
        using var libraries = PartsPaths.WithTestLibrary();
        using var job = ShopDataPath.Use(PartsPaths.SwapJobFile);
        using var runner = LoadSwapped();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var bench = BenchOf(runner);
        var fitted = bench.FittedParts;
        AssertThat(fitted.Count).IsEqual(FittedCount);
        foreach (var (id, node, _) in TestParts)
        {
            var model = Fitted(runner, id);
            AssertThat(model.SceneFilePath).IsEqual($"{PartsPaths.TestLibraryRoot}/{id}/model.glb");
            AssertThat(Nodes.Find<Node3D>(model, node)).IsNotNull();
        }

        AssertThat(Fitted(runner, BoardId).GetParent().Name.ToString()).IsEqual("slot_motherboard");
        AssertThat(Fitted(runner, SupplyId).GetParent().Name.ToString()).IsEqual("slot_power_supply");
        AssertThat(Fitted(runner, FanId).GetParent().Name.ToString()).IsEqual("slot_fan");
        AssertThat(Fitted(runner, FanId).GetParent().GetParent().GetParent()).IsEqual(Fitted(runner, SupplyId));
        AssertThat(Fitted(runner, DiskId).GetParent().Name.ToString()).IsEqual("slot_drive_35");
        AssertThat(Fitted(runner, "base/drive-cage/cage525").GetParent().Name.ToString()).IsEqual("slot_bay_525_upper");
        var shipped = new[] { "base/motherboard/mb386", "base/power-supply/abc1", "base/fan/f80", ShippedDiskId }.Select(MachineAssembly.ModelPath).ToList();
        var inTree = Nodes.FindAll<Node>(runner.Scene(), "*", atLeast: 0).Select(node => node.SceneFilePath).ToList();
        AssertThat(shipped.Any(inTree.Contains)).OverrideFailureMessage("a shipped part is still in the machine").IsFalse();
        AssertThat(bench.Assembly.Card.SceneFilePath).OverrideFailureMessage("the card stays the shipped one").IsEqual(MachineAssembly.ModelPath("base/graphics-card/vga16"));
    }

    [TestCase]
    public async Task The_mouse_over_each_test_part_shows_the_name_in_its_part_file_and_not_the_label_in_its_model()
    {
        using var libraries = PartsPaths.WithTestLibrary();
        using var job = ShopDataPath.Use(PartsPaths.SwapJobFile);
        using var runner = LoadSwapped();
        await StartAt.CoverOff(runner);
        var picker = PickerOf(runner);
        foreach (var (id, node, name) in TestParts)
        {
            // the model as the file holds it: its own label is not the name
            var bare = GD.Load<PackedScene>(MachineAssembly.ModelPath(id)).Instantiate<Node3D>();
            AssertThat(ModelData.ParseLabel(ModelExtras.Of(MachineAssembly.BodyOf(bare))).Value).IsEqual(ModelLabel);
            bare.Free();
            var part = Nodes.Find<Node3D>(Fitted(runner, id), node);
            var at = await ShowPart(runner, part) ?? throw new System.InvalidOperationException($"no view shows {id}");
            await MoveTo(runner, at);
            AssertThat(picker.HoveredLabel).OverrideFailureMessage($"{id}: the name over it").IsEqual(name);
            AssertThat(HudOf(runner).LabelText.Text).IsEqual(name);
        }
    }

    [TestCase]
    public void The_fan_plays_at_the_new_fans_level_with_the_cover_on_and_off()
    {
        using var libraries = PartsPaths.WithTestLibrary();
        using var job = ShopDataPath.Use(PartsPaths.SwapJobFile);
        using var runner = LoadSwapped();
        var bench = BenchOf(runner);
        AssertThat(bench.Sound.Fan.VolumeDb).OverrideFailureMessage("the cover is on").IsEqualApprox(CoverOnDb, Tolerances.Computed);
        AssertThat((float)FanLevel.Decibels(bench.Shop.Data, coverClosed: false)).IsEqualApprox(CoverOffDb, Tolerances.Computed);
    }

    [TestCase]
    public async Task The_start_up_text_shows_the_new_disks_size_and_the_disk_light_flickers_while_it_is_read()
    {
        using var libraries = PartsPaths.WithTestLibrary();
        using var job = ShopDataPath.Use(PartsPaths.SwapJobFile);
        using var runner = SceneRunners.Load(MainScene, TestClock.Sampled);
        var bench = BenchOf(runner);
        var post = bench.Shop.Data.Post;
        var seconds = bench.Shop.Machine.StartUpSeconds + post.CountSeconds + ((post.Lines.Count + 1) * post.LineSeconds);
        FitWorkingCard(bench.Shop.Machine);
        await ClickPowerSwitch(runner);
        var disk = bench.Lights.DiskLed;
        await Wait.Until(runner, () => PowerLights.ColourOf(disk) == PowerLights.Green, TestTimings.Beyond(seconds), "the disk light to flicker on");
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.EndsWith(post.Prompt, System.StringComparison.Ordinal), TestTimings.Beyond(seconds), "the prompt");
        AssertThat(bench.MonitorDisplay.Text.Contains(NewDiskLine, System.StringComparison.Ordinal)).OverrideFailureMessage(bench.MonitorDisplay.Text).IsTrue();
        AssertThat(bench.MonitorDisplay.Text.Contains(ShippedDiskLine, System.StringComparison.Ordinal)).IsFalse();
        AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage("the fan whirrs while the power is on").IsTrue();
    }

    // The reload case (the plan's "Don't block reloading parts at runtime"): in one run, the main scene is loaded on the shipped parts, the settings are pointed at the test library and
    // its job, and it is loaded again; the second has the new models, names and facts, and nothing of the first is in it.
    [TestCase]
    public async Task The_scene_loaded_again_after_the_settings_change_has_the_new_parts_and_nothing_from_the_first()
    {
        Node3D[] firstParts;
        using (var first = LoadSwapped())
        {
            await first.SimulateFrames(TestFrames.SettleFrames);
            firstParts = BenchOf(first).FittedParts.ToArray();
            AssertThat(Fitted(first, ShippedDiskId)).IsNotNull();
            AssertThat(BenchOf(first).Shop.Data.Parts.Build.Parts.Select(f => f.Part.Id)).Contains(new[] { "base/motherboard/mb386", "base/power-supply/abc1", "base/drive-cage/cage525" });
            AssertThat(ShopLoader.PartsPaths.Count).OverrideFailureMessage("the test library is not shipped").IsEqual(1);
        }

        AssertThat(firstParts.Any(node => IsInstanceValid(node))).OverrideFailureMessage("the first scene is gone").IsFalse();
        using var libraries = PartsPaths.WithTestLibrary();
        using var job = ShopDataPath.Use(PartsPaths.SwapJobFile);
        using var second = LoadSwapped();
        await second.SimulateFrames(TestFrames.SettleFrames);
        var data = BenchOf(second).Shop.Data;
        AssertThat(data.Parts.Build.Parts.Select(f => f.Part.Id)).Contains(new[] { BoardId, SupplyId });
        AssertThat(data.Parts.Drives.Single().Megabytes).IsEqual(NewDiskMegabytes);
        AssertThat(Fitted(second, DiskId)).IsNotNull();
        AssertThat(BenchOf(second).FittedParts.Any(node => node.SceneFilePath == MachineAssembly.ModelPath(ShippedDiskId))).IsFalse();
        AssertThat(BenchOf(second).FittedParts.Any(firstParts.Contains)).OverrideFailureMessage("a node of the first scene is in the second").IsFalse();
    }

    private static bool IsInstanceValid(GodotObject node) => GodotObject.IsInstanceValid(node);
}
