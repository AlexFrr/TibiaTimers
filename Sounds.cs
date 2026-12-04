// Sounds for timers: Windows sounds or your own .wav / .mp3 files (played via winmm, no extra DLLs).
using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;

namespace TibiaTimers
{
    static class Sounds
    {
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        static extern int mciSendString(string command, StringBuilder ret, int retLen, IntPtr callback);

        // stored values: "" = default, "none", "builtin:Name", or a file path
        public static readonly string[] BuiltIn = { "Exclamation", "Asterisk", "Beep", "Hand", "Question" };

        public static string Describe(string s)
        {
            if (string.IsNullOrEmpty(s)) return "Default";
            if (s == "none") return "No sound";
            if (s.StartsWith("builtin:")) return s.Substring(8);
            return Path.GetFileName(s);
        }

        static int counter;
        static readonly List<KeyValuePair<string, DateTime>> open = new List<KeyValuePair<string, DateTime>>();

        // volume 0-100 (only for your own files; Windows sounds use the Windows volume)
        public static void Play(string s, int volume)
        {
            try
            {
                CloseOld();
                if (s == "none") return;
                if (string.IsNullOrEmpty(s)) { SystemSounds.Exclamation.Play(); return; }
                if (s.StartsWith("builtin:"))
                {
                    switch (s.Substring(8))
                    {
                        case "Asterisk": SystemSounds.Asterisk.Play(); break;
                        case "Beep": SystemSounds.Beep.Play(); break;
                        case "Hand": SystemSounds.Hand.Play(); break;
                        case "Question": SystemSounds.Question.Play(); break;
                        default: SystemSounds.Exclamation.Play(); break;
                    }
                    return;
                }
                if (!File.Exists(s)) { SystemSounds.Exclamation.Play(); return; }
                string alias = "tt" + (++counter);
                if (mciSendString("open \"" + s + "\" type mpegvideo alias " + alias, null, 0, IntPtr.Zero) != 0)
                {
                    SystemSounds.Exclamation.Play();
                    return;
                }
                int v = Math.Max(0, Math.Min(100, volume)) * 10;
                mciSendString("setaudio " + alias + " volume to " + v, null, 0, IntPtr.Zero);
                mciSendString("play " + alias, null, 0, IntPtr.Zero);
                open.Add(new KeyValuePair<string, DateTime>(alias, DateTime.UtcNow));
            }
            catch { }
        }

        static void CloseOld()
        {
            for (int i = open.Count - 1; i >= 0; i--)
                if ((DateTime.UtcNow - open[i].Value).TotalSeconds > 60)
                {
                    mciSendString("close " + open[i].Key, null, 0, IntPtr.Zero);
                    open.RemoveAt(i);
                }
        }

        public static void CloseAll()
        {
            foreach (KeyValuePair<string, DateTime> kv in open) mciSendString("close " + kv.Key, null, 0, IntPtr.Zero);
            open.Clear();
        }
    }
}
