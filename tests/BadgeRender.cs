using System;
using System.Drawing;
static class BadgeRender
{
    static int Main()
    {
        int n = 0;
        foreach (float sc in new float[] { 1f, 1.5f, 2.2f })
            foreach (bool time in new bool[] { true, false })
            {
                StatusBadge b = new StatusBadge();
                b.Scale = sc; b.ShowTime = time; b.Rec = true; b.RecTime = "4:19"; b.Live = n % 3 == 0; b.LiveTime = "1:02:33";
                Size s = b.Needed();
                using (Bitmap bm = new Bitmap(s.Width, s.Height))
                {
                    using (Graphics g = Graphics.FromImage(bm)) StatusBadge.Draw(g, s.Width, s.Height, b.Live, b.LiveTime, b.Rec, false, b.RecTime, sc, time);
                    bm.Save("badge" + (n++) + ".png");
                }
                Console.WriteLine("badge " + sc + " " + time + " " + s);
            }
        return 0;
    }
}
