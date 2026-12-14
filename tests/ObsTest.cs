// Tests TibiaTimers' OBS connection against tests/mock_obs.py (run by .github/workflows/obs-test.yml)
using System;
using System.Threading;

static class ObsTest
{
    static bool Try(string name, int port, string password, Func<ObsLink, bool> ok, int seconds)
    {
        ObsLink o = new ObsLink();
        o.Port = port; o.Password = password;
        o.Start();
        for (int i = 0; i < seconds * 10; i++)
        {
            if (ok(o)) { Console.WriteLine("PASS " + name + ": " + o.Status + " rec=" + o.Recording + " live=" + o.Streaming + " " + ObsLink.Clock(o.RecordNow)); o.Stop(); return true; }
            Thread.Sleep(100);
        }
        Console.WriteLine("FAIL " + name + ": " + o.Status + " connected=" + o.Connected + " rec=" + o.Recording);
        o.Stop();
        return false;
    }

    static int Main()
    {
        ObsLink.LogFile = "obs.log";
        bool a = Try("right password", 4455, "s3cret-Pass", o => o.Connected && o.Recording && !o.Streaming, 10);
        bool b = Try("wrong password", 4455, "nope", o => o.Status.Contains("password is wrong"), 10);
        bool c = Try("no password", 4455, "", o => o.Status.Contains("asks for a password"), 10);
        bool d = Try("OBS not running", 4466, "x", o => o.Status.Contains("Can't reach OBS"), 15);
        return a && b && c && d ? 0 : 1;
    }
}
