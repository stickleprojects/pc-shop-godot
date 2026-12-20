using Godot;
using PcShop.Core.Jobs;
using PcShop.Game.Display;
using PcShop.Presentation;

namespace PcShop.Game.Jobs;

/// <summary>The stock panel (R7): the one working VGA card with its price, and a Take button. A refusal goes to the message line.</summary>
public partial class StockPanel : PanelContainer
{
    /// <summary>The label with the item and its price.</summary>
    public Label Item => GetNode<Label>("%StockText");

    /// <summary>The Take button.</summary>
    public Button Take => GetNode<Button>("%TakeButton");

    /// <summary>Lists <paramref name="shop"/>'s stock item; Take buys it, and a refusal is shown on <paramref name="message"/>.</summary>
    public void Setup(Shop shop, MessageLine message)
    {
        Item.Text = ShopText.StockLine(shop.Stock.Name, shop.Stock.Price);
        Take.Pressed += () =>
        {
            if (shop.Stock.TryTake() is { } refusal)
            {
                message.ShowRefusal(refusal);
            }
        };
    }
}
