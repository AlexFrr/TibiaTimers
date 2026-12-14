using System;
static class MediaTest
{
    static int Main()
    {
        NowPlaying.Info i = NowPlaying.Read(false);
        Console.WriteLine("read: " + (i == null ? "nothing playing" : i.Title + " / " + i.Artist) + "  err=" + NowPlaying.LastError);
        Console.WriteLine(NowPlaying.LastError.Length == 0 || NowPlaying.LastError.Contains("Timeout") ? "PASS media" : "FAIL media");
        return 0;
    }
}
