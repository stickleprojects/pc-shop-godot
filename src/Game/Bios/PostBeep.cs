using Godot;
using PcShop.Core.Bios;
using PcShop.Core.Chassis;
using PcShop.Game.Audio;

namespace PcShop.Game.Bios;

/// <summary>Sounds POST's beep code when the machine's power-on checks have run (<see cref="Machine.Checked"/>). There is no speaker part yet.</summary>
public partial class PostBeep : Node
{
    private Machine? _machine;
    private SoundPlayer? _sound;

    /// <summary>Gives the beep what it works with.</summary>
    public void Setup(Machine machine, SoundPlayer sound)
    {
        _machine = machine;
        _sound = sound;
        machine.Checked += Play;
    }

    public override void _ExitTree()
    {
        if (_machine is not null)
        {
            _machine.Checked -= Play;
        }
    }

    private void Play(PostResult result)
    {
        if (result.Beep is { } beep)
        {
            _sound!.PlayBeep(beep);
        }
    }
}
