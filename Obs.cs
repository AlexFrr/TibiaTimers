using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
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

        void Loop(int my)
        {
            string last = "";
            while (!Stopped(my))
            {
                try { Session(my); }
                catch (Exception ex)
                {
                    Connected = Recording = Streaming = RecordPaused = false;
                    if (!Stopped(my))
                    {
                        Status = Explain(ex);
                        string l = ex.GetType().Name + ": " + Inner(ex).Message;
                        if (l != last) Log("error: " + l); // don't fill the log with the same line every 5 s
                        last = l;
                    }
                }
                for (int i = 0; i < 50 && !Stopped(my); i++) Thread.Sleep(100); // try again in 5 s
            }
        }

        static Exception Inner(Exception ex)
        {
            while (ex.InnerException != null) ex = ex.InnerException;
            return ex;
        }

        static string Explain(Exception ex)
        {
            Exception e = Inner(ex);
            if (e is SocketException || e is WebSocketException || e is TimeoutException)
                return "Can't reach OBS - is OBS open, WebSocket server enabled, same port, WebSocket server enabled, same port? (" + e.Message + ")";
            return e.Message;
        }

        void Session(int my)
        {
            using (ClientWebSocket ws = new ClientWebSocket())
            {
                ws.Options.Proxy = null;                          // straight to OBS on this PC, never through a proxy
                ws.Options.AddSubProtocol("obswebsocket.json");
                Status = "Connecting to OBS on port " + Port + "...";
                System.Threading.Tasks.Task ct = ws.ConnectAsync(new Uri("ws://127.0.0.1:" + Port), CancellationToken.None);
                if (!ct.Wait(5000)) throw new TimeoutException("no answer from port " + Port);
                if (ws.State != WebSocketState.Open) throw new TimeoutException("connection state " + ws.State);
                Log("connected to port " + Port);

                // Hello -> Identify (with the password if OBS asks for one)
                string hello = Receive(ws);
                string auth = null;
                Match ch = Regex.Match(hello, "\"challenge\"\\s*:\\s*\"([^\"]*)\"");
                Match sa = Regex.Match(hello, "\"salt\"\\s*:\\s*\"([^\"]*)\"");
                Log("hello: " + (ch.Success ? "password required" : "no password") + "  (" + hello.Length + " bytes)");
                if (ch.Success && sa.Success)
                {
                    if (string.IsNullOrEmpty(Password)) { Status = "OBS asks for a password - paste it below and press Connect"; Log("no password entered"); ws.Abort(); return; }
                    auth = Hash(Hash(Password + sa.Groups[1].Value) + ch.Groups[1].Value);
                }
                Send(ws, "{\"op\":1,\"d\":{\"rpcVersion\":1" + (auth != null ? ",\"authentication\":\"" + auth + "\"" : "") + ",\"eventSubscriptions\":0}}");
                string ident;
                try { ident = Receive(ws); }
                catch
                {
                    // OBS closes the connection right away when the password is wrong
                    Status = "OBS refused the password - copy it again from OBS (Show Connect Info) and press Connect";
                    Log("closed after identify (wrong password?)");
                    for (int i = 0; i < 300 && !Stopped(my) && Password == lastBad; i++) Thread.Sleep(100);
                    lastBad = Password;
                    return;
                }
                if (!Regex.IsMatch(ident, "\"op\"\\s*:\\s*2\\b"))
                {
                    Status = "OBS answered unexpectedly - see obs.log";
                    Log("identify answer: " + (ident.Length > 300 ? ident.Substring(0, 300) : ident));
                    return;
                }
                Connected = true;
                Status = "Connected to OBS";
                Log("identified");

                int n = 0;
                while (!Stopped(my) && ws.State == WebSocketState.Open)
                {
                    n++;
                    Send(ws, "{\"op\":6,\"d\":{\"requestType\":\"GetRecordStatus\",\"requestId\":\"r" + n + "\"}}");
                    Read(Receive(ws));
                    Send(ws, "{\"op\":6,\"d\":{\"requestType\":\"GetStreamStatus\",\"requestId\":\"s" + n + "\"}}");
                    Read(Receive(ws));
                    Thread.Sleep(1000);
                }
                Connected = false;
            }
        }

        string lastBad = "";

        void Read(string msg)
        {
            if (!Regex.IsMatch(msg, "\"op\"\\s*:\\s*7\\b")) return;
            bool active = Regex.IsMatch(msg, "\"outputActive\"\\s*:\\s*true");
            Match d = Regex.Match(msg, "\"outputDuration\"\\s*:\\s*(\\d+)");
            long ms = d.Success ? long.Parse(d.Groups[1].Value) : 0;
            if (msg.Contains("GetRecordStatus"))
            {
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

        static void Send(ClientWebSocket ws, string text)
        {
            byte[] b = Encoding.UTF8.GetBytes(text);
            if (!ws.SendAsync(new ArraySegment<byte>(b), WebSocketMessageType.Text, true, CancellationToken.None).Wait(5000))
                throw new SocketException();
        }

        static string Receive(ClientWebSocket ws)
        {
            byte[] buf = new byte[16384];
            using (MemoryStream ms = new MemoryStream())
            {
                while (true)
                {
                    var t = ws.ReceiveAsync(new ArraySegment<byte>(buf), CancellationToken.None);
                    if (!t.Wait(10000)) throw new SocketException();
                    if (t.Result.MessageType == WebSocketMessageType.Close) throw new SocketException();
                    ms.Write(buf, 0, t.Result.Count);
                    if (t.Result.EndOfMessage) break;
                }
                return Encoding.UTF8.GetString(ms.ToArray());
            }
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
    class StatusBadge : Form
    {
        public bool Live, Rec, RecPaused;
        public string LiveTime = "", RecTime = "";
        public Action<Point> Dropped;   // new top-left, screen coordinates
        bool clickThrough = true, dragging;
        Point grab;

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

        public static string LiveText(bool live, string liveTime) { return "LIVE  " + liveTime; }
        public static string RecText(bool paused, string recTime) { return (paused ? "REC  II  " : "REC  ") + recTime; }

        // size the badge for its text
        public Size Needed()
        {
            using (Font f = BadgeFont())
            {
                int w = 0, rows = 0;
                if (Live) { w = Math.Max(w, TextRenderer.MeasureText(LiveText(Live, LiveTime), f).Width); rows++; }
                if (Rec) { w = Math.Max(w, TextRenderer.MeasureText(RecText(RecPaused, RecTime), f).Width); rows++; }
                return new Size(w + 34, Math.Max(1, rows) * 24 + 6);
            }
        }

        public static Font BadgeFont() { return new Font("Segoe UI", 10f, FontStyle.Bold); }

        public void Place(Point p, bool visible)
        {
            if (dragging) return;
            if (!visible) { if (Visible) Hide(); return; }
            Size s = Needed();
            if (Size != s) { Size = s; Invalidate(); }
            if (!Visible) Show();
            if (Location != p) Location = p;
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); // keep on top, no move/size/activate
            Invalidate();
        }

        public static void Draw(Graphics g, int w, int h, bool live, string liveTime, bool rec, bool recPaused, string recTime)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(230, 14, 14, 16)))
                g.FillRectangle(bg, 0, 0, w, h);
            bool blink = (DateTime.UtcNow.Millisecond / 500) == 0;
            int y = 3;
            using (Font f = BadgeFont())
            {
                if (live)
                {
                    using (SolidBrush d = new SolidBrush(Color.FromArgb(235, 40, 40))) g.FillEllipse(d, 10, y + 7, 10, 10);
                    TextRenderer.DrawText(g, LiveText(live, liveTime), f, new Point(26, y + 2), Color.White);
                    y += 24;
                }
                if (rec)
                {
                    Color dot = recPaused ? Color.FromArgb(150, 150, 150) : blink ? Color.FromArgb(235, 40, 40) : Color.FromArgb(120, 30, 30);
                    using (SolidBrush d = new SolidBrush(dot)) g.FillEllipse(d, 10, y + 7, 10, 10);
                    TextRenderer.DrawText(g, RecText(recPaused, recTime), f, new Point(26, y + 2), Color.White);
                }
            }
            using (Pen p = new Pen(Color.FromArgb(235, 40, 40), 1.5f)) g.DrawRectangle(p, 1, 1, w - 2, h - 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Draw(e.Graphics, ClientSize.Width, ClientSize.Height, Live, LiveTime, Rec, RecPaused, RecTime);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (clickThrough || e.Button != MouseButtons.Left) return;
            dragging = true;
            grab = e.Location;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging) return;
            Point c = Cursor.Position;
            Location = new Point(c.X - grab.X, c.Y - grab.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!dragging) return;
            dragging = false;
            Capture = false;
            if (Dropped != null) Dropped(Location);
        }
    }
