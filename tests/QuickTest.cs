using System;
using TibiaTimers;
static class QuickTest
{
    static int Main()
    {
        bool ok = true;
        Console.WriteLine("raids: " + Raids.All.Count);
        if (Raids.All.Count < 50) { Console.WriteLine("FAIL raids"); ok = false; }
        DateTime now = new DateTime(2026, 12, 16, 19, 20, 0);
        string[][] cases = {
            new string[] { "19:05 The seals on Ferumbras' old citadel are glowing. Prepare for HIS return, mortals.", "Ferumbras Raid", "0" },
            new string[] { "[19:15] Ferumbras' return is at hand. The Edron Academy calls for heroes to fight that evil.", "Ferumbras Raid", "1" },
            new string[] { "19:10 Rat plague in Thais!", "Rat Plague in Thais", "0" },
            new string[] { "19:01 Some orcs are assembling north of Thais.\n19:02 Hello world", "Orc Raid North of Thais", "0" },
            new string[] { "Hungry lions scout the western Darashian desert. Travellers beware!", "Lions west of Darashia", "0" },
            new string[] { "23:58 The ancient volcano on Goroma slowly becomes active once again.", "Morgaroth", "0" },
            new string[] { "hello there how are you", "", "" },
        };
        foreach (string[] c in cases)
        {
            RaidHit h = Raids.Find(c[0], now);
            string got = h == null ? "" : h.Raid.Name;
            bool good = got == c[1] && (h == null || h.Index.ToString() == c[2]);
            Console.WriteLine((good ? "ok   " : "FAIL ") + c[0].Replace("\n", " / ") + "  ->  " + (h == null ? "nothing" : h.Raid.Name + " #" + h.Index + " at " + h.At.ToString("yyyy-MM-dd HH:mm") + " start " + h.Start.ToString("HH:mm:ss") + " last " + h.Start.AddSeconds(h.Raid.LastSecond).ToString("HH:mm:ss") + " mobs " + string.Join(",", h.Raid.Mobs.ToArray())));
            if (!good) ok = false;
        }
        string[][] d = {
            new string[] { "15m", "900" }, new string[] { "15 m", "900" }, new string[] { "15min", "900" }, new string[] { "15 minutes", "900" },
            new string[] { "1h", "3600" }, new string[] { "1hour", "3600" }, new string[] { "1 hour", "3600" }, new string[] { "1 hour 30 min", "5400" },
            new string[] { "90s", "90" }, new string[] { "1:30", "5400" }, new string[] { "0:45:10", "2710" }, new string[] { "20", "1200" },
            new string[] { "1.5h", "5400" }, new string[] { "2 std", "7200" }, new string[] { "pizza", "" }, new string[] { "15 pizzas", "" },
        };
        foreach (string[] c in d)
        {
            TimeSpan? t = Durations.Parse(c[0]);
            string got = t == null ? "" : ((int)t.Value.TotalSeconds).ToString();
            bool good = got == c[1];
            Console.WriteLine((good ? "ok   " : "FAIL ") + "\"" + c[0] + "\" -> " + (got.Length == 0 ? "not understood" : got + " s (" + Durations.Text(t.Value) + ")"));
            if (!good) ok = false;
        }
        Console.WriteLine(ok ? "PASS quick" : "FAIL quick");
        return ok ? 0 : 1;
    }
}
