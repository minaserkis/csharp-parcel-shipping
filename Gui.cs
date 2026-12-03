// ============================================================
// GUI (Part 3): one small web page built from plain strings.
// The page only talks to ShippingFacade (the Facade pattern).
// Run the program, then open http://localhost:5055
// ============================================================
using System.Collections.Specialized;
using System.Globalization;
using System.Net;
using System.Text;

public static class Gui
{
    static ShippingFacade app = new ShippingFacade();

    public static void Start(int port)
    {
        Seed();
        HttpListener server = new HttpListener();
        server.Prefixes.Add("http://localhost:" + port + "/");
        server.Start();
        Console.WriteLine("Open http://localhost:" + port + "  (Ctrl+C to stop)");
        while (true)
        {
            HttpListenerContext ctx = server.GetContext();
            byte[] bytes = Encoding.UTF8.GetBytes(BuildPage(ctx.Request.QueryString));
            ctx.Response.ContentType = "text/html; charset=utf-8";
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            ctx.Response.Close();
        }
    }

    // a little demo data so the page is not empty
    static void Seed()
    {
        User mona = app.FindUser("Mona Shop");
        User karim = app.FindUser("Karim");
        ParcelBundle bundle = new ParcelBundle();                    // Composite: 2 items in one shipment
        bundle.Add(new Parcel("Phone case", 0.3));
        bundle.Add(new Parcel("Charger", 0.5));
        Shipment a = app.CreateShipment(mona, mona.AddressBook[1], bundle, app.Carriers[0], true);
        Shipment b = app.CreateShipment(mona, mona.AddressBook[2], new Parcel("Books", 2.5), app.Carriers[1], false);
        app.SchedulePickup(karim, a, 1);
        app.SchedulePickup(karim, b, 1);
        app.Advance(a); app.Advance(a);                              // a: in transit
        for (int i = 0; i < 4; i++) app.Advance(b);                  // b: delivered
        app.OpenClaim(b, "Damaged", 30);
    }

    static string Esc(string text) { return WebUtility.HtmlEncode(text); }

    // runs the pressed button, returns the message shown on top of the page
    static string Do(NameValueCollection q, User user)
    {
        try
        {
            string action = q["action"];
            if (action == "ship")
            {
                Address to = user.AddressBook[int.Parse(q["to"])];
                ICarrier carrier = app.Carriers[int.Parse(q["carrier"])];
                Shipment s = app.CreateShipment(user, to, new Parcel(q["item"], double.Parse(q["kg"], CultureInfo.InvariantCulture)), carrier, q["insured"] == "on");
                return "Created: " + s.MakeLabel() + " | price " + s.Price;
            }
            if (action == "claim")
            {
                Claim c = app.OpenClaim(app.FindShipment(int.Parse(q["id"])), q["type"], double.Parse(q["amount"], CultureInfo.InvariantCulture));
                return "Claim " + c.Type + " -> " + c.Status + " (" + c.Reason + ")";
            }
            if (action == "undo") return app.Pickups.UndoLast();
            Shipment sh = app.FindShipment(int.Parse(q["id"]));
            if (action == "pickup") return app.SchedulePickup(user, sh, int.Parse(q["day"]));
            if (action == "cancelpickup") return app.CancelPickup(user, sh);
            if (action == "advance") return app.Advance(sh);
            if (action == "problem") return app.ReportProblem(sh);
        }
        catch (Exception e) { return "Error: " + e.Message; }
        return "";
    }

    static string Hidden(User user) { return "<input type=hidden name=u value=\"" + Esc(user.Name) + "\">"; }

