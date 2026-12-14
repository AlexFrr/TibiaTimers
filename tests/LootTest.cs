// Real-world checks (run by the Tests workflow). TibiaLoot blocks data-centre machines, so that part may be skipped.
using System;

static class LootTest
{
    static int Main(string[] args)
    {
        bool ok = true;
        try
        {
            string html = TibiaLoot.Get(TibiaLoot.BoardUrl("806152499760201738", "Last Goordito"));
            Console.WriteLine("board: " + TibiaLoot.ServerName(html) + "  reservations: " + TibiaLoot.Parse(html).Count);
        }
        catch (Exception ex) { Console.WriteLine("SKIP tibialoot (" + ex.Message + ")"); }

        // exp in a spawn (stats page) - slug comes from the board
        try
        {
            string html = TibiaLoot.Get(TibiaLoot.BoardUrl("806152499760201738", "Norcferatu Fortress"));
            string slug = "";
            foreach (TibiaLoot.Reservation r in TibiaLoot.Parse(html)) if (r.Slug.Length > 0) { slug = r.Slug; break; }
            Console.WriteLine("slug: " + slug);
            if (slug != "norcferatu-fortress") { Console.WriteLine("FAIL slug"); ok = false; }
            string top = null;
            foreach (string d in new string[] { "7d", "30d" })
            {
                string page = TibiaLoot.Get("https://tibialoot.com/servers/806152499760201738/stats/spots/" + slug + "?days=" + d);
                System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(page, "href=\"/characters/[^\"]*\"[^>]*>([^<]+)</a>");
                if (top == null && m.Success) top = TibiaLoot.Unesc(m.Groups[1].Value).Trim();
                long[] me = TibiaLoot.ParseSpotExp(page, "Last Goordito");
                long[] other = top == null ? null : TibiaLoot.ParseSpotExp(page, top);
                Console.WriteLine(d + ": Last Goordito " + (me == null ? "null" : string.Join(" / ", Array.ConvertAll(me, x => x.ToString()))) +
                                  "  |  " + top + " " + (other == null ? "null" : string.Join(" / ", Array.ConvertAll(other, x => x.ToString()))) +
                                  "  -> " + (me == null ? "" : BookingsWindow.Kk(me[0])));
                if (me == null || other == null || other[2] <= 0) { Console.WriteLine("FAIL exp parse"); ok = false; }
            }
        }
        catch (Exception ex) { Console.WriteLine("SKIP tibialoot exp (" + ex.Message + ")"); }

        foreach (string sp in new string[] { "Norcferatu Fortress", "Norcferatu West", "Falcon Bastion -1", "Roshamuul Prison (Frazzlemaws)", "Asura Palace" })
            Console.WriteLine("creatures " + sp + ": " + string.Join(", ", HuntPlaces.Creatures(sp, null).ToArray()));
        if (HuntPlaces.Creatures("Norcferatu Fortress", null).Count == 0) { Console.WriteLine("FAIL huntplaces"); ok = false; }

        try
        {
            Presence.Poll("Celesta");
            string[] me = Presence.Lookup("Last Goordito");
            Console.WriteLine("Last Goordito: " + (me == null ? "?" : string.Join(" | ", me)) + "  online=" + Presence.IsOnline("Last Goordito") +
                              "  voc=" + (me == null ? "" : Presence.VocShort(me[1])) + "  note=" + Presence.Note("Last Goordito"));
            if (Presence.IsOnline("Last Goordito") == null) ok = false;   // the world list must work; a single character lookup may be slow on TibiaData's side
            if (me == null) Console.WriteLine("note: character lookup didn't answer this time");
        }
        catch (Exception ex) { Console.WriteLine("FAIL tibiadata " + ex.Message); ok = false; }
        Console.WriteLine(ok ? "PASS live" : "FAIL live");
        return ok ? 0 : 1;
    }
}
