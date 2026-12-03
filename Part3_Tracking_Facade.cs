// ============================================================
// PART 3 (Person 3): Tracking, Notifications, Reports, Facade, GUI
// Patterns: State, Observer, Facade   (GUI is in Gui.cs)
// ============================================================
using System.Collections.Generic;

// ------------------------------------------------------------
// PATTERN 8: STATE - the shipment behaves differently in each delivery stage.
// Each stage is a class that knows what can happen next.
// ------------------------------------------------------------
public abstract class ShipmentState
{
    public abstract string Name { get; }
    public virtual void Advance(Shipment s) { throw new Exception("Cannot move forward from " + Name); }
    public virtual void ReportProblem(Shipment s) { throw new Exception("Cannot report a problem in state " + Name); }
    public virtual void Return(Shipment s) { throw new Exception("Cannot return a parcel in state " + Name); }
}
public class CreatedState : ShipmentState
{
    public override string Name { get { return "Created"; } }
    public override void Advance(Shipment s)
    {
        if (s.PickupDay == 0) throw new Exception("Schedule a pickup first");
        s.ChangeState(new PickedUpState());
    }
}
public class PickedUpState : ShipmentState
{
    public override string Name { get { return "Picked up"; } }
    public override void Advance(Shipment s) { s.ChangeState(new InTransitState()); }
}
public class InTransitState : ShipmentState
{
    public override string Name { get { return "In transit"; } }
    public override void Advance(Shipment s) { s.ChangeState(new OutForDeliveryState()); }
    public override void ReportProblem(Shipment s) { s.HadException = true; s.ChangeState(new ExceptionState()); }
}
public class OutForDeliveryState : ShipmentState
{
    public override string Name { get { return "Out for delivery"; } }
    public override void Advance(Shipment s) { s.ChangeState(new DeliveredState()); }
    public override void ReportProblem(Shipment s) { s.HadException = true; s.ChangeState(new ExceptionState()); }
}
public class ExceptionState : ShipmentState           // delivery problem; after fixing, goes back to transit
{
    public override string Name { get { return "Delivery exception"; } }
    public override void Advance(Shipment s) { s.ChangeState(new InTransitState()); }
}
public class DeliveredState : ShipmentState
{
    public override string Name { get { return "Delivered"; } }
    public override void Return(Shipment s) { s.ChangeState(new ReturnedState()); }
}
public class ReturnedState : ShipmentState
{
    public override string Name { get { return "Returned"; } }
}

// ------------------------------------------------------------
// PATTERN 9: OBSERVER - whoever subscribed is told automatically when the status changes.
// ------------------------------------------------------------
public interface IShipmentObserver
{
    void Update(Shipment s);
}
public class NotificationLog
{
    public List<string> Messages = new List<string>();
}
public class EmailNotifier : IShipmentObserver
{
    private NotificationLog log;
    public EmailNotifier(NotificationLog log) { this.log = log; }
    public void Update(Shipment s) { log.Messages.Add("EMAIL to " + s.To.Name + ": parcel " + s.TrackingNumber + " is now '" + s.State.Name + "'"); }
}
public class SmsNotifier : IShipmentObserver
{
    private NotificationLog log;
    public SmsNotifier(NotificationLog log) { this.log = log; }
    public void Update(Shipment s)
    {
        if (s.State.Name == "Out for delivery" || s.State.Name == "Delivered" || s.State.Name == "Delivery exception")
            log.Messages.Add("SMS to " + s.To.Name + ": " + s.State.Name);
    }
}

// ------------------------------------------------------------
// Reports
// ------------------------------------------------------------
public class ReportService
{
    public string Build(List<Shipment> shipments, List<Claim> claims)
    {
        int delivered = 0, onTime = 0, exceptions = 0;
        double revenue = 0, claimCost = 0;
        foreach (Shipment s in shipments)
        {
            revenue = revenue + s.Price;
            if (s.HadException) exceptions++;
            if (s.State.Name == "Delivered") { delivered++; if (!s.HadException) onTime++; }
        }
        foreach (Claim c in claims) if (c.Status == "Approved") claimCost = claimCost + c.Amount;
        string text = "Shipments: " + shipments.Count + " | Delivered: " + delivered + " | Exceptions: " + exceptions;
        if (delivered > 0) text = text + " | On-time: " + (onTime * 100 / delivered) + "%";
        text = text + " | Shipping revenue: " + revenue + " | Approved claims cost: " + claimCost;
        return text;
    }
    public Dictionary<string, int> ShipmentsPerCarrier(List<Shipment> shipments)
    {
        Dictionary<string, int> result = new Dictionary<string, int>();
        foreach (Shipment s in shipments)
        {
            if (!result.ContainsKey(s.Carrier.Name)) result[s.Carrier.Name] = 0;
            result[s.Carrier.Name]++;
        }
        return result;
    }
}

