// Reads the real TibiaLoot board once for a character and prints what it finds (run by the Tests workflow)
using System;

static class LootTest
{
    static int Main(string[] args)
    {
        string server = args.Length > 0 ? args[0] : "806152499760201738";
        string ch = args.Length > 1 ? args[1] : "Last Goordito";
        string html = TibiaLoot.Get(TibiaLoot.BoardUrl(server, ch));
        Console.WriteLine("board: " + TibiaLoot.ServerName(html) + "  (" + html.Length + " chars)");
        var all = TibiaLoot.Parse(html);
        Console.WriteLine("reservations on page: " + all.Count);
        int mine = 0;
        foreach (var r in all)
        {
            bool m = TibiaLoot.IsMine(r.Who, ch);
            if (m) mine++;
            Console.WriteLine((m ? "MINE " : "     ") + r.Spawn + " | " + r.Start.ToString("ddd dd.MM HH:mm") + " - " + r.End.ToString("HH:mm") + " | " + r.Who + " | " + r.Img);
        }
        Console.WriteLine("local zone: " + TimeZoneInfo.Local.Id + "   mine: " + mine);
        bool ok = TibiaLoot.ServerName(html) != null;
        Console.WriteLine(ok ? "PASS tibialoot" : "FAIL tibialoot");
        return ok ? 0 : 1;
    }
}
