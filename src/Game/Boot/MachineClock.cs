using Godot;
using PcShop.Core.Chassis;

namespace PcShop.Game.Boot;

/// <summary>Passes the game's time to the machine every frame, which counts its start-up delay with it. It is a pausable node, so the Esc menu stops the time that reaches the machine.</summary>
public partial class MachineClock : Node
{
    private Machine? _machine;

    /// <summary>Gives the clock the machine it passes time to.</summary>
    public void Setup(Machine machine) => _machine = machine;

    public override void _Process(double delta) => _machine?.Advance(delta);
}
