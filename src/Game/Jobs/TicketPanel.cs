using System;
using System.Collections.Generic;
using Godot;
using PcShop.Controller;
using PcShop.Core.Chassis;
using PcShop.Core.Checks;
using PcShop.Core.Jobs;
using PcShop.Game.Display;
using PcShop.Presentation;

namespace PcShop.Game.Jobs;

/// <summary>
/// The job ticket (R1): the customer, the machine, the complaint and the pay, where the job is, the list of what counts as done
/// (ticked as the last Hand back found it, never live), and the Accept and Hand back buttons.
/// </summary>
public partial class TicketPanel : PanelContainer
{
    private readonly List<Label> _criteria = new();
    private readonly List<CriterionMarkView> _marks = new();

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

    /// <summary>One line for each of the job's criteria, in the job's order: its words, ticked when the last Hand back found it met.</summary>
    public IReadOnlyList<Label> Criteria => _criteria;

    /// <summary>The marks beside the criteria, in the same order.</summary>
    public IReadOnlyList<CriterionMarkView> Marks => _marks;

    /// <summary>The Accept button, shown while the job is on offer.</summary>
    public Button Accept => GetNode<Button>("%AcceptButton");

    /// <summary>The Hand back button, shown while the job is accepted.</summary>
    public Button HandBack => GetNode<Button>("%HandBackButton");

    /// <summary>
    /// Fills the ticket from <paramref name="shop"/>, keeps its state in step with the job, and shows a refused hand-back on <paramref name="message"/>.
    /// <paramref name="closure"/> says how the case is closed up at the moment of each press.
    /// </summary>
    public void Setup(Shop shop, MessageLine message, Func<CaseClosure> closure)
    {
        Customer.Text = shop.Data.Customer;
        Machine.Text = ShopText.MachineLine(shop.Data.Machine);
        Complaint.Text = shop.Data.Complaint;
        Pay.Text = ShopText.PayLine(shop.Data.Pay);
        Accept.Pressed += () => shop.Job.Accept();
        AddCriteria(shop.Job);
        HandBack.Pressed += () =>
        {
            var result = shop.Job.TryHandBack(HandBackFacts.From(shop.Machine, closure()), shop.Wallet);
            switch (result.Outcome)
            {
                case HandBackOutcome.NotDone:
                    message.ShowText(shop.ReplyTo(result.Problem!.Value));
                    break;
                case HandBackOutcome.NoOpenJob:
                    message.ShowRefusal(Refusal.NoOpenJob);
                    break;
            }
        };
        shop.Job.Changed += () => Refresh(shop.Job);
        shop.Job.HandBackChecked += () => ShowMarks(shop.Job);
        Refresh(shop.Job);
    }

    // The list sits between the state and the buttons.
    private void AddCriteria(Job job)
    {
        var lines = State.GetParent();
        var place = State.GetIndex() + 1;
        for (var index = 0; index < job.Criteria.Count; index++)
        {
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Name = $"Criterion{index}" };
            var mark = new CriterionMarkView();
            var words = new Label { MouseFilter = MouseFilterEnum.Ignore, Text = job.Criteria[index].Words };
            row.AddChild(mark);
            row.AddChild(words);
            lines.AddChild(row);
            lines.MoveChild(row, place + index);
            _criteria.Add(words);
            _marks.Add(mark);
        }

        ShowMarks(job);
    }

    private void ShowMarks(Job job)
    {
        var marks = job.Marks;
        for (var index = 0; index < _marks.Count; index++)
        {
            _marks[index].Mark = marks[index];
        }
    }

    private void Refresh(Job job)
    {
        State.Text = ShopText.StateLine(job.State);
        Accept.Visible = job.State == JobState.Offered;
        HandBack.Visible = job.State == JobState.Accepted;
    }
}
