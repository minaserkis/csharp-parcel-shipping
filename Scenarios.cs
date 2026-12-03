// Program.cs content is at the bottom of this file (Main).
// ============================================================
// One small runnable scenario for each pattern.  Run:  dotnet run -- scenarios
// ============================================================
using System.Collections.Generic;

public static class Scenarios
{
    static void Title(string text) { Console.WriteLine(); Console.WriteLine("=== " + text + " ==="); }

    public static void RunAll()
    {
        Strategy(); Adapter(); FactoryMethod(); Composite(); Builder(); Command(); Chain(); State(); Observer(); Facade();
    }

    static Shipment Quick(ShippingFacade app, int carrier)
    {
        User mona = app.FindUser("Mona Shop");
        return app.CreateShipment(mona, mona.AddressBook[1], new Parcel("Book", 1), app.Carriers[carrier], false);
    }

    static void Strategy()
    {
        Title("1. STRATEGY - same parcel (2kg, 250km), different price rules");
        IPricingStrategy[] all = { new WeightPricing(), new DistancePricing(), new FlatPricing() };
        foreach (IPricingStrategy p in all) Console.WriteLine(p.GetType().Name + " -> " + p.Calculate(2, 250));
    }
    static void Adapter()
    {
        Title("2. ADAPTER - GlobalCourierApi (grams/meters) used as a normal ICarrier");
        ICarrier c = new GlobalCourierAdapter();
        Console.WriteLine(c.Name + " price for 2kg, 250km = " + c.GetPrice(2, 250, false) + ", waybill = " + c.NewTrackingNumber(7));
    }
    static void FactoryMethod()
    {
        Title("3. FACTORY METHOD - each creator makes its own carrier");
        List<ICarrier> list = new List<ICarrier>();
        CarrierCreator[] creators = { new SpeedyCreator(), new EcoCreator(), new LocalCreator(), new GlobalCreator() };
        foreach (CarrierCreator c in creators) Console.WriteLine("Created: " + c.CreateAndAdd(list).Name);
    }
    static void Composite()
    {
        Title("4. COMPOSITE - a bundle is used like one parcel");
        ParcelBundle bundle = new ParcelBundle();
        bundle.Add(new Parcel("Shirt", 0.5)); bundle.Add(new Parcel("Jeans", 0.8));
        ParcelBundle big = new ParcelBundle();
        big.Add(bundle); big.Add(new Parcel("Shoes", 1.2));
        Console.WriteLine(big.Describe() + " total = " + big.GetWeight() + "kg");
    }
    static void Builder()
    {
        Title("5. BUILDER - build a shipment, and a wrong one is refused");
        ShippingFacade app = new ShippingFacade();
        User mona = app.FindUser("Mona Shop");
        Shipment s = new ShipmentBuilder().Sender(mona).From(mona.AddressBook[0]).To(mona.AddressBook[2])
            .Contents(new Parcel("Lamp", 3)).Carrier(app.Carriers[1]).Insured(true).Build(1);
        Console.WriteLine(s.MakeLabel() + " | price " + s.Price);
        try { new ShipmentBuilder().Sender(mona).Build(2); }
        catch (Exception e) { Console.WriteLine("Refused: " + e.Message); }
    }
    static void Command()
    {
        Title("6. COMMAND - pickups with audit log, capacity (2/day) and undo");
        ShippingFacade app = new ShippingFacade();
        User karim = app.FindUser("Karim");
        Shipment a = Quick(app, 0), b = Quick(app, 1), c = Quick(app, 2);
        Console.WriteLine(app.SchedulePickup(karim, a, 1));
        Console.WriteLine(app.SchedulePickup(karim, b, 1));
        Console.WriteLine(app.SchedulePickup(karim, c, 1));       // day is full
        Console.WriteLine(app.ReschedulePickup(karim, b, 2));
        Console.WriteLine(app.Pickups.UndoLast());                // undo the move
        Console.WriteLine("Audit log has " + app.Pickups.AuditLog.Count + " lines");
    }
    static void Chain()
    {
        Title("7. CHAIN OF RESPONSIBILITY - claims: eligibility > auto-approve > manager");
        ShippingFacade app = new ShippingFacade();
        User karim = app.FindUser("Karim");
        Shipment s = Quick(app, 0);
        Console.WriteLine("Damaged before delivery: " + app.OpenClaim(s, "Damaged", 20).Status);
        app.SchedulePickup(karim, s, 1);
        for (int i = 0; i < 4; i++) app.Advance(s);
        Console.WriteLine("Damaged 20 : " + app.OpenClaim(s, "Damaged", 20).Status);
        Console.WriteLine("Damaged 200: " + app.OpenClaim(s, "Damaged", 200).Status);
    }
    static void State()
    {
        Title("8. STATE - delivery stages, a delay, and a return");
        ShippingFacade app = new ShippingFacade();
        Shipment s = Quick(app, 0);
        Console.WriteLine(app.Advance(s));                         // no pickup yet -> error
        app.SchedulePickup(app.FindUser("Karim"), s, 1);
        Console.WriteLine(app.Advance(s)); Console.WriteLine(app.Advance(s));
        Console.WriteLine(app.ReportProblem(s));                   // delay
        Console.WriteLine(app.Advance(s)); Console.WriteLine(app.Advance(s)); Console.WriteLine(app.Advance(s));
        Claim r = app.OpenClaim(s, "Return", 10);
        Console.WriteLine("Return claim: " + r.Status + " -> shipment is " + s.State.Name);
    }
    static void Observer()
    {
        Title("9. OBSERVER - customer is notified on every change");
        ShippingFacade app = new ShippingFacade();
        Shipment s = Quick(app, 0);
        app.SchedulePickup(app.FindUser("Karim"), s, 1);
        for (int i = 0; i < 4; i++) app.Advance(s);
        foreach (string m in app.Notifications.Messages) Console.WriteLine(m);
    }
    static void Facade()
    {
        Title("10. FACADE - one class, the whole workflow, plus a report");
        ShippingFacade app = new ShippingFacade();
        User mona = app.FindUser("Mona Shop");
        List<Quote> quotes = app.GetQuotes(2, 250, false);
        Console.WriteLine("Cheapest: " + quotes[0].Carrier.Name + " " + quotes[0].Price);
        Shipment s = app.CreateShipment(mona, mona.AddressBook[2], new Parcel("Books", 2), quotes[0].Carrier, false);
        app.SchedulePickup(app.FindUser("Karim"), s, 1);
        for (int i = 0; i < 4; i++) app.Advance(s);
        Console.WriteLine(app.Report());
        try { app.CreateShipment(app.FindUser("Ali Hassan"), mona.AddressBook[1], new Parcel("x", 1), app.Carriers[0], false); }
        catch (Exception e) { Console.WriteLine("Customer tried to ship: " + e.Message); }
    }
}
public class Program
{
    public static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "scenarios") Scenarios.RunAll();
        else Gui.Start(5055);
    }
}
