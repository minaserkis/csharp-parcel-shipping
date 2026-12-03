# Multi-Carrier Parcel Shipping & Returns (C#, project 2)

Plain C#: classes, interfaces, inheritance, lists. No LINQ, no lambdas.
Tested with .NET 8 (`dotnet --version`).

## How to run
1. `dotnet new console -n ParcelShipping`, delete the default Program.cs.
2. Copy the files (rename .txt to .cs): Part1_Accounts_Carriers.cs, Part2_Shipments_Returns.cs, Part3_Tracking_Facade.cs, Gui.cs, Scenarios.cs.
3. `dotnet run` then open http://localhost:5055 (the GUI, a simple web page).
4. `dotnet run -- scenarios` runs one demo per pattern in the console.
In the GUI, click the users at the top: Mona Shop (merchant), Karim (dispatcher), Ali Hassan (customer), Admin.

## Who writes what (3 people)
| Person | File | Covers |
|---|---|---|
| 1 | Part1_Accounts_Carriers.cs | users, address book, carriers, price quotes (Strategy, Adapter, Factory Method) |
| 2 | Part2_Shipments_Returns.cs | parcels, bundles, shipments, labels, pickups, returns and claims (Composite, Builder, Command, Chain) |
| 3 | Part3_Tracking_Facade.cs + Gui.cs | tracking stages, notifications, reports, one facade, the web GUI (State, Observer, Facade) |

How they connect: Part 3 (Facade) uses Part 1 carriers/quotes and Part 2 builder, pickups, claims. Part 2 uses Part 1's ICarrier and User. Shipment (Part 2) uses the State and Observer classes of Part 3.
Only 2 people? Move the Command section (pickups) from Part 2 into Part 1's file.

## What each pattern does and why we use it
1. **Strategy** (Part 1): a family of ways to do one job, each in its own class, and you can swap them. Here: how to calculate a price (WeightPricing, DistancePricing, FlatPricing). Each carrier just holds one, so a new price rule needs no change in the carrier.
2. **Adapter** (Part 1): makes a class with a different interface fit the interface we want. Here: GlobalCourierApi uses grams and meters and its own method names. GlobalCourierAdapter converts them so it works like any other ICarrier.
3. **Factory Method** (Part 1): a method that creates objects, and subclasses decide which one. Here: SpeedyCreator, EcoCreator, LocalCreator, GlobalCreator each create their carrier, so other code never writes `new` for a carrier.
4. **Composite** (Part 2): treat one object and a group of objects the same way. Here: a Parcel and a ParcelBundle (bundle of parcels, even bundles inside bundles) both have GetWeight() and Describe().
5. **Builder** (Part 2): build a complex object step by step, then check it at the end. Here: ShipmentBuilder sets sender, addresses, parcel, carrier, insurance, and Build() refuses a wrong shipment, then calculates the price and tracking number.
6. **Command** (Part 2): turn an action into an object. Here: Schedule, Reschedule and Cancel pickup are objects, so PickupManager can keep an audit log and Undo.
7. **Chain of Responsibility** (Part 2): a request goes through a chain, each handler decides to stop it or pass it. Here, a return or claim: EligibilityHandler (is it allowed?), then AutoApproveHandler (50 or less), then ManagerReviewHandler.
8. **State** (Part 3): an object changes behavior when its state changes, with one class per state. Here: Created, Picked up, In transit, Out for delivery, Delivery exception, Delivered, Returned. Each state knows what is allowed next (for example you cannot return a parcel that is not delivered).
9. **Observer** (Part 3): objects subscribe and are told automatically when something changes. Here: EmailNotifier and SmsNotifier are told on every status change of a shipment.
10. **Facade** (Part 3): one simple class in front of a complex system. Here: ShippingFacade is the only class the GUI talks to.

## Pattern matrix
| Pattern | Design problem | Participating classes | Usage scenario | Benefit / trade-off |
|---|---|---|---|---|
| Strategy | Every carrier prices differently | IPricingStrategy, WeightPricing, DistancePricing, FlatPricing, BasicCarrier | Price shown when a shipment is created; scenario 1 compares all strategies | Easy to add rules / more small classes |
| Adapter | Third-party API has different units and names | ICarrier, GlobalCourierApi, GlobalCourierAdapter | GlobalCourier in the carrier list like the others | Reuse code we cannot edit / one extra class |
| Factory Method | Do not hard-code which carrier class is created | CarrierCreator and 4 creators | Facade creates all carriers at start | New carrier = new creator / more classes |
| Composite | Send one parcel or a bundle the same way | IParcelItem, Parcel, ParcelBundle | The demo bundle (Phone case + Charger) in the sample data | Same code for both / hard to limit what goes in a bundle |
| Builder | A shipment has many parts and must be valid | ShipmentBuilder, Shipment | New shipment form | Clear steps and checks / longer code |
| Command | Pickups need audit history and undo | IPickupCommand, 3 commands, PickupManager | Pickup / Cancel / "Undo last pickup action" buttons | Log + undo / one class per action |
| Chain of Responsibility | Claims need different checks and approvers | ClaimHandler, Eligibility/AutoApprove/ManagerReview, Claim | Returns & claims form | Easy to add a step / hard to see the full path |
| State | Rules depend on the delivery stage | ShipmentState + 7 state classes, Shipment | "Next stage" and "Delay" buttons | No big if/else / many small classes |
| Observer | Customer must hear about every update | IShipmentObserver, EmailNotifier, SmsNotifier, Shipment | Notifications box | Loose coupling / hard to trace who reacts |
| Facade | GUI should not know the inner classes | ShippingFacade | Every button in the GUI | Simple GUI code / facade can grow big |

## UML
One small diagram per pattern (see the images): Part1_Strategy.png, Part1_Adapter.png, Part1_FactoryMethod.png, Part2_Composite.png, Part2_Builder.png, Part2_Command.png, Part2_ChainOfResponsibility.png, Part3_State.png, Part3_Observer.png, Part3_Facade.png.

## Rubric coverage
Accounts, roles, address book: User, Role, Address, role checks in ShippingFacade. Carrier quotes: Part 1. Shipment, label, pickup: Part 2. Tracking, states, notifications: Part 3. Returns, claims, reports: Part 2 + ReportService. GUI: Gui.cs.

## Honest limits
- Login has no password: you pick the user at the top of the page.
- Address validation is only "address is not empty"; dates are simple day numbers (day 1, day 2).
- Tracking events are simulated with the "Next stage" button (no real import file).
