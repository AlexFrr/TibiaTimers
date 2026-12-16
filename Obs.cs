using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

    // Talks to OBS through its built-in WebSocket server (OBS 28+: Tools > WebSocket Server Settings).
    // Only asks OBS whether it is recording / streaming - it never changes anything in OBS.
    class ObsLink
    {
        public volatile bool Connected, Recording, RecordPaused, Streaming;
        public long RecordMs, StreamMs;          // how long it has been running (from OBS)
        public DateTime RecordAt, StreamAt;       // when those values were read
        public volatile string Status = "Not connected";

        public int Port = 4455;
        public string Password = "";
        volatile int gen;          // every Start/Stop makes older connection threads quit
        Thread thread;
        public static string LogFile = "";

        public void Start()
        {
            if (thread != null && thread.IsAlive) return;
            int my = ++gen;
            thread = new Thread(() => Loop(my));
            thread.IsBackground = true;
            thread.Start();
        }

        public void Stop()
        {
            gen++;
            thread = null;
            Connected = Recording = Streaming = RecordPaused = false;
            Status = "Off";
        }

        bool Stopped(int my) { return my != gen; }

        public static void Log(string what)
        {
            try
            {
                if (LogFile.Length == 0) return;
                if (File.Exists(LogFile) && new FileInfo(LogFile).Length > 200000) File.Delete(LogFile);
                File.AppendAllText(LogFile, DateTime.Now.ToString("HH:mm:ss") + "  " + what + Environment.NewLine);
            }
            catch { }
        }

        volatile bool wrongPassword;
        int failures;

        void Loop(int my)
        {
            string last = "";
            failures = 0;
            while (!Stopped(my))
            {
                try { Session(my); }
                catch (Exception ex)
                {
                    if (!Stopped(my))
                    {
                        Status = Explain(ex, Port);
                        string l = ex.GetType().Name + ": " + Inner(ex).Message;
                        if (l != last) Log("error: " + l); // don't fill the log with the same line again and again
                        last = l;
                    }
                }
                Connected = Recording = Streaming = RecordPaused = false;
                failures++;
                // try again: 5 s, then slower (up to 30 s); after a wrong password only when you press Connect again
                int wait = wrongPassword ? int.MaxValue : Math.Min(30, 5 * failures) * 10;
                for (int i = 0; i < wait && !Stopped(my); i++) Thread.Sleep(100);
            }
        }

        static Exception Inner(Exception ex)
        {
            while (ex.InnerException != null) ex = ex.InnerException;
            return ex;
        }

        static string Explain(Exception ex, int port)
        {
            Exception e = Inner(ex);
            if (e is SocketException || e is TimeoutException)
                return "Can't reach OBS on port " + port + ". Is OBS open, 'Enable WebSocket server' ticked, and the port the same as in OBS?";
            return "OBS connection problem: " + e.Message;
        }

        void Session(int my)
        {
            using (MiniWs ws = new MiniWs())
            {
                if (!Connected && Status.StartsWith("Off")) Status = "Connecting to OBS on port " + Port + "...";
                ws.Connect(Port, "obswebsocket.json", 4000);
                Log("connected to port " + Port);

                // Hello -> Identify (with the password if OBS asks for one)
                string hello = ws.ReceiveText();
                string auth = null;
                Match ch = Regex.Match(hello, "\"challenge\"\\s*:\\s*\"([^\"]*)\"");
                Match sa = Regex.Match(hello, "\"salt\"\\s*:\\s*\"([^\"]*)\"");
                Log("hello: " + (ch.Success ? "password required" : "no password") + "  (" + hello.Length + " bytes)");
                if (ch.Success && sa.Success)
                {
                    if (string.IsNullOrEmpty(Password)) { Status = "OBS asks for a password - paste it below and press Connect"; Log("no password entered"); wrongPassword = true; return; }
                    auth = Hash(Hash(Password.Trim() + sa.Groups[1].Value) + ch.Groups[1].Value);
                }
                ws.SendText("{\"op\":1,\"d\":{\"rpcVersion\":1" + (auth != null ? ",\"authentication\":\"" + auth + "\"" : "") + ",\"eventSubscriptions\":0}}");
                string ident;
                try { ident = ws.ReceiveText(); }
                catch (IOException ex)
                {
                    // OBS closes the connection right away (code 4009) when the password is wrong
                    Log("closed after identify: " + ex.Message);
                    Status = ex.Message.Contains("4009") || auth != null
                        ? "OBS says the password is wrong - copy it again from OBS (Show Connect Info) and press Connect"
                        : "OBS closed the connection (" + ex.Message + ")";
                    wrongPassword = true;
                    return;
                }
                if (!Regex.IsMatch(ident, "\"op\"\\s*:\\s*2\\b"))
                {
                    Status = "OBS answered unexpectedly - see obs.log";
                    Log("identify answer: " + (ident.Length > 300 ? ident.Substring(0, 300) : ident));
                    return;
                }
                wrongPassword = false;
                failures = 0;
                Connected = true;
                Status = "Connected to OBS";
                Log("identified");

                int n = 0;
                while (!Stopped(my))
                {
                    n++;
                    ws.SendText("{\"op\":6,\"d\":{\"requestType\":\"GetRecordStatus\",\"requestId\":\"r" + n + "\"}}");
                    Read(ws.ReceiveText());
                    ws.SendText("{\"op\":6,\"d\":{\"requestType\":\"GetStreamStatus\",\"requestId\":\"s" + n + "\"}}");
                    Read(ws.ReceiveText());
                    if (n % 30 == 1)
                    {
                        // where OBS records to, and how much room that drive has left (every 30 s)
                        ws.SendText("{\"op\":6,\"d\":{\"requestType\":\"GetRecordDirectory\",\"requestId\":\"d" + n + "\"}}");
                        Read(ws.ReceiveText());
                        UpdateFree();
                    }
                    Thread.Sleep(1000);
                }
                Connected = false;
            }
        }

        string lastBad = "";

        // ---- room left on the recording drive ----
        public string RecordDir = "";
        public long RecordBytes;          // size of the recording so far
        public long FreeBytes = -1;       // free on the recording drive (-1 = unknown)
        public double BytesPerSecond      // how fast the recording grows (after half a minute, so it's settled)
        {
            get { return Recording && RecordMs > 30000 && RecordBytes > 0 ? RecordBytes * 1000.0 / RecordMs : 0; }
        }

        void UpdateFree()
        {
            try
            {
                if (RecordDir.Length < 2 || RecordDir.StartsWith("\\\\")) { FreeBytes = -1; return; }
                DriveInfo di = new DriveInfo(Path.GetPathRoot(RecordDir));
                FreeBytes = di.IsReady ? di.AvailableFreeSpace : -1;
            }
            catch { FreeBytes = -1; }
        }

        void Read(string msg)
        {
            if (!Regex.IsMatch(msg, "\"op\"\\s*:\\s*7\\b")) return;
            bool active = Regex.IsMatch(msg, "\"outputActive\"\\s*:\\s*true");
            Match d = Regex.Match(msg, "\"outputDuration\"\\s*:\\s*(\\d+)");
            long ms = d.Success ? long.Parse(d.Groups[1].Value) : 0;
            if (msg.Contains("GetRecordDirectory"))
            {
                Match rd = Regex.Match(msg, "\"recordDirectory\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                if (rd.Success) RecordDir = Regex.Unescape(rd.Groups[1].Value).Replace('/', '\\');
                return;
            }
            if (msg.Contains("GetRecordStatus"))
            {
                Match bytes = Regex.Match(msg, "\"outputBytes\"\\s*:\\s*(\\d+)");
                RecordBytes = bytes.Success ? long.Parse(bytes.Groups[1].Value) : 0;
                Recording = active;
                RecordPaused = Regex.IsMatch(msg, "\"outputPaused\"\\s*:\\s*true");
                RecordMs = ms; RecordAt = DateTime.UtcNow;
            }
            else if (msg.Contains("GetStreamStatus"))
            {
                Streaming = active;
                StreamMs = ms; StreamAt = DateTime.UtcNow;
            }
        }

        static string Hash(string s)
        {
            using (SHA256 sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(s)));
        }

        public static string Clock(long ms)
        {
            long s = ms / 1000;
            return s >= 3600 ? string.Format("{0}:{1:00}:{2:00}", s / 3600, s / 60 % 60, s % 60) : string.Format("{0}:{1:00}", s / 60, s % 60);
        }

        // running time now (OBS is asked every second, this keeps it ticking in between)
        public long RecordNow { get { return Recording && !RecordPaused ? RecordMs + (long)(DateTime.UtcNow - RecordAt).TotalMilliseconds : RecordMs; } }
        public long StreamNow { get { return Streaming ? StreamMs + (long)(DateTime.UtcNow - StreamAt).TotalMilliseconds : StreamMs; } }
    }

    // A small WebSocket client (RFC 6455), just enough for OBS - no Windows WebSocket component needed.
    class MiniWs : IDisposable
    {
        TcpClient tcp;
        Stream st;
        readonly Random rnd = new Random();

        public void Connect(int port, string protocol, int timeoutMs)
        {
            Exception lastErr = null;
            foreach (IPAddress ip in new IPAddress[] { IPAddress.Loopback, IPAddress.IPv6Loopback })
            {
                TcpClient t = new TcpClient(ip.AddressFamily);
                try
                {
                    IAsyncResult ar = t.BeginConnect(ip, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) throw new TimeoutException("no answer on port " + port);
                    t.EndConnect(ar);
                    tcp = t;
                    break;
                }
                catch (Exception ex) { lastErr = ex; t.Close(); }
            }
            if (tcp == null) throw lastErr ?? new TimeoutException("no answer on port " + port);
            tcp.NoDelay = true;
            st = tcp.GetStream();
            st.ReadTimeout = 15000;
            st.WriteTimeout = 5000;

            string key = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
            string req = "GET / HTTP/1.1\r\nHost: 127.0.0.1:" + port + "\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n" +
                         "Sec-WebSocket-Key: " + key + "\r\nSec-WebSocket-Version: 13\r\nSec-WebSocket-Protocol: " + protocol + "\r\n\r\n";
            byte[] rb = Encoding.ASCII.GetBytes(req);
            st.Write(rb, 0, rb.Length);

            StringBuilder head = new StringBuilder();
            while (!head.ToString().EndsWith("\r\n\r\n"))
            {
                int b = st.ReadByte();
                if (b < 0) throw new IOException("OBS closed the connection during the handshake");
                head.Append((char)b);
                if (head.Length > 8192) throw new IOException("unexpected answer");
            }
            string first = head.ToString().Split('\n')[0];
            if (!first.Contains(" 101")) throw new IOException("OBS didn't accept the connection: " + first.Trim());
        }

        void ReadExact(byte[] buf, int count)
        {
            int got = 0;
            while (got < count)
            {
                int n = st.Read(buf, got, count - got);
                if (n <= 0) throw new IOException("OBS closed the connection");
                got += n;
            }
        }

        void SendFrame(int opcode, byte[] payload)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                ms.WriteByte((byte)(0x80 | opcode));
                int len = payload.Length;
                if (len < 126) ms.WriteByte((byte)(0x80 | len));
                else if (len < 65536) { ms.WriteByte(0x80 | 126); ms.WriteByte((byte)(len >> 8)); ms.WriteByte((byte)len); }
                else { ms.WriteByte(0x80 | 127); for (int i = 7; i >= 0; i--) ms.WriteByte((byte)((long)len >> (8 * i))); }
                byte[] mask = new byte[4];
                lock (rnd) rnd.NextBytes(mask);
                ms.Write(mask, 0, 4);
                for (int i = 0; i < len; i++) ms.WriteByte((byte)(payload[i] ^ mask[i % 4]));
                byte[] f = ms.ToArray();
                st.Write(f, 0, f.Length);
            }
        }

        public void SendText(string text) { SendFrame(0x1, Encoding.UTF8.GetBytes(text)); }

        public string ReceiveText()
        {
            using (MemoryStream msg = new MemoryStream())
            {
                byte[] h = new byte[2];
                while (true)
                {
                    ReadExact(h, 2);
                    bool fin = (h[0] & 0x80) != 0;
                    int op = h[0] & 0x0F;
                    bool masked = (h[1] & 0x80) != 0;
                    long len = h[1] & 0x7F;
                    if (len == 126) { byte[] e = new byte[2]; ReadExact(e, 2); len = (e[0] << 8) | e[1]; }
                    else if (len == 127) { byte[] e = new byte[8]; ReadExact(e, 8); len = 0; for (int i = 0; i < 8; i++) len = (len << 8) | e[i]; }
                    if (len > 16 * 1024 * 1024) throw new IOException("message too big");
                    byte[] mask = null;
                    if (masked) { mask = new byte[4]; ReadExact(mask, 4); }
                    byte[] p = new byte[len];
                    ReadExact(p, (int)len);
                    if (masked) for (int i = 0; i < p.Length; i++) p[i] ^= mask[i % 4];

                    if (op == 0x8)
                    {
                        int code = p.Length >= 2 ? (p[0] << 8) | p[1] : 0;
                        string why = p.Length > 2 ? Encoding.UTF8.GetString(p, 2, p.Length - 2) : "";
                        throw new IOException("OBS closed the connection (code " + code + (why.Length > 0 ? ", " + why : "") + ")");
                    }
                    if (op == 0x9) { SendFrame(0xA, p); continue; } // ping -> pong
                    if (op == 0xA) continue;                         // pong
                    msg.Write(p, 0, p.Length);
                    if (fin) return Encoding.UTF8.GetString(msg.ToArray());
                }
            }
        }

        public void Dispose()
        {
            try { if (st != null) st.Close(); } catch { }
            try { if (tcp != null) tcp.Close(); } catch { }
        }
    }

    // A tiny web server on this PC only (127.0.0.1) for an OBS "Browser Source":
    // http://127.0.0.1:<port>/ shows a picture of the overlay with a transparent background.
    class OverlayServer
    {
        public int Port;
        public Func<byte[]> Frame;          // PNG of the current overlay (one big picture)
        public Func<string> State;          // or: JSON list of small boxes ...
        public Func<string, byte[]> Box;    // ... and the PNG of one box
        public string Title = "Overlay";
        public volatile string Status = "Off";
        TcpListener listener;
        Thread thread;

        public bool Running { get { return listener != null; } }
        public string Url { get { return "http://127.0.0.1:" + Port + "/"; } }

        public void Start()
        {
            if (listener != null) return;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, Port);
                listener.Start();
                Status = "Running - " + Url;
            }
            catch (Exception ex) { listener = null; Status = "Couldn't start on port " + Port + ": " + ex.Message; return; }
            thread = new Thread(Accept);
            thread.IsBackground = true;
            thread.Start();
        }

        public void Stop()
        {
            try { if (listener != null) listener.Stop(); } catch { }
            listener = null;
            Status = "Off";
        }

        void Accept()
        {
            TcpListener l = listener;
            while (l != null && listener == l)
            {
                TcpClient c;
                try { c = l.AcceptTcpClient(); }
                catch { return; }
                ThreadPool.QueueUserWorkItem(_ => Serve(c));
            }
        }

        void Serve(TcpClient c)
        {
            try
            {
                using (c)
                using (NetworkStream ns = c.GetStream())
                {
                    ns.ReadTimeout = 3000;
                    StringBuilder req = new StringBuilder();
                    byte[] buf = new byte[2048];
                    while (!req.ToString().Contains("\r\n\r\n"))
                    {
                        int n = ns.Read(buf, 0, buf.Length);
                        if (n <= 0) break;
                        req.Append(Encoding.ASCII.GetString(buf, 0, n));
                        if (req.Length > 16384) break;
                    }
                    string first = req.ToString().Split('\n')[0];
                    string[] parts = first.Split(' ');
                    string path = parts.Length > 1 ? parts[1] : "/";
                    if (path.StartsWith("/state") && State != null)
                    {
                        string js = null;
                        try { js = State(); } catch { }
                        Write(ns, "200 OK", "application/json", Encoding.UTF8.GetBytes(js ?? "{\"w\":0,\"h\":0,\"boxes\":[]}"));
                    }
                    else if (path.StartsWith("/box/") && Box != null)
                    {
                        string k = path.Substring(5);
                        int q = k.IndexOf('/'); if (q >= 0) k = k.Substring(0, q);
                        byte[] png = null;
                        try { png = Box(Uri.UnescapeDataString(k)); } catch { }
                        Write(ns, "200 OK", "image/png", png ?? Empty());
                    }
                    else if (path.StartsWith("/frame"))
                    {
                        byte[] png = null;
                        try { png = Frame != null ? Frame() : null; } catch { }
                        if (png == null) png = Empty();
                        Write(ns, "200 OK", "image/png", png);
                    }
                    else if (path == "/" || path.StartsWith("/?") || path.StartsWith("/index"))
                        Write(ns, "200 OK", "text/html; charset=utf-8", Encoding.UTF8.GetBytes(Page()));
                    else
                        Write(ns, "404 Not Found", "text/plain", Encoding.ASCII.GetBytes("not found"));
                }
            }
            catch { }
        }

        static void Write(NetworkStream ns, string status, string type, byte[] body)
        {
            string head = "HTTP/1.1 " + status + "\r\nContent-Type: " + type + "\r\nContent-Length: " + body.Length +
                          "\r\nCache-Control: no-store\r\nAccess-Control-Allow-Origin: *\r\nConnection: close\r\n\r\n";
            byte[] h = Encoding.ASCII.GetBytes(head);
            ns.Write(h, 0, h.Length);
            ns.Write(body, 0, body.Length);
        }

        static byte[] emptyPng;
        static byte[] Empty()
        {
            if (emptyPng == null)
                using (Bitmap b = new Bitmap(1, 1, PixelFormat.Format32bppArgb))
                using (MemoryStream ms = new MemoryStream())
                {
                    b.SetPixel(0, 0, Color.Transparent);
                    b.Save(ms, ImageFormat.Png);
                    emptyPng = ms.ToArray();
                }
            return emptyPng;
        }

        // the page OBS shows: the overlay picture, refreshed about 10 times a second, stretched to the source size
        string Page()
        {
            if (State != null) return BoxPage();
            return "<!DOCTYPE html><html><head><meta charset='utf-8'><title>" + Title + "</title><style>" +
                   "html,body{margin:0;padding:0;background:transparent;overflow:hidden;width:100%;height:100%}" +
                   "img{position:absolute;left:0;top:0;width:100%;height:100%;object-fit:contain}</style></head><body>" +
                   "<img id='f' alt=''><script>" +
                   "var img=document.getElementById('f'),last=null;" +
                   "function next(){fetch('/frame?'+Date.now(),{cache:'no-store'}).then(function(r){return r.blob();})" +
                   ".then(function(b){var u=URL.createObjectURL(b);img.onload=function(){if(last)URL.revokeObjectURL(last);last=u;setTimeout(next,90);};img.src=u;})" +
                   ".catch(function(){setTimeout(next,1000);});}next();" +
                   "</script></body></html>";
        }

        // boxes page: only the small timer boxes are sent, and only when they change - no lag
        string BoxPage()
        {
            return "<!DOCTYPE html><html><head><meta charset='utf-8'><title>" + Title + "</title><style>" +
                   "html,body{margin:0;padding:0;background:transparent;overflow:hidden;width:100%;height:100%}" +
                   "#r{position:absolute;left:0;top:0;transform-origin:0 0}#r img{position:absolute;image-rendering:auto}</style></head><body>" +
                   "<div id='r'></div><script>" +
                   "var root=document.getElementById('r'),imgs={};" +
                   "function apply(st){" +
                   " if(st.w>0&&st.h>0){var s=Math.min(window.innerWidth/st.w,window.innerHeight/st.h);" +
                   "  root.style.width=st.w+'px';root.style.height=st.h+'px';root.style.transform='scale('+s+')';}" +
                   " var seen={};" +
                   " for(var i=0;i<st.boxes.length;i++){var b=st.boxes[i];seen[b.k]=1;var im=imgs[b.k];" +
                   "  if(!im){im=document.createElement('img');root.appendChild(im);imgs[b.k]=im;}" +
                   "  var src='/box/'+encodeURIComponent(b.k)+'/'+b.v+'.png';if(im.getAttribute('src')!==src)im.setAttribute('src',src);" +
                   "  im.style.left=b.x+'px';im.style.top=b.y+'px';im.style.width=b.w+'px';im.style.height=b.h+'px';}" +
                   " for(var k in imgs){if(!seen[k]){root.removeChild(imgs[k]);delete imgs[k];}}}" +
                   "function tick(){fetch('/state?'+Date.now(),{cache:'no-store'}).then(function(r){return r.json();})" +
                   ".then(function(st){apply(st);setTimeout(tick,100);}).catch(function(){setTimeout(tick,1000);});}tick();" +
                   "</script></body></html>";
        }

        public static byte[] Png(Bitmap b)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                b.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }
    }

    // the LIVE / REC badge on top of Tibia
    public class StatusBadge : Form
    {
        public static bool HoldTop;   // one of our own windows is in front: don't push above it

        public bool Live, Rec, RecPaused;
        public bool NotRec, FlashOn;   // "NOT REC" (OBS isn't recording) and its reminder flash
        public string Disk = "";       // "DISK  42 GB  ~3 h" when the recording drive gets full ("" = fine)
        public bool DiskRed;
        public string LiveTime = "", RecTime = "";
        public Action<Point> Dropped;   // new top-left, screen coordinates
        bool clickThrough = true, dragging;
        Point grab;
        string lastLook = "";
        DateTime topAt = DateTime.MinValue;

        const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_LAYERED = 0x80000;
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int idx, int val);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

        public StatusBadge()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.Black;
            DoubleBuffered = true;
            Size = new Size(120, 30);
            Text = "TibiaTimers LIVE/REC";
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST;
                if (clickThrough) cp.ExStyle |= WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public bool Busy { get { return dragging; } }

        public void SetClickThrough(bool on)
        {
            if (on == clickThrough) return;
            clickThrough = on;
            Cursor = on ? Cursors.Default : Cursors.SizeAll;
            if (!IsHandleCreated) return;
            int ex = GetWindowLong(Handle, GWL_EXSTYLE);
            SetWindowLong(Handle, GWL_EXSTYLE, on ? (ex | WS_EX_TRANSPARENT) : (ex & ~WS_EX_TRANSPARENT));
        }

        public float Scale = 1f;
        public bool ShowTime = true;
        public Action<float> Resized;

        public static string LiveText(bool live, string liveTime, bool showTime) { return showTime && liveTime.Length > 0 ? "LIVE  " + liveTime : "LIVE"; }
        public static string RecText(bool paused, string recTime, bool showTime) { return (paused ? "REC  II" : "REC") + (showTime && recTime.Length > 0 ? "  " + recTime : ""); }

        public static Font BadgeFont(float scale) { return new Font("Segoe UI", 10f * scale, FontStyle.Bold); }

        // all sizes come from the real text height, so Windows' display scaling can't push the text out of the box
        struct Lay { public int lineH, dot, padX, padY, gap, rowGap; }
        static Lay Layout(Graphics g, Font f, float scale)
        {
            Lay l = new Lay();
            l.lineH = TextRenderer.MeasureText(g, "RECLIVE 0:00", f, new Size(9999, 999), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Height;
            l.dot = Math.Max(6, (int)Math.Round(l.lineH * 0.5));
            l.padX = Math.Max(5, (int)Math.Round(l.lineH * 0.45));
            l.padY = Math.Max(3, (int)Math.Round(l.lineH * 0.28));
            l.gap = Math.Max(4, (int)Math.Round(l.lineH * 0.35));
            l.rowGap = Math.Max(2, (int)Math.Round(l.lineH * 0.2));
            return l;
        }

        static int TextW(Graphics g, string t, Font f)
        {
            return TextRenderer.MeasureText(g, t, f, new Size(9999, 999), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
        }

        // "4:19" -> "8:88": as wide as the time can get with this many digits, so the badge only grows at 10:00 / 1:00:00
        static string Eights(string t)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (char c in t ?? "") sb.Append(char.IsDigit(c) ? '8' : c);
            return sb.ToString();
        }

        // size the badge for its text
        public Size Needed()
        {
            using (Bitmap tmp = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(tmp))
            using (Font f = BadgeFont(Scale))
            {
                Lay l = Layout(g, f, Scale);
                int w = 0, rows = 0;
                // widest the time can get ("88:88:88"), so the badge doesn't twitch every second
                if (Live) { w = Math.Max(w, TextW(g, LiveText(true, ShowTime ? Eights(LiveTime) : "", ShowTime), f)); rows++; }
                if (Rec) { w = Math.Max(w, TextW(g, RecText(RecPaused, ShowTime ? Eights(RecTime) : "", ShowTime), f)); rows++; }
                if (NotRec) { w = Math.Max(w, TextW(g, "NOT REC", f)); rows++; }
                if (Disk.Length > 0) { w = Math.Max(w, TextW(g, Eights(Disk), f)); rows++; }
                rows = Math.Max(1, rows);
                return new Size(l.padX + l.dot + l.gap + w + l.padX + 2, l.padY * 2 + rows * l.lineH + (rows - 1) * l.rowGap + 2);
            }
        }

        public void Place(Point p, bool visible)
        {
            if (dragging) return;
            if (!visible) { if (Visible) Hide(); return; }
            string look = Live + LiveTime + Rec + RecPaused + RecTime + ((DateTime.UtcNow.Millisecond / 500) == 0) + Scale + ShowTime + NotRec + FlashOn + Disk + DiskRed;
            if (look != lastLook)
            {
                // only redraw when the text or the blink changed
                lastLook = look;
                Size s = Needed();
                if (Size != s) Size = s;
                Invalidate();
            }
            bool fresh = !Visible;
            if (fresh) Show();
            if (Location != p) Location = p;
            if (fresh || ((DateTime.UtcNow - topAt).TotalMilliseconds > 1000 && !HoldTop))
            {
                topAt = DateTime.UtcNow;
                SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); // keep on top, no move/size/activate
            }
        }

        public static void Draw(Graphics g, int w, int h, bool live, string liveTime, bool rec, bool recPaused, string recTime, float scale, bool showTime)
        {
            Draw(g, w, h, live, liveTime, rec, recPaused, recTime, scale, showTime, false, false);
        }

        public static void Draw(Graphics g, int w, int h, bool live, string liveTime, bool rec, bool recPaused, string recTime, float scale, bool showTime, bool notRec, bool flashOn)
        {
            Draw(g, w, h, live, liveTime, rec, recPaused, recTime, scale, showTime, notRec, flashOn, "", false);
        }

        public static void Draw(Graphics g, int w, int h, bool live, string liveTime, bool rec, bool recPaused, string recTime, float scale, bool showTime, bool notRec, bool flashOn, string disk, bool diskRed)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // reminder flash: the badge turns red for a moment
            using (SolidBrush bg = new SolidBrush(flashOn ? Color.FromArgb(235, 200, 30, 30) : Color.FromArgb(230, 14, 14, 16)))
                g.FillRectangle(bg, 0, 0, w, h);
            bool blink = (DateTime.UtcNow.Millisecond / 500) == 0;
            using (Font f = BadgeFont(scale))
            {
                Lay l = Layout(g, f, scale);
                int y = 1 + l.padY;
                int tx = 1 + l.padX + l.dot + l.gap;
                TextFormatFlags tf = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
                if (live)
                {
                    using (SolidBrush d = new SolidBrush(Color.FromArgb(235, 40, 40))) g.FillEllipse(d, 1 + l.padX, y + (l.lineH - l.dot) / 2, l.dot, l.dot);
                    TextRenderer.DrawText(g, LiveText(live, liveTime, showTime), f, new Point(tx, y), Color.White, tf);
                    y += l.lineH + l.rowGap;
                }
                if (rec)
                {
                    Color dot = recPaused ? Color.FromArgb(150, 150, 150) : blink ? Color.FromArgb(235, 40, 40) : Color.FromArgb(120, 30, 30);
                    using (SolidBrush d = new SolidBrush(dot)) g.FillEllipse(d, 1 + l.padX, y + (l.lineH - l.dot) / 2, l.dot, l.dot);
                    TextRenderer.DrawText(g, RecText(recPaused, recTime, showTime), f, new Point(tx, y), Color.White, tf);
                    y += l.lineH + l.rowGap;
                }
                if (notRec)
                {
                    using (Pen d = new Pen(flashOn ? Color.White : Color.FromArgb(150, 150, 150), Math.Max(1.5f, l.dot / 5f)))
                        g.DrawEllipse(d, 1 + l.padX, y + (l.lineH - l.dot) / 2, l.dot - 1, l.dot - 1);
                    TextRenderer.DrawText(g, "NOT REC", f, new Point(tx, y), flashOn ? Color.White : Color.FromArgb(200, 200, 200), tf);
                    y += l.lineH + l.rowGap;
                }
                if (!string.IsNullOrEmpty(disk))
                {
                    Color dc = flashOn ? Color.White : diskRed ? Color.FromArgb(255, 90, 80) : Color.FromArgb(255, 190, 60);
                    using (SolidBrush d = new SolidBrush(dc)) g.FillRectangle(d, 1 + l.padX, y + (l.lineH - l.dot) / 2, l.dot, l.dot);
                    TextRenderer.DrawText(g, disk, f, new Point(tx, y), dc, tf);
                }
            }
            using (Pen p = new Pen(Color.FromArgb(235, 40, 40), 1f)) g.DrawRectangle(p, 0, 0, w - 1, h - 1);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Draw(e.Graphics, ClientSize.Width, ClientSize.Height, Live, LiveTime, Rec, RecPaused, RecTime, Scale, ShowTime, NotRec, FlashOn, Disk, DiskRed);
        }

        bool resizing;
        float startScale;
        int startY;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (clickThrough || e.Button != MouseButtons.Left) return;
            dragging = true;
            resizing = (Control.ModifierKeys & Keys.Alt) != 0;   // Alt + drag: bigger / smaller
            grab = e.Location;
            startScale = Scale;
            startY = Cursor.Position.Y;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging) return;
            Point c = Cursor.Position;
            if (resizing)
            {
                float ns = Math.Max(0.6f, Math.Min(3f, startScale * (1f + (c.Y - startY) / 120f)));
                if (Math.Abs(ns - Scale) > 0.01f) { Scale = ns; Size = Needed(); lastLook = ""; Invalidate(); }
                return;
            }
            Location = new Point(c.X - grab.X, c.Y - grab.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!dragging) return;
            dragging = false;
            Capture = false;
            if (resizing) { resizing = false; if (Resized != null) Resized(Scale); return; }
            if (Dropped != null) Dropped(Location);
        }
    }
