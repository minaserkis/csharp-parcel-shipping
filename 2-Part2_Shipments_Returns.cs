// ============================================================
// PART 2 (Person 2): Parcels, Shipments, Pickups, Returns & Claims
// Patterns: Composite, Builder, Command, Chain of Responsibility
// (If you are only 2 people: put the Command section in Part 1's file.)
// ============================================================
using System.Collections.Generic;

// ------------------------------------------------------------
// PATTERN 4: COMPOSITE - a single parcel and a bundle of parcels are used the same way.
// ------------------------------------------------------------
public interface IParcelItem
{
    double GetWeight();
    string Describe();
}
public class Parcel : IParcelItem                      // leaf
{
    public string Content; public double WeightKg;
    public Parcel(string content, double weightKg) { Content = content; WeightKg = weightKg; }
    public double GetWeight() { return WeightKg; }
    public string Describe() { return Content + " (" + WeightKg + "kg)"; }
}
public class ParcelBundle : IParcelItem                // composite: holds other items
{
    private List<IParcelItem> items = new List<IParcelItem>();
    public void Add(IParcelItem item) { items.Add(item); }
    public double GetWeight()
    {
        double total = 0;
        foreach (IParcelItem i in items) total = total + i.GetWeight();
        return total;
    }
    public string Describe()
    {
        string text = "Bundle[";
        foreach (IParcelItem i in items) text = text + i.Describe() + "; ";
        return text + "]";
    }
}

// ------------------------------------------------------------
// Shipment: the main object that travels through the system.
// ------------------------------------------------------------
public class Shipment
{
    public int Id;
    public User Sender;
    public Address From;
    public Address To;
    public IParcelItem Contents;
    public ICarrier Carrier;
    public double Price;
    public bool Insured;
    public string TrackingNumber;
    public int PickupDay = 0;                          // 0 = no pickup yet
    public bool HadException = false;
    public ShipmentState State = new CreatedState();   // see Part 3 (State pattern)
    public List<string> History = new List<string>();
    public List<IShipmentObserver> Observers = new List<IShipmentObserver>();   // see Part 3

    public string MakeLabel()
    {
        return "LABEL " + TrackingNumber + " | " + Carrier.Name + " | From: " + From + " | To: " + To
             + " | " + Contents.GetWeight() + "kg";
    }
    // called by the State classes (Part 3)
    public void ChangeState(ShipmentState newState)
    {
        State = newState;
        History.Add(newState.Name);
        foreach (IShipmentObserver o in Observers) o.Update(this);
    }
    public void Advance() { State.Advance(this); }
    public void ReportProblem() { State.ReportProblem(this); }
    public void Return() { State.Return(this); }
}

// ------------------------------------------------------------
// PATTERN 5: BUILDER - build a shipment step by step, then check it before creating it.
// ------------------------------------------------------------
public class ShipmentBuilder
{
    private Shipment s = new Shipment();
    public ShipmentBuilder Sender(User u) { s.Sender = u; return this; }
    public ShipmentBuilder From(Address a) { s.From = a; return this; }
    public ShipmentBuilder To(Address a) { s.To = a; return this; }
    public ShipmentBuilder Contents(IParcelItem c) { s.Contents = c; return this; }
    public ShipmentBuilder Carrier(ICarrier c) { s.Carrier = c; return this; }
    public ShipmentBuilder Insured(bool value) { s.Insured = value; return this; }

    public Shipment Build(int id)
    {
        if (s.Sender == null) throw new Exception("Sender is missing");
        if (s.From == null || s.To == null) throw new Exception("Address is missing");
        if (s.Contents == null || s.Contents.GetWeight() <= 0) throw new Exception("Parcel weight must be more than 0");
        if (s.Carrier == null) throw new Exception("Choose a carrier first");
        s.Id = id;
        s.Price = Math.Round(s.Carrier.GetPrice(s.Contents.GetWeight(), s.To.DistanceKm, s.Insured), 2);
        s.TrackingNumber = s.Carrier.NewTrackingNumber(id);
        s.History.Add("Created");
        return s;
    }
}

// ------------------------------------------------------------
// PATTERN 6: COMMAND - every pickup action is an object. This gives us an audit history and Undo.
// ------------------------------------------------------------
public interface IPickupCommand
{
    string Execute();
    string Undo();
}
public class PickupManager
{
    public const int MaxPerDay = 2;                    // capacity rule
    public List<Shipment> Scheduled = new List<Shipment>();
    public List<string> AuditLog = new List<string>();
    private Stack<IPickupCommand> done = new Stack<IPickupCommand>();

