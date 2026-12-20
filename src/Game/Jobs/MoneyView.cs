using Godot;
using PcShop.Core.Jobs;

namespace PcShop.Game.Jobs;

/// <summary>The money readout at the top of the screen (R7, R10).</summary>
public partial class MoneyView : PanelContainer
{
    /// <summary>The label with the money.</summary>
    public Label Text => GetNode<Label>("%MoneyText");

    /// <summary>Shows <paramref name="wallet"/>'s money now and whenever it changes.</summary>
    public void Setup(Wallet wallet)
    {
        Text.Text = wallet.Text;
        wallet.Changed += _ => Text.Text = wallet.Text;
    }
}
