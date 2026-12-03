// ============================================================
// GUI (belongs to Part 3): a very small web page built with plain strings.
// It only talks to ShippingFacade. Run the program, open http://localhost:8080
// ============================================================
using System.Net;
using System.Text;
using System.Globalization;
using System.Collections.Generic;

public static class Gui
{
    static ShippingFacade app = new ShippingFacade();
    static HttpListenerContext ctx;

    public static void Start(int port)
    {
        Seed();
        HttpListener listener = new HttpListener();
        listener.Prefixes.Add("http://localhost:" + port + "/");
        listener.Start();
        Console.WriteLine("Open http://localhost:" + port + "  (Ctrl+C to stop)");
        while (true)
        {
            ctx = listener.GetContext();
            try { Handle(); }
            catch (Exception e) { Console.WriteLine("Error: " + e.Message); }
        }
    }

    // a few sample shipments so the page is not empty
    static void Seed()
    {
        User mona = app.FindUser("Mona Shop"); User karim = app.FindUser("Karim");
        ParcelBundle bundle = new ParcelBundle();
        bundle.Add(new Parcel("Phone case", 0.3)); bundle.Add(new Parcel("Charger", 0.5));
        Shipment a = app.CreateShipment(mona, mona.AddressBook[1], bundle, app.Carriers[0], true);
        Shipment b = app.CreateShipment(mona, mona.AddressBook[2], new Parcel("Books", 2.5), app.Carriers[1], false);
        app.CreateShipment(mona, mona.AddressBook[3], new Parcel("Shoes", 1.2), app.Carriers[3], false);
        app.SchedulePickup(karim, a, 1); app.SchedulePickup(karim, b, 1);
        app.Advance(a); app.Advance(a); app.Advance(a);
        app.Advance(b); app.Advance(b); app.Advance(b); app.Advance(b);
        app.OpenClaim(b, "Damaged", 30);
    }

    static string Q(string name) { string v = ctx.Request.QueryString[name]; return v == null ? "" : v; }
    static string H(string text) { return WebUtility.HtmlEncode(text); }

    static void Handle()
    {
        if (ctx.Request.Url.AbsolutePath != "/") { ctx.Response.StatusCode = 404; ctx.Response.Close(); return; }
        string userName = Q("u"); if (userName == "") userName = "Mona Shop";
        string action = Q("action");
        if (action != "")
        {
            string msg;
            try { msg = DoAction(action, app.FindUser(userName)); }
            catch (Exception e) { msg = "Error: " + e.Message; }
            ctx.Response.Redirect("/?u=" + Uri.EscapeDataString(userName) + "&msg=" + Uri.EscapeDataString(msg));
            ctx.Response.Close();
            return;
        }
        byte[] bytes = Encoding.UTF8.GetBytes(BuildPage(app.FindUser(userName), Q("msg")));
        ctx.Response.ContentType = "text/html; charset=utf-8";
        ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
        ctx.Response.Close();
    }

    static double Num(string name) { return double.Parse(Q(name), CultureInfo.InvariantCulture); }

    static string DoAction(string action, User user)
    {
        if (action == "ship")
        {
            Address to = user.AddressBook[int.Parse(Q("to"))];
            IParcelItem contents = new Parcel(Q("item1"), Num("kg1"));
            if (Q("item2") != "")                                   // two items -> make a bundle (Composite)
            {
                ParcelBundle bundle = new ParcelBundle();
                bundle.Add(contents); bundle.Add(new Parcel(Q("item2"), Num("kg2")));
                contents = bundle;
            }
            ICarrier carrier = app.Carriers[int.Parse(Q("carrier"))];
            Shipment s = app.CreateShipment(user, to, contents, carrier, Q("insured") == "on");
            return "Shipment #" + s.Id + " created. " + s.MakeLabel() + " | price " + s.Price;
        }
        if (action == "undo") return app.Pickups.UndoLast();
        if (action == "claim")
        {
            Shipment s = app.FindShipment(int.Parse(Q("id")));
            Claim c = app.OpenClaim(s, Q("type"), Num("amount"));
            return "Claim " + c.Type + " for #" + s.Id + ": " + c.Status + (c.Reason != "" ? " (" + c.Reason + ")" : "");
        }
        Shipment sh = app.FindShipment(int.Parse(Q("id")));
        if (action == "pickup") return app.SchedulePickup(user, sh, int.Parse(Q("day")));
        if (action == "repickup") return app.ReschedulePickup(user, sh, int.Parse(Q("day")));
        if (action == "cancelpickup") return app.CancelPickup(user, sh);
        if (action == "advance") return app.Advance(sh);
        if (action == "problem") return app.ReportProblem(sh);
        return "Unknown action";
    }

