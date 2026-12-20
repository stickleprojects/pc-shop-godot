using Godot;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;
using PcShop.Game.Workbench;

namespace PcShop.Game.Parts;

/// <summary>What a loose part's model shows of what it holds: a cage in hand or in the box shows its disk only while it holds one.</summary>
public static class PartLook
{
    /// <summary>Shows or hides the disk drawn in the loose cage model <paramref name="model"/> as <paramref name="part"/> holds one or not; any other part is left as it is.</summary>
    public static void ShowHeld(Node3D model, IPart part)
    {
        if (part is DriveCage cage && model.FindChild(BenchProps.HeldName, true, false) is Node3D held)
        {
            held.Visible = cage.Held.Count > 0;
        }
    }
}