    static string BuildPage(NameValueCollection q)
    {
        User user = app.FindUser(q["u"] ?? "Mona Shop") ?? app.Users[0];
        string msg = q["action"] == null ? "" : Do(q, user);
        bool isMerchant = user.Role == Role.Merchant || user.Role == Role.Admin;
        bool isOps = user.Role == Role.Dispatcher || user.Role == Role.Admin;

        StringBuilder h = new StringBuilder();
        h.Append("<html><head><meta charset=utf-8><title>Parcel Shipping</title><style>");
        h.Append("body{font-family:Arial,sans-serif;background:#eef2f7;margin:0;color:#222}");
        h.Append("header{background:#2d6cdf;color:white;padding:12px 20px}header a{color:#d6e4ff;margin-left:12px}");
        h.Append(".card{background:white;margin:14px 20px;padding:12px 16px;border-radius:8px;box-shadow:0 1px 3px #ccc}");
        h.Append("h3{margin:2px 0 10px}table{border-collapse:collapse;width:100%;margin-top:8px}");
        h.Append("td,th{padding:6px 8px;border-bottom:1px solid #eee;text-align:left;font-size:14px}th{color:#777}");
        h.Append("button{background:#2d6cdf;color:white;border:0;border-radius:4px;padding:5px 10px;cursor:pointer}input,select{padding:4px}form{display:inline}");
        h.Append(".msg{background:#fff3cd;margin:12px 20px 0;padding:8px 12px;border-radius:6px}.tag{background:#e3ecff;border-radius:10px;padding:2px 8px;font-size:13px}");
        h.Append("</style></head><body>");

        // top bar: pick the user (no passwords, just for the demo)
        h.Append("<header><b>Parcel Shipping</b>");
        foreach (User u in app.Users)
            h.Append(" <a href=\"?u=" + Uri.EscapeDataString(u.Name) + "\">" + Esc(u.Name) + " (" + u.Role + ")</a>");
        h.Append("</header>");
        if (msg != "") h.Append("<div class=msg>" + Esc(msg) + "</div>");

        // merchant: create a shipment
        if (isMerchant)
        {
            h.Append("<div class=card><h3>New shipment</h3><form>" + Hidden(user));
            h.Append("<input type=hidden name=action value=ship>To <select name=to>");
            for (int i = 1; i < user.AddressBook.Count; i++)
                h.Append("<option value=" + i + ">" + Esc(user.AddressBook[i].ToString()) + "</option>");
            h.Append("</select> Carrier <select name=carrier>");
            for (int i = 0; i < app.Carriers.Count; i++)
                h.Append("<option value=" + i + ">" + app.Carriers[i].Name + " (" + app.Carriers[i].Days + " days)</option>");
            h.Append("</select> Item <input name=item value=Books> kg <input name=kg value=1 size=2>");
            h.Append(" <label><input type=checkbox name=insured>Insured</label> <button>Create</button></form></div>");
        }

        // shipments and tracking
        h.Append("<div class=card><h3>Shipments</h3><table>");
        h.Append("<tr><th>#</th><th>Tracking</th><th>Carrier</th><th>To</th><th>Contents</th><th>Price</th><th>Status</th><th></th></tr>");
        foreach (Shipment s in app.Shipments)
        {
            h.Append("<tr><td>" + s.Id + "</td><td>" + s.TrackingNumber + "</td><td>" + s.Carrier.Name + "</td><td>" + Esc(s.To.ToString()) + "</td>");
            h.Append("<td>" + Esc(s.Contents.Describe()) + "</td><td>" + s.Price + (s.Insured ? " (insured)" : "") + "</td>");
            h.Append("<td><span class=tag>" + s.State.Name + "</span><br><small>" + Esc(string.Join(" > ", s.History)) + "</small></td><td>");
            if (isOps)
            {
                h.Append("<form>" + Hidden(user) + "<input type=hidden name=id value=" + s.Id + ">day <input name=day value=1 size=1> ");
                h.Append("<button name=action value=pickup>Pickup</button> <button name=action value=cancelpickup>Cancel</button> ");
                h.Append("<button name=action value=advance>Next stage</button> <button name=action value=problem>Delay</button></form>");
            }
            h.Append("</td></tr>");
        }
        h.Append("</table>");
        if (isOps) h.Append("<br><form>" + Hidden(user) + "<button name=action value=undo>Undo last pickup action</button></form>");
        h.Append("</div>");

        // returns and claims
        h.Append("<div class=card><h3>Returns &amp; claims</h3><form>" + Hidden(user));
        h.Append("<input type=hidden name=action value=claim>Shipment # <input name=id value=1 size=2> ");
        h.Append("<select name=type><option>Return</option><option>Damaged</option><option>Lost</option><option>Late</option></select> ");
        h.Append("Amount <input name=amount value=30 size=3> <button>Submit</button></form>");
        h.Append("<table><tr><th>Shipment</th><th>Type</th><th>Amount</th><th>Result</th><th>Why</th></tr>");
        foreach (Claim c in app.Claims)
            h.Append("<tr><td>#" + c.Shipment.Id + "</td><td>" + c.Type + "</td><td>" + c.Amount + "</td><td>" + c.Status + "</td><td>" + Esc(c.Reason) + "</td></tr>");
        h.Append("</table></div>");

        // notifications and the report
        h.Append("<div class=card><h3>Notifications</h3>");
        foreach (string m in app.Notifications.Messages) h.Append(Esc(m) + "<br>");
        h.Append("</div><div class=card><h3>Report</h3>" + Esc(app.Report()) + "</div></body></html>");
        return h.ToString();
    }
}