    static string Hidden(User u, string action) { return "<input type=hidden name=u value=\"" + H(u.Name) + "\"><input type=hidden name=action value=" + action + ">"; }
    static string Button(User u, string action, int id, string text, string extra)
    {
        return "<form class=inline>" + Hidden(u, action) + "<input type=hidden name=id value=" + id + ">" + extra + "<button>" + text + "</button></form>";
    }

    static string BuildPage(User user, string msg)
    {
        StringBuilder sb = new StringBuilder();
        bool isOps = user.Role == Role.Dispatcher || user.Role == Role.Admin;
        bool isMerchant = user.Role == Role.Merchant || user.Role == Role.Admin;
        sb.Append("<html><head><meta charset=utf-8><title>Parcel Shipping</title><style>");
        sb.Append("body{font-family:Arial;margin:20px;background:#f4f6f9;color:#222}h1{margin:0 0 8px}h2{margin:18px 0 6px;font-size:17px;border-bottom:2px solid #2d6cdf;padding-bottom:3px}");
        sb.Append("table{border-collapse:collapse;background:white;width:100%}td,th{border:1px solid #ccd;padding:5px 8px;font-size:13px;text-align:left}th{background:#e6ecf7}");
        sb.Append(".box{background:white;padding:10px;border:1px solid #ccd;margin-bottom:6px}.msg{background:#fff6d6;border:1px solid #e0c36a;padding:8px;margin:8px 0}");
        sb.Append("form.inline{display:inline}button{background:#2d6cdf;color:white;border:0;padding:4px 9px;margin:1px;cursor:pointer}input,select{padding:3px}.user a{margin-right:8px}.cur{font-weight:bold;color:#c00}");
        sb.Append("input.n{width:50px}.tag{padding:2px 6px;background:#dde;border-radius:3px}</style></head><body>");
        sb.Append("<h1>Multi-Carrier Parcel Shipping &amp; Returns</h1><div class=user>Logged in as: ");
        foreach (User u in app.Users)
        {
            string css = u.Name == user.Name ? " class=cur" : "";
            sb.Append("<a" + css + " href=\"/?u=" + Uri.EscapeDataString(u.Name) + "\">" + H(u.Name) + " (" + u.Role + ")</a>");
        }
        sb.Append("</div>");
        if (msg != "") sb.Append("<div class=msg>" + H(msg) + "</div>");

        if (isMerchant) AppendMerchant(sb, user);

        // ---- shipments table ----
        sb.Append("<h2>Shipments &amp; tracking</h2><table><tr><th>#</th><th>Tracking</th><th>Carrier</th><th>To</th><th>Contents</th><th>Price</th><th>Pickup day</th><th>Status</th><th>Actions</th></tr>");
        foreach (Shipment s in app.Shipments)
        {
            if (user.Role == Role.Customer && s.To.Name != user.Name) continue;
            sb.Append("<tr><td>" + s.Id + "</td><td>" + s.TrackingNumber + "</td><td>" + s.Carrier.Name + "</td><td>" + H(s.To.ToString()) + "</td><td>" + H(s.Contents.Describe()) + "</td>");
            sb.Append("<td>" + s.Price + (s.Insured ? " (insured)" : "") + "</td><td>" + (s.PickupDay == 0 ? "-" : s.PickupDay.ToString()) + "</td>");
            sb.Append("<td><span class=tag>" + s.State.Name + "</span><br><small>" + H(string.Join(" > ", s.History)) + "</small></td><td>");
            if (isOps)
            {
                string day = "<input class=n name=day value=2>";
                sb.Append(Button(user, "pickup", s.Id, "Schedule", day) + Button(user, "repickup", s.Id, "Move", day) + Button(user, "cancelpickup", s.Id, "Cancel pickup", "") + "<br>");
                sb.Append(Button(user, "advance", s.Id, "Next stage", "") + Button(user, "problem", s.Id, "Report delay", ""));
            }
            sb.Append("</td></tr>");
        }
        sb.Append("</table>");

        // ---- returns / claims ----
        sb.Append("<h2>Returns &amp; claims</h2><div class=box><form>" + Hidden(user, "claim") + "Shipment # <input class=n name=id value=1> Type <select name=type><option>Return</option><option>Damaged</option><option>Lost</option><option>Late</option></select> Amount <input class=n name=amount value=30> <button>Submit</button></form></div>");
        sb.Append("<table><tr><th>Shipment</th><th>Type</th><th>Amount</th><th>Result</th><th>Why</th></tr>");
        foreach (Claim c in app.Claims) sb.Append("<tr><td>#" + c.Shipment.Id + "</td><td>" + c.Type + "</td><td>" + c.Amount + "</td><td>" + c.Status + "</td><td>" + H(c.Reason) + "</td></tr>");
        sb.Append("</table>");

        // ---- pickup audit, notifications, report ----
        sb.Append("<h2>Pickup audit history</h2><div class=box>");
        foreach (string line in app.Pickups.AuditLog) sb.Append(H(line) + "<br>");
        if (isOps) sb.Append("<form>" + Hidden(user, "undo") + "<button>Undo last pickup action</button></form>");
        sb.Append("</div><h2>Customer notifications</h2><div class=box>");
        foreach (string line in app.Notifications.Messages) sb.Append(H(line) + "<br>");
        sb.Append("</div><h2>Report</h2><div class=box>" + H(app.Report()) + "<br>Shipments per carrier: ");
        foreach (KeyValuePair<string, int> p in app.PerCarrier()) sb.Append(p.Key + " = " + p.Value + " &nbsp; ");
        sb.Append("</div></body></html>");
        return sb.ToString();
    }

