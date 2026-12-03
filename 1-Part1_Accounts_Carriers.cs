// ============================================================
// PART 1 (Person 1): Accounts, Address Book, Carriers, Quotes
// Patterns: Strategy, Adapter, Factory Method
// ============================================================
using System.Collections.Generic;

public enum Role { Merchant, Dispatcher, Customer, Admin }

public class Address
{
    public string Name;
    public string City;
    public int DistanceKm;   // distance from our warehouse (simple way to price a trip)

    public Address(string name, string city, int distanceKm)
    {
        Name = name; City = city; DistanceKm = distanceKm;
    }
    public override string ToString() { return Name + " (" + City + ")"; }
}

public class User
{
    public string Name;
    public Role Role;
    public List<Address> AddressBook = new List<Address>();

    public User(string name, Role role) { Name = name; Role = role; }
}

public class Quote : IComparable<Quote>
{
    public ICarrier Carrier;
    public double Price;
    public int Days;

    public int CompareTo(Quote other) { return Price.CompareTo(other.Price); }  // cheapest first
}

// ------------------------------------------------------------
// PATTERN 1: STRATEGY  - each carrier calculates price in its own way.
// The carrier does not care how: it just asks its pricing strategy.
// ------------------------------------------------------------
public interface IPricingStrategy
{
    double Calculate(double weightKg, int distanceKm);
}
public class WeightPricing : IPricingStrategy      // cheap per km, pays mostly for weight
{
    public double Calculate(double kg, int km) { return 3 + kg * 1.5 + km * 0.005; }
}
public class DistancePricing : IPricingStrategy    // fast service, pays mostly for distance
{
    public double Calculate(double kg, int km) { return 8 + kg * 0.5 + km * 0.03; }
}
public class FlatPricing : IPricingStrategy        // one price for any parcel
{
    public double Calculate(double kg, int km) { return 12; }
}

// ------------------------------------------------------------
// Every courier company looks like this to the rest of the system.
// ------------------------------------------------------------
public interface ICarrier
{
    string Name { get; }
    int Days { get; }                                // delivery speed
    double GetPrice(double weightKg, int distanceKm, bool insured);
    string NewTrackingNumber(int shipmentId);        // each courier has its own format
}

public class BasicCarrier : ICarrier
{
    private string name;
    private int days;
    private string prefix;
    private IPricingStrategy pricing;                // <-- the Strategy

    public BasicCarrier(string name, int days, string prefix, IPricingStrategy pricing)
    {
        this.name = name; this.days = days; this.prefix = prefix; this.pricing = pricing;
    }
    public string Name { get { return name; } }
    public int Days { get { return days; } }
    public double GetPrice(double kg, int km, bool insured)
    {
        double price = pricing.Calculate(kg, km);
        if (insured) price = price + 5;              // optional service
        return price;
    }
    public string NewTrackingNumber(int id) { return prefix + "-" + (1000 + id); }
}

// ------------------------------------------------------------
// PATTERN 2: ADAPTER - a third-party courier has its OWN API (grams, meters...).
// We cannot change it, so the adapter makes it look like ICarrier.
// ------------------------------------------------------------
public class GlobalCourierApi       // pretend this is a library we got from the courier
{
    public double ComputeCharge(int grams, int meters) { return 10 + grams * 0.002 + meters * 0.00002; }
    public string NewWaybill(int number) { return "GC" + (500000 + number); }
}

public class GlobalCourierAdapter : ICarrier
{
    private GlobalCourierApi api = new GlobalCourierApi();
    public string Name { get { return "GlobalCourier"; } }
    public int Days { get { return 3; } }
    public double GetPrice(double kg, int km, bool insured)
    {
        double price = api.ComputeCharge((int)(kg * 1000), km * 1000);   // convert units
        if (insured) price = price + 5;
        return price;
    }
    public string NewTrackingNumber(int id) { return api.NewWaybill(id); }
}

// ------------------------------------------------------------
// PATTERN 3: FACTORY METHOD - subclasses decide WHICH carrier object to create.
// ------------------------------------------------------------
public abstract class CarrierCreator
{
    public abstract ICarrier CreateCarrier();        // the factory method

    public ICarrier CreateAndAdd(List<ICarrier> list)
    {
        ICarrier c = CreateCarrier();
        list.Add(c);
        return c;
    }
}
public class SpeedyCreator : CarrierCreator
{
    public override ICarrier CreateCarrier() { return new BasicCarrier("SpeedyExpress", 1, "SPX", new DistancePricing()); }
}
public class EcoCreator : CarrierCreator
{
    public override ICarrier CreateCarrier() { return new BasicCarrier("EcoPost", 4, "ECO", new WeightPricing()); }
}
public class LocalCreator : CarrierCreator
{
    public override ICarrier CreateCarrier() { return new BasicCarrier("CityRunner", 2, "CTY", new FlatPricing()); }
}
public class GlobalCreator : CarrierCreator
{
    public override ICarrier CreateCarrier() { return new GlobalCourierAdapter(); }
}

// ------------------------------------------------------------
// Rate comparison: ask every carrier, sort by price.
// ------------------------------------------------------------
public class QuoteService
{
    private List<ICarrier> carriers;
    public QuoteService(List<ICarrier> carriers) { this.carriers = carriers; }

    public List<Quote> GetQuotes(double weightKg, int distanceKm, bool insured)
    {
        List<Quote> result = new List<Quote>();
        foreach (ICarrier c in carriers)
        {
            Quote q = new Quote();
            q.Carrier = c;
            q.Price = Math.Round(c.GetPrice(weightKg, distanceKm, insured), 2);
            q.Days = c.Days;
            result.Add(q);
        }
        result.Sort();
        return result;
    }
}
