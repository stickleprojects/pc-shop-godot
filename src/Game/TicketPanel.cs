using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>The job ticket (R1): the customer, the machine, the complaint and the pay, where the job is, and the Accept and Hand back buttons.</summary>
public partial class TicketPanel : PanelContainer
{
    /// <summary>The customer's name.</summary>
    public Label Customer => GetNode<Label>("%CustomerText");

    /// <summary>The machine's name and year.</summary>
    public Label Machine => GetNode<Label>("%MachineText");

    /// <summary>What the customer says is wrong.</summary>
    public Label Complaint => GetNode<Label>("%ComplaintText");

    /// <summary>What the job pays.</summary>
    public Label Pay => GetNode<Label>("%PayText");

    /// <summary>Where the job is: offered, accepted or closed.</summary>
    public Label State => GetNode<Label>("%StateText");

    /// <summary>The Accept button, shown while the job is on offer.</summary>
    public Button Accept => GetNode<Button>("%AcceptButton");

    /// <summary>The Hand back button, shown while the job is accepted.</summary>
    public Button HandBack => GetNode<Button>("%HandBackButton");

    /// <summary>Fills the ticket from <paramref name="shop"/>, keeps its state in step with the job, and shows a refused hand-back on <paramref name="message"/>.</summary>
    public void Setup(Shop shop, MessageLine message)
    {
        Customer.Text = shop.Data.Customer;
        Machine.Text = ShopText.MachineLine(shop.Data.Machine);
        Complaint.Text = shop.Data.Complaint;
        Pay.Text = ShopText.PayLine(shop.Data.Pay);
        Accept.Pressed += () => shop.Job.Accept();
        HandBack.Pressed += () =>
        {
            if (shop.Job.TryHandBack(shop.Machine, shop.Wallet) is { } refusal)
            {
                message.ShowRefusal(refusal);
            }
        };
        shop.Job.Changed += () => Refresh(shop.Job);
        Refresh(shop.Job);
    }

    private void Refresh(Job job)
    {
        State.Text = ShopText.StateLine(job.State);
        Accept.Visible = job.State == JobState.Offered;
        HandBack.Visible = job.State == JobState.Accepted;
    }
}
