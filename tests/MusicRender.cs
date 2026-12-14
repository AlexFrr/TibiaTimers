using System;
using System.Drawing;
static class MusicRender
{
    static int Main()
    {
        int n = 0;
        foreach (float sc in new float[] { 1f, 1.5f })
            foreach (bool playing in new bool[] { true, false })
            {
                NowPlaying.Info i = new NowPlaying.Info();
                i.Title = sc > 1.2f && playing ? "Blinding Lights (Remastered 2026 Version)" : playing ? "Short" : "A Very Long Song Title That Should Continue On The Next Line And Then Be Cut Off Somewhere Later Maybe";
                i.Artist = "The Weeknd";
                i.Duration = TimeSpan.FromSeconds(200);
                i.Position = TimeSpan.FromSeconds(83);
                i.PositionAtUtc = DateTime.UtcNow;
                i.Playing = playing;
                using (Bitmap c = new Bitmap(64, 64))
                {
                    using (Graphics g = Graphics.FromImage(c)) { g.Clear(Color.DarkRed); g.FillEllipse(Brushes.Orange, 10, 10, 44, 44); }
                    using (System.IO.MemoryStream ms = new System.IO.MemoryStream()) { c.Save(ms, System.Drawing.Imaging.ImageFormat.Png); i.Cover = ms.ToArray(); }
                }
                i.CoverKey = i.Title;
                MusicWindow w = new MusicWindow();
                w.Scale = sc;
                w.Song = i;
                if (n == 1) { w.CoverMode = "icon"; w.ShowLength = true; }
                if (n == 3) { w.CoverMode = "none"; w.ShowElapsed = false; w.ShowBar = false; }
                w.Size = w.Needed();
                using (Bitmap b = new Bitmap(w.Width, w.Height))
                {
                    using (Graphics g = Graphics.FromImage(b)) w.PaintTo(g);
                    b.Save("music" + (n++) + ".png");
                }
                Console.WriteLine("size " + w.Size);
            }
        return 0;
    }
}
