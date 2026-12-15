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

        // all past reservations of a character (split into ranges of < 20)
        try
        {
            System.Collections.Generic.List<TibiaLoot.Hunt> hs = TibiaLoot.Hunts("Toza", new DateTime(2025, 1, 1), TibiaLoot.BerlinToday);
            if (hs.Count == 0) hs = TibiaLoot.Hunts("Last Goordito", new DateTime(2025, 1, 1), TibiaLoot.BerlinToday);
            long all = 0, fort = 0, fort30 = 0;
            foreach (TibiaLoot.Hunt h in hs)
            {
                if (h.Exp > 0) all += h.Exp;
                if (h.Exp > 0 && h.Slug == "norcferatu-fortress") { fort += h.Exp; if (h.Start >= DateTime.Now.AddDays(-30)) fort30 += h.Exp; }
            }
            Console.WriteLine("hunts: " + hs.Count + "  first " + (hs.Count > 0 ? hs[0].Start.ToString("yyyy-MM-dd HH:mm") + " " + hs[0].Spawn : "-") +
                              "  last " + (hs.Count > 0 ? hs[hs.Count - 1].Start.ToString("yyyy-MM-dd HH:mm") + " " + hs[hs.Count - 1].Spawn + " [" + hs[hs.Count - 1].Slug + "] " + hs[hs.Count - 1].Exp : "-"));
            Console.WriteLine("exp all " + all + "  Norcferatu Fortress all " + fort + " / 30 days " + fort30);
            if (hs.Count < 21) Console.WriteLine("NOTE hunts: TibiaLoot lists fewer than 21 (it was moving the history to the new name)");
        }
        catch (Exception ex) { Console.WriteLine("SKIP tibialoot hunts (" + ex.Message + ")"); }

        System.Collections.Generic.List<string> fn = Presence.FormerNames("Toza");
        Console.WriteLine("former names of Toza: " + (fn == null ? "null" : string.Join(", ", fn.ToArray())));
        if (fn == null || !fn.Contains("Last Goordito")) { Console.WriteLine("FAIL former names"); ok = false; }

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
