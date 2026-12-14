// Tests reading Tibia Bestiary bookings (run by .github/workflows/obs-test.yml)
using System;
using System.IO;

static class BookingsTest
{
    static int Main()
    {
        string dir = Path.Combine(Path.GetTempPath(), "bt_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        long h = 3600000;
        string json = "{\"format\":\"TibiaHuntTracker\",\"hunts\":[],\"settings\":{\"world\":\"Celesta\",\"bookings\":[" +
            "{\"spawn\":\"Norcferatu Fortress\",\"who\":\"Last Goordito\",\"start\":" + (now - h) + ",\"end\":" + (now + h) + ",\"mine\":true,\"source\":\"tibialoot\",\"img\":\"/spot-images/259?v=abc\"}," +
            "{\"spawn\":\"Feru Pumin Seal -1 & -2 (Tarbaz)\",\"who\":\"Someone\",\"start\":" + (now + h) + ",\"end\":" + (now + 2 * h) + ",\"mine\":false,\"source\":\"tibialoot\"}," +
            "{\"spawn\":\"Old one\",\"who\":\"Last Goordito\",\"start\":" + (now - 5 * h) + ",\"end\":" + (now - 4 * h) + ",\"mine\":true,\"source\":\"tibialoot\"}," +
            "{\"spawn\":\"Asura Mirror\",\"who\":\"Last Goordito\",\"start\":" + (now + 26 * h) + ",\"end\":" + (now + 28 * h) + ",\"mine\":true,\"source\":\"tibialoot\"}" +
            "]}}";
        string file = Path.Combine(dir, "hunts.json");
        File.WriteAllText(file, json);
        var l = BestiaryBookings.Read(file);
        foreach (var b in l)
        {
            string w, s; bool a;
            BookingsWindow.Lines(b, DateTime.Now, out w, out s, out a);
            Console.WriteLine(b.Spawn + " | " + w + " | " + s + " | active=" + a + " | img=" + Path.GetFileName(b.ImageFile));
        }
        bool ok = l.Count == 2 && l[0].Spawn == "Norcferatu Fortress" && l[1].Spawn == "Asura Mirror" && Path.GetFileName(l[0].ImageFile) == "259.png";
        Console.WriteLine(ok ? "PASS bookings" : "FAIL bookings");
        return ok ? 0 : 1;
    }
}