    public int CountOnDay(int day)
    {
        int n = 0;
        foreach (Shipment s in Scheduled) if (s.PickupDay == day) n++;
        return n;
    }
    public string Run(IPickupCommand cmd)
    {
        string message = cmd.Execute();
        if (!message.StartsWith("Error")) done.Push(cmd);
        AuditLog.Add(message);
        return message;
    }
    public string UndoLast()
    {
        if (done.Count == 0) return "Nothing to undo";
        string message = "UNDO: " + done.Pop().Undo();
        AuditLog.Add(message);
        return message;
    }
}
public class SchedulePickupCommand : IPickupCommand
{
    private PickupManager m; private Shipment s; private int day;
    public SchedulePickupCommand(PickupManager m, Shipment s, int day) { this.m = m; this.s = s; this.day = day; }
    public string Execute()
    {
        if (s.PickupDay != 0) return "Error: pickup already scheduled for #" + s.Id;
        if (m.CountOnDay(day) >= PickupManager.MaxPerDay) return "Error: day " + day + " is full";
        s.PickupDay = day; m.Scheduled.Add(s);
        return "Pickup for #" + s.Id + " scheduled on day " + day;
    }
    public string Undo() { s.PickupDay = 0; m.Scheduled.Remove(s); return "Pickup of #" + s.Id + " removed"; }
}
public class ReschedulePickupCommand : IPickupCommand
{
    private PickupManager m; private Shipment s; private int newDay; private int oldDay;
    public ReschedulePickupCommand(PickupManager m, Shipment s, int newDay) { this.m = m; this.s = s; this.newDay = newDay; }
    public string Execute()
    {
        if (s.PickupDay == 0) return "Error: no pickup to reschedule";
        if (m.CountOnDay(newDay) >= PickupManager.MaxPerDay) return "Error: day " + newDay + " is full";
        oldDay = s.PickupDay; s.PickupDay = newDay;
        return "Pickup for #" + s.Id + " moved from day " + oldDay + " to day " + newDay;
    }
    public string Undo() { s.PickupDay = oldDay; return "Pickup of #" + s.Id + " moved back to day " + oldDay; }
}
public class CancelPickupCommand : IPickupCommand
{
    private PickupManager m; private Shipment s; private int oldDay;
    public CancelPickupCommand(PickupManager m, Shipment s) { this.m = m; this.s = s; }
    public string Execute()
    {
        if (s.PickupDay == 0) return "Error: no pickup to cancel";
        oldDay = s.PickupDay; s.PickupDay = 0; m.Scheduled.Remove(s);
        return "Pickup for #" + s.Id + " cancelled";
    }
    public string Undo() { s.PickupDay = oldDay; m.Scheduled.Add(s); return "Pickup of #" + s.Id + " restored on day " + oldDay; }
}

// ------------------------------------------------------------
// PATTERN 7: CHAIN OF RESPONSIBILITY - a claim/return goes along a chain of checkers.
// Each one either stops it (rejects), approves it, or passes it on.
// ------------------------------------------------------------
public class Claim
{
    public Shipment Shipment;
    public string Type;          // "Return", "Damaged", "Lost" or "Late"
    public double Amount;
    public string Status = "New";
    public string Reason = "";
}
public abstract class ClaimHandler
{
    protected ClaimHandler next;
    public ClaimHandler SetNext(ClaimHandler h) { next = h; return h; }
    public abstract void Handle(Claim c);
    protected void Pass(Claim c) { if (next != null) next.Handle(c); }
}
public class EligibilityHandler : ClaimHandler        // 1) is the claim allowed at all?
{
    public override void Handle(Claim c)
    {
        string state = c.Shipment.State.Name;
        string problem = "";
        if ((c.Type == "Return" || c.Type == "Damaged") && state != "Delivered") problem = "Parcel was not delivered yet";
        if (c.Type == "Lost" && (state == "Delivered" || state == "Created")) problem = "Parcel is not lost";
        if (c.Type == "Late" && !c.Shipment.HadException) problem = "No delay was recorded";
        if (problem != "") { c.Status = "Rejected"; c.Reason = problem; }
        else Pass(c);
    }
}
public class AutoApproveHandler : ClaimHandler        // 2) small amounts are approved automatically
{
    public override void Handle(Claim c)
    {
        if (c.Amount <= 50) { c.Status = "Approved"; c.Reason = "Small amount, approved automatically"; }
        else Pass(c);
    }
}
public class ManagerReviewHandler : ClaimHandler      // 3) big amounts wait for a manager
{
    public override void Handle(Claim c) { c.Status = "Pending manager review"; c.Reason = "Amount is more than 50"; }
}
