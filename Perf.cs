using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace TibiaTimers
{
    // Writes slow moments of TibiaTimers itself to lag.log (settings folder), so lag can be traced to it - or ruled out.
    static class Perf
    {
        static readonly Stopwatch watch = Stopwatch.StartNew();
        static double tickStart, lastTickEnd = -1;
        static readonly List<KeyValuePair<string, double>> marks = new List<KeyValuePair<string, double>>();
        static int gcAt = GC.CollectionCount(2);
        static DateTime cpuAt = DateTime.UtcNow;
        static TimeSpan cpuWas = TimeSpan.Zero;

        public static string File { get { return Path.Combine(Settings.Dir, "lag.log"); } }

        public static void Mark(string what)
        {
            marks.Add(new KeyValuePair<string, double>(what, watch.Elapsed.TotalMilliseconds));
        }

        // called at the end of every timer tick with how long the tick took
        public static void Tick(double ms)
        {
            double now = watch.Elapsed.TotalMilliseconds;
            double start = now - ms;
            StringBuilder sb = null;
            if (lastTickEnd >= 0 && start - lastTickEnd > 300)
                (sb = new StringBuilder()).Append("TibiaTimers was busy for ").Append((int)(start - lastTickEnd)).Append(" ms between updates (drawing / settings window)");
            if (ms > 40)
            {
                if (sb == null) sb = new StringBuilder(); else sb.Append(" | ");
                sb.Append("one update took ").Append((int)ms).Append(" ms:");
                double prev = start;
                foreach (KeyValuePair<string, double> m in marks) { sb.Append(' ').Append(m.Key).Append(' ').Append((int)(m.Value - prev)); prev = m.Value; }
                sb.Append(" boxes ").Append((int)(now - prev));
            }
            int gc = GC.CollectionCount(2);
            if (gc != gcAt && sb != null) sb.Append(" (memory clean-up)");
            gcAt = gc;
            marks.Clear();
            lastTickEnd = now;

            // once a minute: how much CPU TibiaTimers used (only noted when it's more than a little)
            if ((DateTime.UtcNow - cpuAt).TotalSeconds >= 60)
            {
                try
                {
                    TimeSpan cpu = Process.GetCurrentProcess().TotalProcessorTime;
                    double pct = (cpu - cpuWas).TotalMilliseconds / (DateTime.UtcNow - cpuAt).TotalMilliseconds / Environment.ProcessorCount * 100;
                    if (cpuWas != TimeSpan.Zero && pct >= 3)
                    {
                        if (sb == null) sb = new StringBuilder(); else sb.Append(" | ");
                        sb.Append("CPU last minute: ").Append(pct.ToString("0.0")).Append("%");
                    }
                    cpuWas = cpu;
                }
                catch { }
                cpuAt = DateTime.UtcNow;
            }
            if (sb != null) Write(sb.ToString());
        }

        public static void Note(string line) { Write(line); }

        static void Write(string line)
        {
            try
            {
                string f = File;
                FileInfo fi = new FileInfo(f);
                if (fi.Exists && fi.Length > 300000) System.IO.File.Delete(f);
                System.IO.File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + line + Environment.NewLine);
            }
            catch { }
        }
    }
}
