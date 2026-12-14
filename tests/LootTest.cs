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