    static void AppendMerchant(StringBuilder sb, User user)
    {
        // ---- quotes ----
        double kg = 1; int toIndex = 1;
        if (Q("qkg") != "") kg = double.Parse(Q("qkg"), CultureInfo.InvariantCulture);
        if (Q("qto") != "") toIndex = int.Parse(Q("qto"));
        sb.Append("<h2>Compare carrier prices</h2><div class=box><form>" + "<input type=hidden name=u value=\"" + H(user.Name) + "\">");
        sb.Append("Weight kg <input class=n name=qkg value=" + kg.ToString(CultureInfo.InvariantCulture) + "> To " + AddressSelect("qto", user, toIndex) + " <label><input type=checkbox name=qins " + (Q("qins") == "on" ? "checked" : "") + ">Insurance</label> <button>Get quotes</button></form>");
        if (Q("qkg") != "")
        {
            sb.Append("<table><tr><th>Carrier</th><th>Price</th><th>Days</th></tr>");
            foreach (Quote q in app.GetQuotes(kg, user.AddressBook[toIndex].DistanceKm, Q("qins") == "on"))
                sb.Append("<tr><td>" + q.Carrier.Name + "</td><td>" + q.Price + "</td><td>" + q.Days + "</td></tr>");
            sb.Append("</table>");
        }
        sb.Append("</div>");

        // ---- new shipment ----
        sb.Append("<h2>New shipment</h2><div class=box><form>" + Hidden(user, "ship"));
        sb.Append("To " + AddressSelect("to", user, 1) + " Carrier <select name=carrier>");
        for (int i = 0; i < app.Carriers.Count; i++) sb.Append("<option value=" + i + ">" + app.Carriers[i].Name + "</option>");
        sb.Append("</select> <label><input type=checkbox name=insured>Insured</label><br>");
        sb.Append("Item 1 <input name=item1 value=Headphones> kg <input class=n name=kg1 value=0.4> &nbsp; Item 2 (optional, makes a bundle) <input name=item2> kg <input class=n name=kg2 value=0.2> <button>Create shipment</button></form></div>");
    }

    static string AddressSelect(string name, User user, int selected)
    {
        string html = "<select name=" + name + ">";
        for (int i = 1; i < user.AddressBook.Count; i++)
            html += "<option value=" + i + (i == selected ? " selected" : "") + ">" + H(user.AddressBook[i].ToString()) + " - " + user.AddressBook[i].DistanceKm + "km</option>";
        return html + "</select>";
    }
}
