using Godot;
using PcShop.Core.Audio;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Game.Chassis;
using PcShop.Game.Jobs;
using PcShop.Game.Workbench;
using PcShop.Presentation;

namespace PcShop.Game.Display;

/// <summary>
/// The on-screen layer above the 3D view: the tool bar and the hover label, drawn at 640x480 like
/// everything else (the colour limit covers it).
/// </summary>
public partial class Hud : CanvasLayer
{
    private Control? _panel;
    private Label? _text;

    /// <summary>The parent of the panels that are put away while a part is held: the tool bar, the ticket, the money, the stock, the bin and the tray.</summary>
    public Control Panels => GetNode<Control>("%Panels");

    /// <summary>True while those panels are shown; each keeps its own shown or hidden state under the parent.</summary>
    public bool PanelsShown
    {
        get => Panels.Visible;
        set => Panels.Visible = value;
    }

    /// <summary>The tool bar.</summary>
    public Toolbar Toolbar => GetNode<Toolbar>("%Toolbar");

    /// <summary>The tray at the bottom right.</summary>
    public TrayView Tray => GetNode<TrayView>("%Tray");

    /// <summary>The job ticket.</summary>
    public TicketPanel Ticket => GetNode<TicketPanel>("%Ticket");

    /// <summary>The money readout.</summary>
    public MoneyView Money => GetNode<MoneyView>("%Money");

    /// <summary>The stock panel.</summary>
    public StockPanel Stock => GetNode<StockPanel>("%Stock");

    /// <summary>The bin.</summary>
    public BinPanel Bin => GetNode<BinPanel>("%Bin");

    /// <summary>The line that says why a guard refused.</summary>
    public MessageLine Message => GetNode<MessageLine>("%Message");

    /// <summary>The strip that shows a sound's caption.</summary>
    public CaptionStrip Captions => GetNode<CaptionStrip>("%Captions");

    /// <summary>The label's text control (what the player reads).</summary>
    public Label LabelText => _text ??= GetNode<Label>("%HoverText");

    /// <summary>The label's background panel, around the text.</summary>
    public Control LabelPanel => _panel ??= GetNode<Control>("%HoverPanel");

    /// <summary>True while the hover label is shown.</summary>
    public bool LabelVisible => LabelPanel.Visible;

    /// <summary>Gives the panels the shop they show; <paramref name="closure"/> is asked at each press of Hand back for how the case is closed up.</summary>
    public void Setup(Shop shop, System.Func<CaseClosure> closure)
    {
        Money.Setup(shop.Wallet);
        Ticket.Setup(shop, Message, closure);
        Stock.Setup(shop, Message);
    }

    /// <summary>Shows <paramref name="text"/> beside the pointer at <paramref name="cursor"/>, kept inside the frame.</summary>
    public void ShowLabel(string text, Vector2 cursor)
    {
        LabelText.Text = text;
        LabelPanel.Visible = true;
        LabelPanel.ResetSize();
        var size = LabelPanel.GetCombinedMinimumSize();
        var frame = GetViewport().GetVisibleRect().Size;
        LabelPanel.Position = LabelPlacement.Place(cursor, size, frame);
    }

    /// <summary>Hides the label.</summary>
    public void HideLabel() => LabelPanel.Visible = false;
}