// ------------------------------------------------------------
// PATTERN 10: FACADE - one simple class that hides everything above.
// The GUI only talks to this class.
// ------------------------------------------------------------
public class ShippingFacade
{
    public List<User> Users = new List<User>();
    public List<ICarrier> Carriers = new List<ICarrier>();
    public List<Shipment> Shipments = new List<Shipment>();
    public List<Claim> Claims = new List<Claim>();
    public PickupManager Pickups = new PickupManager();
    public NotificationLog Notifications = new NotificationLog();
    public QuoteService Quotes;
    private ClaimHandler claimChain;
    private ReportService reports = new ReportService();
    private int nextId = 1;

    public ShippingFacade()
    {
        // Factory Method: create the carriers
        new SpeedyCreator().CreateAndAdd(Carriers);
        new EcoCreator().CreateAndAdd(Carriers);
        new LocalCreator().CreateAndAdd(Carriers);
        new GlobalCreator().CreateAndAdd(Carriers);
        Quotes = new QuoteService(Carriers);

        // Chain of Responsibility: connect the handlers
        ClaimHandler first = new EligibilityHandler();
        first.SetNext(new AutoApproveHandler()).SetNext(new ManagerReviewHandler());
        claimChain = first;

        // sample data
        User mona = new User("Mona Shop", Role.Merchant);
        mona.AddressBook.Add(new Address("Mona Shop", "Cairo", 0));
        mona.AddressBook.Add(new Address("Ali Hassan", "Alexandria", 220));
        mona.AddressBook.Add(new Address("Sara Adel", "Minya", 250));
        mona.AddressBook.Add(new Address("Omar Nabil", "Aswan", 880));
        Users.Add(mona);
        Users.Add(new User("Karim", Role.Dispatcher));
        Users.Add(new User("Ali Hassan", Role.Customer));
        Users.Add(new User("Admin", Role.Admin));
    }

    public User FindUser(string name)
    {
        foreach (User u in Users) if (u.Name == name) return u;
        return null;
    }
    public Shipment FindShipment(int id)
    {
        foreach (Shipment s in Shipments) if (s.Id == id) return s;
        return null;
    }
    public Shipment FindByTracking(string tracking)
    {
        foreach (Shipment s in Shipments) if (s.TrackingNumber == tracking) return s;
        return null;
    }

    public List<Quote> GetQuotes(double kg, int km, bool insured) { return Quotes.GetQuotes(kg, km, insured); }

    public Shipment CreateShipment(User sender, Address to, IParcelItem contents, ICarrier carrier, bool insured)
    {
        if (sender.Role != Role.Merchant && sender.Role != Role.Admin) throw new Exception("Only merchants can create shipments");
        ShipmentBuilder b = new ShipmentBuilder();
        b.Sender(sender).From(sender.AddressBook[0]).To(to).Contents(contents).Carrier(carrier).Insured(insured);
        Shipment s = b.Build(nextId++);
        s.Observers.Add(new EmailNotifier(Notifications));    // Observer: subscribe the customer
        s.Observers.Add(new SmsNotifier(Notifications));
        Shipments.Add(s);
        return s;
    }

    public string SchedulePickup(User by, Shipment s, int day)
    {
        if (by.Role != Role.Dispatcher && by.Role != Role.Admin) return "Error: only dispatchers can manage pickups";
        return Pickups.Run(new SchedulePickupCommand(Pickups, s, day));
    }
    public string ReschedulePickup(User by, Shipment s, int day)
    {
        if (by.Role != Role.Dispatcher && by.Role != Role.Admin) return "Error: only dispatchers can manage pickups";
        return Pickups.Run(new ReschedulePickupCommand(Pickups, s, day));
    }
    public string CancelPickup(User by, Shipment s)
    {
        if (by.Role != Role.Dispatcher && by.Role != Role.Admin) return "Error: only dispatchers can manage pickups";
        return Pickups.Run(new CancelPickupCommand(Pickups, s));
    }

    public string Advance(Shipment s)
    {
        try { s.Advance(); return "#" + s.Id + " is now: " + s.State.Name; }
        catch (Exception e) { return "Error: " + e.Message; }
    }
    public string ReportProblem(Shipment s)
    {
        try { s.ReportProblem(); return "#" + s.Id + " is now: " + s.State.Name; }
        catch (Exception e) { return "Error: " + e.Message; }
    }

    public Claim OpenClaim(Shipment s, string type, double amount)
    {
        Claim c = new Claim();
        c.Shipment = s; c.Type = type; c.Amount = amount;
        claimChain.Handle(c);
        if (c.Type == "Return" && c.Status == "Approved") s.Return();   // State pattern again
        Claims.Add(c);
        return c;
    }

    public string Report() { return reports.Build(Shipments, Claims); }
    public Dictionary<string, int> PerCarrier() { return reports.ShipmentsPerCarrier(Shipments); }
}
