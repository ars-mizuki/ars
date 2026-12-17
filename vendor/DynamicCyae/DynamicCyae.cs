using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

class Media
{
    public string Title, Artist;
    public bool Playing;
    public double Pos, Len;
    public DateTime At;
    public Bitmap Art;
    public Color Accent = Color.FromArgb(80, 220, 120);
}

class Lyric { public double[] T; public string[] L; }

partial class Island : Form
{
    volatile Lyric lyric;
    string lyricKey = "";
    bool lyricsOn = true, dotsHover;
    [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; public PT(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref PT size, IntPtr src, ref PT srcPos, int key, ref BLEND b, int flags);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [StructLayout(LayoutKind.Sequential)] struct RC { public int L, T, R, B; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RC r);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);

    Media view;
    DateTime lastPlaying = DateTime.MinValue, pressedAt = DateTime.MinValue;
    float pressedX;
    bool hidden;
    int cmd;
    double seekTo;
    AutoResetEvent wake = new AutoResetEvent(false);

    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, int flags, IntPtr extra);
    volatile string noteApp, noteTitle, noteBody;
    DateTime noteUntil = DateTime.MinValue;
    Dictionary<uint, string> seen;
    bool asked;

    const int W = 660, H = 350;
    const int Actions = 8, VisItems = 5, ItemW = 46;
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [StructLayout(LayoutKind.Sequential)]
    class MEM
    {
        public uint Len = (uint)Marshal.SizeOf(typeof(MEM));
        public uint Load;
        public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirt, AvailVirt, AvailExt;
    }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] MEM m);

    // mode panel: 0 normal, 1 timer, 2 catatan, 3 to-do, 4 clipboard, 5 sistem
    int mode, rev;
    bool editing, barDown, barMoved;
    float bar, barT, barDownX, barDownBar;
    System.Text.StringBuilder noteText = new System.Text.StringBuilder(), input = new System.Text.StringBuilder();
    List<string> todo = new List<string>();
    List<bool> done = new List<bool>();
    uint clipSeq;
    int tSet = 1500;
    bool tRun;
    DateTime tEnd;
    double tLeft = 1500;
    double cpu, ram, ramUsed, ramTotal;
    long pIdle, pKern, pUser;
    DateTime statAt = DateTime.MinValue;
    bool capsInit, caps, num;
    string dataDir;
    System.Collections.Generic.List<string> shelf = new System.Collections.Generic.List<string>();
    System.Collections.Generic.Dictionary<string, Bitmap> icons = new System.Collections.Generic.Dictionary<string, Bitmap>();
    bool dragOver;
    int dragIndex = -1;
    Point dragStart;
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    float w = 120, h = 32, vw, vh, scale = 1;
    bool open, charging;
    DateTime notifyUntil = DateTime.MinValue;
    string last = "";
    volatile Media media;
    System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

    Island()
    {
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpiScale = scale = g.DpiX / 96f;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size((int)(W * scale), (int)(H * scale));
        Rectangle s = Screen.PrimaryScreen.Bounds;
        Location = new Point(s.Left + (s.Width - Width) / 2, s.Top);

        ContextMenuStrip menu = new ContextMenuStrip();
        ToolStripMenuItem lm = new ToolStripMenuItem("Lirik online (lrclib.net)");
        lm.Checked = true;
        lm.Click += delegate { lm.Checked = lyricsOn = !lyricsOn; lyric = null; lyricKey = ""; SetStyle("lirik", lyricsOn ? "1" : "0"); };
        menu.Items.Add(lm);
        ToolStripMenuItem gm = new ToolStripMenuItem("Efek kaca blur");
        gm.Click += delegate { SetGlass(!glass); gm.Checked = glass; SetStyle("kaca", glass ? "1" : "0"); };
        menu.Opening += delegate { gm.Checked = glass; };
        menu.Items.Add(gm);
        ToolStripMenuItem lineM = new ToolStripMenuItem("Garis biru di tepi");
        lineM.Click += delegate { rgb = !rgb; SaveCustom(); SetStyle("garis", rgb ? "1" : "0"); };
        menu.Opening += delegate { lineM.Checked = rgb; };
        menu.Items.Add(lineM);
        ToolStripMenuItem hideItem = new ToolStripMenuItem("Auto-hide");
        menu.Opening += delegate {
            LoadStyle();
            hideItem.Checked = autoHide;
            activeAt = DateTime.Now;
        };
        hideItem.Click += delegate {
            autoHide = !autoHide;
            hideItem.Checked = autoHide;
            activeAt = DateTime.Now;
            hideLine = false;
            SetStyle("autohide", autoHide ? "1" : "0");
            SaveCustom();
            rev++;
        };
        menu.Items.Add(hideItem);
        menu.Items.Add("Pengaturan ARS", null, delegate {
            try { System.Diagnostics.Process.Start(Environment.GetEnvironmentVariable("ARS_SHELL"), "--open-settings"); }
            catch { Note("ARS", "Pengaturan tidak tersedia", "Buka ARS dari Start."); }
        });
        menu.Items.Add("Putar animasi hello", null, delegate { StartHello(); });
        menu.Items.Add("Ke tengah atas", null, delegate { ToCenter(); });
        menu.Items.Add("Mode atur (atau tahan 1,2 detik)", null, delegate { EnterCustom(); });
        menu.Items.Add("Keluar", null, delegate { Close(); });
        ContextMenuStrip = menu;
        AllowDrop = true;
        dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DynamicCyae");
        Migrate();
        LoadData();

        charging = Plugged();
        timer.Tick += delegate { Step(); };
        Shown += delegate
        {
            SetGlass(true);
            Render();
            timer.Start();
            try {
                using(var signal=EventWaitHandle.OpenExisting("Local\\ARS.Island."+Environment.GetEnvironmentVariable("ARS_SESSION"))) signal.Set();
            } catch(WaitHandleCannotBeOpenedException) { }
            Thread t = new Thread(WatchMedia);
            t.IsBackground = true;
            t.Start();
        };
    }

    protected override CreateParams CreateParams
    {
        get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x08000000 | 0x80; return p; }
    }
    protected override bool ShowWithoutActivation { get { return true; } }

    // nunggu hasil API Windows tanpa AsTask()
    static T Wait<T>(IAsyncOperation<T> op)
    {
        for (int i = 0; op.Status == AsyncStatus.Started; i++)
        {
            if (i > 300) throw new TimeoutException();
            Thread.Sleep(10);
        }
        return op.GetResults();
    }

    // jalan di thread terpisah biar UI gak pernah nge-lag
    void WatchMedia()
    {
        GlobalSystemMediaTransportControlsSessionManager mgr = null;
        while (true)
        {
            WatchNotifications();
            try
            {
                if (mgr == null) mgr = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
                var ses = PickSession(mgr);
                if (ses == null) media = null;
                else
                {
                    RunCommand(ses);
                    var p = Wait(ses.TryGetMediaPropertiesAsync());
                    var tl = ses.GetTimelineProperties();
                    Media m = new Media();
                    m.Title = p.Title; m.Artist = p.Artist;
                    m.Playing = ses.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                    m.Len = (tl.EndTime - tl.StartTime).TotalSeconds;
                    m.Pos = (tl.Position - tl.StartTime).TotalSeconds;
                    if (m.Playing && tl.LastUpdatedTime.Year > 2000) m.Pos += (DateTimeOffset.Now - tl.LastUpdatedTime).TotalSeconds;
                    m.At = DateTime.Now;
                    Media old = media;
                    if (old != null && old.Title == m.Title && old.Artist == m.Artist && old.Art != null) { m.Art = old.Art; m.Accent = old.Accent; }
                    else if (p.Thumbnail != null)
                    {
                        try
                        {
                            byte[] data;
                            using (var ras = Wait(p.Thumbnail.OpenReadAsync()))
                            using (var reader = new DataReader(ras.GetInputStreamAt(0)))
                            {
                                Wait(reader.LoadAsync((uint)ras.Size));
                                data = new byte[reader.UnconsumedBufferLength];
                                reader.ReadBytes(data);
                            }
                            using (Stream st = new MemoryStream(data))
                            using (Image img = Image.FromStream(st))
                                m.Art = new Bitmap(img, 128, 128);
                            using (Bitmap one = new Bitmap(m.Art, 1, 1))
                            {
                                Color c = one.GetPixel(0, 0);
                                int max = Math.Max(1, Math.Max((int)c.R, Math.Max((int)c.G, (int)c.B)));
                                m.Accent = Color.FromArgb(c.R * 255 / max, c.G * 255 / max, c.B * 255 / max);
                            }
                        }
                        catch { }
                    }
                    string key = m.Title + "|" + m.Artist;
                    if (lyricsOn && m.Len > 0 && key != lyricKey)
                    {
                        lyricKey = key; lyric = null;
                        string title = m.Title, artist = m.Artist; double len = m.Len;
                        ThreadPool.QueueUserWorkItem(delegate { FetchLyrics(key, title, artist, len); });
                    }
                    media = string.IsNullOrEmpty(m.Title) ? null : m;
                }
            }
            catch { media = null; mgr = null; }
            wake.WaitOne(media==null ? 1250 : 700);
        }
    }

    // jalanin perintah tombol langsung ke player-nya
    void RunCommand(GlobalSystemMediaTransportControlsSession ses)
    {
        int c = Interlocked.Exchange(ref cmd, 0);
        if (c == 0) return;
        var ctl = ses.GetPlaybackInfo().Controls;
        Media m = media;
        double now = m == null ? 0 : m.Pos + (m.Playing ? (DateTime.Now - m.At).TotalSeconds : 0);
        if (c == 2) Wait(ses.TryTogglePlayPauseAsync());
        else if (c == 1 && ctl.IsPreviousEnabled) Wait(ses.TrySkipPreviousAsync());
        else if (c == 3 && ctl.IsNextEnabled) Wait(ses.TrySkipNextAsync());
        else
        {
            // gak ada lagu sebelum/sesudah: mundur/maju 10 detik
            double to = c == 4 ? seekTo : Math.Max(0, now + (c == 1 ? -10 : 10));
            var tl = ses.GetTimelineProperties();
            Wait(ses.TryChangePlaybackPositionAsync((tl.StartTime + TimeSpan.FromSeconds(to)).Ticks));
        }
        Thread.Sleep(200);
    }

    void Note(string app, string title, string body, double secs = 5)
    {
        noteRef = null;
        noteApp = app; noteTitle = title; noteBody = body;
        noteUntil = DateTime.Now.AddSeconds(secs * noteSecs / 5.0);
    }

    // notif Windows: butuh izin, dicek tiap putaran
    void WatchNotifications()
    {
        try
        {
            var listener = UserNotificationListener.Current;
            if (!asked) { asked = true; Wait(listener.RequestAccessAsync()); }
            notifOk = listener.GetAccessStatus() == UserNotificationListenerAccessStatus.Allowed;
            if (!notifOk) return;
            var list = Wait(listener.GetNotificationsAsync(NotificationKinds.Toast));
            bool first = seen == null;
            if (first) seen = new Dictionary<uint, string>();
            foreach (var n in list)
            {
                try
                {
                    var text = n.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric).GetTextElements();
                    string title = "", body = "";
                    foreach (var t in text) { if (title == "") title = t.Text; else body += (body == "" ? "" : "\n") + t.Text; }
                    // notifikasi yang sama tapi isinya nambah (chat baru masuk) dihitung ulang
                    string sig = title + "\n" + body, old;
                    if (seen.TryGetValue(n.Id, out old) && old == sig) continue;
                    seen[n.Id] = sig;
                    string app = "Notifikasi";
                    try { app = n.AppInfo.DisplayInfo.DisplayName; } catch { }
                    string sender = app;
                    try { sender = n.AppInfo.AppUserModelId ?? app; } catch { }
                    LoadProfile(n, sender);
                    Past rec = Remember(app, title, body, n.CreationTime.LocalDateTime, n.Id, sender);
                    if (!first && popup) { Note(app, title, body, 7); noteRef = rec; }
                }
                catch { }
            }
        }
        catch { }
    }

    static void Hotkey(params byte[] keys)
    {
        foreach (byte k in keys) keybd_event(k, 0, 0, IntPtr.Zero);
        for (int i = keys.Length - 1; i >= 0; i--) keybd_event(keys[i], 0, 2, IntPtr.Zero);
    }

    void Action(int i)
    {
        try
        {
            if (i == 0)
            {
                ShowWindow(Handle, 0);
                Thread.Sleep(250);
                Rectangle b = Screen.PrimaryScreen.Bounds;
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");
                Directory.CreateDirectory(dir);
                string file = "DynamicCyae " + DateTime.Now.ToString("yyyy-MM-dd HHmmss") + ".png";
                using (Bitmap shot = new Bitmap(b.Width, b.Height))
                {
                    using (Graphics g = Graphics.FromImage(shot)) g.CopyFromScreen(b.Location, Point.Empty, b.Size);
                    shot.Save(Path.Combine(dir, file), ImageFormat.Png);
                    Clipboard.SetImage(shot);
                }
                AddShelf(Path.Combine(dir, file));
                Note("Screenshot", "Tersimpan & tersalin", "Pictures\\Screenshots");
            }
            else if (i == 1) System.Diagnostics.Process.Start("ms-screenclip:");
            else
            {
                // Game Bar: langsung rekam jendela aktif, pencet lagi buat stop
                Hotkey(0x5B, 0x12, 0x52);
                Note("Rekam (Game Bar)", "Pencet Rekam lagi buat stop", "Hasil di Videos\\Captures");
            }
        }
        catch (Exception ex) { Note("Gagal", ex.Message, ""); }
        finally { ShowWindow(Handle, 4); }
    }

    void AddShelf(string path)
    {
        if (shelf.Contains(path)) return;
        if (shelf.Count == 5) shelf.RemoveAt(0);
        shelf.Add(path);
        try { using (Icon ic = Icon.ExtractAssociatedIcon(path)) icons[path] = ic.ToBitmap(); } catch { }
    }

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        if (dragIndex >= 0 || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        e.Effect = DragDropEffects.Copy;
        dragOver = true;
        mode = 0; if (order.Contains(2)) SetPage(order.IndexOf(2));
        timer.Interval = 15;
    }
    protected override void OnDragLeave(EventArgs e) { base.OnDragLeave(e); dragOver = false; }
    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        dragOver = false;
        string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (files != null) foreach (string f in files) AddShelf(f);
    }

    // tarik file keluar dari rak
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (custOn) { if (e.Button == MouseButtons.Left) CustomMove(); return; }
        if (dragIndex < 0 || e.Button != MouseButtons.Left) return;
        Size d = SystemInformation.DragSize;
        if (Math.Abs(e.X - dragStart.X) < d.Width && Math.Abs(e.Y - dragStart.Y) < d.Height) return;
        if (dragIndex < shelf.Count)
            DoDragDrop(new DataObject(DataFormats.FileDrop, new string[] { shelf[dragIndex] }), DragDropEffects.Copy);
        dragIndex = -1;
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        dragIndex = -1;
        if (noteDown) { noteDown = false; NoteClick(e.X / scale); return; }
        if (custOn) { CustomUp(); return; }
        if (pending && e.Button == MouseButtons.Left)
        {
            pending = false;
            if (mode != 0) ModeClick(e.X / scale, e.Y / scale); else PageClick(e.X / scale, e.Y / scale);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (open && !HistoryScroll(e.Delta > 0 ? -1 : 1)) BarScroll(e.Delta > 0 ? -1 : 1);
    }

    // geser kiri/kanan di touchpad (WM_MOUSEHWHEEL)
    protected override void WndProc(ref Message msg)
    {
        if (msg.Msg == 0x020E && open)
        {
            int d = (short)((msg.WParam.ToInt64() >> 16) & 0xFFFF);
            BarScroll(d > 0 ? 1 : -1);
            return;
        }
        base.WndProc(ref msg);
    }

    protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); EndEdit(); }
    protected override void OnFormClosing(FormClosingEventArgs e) { SaveData(); base.OnFormClosing(e); }

    static bool Fullscreen()
    {
        IntPtr h = GetForegroundWindow();
        RC r;
        if (h == IntPtr.Zero || !GetWindowRect(h, out r)) return false;
        var name = new System.Text.StringBuilder(64);
        GetClassName(h, name, 64);
        string n = name.ToString();
        if (n == "Progman" || n == "WorkerW" || n == "Shell_TrayWnd") return false;
        if (IsZoomed(h) && (GetWindowLong(h, -16) & 0xC00000) == 0xC00000) return false;
        Rectangle b = Screen.PrimaryScreen.Bounds;
        return r.L <= b.Left && r.T <= b.Top && r.R >= b.Right && r.B >= b.Bottom;
    }

    static string Clean(string t)
    {
        t = System.Text.RegularExpressions.Regex.Replace(t ?? "", @"\(.*?\)|\[.*?\]|\|.*$| - Topic$", "");
        return t.Trim();
    }

    // cari lirik bertimestamp: coba beberapa query, ambil yang durasinya paling mirip
    void FetchLyrics(string key, string title, string artist, double len)
    {
        try
        {
            string t = Clean(title), a = Clean(artist);
            int dash = t.IndexOf(" - ");
            if (dash > 0) { a = t.Substring(0, dash); t = t.Substring(dash + 3); }
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            string[] urls = new string[]
            {
                "https://lrclib.net/api/search?track_name=" + Uri.EscapeDataString(t) + "&artist_name=" + Uri.EscapeDataString(a),
                "https://lrclib.net/api/search?q=" + Uri.EscapeDataString((a + " " + t).Trim()),
                "https://lrclib.net/api/search?q=" + Uri.EscapeDataString(t)
            };
            foreach (string url in urls)
            {
                if (key != lyricKey) return;
                Lyric f = TryLyrics(url, len);
                if (f != null) { if (key == lyricKey) lyric = f; return; }
            }
        }
        catch { }
    }

    Lyric TryLyrics(string url, double len)
    {
        try
        {
            string json;
            using (WebClient web = new WebClient())
            {
                web.Encoding = System.Text.Encoding.UTF8;
                web.Headers["User-Agent"] = "IslandLite/1.5";
                json = web.DownloadString(url);
            }
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            string best = null;
            double bestDiff = 10.5;
            foreach (object o in (object[])js.DeserializeObject(json))
            {
                var d = (Dictionary<string, object>)o;
                object syn = null, dur = null;
                if (!d.TryGetValue("syncedLyrics", out syn) || !(syn is string)) continue;
                if (!d.TryGetValue("duration", out dur) || dur == null) continue;
                double diff = Math.Abs(Convert.ToDouble(dur) - len);
                if (diff < bestDiff) { bestDiff = diff; best = (string)syn; }
            }
            if (best == null) return null;
            var times = new List<double>();
            var lines = new List<string>();
            foreach (string row in best.Split('\n'))
            {
                var x = System.Text.RegularExpressions.Regex.Match(row, @"^\[(\d+):(\d+(\.\d+)?)\](.*)");
                if (!x.Success) continue;
                times.Add(int.Parse(x.Groups[1].Value) * 60 + double.Parse(x.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
                string line = x.Groups[4].Value.Trim();
                lines.Add(line == "" ? "♪" : line);
            }
            if (lines.Count == 0) return null;
            Lyric found = new Lyric(); found.T = times.ToArray(); found.L = lines.ToArray();
            return found;
        }
        catch { return null; }
    }

    static int LineAt(Lyric l, Media m)
    {
        double pos = m.Pos + (m.Playing ? (DateTime.Now - m.At).TotalSeconds : 0) + 0.2;
        int i = -1;
        while (i + 1 < l.T.Length && l.T[i + 1] <= pos) i++;
        return i;
    }

    static string Line(Lyric l, int i) { return i >= 0 && i < l.L.Length ? l.L[i] : i < 0 ? "♪" : ""; }

    Lyric Current() { return lyricsOn && view != null && view.Title + "|" + view.Artist == lyricKey ? lyric : null; }
    float BaseHeight() { return mode != 0 ? 220 : view == null ? 70 : Current() == null ? 166 : 232; }
    float Footer() { return dotsHover ? 44 : 22; }

    static bool Plugged() { return SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Online; }
    static string Battery()
    {
        float b = SystemInformation.PowerStatus.BatteryLifePercent;
        return b > 1 ? "" : Math.Round(b * 100) + "%";
    }
    RectangleF Pill() { return new RectangleF((W - w) / 2, 0, w, h); }

    DateTime nextConfig, nextSystem;
    void Step()
    {
        DateTime now=DateTime.Now;
        if(now>=nextConfig){
            nextConfig=now.AddMilliseconds(650);
            LoadConfig(); LoadStyle();
        }
        if (open || tRun || now>=nextSystem) Housekeeping();
        if(now>=nextSystem){
        nextSystem=now.AddMilliseconds(400);
        bool plug = Plugged();
        if (plug != charging) { charging = plug; notifyUntil = DateTime.Now.AddSeconds(3); }
        bool full = Fullscreen();
        if (full != hidden) { hidden = full; ShowWindow(Handle, full ? 0 : 4); }
        CheckLinks(); WatchEvents();
        }
        if (hidden) { timer.Interval = 500; return; }
        Media m = media;
        if (m != null && m.Playing) lastPlaying = DateTime.Now;
        Point c = PointToClient(Cursor.Position);
        if (!custLoaded) { custLoaded = true; LoadConfig(); LoadCustom(); }

        if (pending && MouseButtons == MouseButtons.Left && (DateTime.Now - downAt).TotalMilliseconds > HoldMs
            && Math.Abs(Cursor.Position.X - downPt.X) + Math.Abs(Cursor.Position.Y - downPt.Y) < 10) StartCustom();
        CustomWatch(c);
        if (HelloStep()) return;
        bool over = Pill().Contains(c.X / scale, c.Y / scale), noteLive = NoteLive();
        // notifikasi bisa diketuk: selama muncul, kursor di atasnya gak buka halaman (kecuali udah kebuka)
        if (noteLive && over && (noteUntil - DateTime.Now).TotalSeconds < 1.5) noteUntil = DateTime.Now.AddSeconds(1.5);
        open = custOn || editing || (over && (!noteLive || open));
        if (!open && mode != 0) { mode = 0; rev++; }
        if (open && !wasOpen) openAt = DateTime.Now;
        wasOpen = open;
        bool notify = DateTime.Now < notifyUntil;
        // dijeda: pil kecil balik ke jam setelah 5 dtk, panel besar setelah 1 menit
        if ((DateTime.Now - lastPlaying).TotalSeconds > (open ? 60 : 5)) m = null;
        view = m;
        Cursor = custOn ? Cursors.SizeAll : open || (noteLive && over) ? Cursors.Hand : Cursors.Default;
        bool pressed = (DateTime.Now - pressedAt).TotalMilliseconds < 250;

        view = m;
        bool note = !open && DateTime.Now < noteUntil;
        // auto hide: 5 detik gak dipakai -> jadi garis biru tipis; harus tepat di garisnya buat memanggil lagi
        bool busy = open || editing || note || notify || dragOver || pending || custOn || ContextMenuStrip.Visible;
        if (busy || !autoHide) activeAt = DateTime.Now;
        hideLine = autoHide && (DateTime.Now - activeAt).TotalSeconds > hideSecs;
        dotsHover = false;
        float tw = hideLine ? 220 : open ? PageWidth() : note ? (noteRef != null ? 380 : 340) : notify ? 300 : m != null ? (Current() != null ? 285 : 180) : tRun ? 130 : 200;
        float th = hideLine ? 4 : open ? (mode != 0 ? BaseHeight() + Footer() : PageH) : note ? NoteH() : notify ? 58 : m != null ? LyricPillHeight(m) : 34;
        // animasi pegas, sedikit membal
        vw = (vw + (tw - w) * 0.16f) * 0.68f;
        vh = (vh + (th - h) * 0.16f) * 0.68f;
        bool moving = Math.Abs(tw - w) + Math.Abs(th - h) + Math.Abs(vw) + Math.Abs(vh) > 1;
        if (moving) { w += vw; h += vh; } else { w = tw; h = th; }


        bool playing = m != null && m.Playing;
        timer.Interval = moving ? 15 : notify ? 30 : editing ? 40 : playing ? 66 : 50;
        bool idle = !open && m == null && !notify && !note && !tRun;
        if (!idle) idleAt = DateTime.Now;
        if(idle && !moving && !pressed && !pending && !custOn) {
            string pose=IdlePose();
            timer.Interval=hideLine?100:pose.StartsWith("fx")?33:65;
            string idleKey=pose+"|"+rev+"|"+shelf.Count+"|"+DateTime.Now.ToString("HH:mm");
            if(last!=idleKey){last=idleKey;Render();}
            return;
        }
        string key = "" + (idle ? Environment.TickCount / 50 : 0) + (notify ? Environment.TickCount / 30 : 0) + dotsHover + (Current() != null) + shelf.Count + dragOver + note + noteTitle + noteBody + DateTime.Now.ToString("HH:mm") + Battery() + open + notify + rev + "|" + mode + "|" + page + "," + (int)(vol * 100) + "," + bright + editing + (editing ? Environment.TickCount / 500 : 0) + (tRun ? (int)TRemain() : -1) + (m == null ? "" : m.Title + m.Artist + m.Playing + (int)m.Pos + (m.Art != null));
        if (open) timer.Interval = moving ? 15 : 30;
        if (open || moving || playing || pressed || key != last) { last = key; Render(); }
    }

    static GraphicsPath Round(float x, float y, float wd, float ht, float rad)
    {
        float d = Math.Max(1, Math.Min(rad * 2, Math.Min(wd, ht)));
        GraphicsPath p = new GraphicsPath();
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + wd - d, y, d, d, 270, 90);
        p.AddArc(x + wd - d, y + ht - d, d, d, 0, 90);
        p.AddArc(x, y + ht - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static void Fill(Graphics g, Color c, float x, float y, float wd, float ht, float rad)
    {
        using (GraphicsPath p = Round(x, y, wd, ht, rad))
        using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
    }

    static void Label(Graphics g, string s, float px, Color c, float x, float y, float wd, StringAlignment a)
    {
        using (Font f = new Font(px >= 13 && menuFont == "Segoe UI" ? "Segoe UI Semibold" : menuFont, px, FontStyle.Regular, GraphicsUnit.Pixel))
        using (SolidBrush b = new SolidBrush(c))
        using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
        {
            sf.Alignment = a;
            sf.Trimming = StringTrimming.EllipsisCharacter;
            g.DrawString(s ?? "", f, b, new RectangleF(x, y, wd, px * 1.5f), sf);
        }
    }

    static void Art(Graphics g, Media m, float x, float y, float size)
    {
        using (GraphicsPath p = Round(x, y, size, size, size * 0.22f))
        {
            GraphicsState st = g.Save();
            g.SetClip(p, CombineMode.Intersect);
            if (m.Art != null) g.DrawImage(m.Art, x, y, size, size);
            else { g.Clear(Color.FromArgb(50, 50, 55)); Label(g, "♪", size * 0.5f, Color.White, x, y + size * 0.15f, size, StringAlignment.Center); }
            g.Restore(st);
        }
    }

    static void Bars(Graphics g, Media m, float x, float mid)
    {
        double t = Environment.TickCount / 1000.0;
        for (int i = 0; i < 5; i++)
        {
            float ht = m.Playing ? 5 + 13 * (float)Math.Abs(Math.Sin(t * (3.1 + i * 1.3) + i)) : 4;
            Fill(g, m.Accent, x + i * 5, mid - ht / 2, 3, ht, 1.5f);
        }
    }

    static string Time(double s) { int n = (int)Math.Max(0, s); return (n / 60) + ":" + (n % 60).ToString("00"); }

    static void Triangle(Graphics g, float x, float y, float size, int dir)
    {
        g.FillPolygon(Brushes.White, new PointF[] { new PointF(x - size * dir / 2, y - size / 2), new PointF(x + size * dir / 2, y), new PointF(x - size * dir / 2, y + size / 2) });
    }

    void Render()
    {
        Media m = view;
        Bitmap bmp=FrameBuffer();
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.ScaleTransform(scale, scale);
                RectangleF r = Pill();
                Color grey = Color.FromArgb(150, 150, 158);
                CheckDock();
                using (GraphicsPath path = Shape(r, 0, 0, true))
                {
                    if (!hideLine) Shadow(g, r);
                    Backdrop(g, path, r, m);
                    Merge(g, path, r);
                    g.SetClip(path);
                    if (hideLine) Fill(g, Color.FromArgb((int)(255 * Clamp01((40 - r.Height) / 36f)), 75, 170, 255), r.X, r.Y, r.Width, r.Height, r.Height / 2);
                }
                float x = r.X, rw = r.Width, right = x + rw, mid = x + rw / 2;
                if (helloOn) DrawHello(g, r);
                else if (hideLine) { }
                else if (open && mode != 0) { if (h > 100) { DrawMode(g, r, grey); Reveal(g, r); } }
                else if (open) { if (h > 100 && w > 300) { DrawPages(g, r, m); g.ResetTransform(); g.ScaleTransform(scale, scale); Reveal(g, r); } }
                else if (!open && DateTime.Now < noteUntil)
                {
                    if (noteRef != null) DrawNotif(g, r);
                    else
                    {
                        Icon_(g,"\uE7F4",20,accent,x+23,32);
                        Label(g, noteApp, 11, grey, x + 43, 7, r.Width - 60, StringAlignment.Near);
                        Label(g, noteTitle, 13, Color.White, x + 43, 23, r.Width - 60, StringAlignment.Near);
                        Label(g, noteBody, 12, grey, x + 43, 42, r.Width - 60, StringAlignment.Near);
                    }
                }
                else if (!open && DateTime.Now < notifyUntil)
                    DrawEvent(g, r);
                else if (!open && m != null)
                {
                    Art(g, m, x + 9, r.Height / 2 - 11, 22); Bars(g, m, r.Right - 36, r.Height / 2);
                    Lyric l = Current();
                    if (l != null && r.Width > 250) Wrapped(g, Line(l, LineAt(l, m)), PillPx(), LyricColor(m), new RectangleF(x + 38, 0, r.Width - 80, r.Height));
                }
                else if (!open && tRun) Label(g, "Timer " + Time(TRemain()), 14, Color.FromArgb(80, 220, 120), x, 7, r.Width, StringAlignment.Center);
                else if (!open) DrawIdle(g, r);
                Deco(g, r);
                g.ResetClip();
                if (!open && !helloOn && !hideLine && !custOn && h>24) {
                    int count=0;
                    bool alert=DateTime.Now<noteUntil || DateTime.Now<notifyUntil;
                    if (alert && m!=null && m.Playing) Satellite(g,r,count++,0);
                    if (tRun && (alert || m!=null)) Satellite(g,r,count++,1);
                    if (shelf.Count>0 && count<2) Satellite(g,r,count,2);
                }
            }
            Push(bmp);
        }
    }

    void Satellite(Graphics g,RectangleF r,int slot,int kind)
    {
        float x=slot==0?r.Right+7:r.Left-39, y=(r.Height-32)/2;
        Color tint=kind==0?Color.FromArgb(110,206,255):kind==1?Color.FromArgb(93,240,185):Color.FromArgb(196,164,255);
        Fill(g,Color.FromArgb(246,8,12,22),x,y,32,32,16);
        using(Pen pen=new Pen(Color.FromArgb(115,tint),1.3f)) g.DrawEllipse(pen,x+1,y+1,30,30);
        if(kind==1) {
            using(Pen pen=new Pen(tint,2)) g.DrawArc(pen,x+4,y+4,24,24,-90,360f*(float)Math.Min(1,TRemain()/Math.Max(1,tSet)));
            Icon_(g,"\uE916",12,tint,x+16,y+16);
        } else if(kind==0) Icon_(g,"\uE8D6",16,tint,x+16,y+16);
        else {
            Icon_(g,"\uE8B7",14,tint,x+12,y+16);
            Label(g,shelf.Count.ToString(),10,Color.White,x+19,y+9,10,StringAlignment.Center);
        }
    }

    // A top-down DIB is both the drawing surface and the layered-window source.
    [StructLayout(LayoutKind.Sequential)]
    struct DibInfo {
        public uint cb;
        public int width,height;
        public ushort planes,bpp;
        public uint compression,bytes;
        public int dx,dy;
        public uint used,important;
    }
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref DibInfo info,uint usage,out IntPtr bits,IntPtr section,uint offset);
    Bitmap frame;
    IntPtr frameDC,frameHandle,frameOld;
    void FreeFrame(){
        if(frame!=null){frame.Dispose();frame=null;}
        if(frameDC!=IntPtr.Zero){
            if(frameOld!=IntPtr.Zero)SelectObject(frameDC,frameOld);
            DeleteDC(frameDC);frameDC=frameOld=IntPtr.Zero;
        }
        if(frameHandle!=IntPtr.Zero){DeleteObject(frameHandle);frameHandle=IntPtr.Zero;}
    }
    protected override void OnFormClosed(FormClosedEventArgs e){
        timer.Stop(); ClearIdleGlass(); FreeFrame(); base.OnFormClosed(e);
    }
    Bitmap FrameBuffer(){
        if(frame!=null && frame.Width==Width && frame.Height==Height)return frame;
        FreeFrame();
        DibInfo info=new DibInfo{cb=40,width=Width,height=-Height,planes=1,bpp=32};
        IntPtr bits;
        frameDC=CreateCompatibleDC(IntPtr.Zero);
        frameHandle=CreateDIBSection(frameDC,ref info,0,out bits,IntPtr.Zero,0);
        if(frameDC!=IntPtr.Zero && frameHandle!=IntPtr.Zero && bits!=IntPtr.Zero){
            frameOld=SelectObject(frameDC,frameHandle);
            if(frameOld!=IntPtr.Zero && frameOld!=new IntPtr(-1)){
                frame=new Bitmap(Width,Height,Width*4,PixelFormat.Format32bppPArgb,bits);
                return frame;
            }
        }
        FreeFrame();
        return frame=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
    }
    void Push(Bitmap bmp){
        IntPtr mem=frameDC,copy=IntPtr.Zero,old=IntPtr.Zero;
        if(mem==IntPtr.Zero){
            mem=CreateCompatibleDC(IntPtr.Zero);
            copy=bmp.GetHbitmap(Color.Transparent);
            old=SelectObject(mem,copy);
        }
        PT pos=new PT(Left,Top),size=new PT(bmp.Width,bmp.Height),src=new PT(0,0);
        BLEND b=new BLEND();b.Alpha=255;b.Format=1;
        UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,mem,ref src,0,ref b,2);
        if(copy!=IntPtr.Zero){SelectObject(mem,old);DeleteObject(copy);DeleteDC(mem);}
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (helloOn) { SkipHello(); return; }
        Media m = view;
        float mx = e.X / scale, x = mx - W / 2f, y = e.Y / scale;
        if (e.Button == MouseButtons.Left && !open && NoteLive()) { noteDown = true; return; }
        if (e.Button != MouseButtons.Left || !open) return;
        if (custOn) { CustomDown(mx, y); return; }
        int f0 = ShelfAt(mx, y);
        if (f0 >= 0)
        {
            if (mx - Pill().X > 238) shelf.RemoveAt(f0);
            else { dragIndex = f0; dragStart = e.Location; }
            rev++;
            return;
        }
        pending = true; downAt = DateTime.Now; downPt = Cursor.Position;
    }

    // ====================== v1.5: bar ikon, timer, catatan, to-do, clipboard, sistem ======================

    // prioritaskan sesi yang lagi muter (Spotify, YouTube di browser, dll), bukan sekadar "current"
    static GlobalSystemMediaTransportControlsSession PickSession(GlobalSystemMediaTransportControlsSessionManager mgr)
    {
        var cur = mgr.GetCurrentSession();
        try
        {
            var playing = GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            if (cur != null && cur.GetPlaybackInfo().PlaybackStatus == playing) return cur;
            foreach (var s in mgr.GetSessions())
                if (s.GetPlaybackInfo().PlaybackStatus == playing) return s;
        }
        catch { }
        return cur;
    }

    // 0 screenshot, 1 area, 2 rekam, 3 timer, 4 catatan, 5 to-do, 6 clipboard, 7 sistem
    void SetMode(int m)
    {
        EndEdit();
        if (mode == m) mode = 0;
        else
        {
            mode = m;
        }
        rev++;
        timer.Interval = 15;
    }

    void Migrate()
    {
        try
        {
            string old = Path.Combine(Path.GetDirectoryName(dataDir), "IslandLite");
            if (Directory.Exists(dataDir) || !Directory.Exists(old)) return;
            Directory.CreateDirectory(dataDir);
            foreach (string f in Directory.GetFiles(old)) File.Copy(f, Path.Combine(dataDir, Path.GetFileName(f)));
        }
        catch { }
    }

    void LoadData()
    {
        try
        {
            Directory.CreateDirectory(dataDir);
            string n = Path.Combine(dataDir, "notes.txt");
            if (File.Exists(n)) noteText.Append(File.ReadAllText(n, System.Text.Encoding.UTF8));
            string t = Path.Combine(dataDir, "todo.txt");
            if (File.Exists(t))
                foreach (string line in File.ReadAllLines(t, System.Text.Encoding.UTF8))
                    if (line.Length > 2 && todo.Count < 5) { done.Add(line[0] == '1'); todo.Add(line.Substring(2)); }
        }
        catch { }
    }

    void SaveData()
    {
        try
        {
            Directory.CreateDirectory(dataDir);
            File.WriteAllText(Path.Combine(dataDir, "notes.txt"), noteText.ToString(), System.Text.Encoding.UTF8);
            string[] rows = new string[todo.Count];
            for (int i = 0; i < rows.Length; i++) rows[i] = (done[i] ? "1|" : "0|") + todo[i];
            File.WriteAllLines(Path.Combine(dataDir, "todo.txt"), rows, System.Text.Encoding.UTF8);
        }
        catch { }
    }

    // ---------- timer / OSD / clipboard / statistik ----------
    double TRemain() { return tRun ? Math.Max(0, (tEnd - DateTime.Now).TotalSeconds) : tLeft; }

    void TimerToggle()
    {
        if (tRun) { tLeft = TRemain(); tRun = false; }
        else
        {
            if (tLeft <= 0) tLeft = tSet;
            tEnd = DateTime.Now.AddSeconds(tLeft);
            tRun = true;
        }
    }

    void Housekeeping()
    {
        try
        {
            if (tRun && TRemain() <= 0)
            {
                tRun = false; tLeft = tSet; rev++;
                Note("Timer", "Waktu habis!", "", 6);
                try { System.Media.SystemSounds.Exclamation.Play(); } catch { }
            }
            bool cl = Control.IsKeyLocked(Keys.CapsLock), nl = Control.IsKeyLocked(Keys.NumLock);
            if (!capsInit) { capsInit = true; caps = cl; num = nl; }
            else
            {
                if (cl != caps) { caps = cl; Note("Caps Lock", cl ? "Aktif" : "Mati", "", 2); }
                if (nl != num) { num = nl; Note("Num Lock", nl ? "Aktif" : "Mati", "", 2); }
            }
            uint cs = GetClipboardSequenceNumber();
            if (cs != clipSeq) { clipSeq = cs; CaptureClip(); }
            if (Cur == 4 && open && (DateTime.Now - statAt).TotalMilliseconds > 700) { ReadStats(); ReadVolume(); }
        }
        catch { }
    }

    void ReadStats()
    {
        long idle, kern, user;
        if (GetSystemTimes(out idle, out kern, out user))
        {
            long di = idle - pIdle, dt = (kern - pKern) + (user - pUser);
            if (pKern != 0 && dt > 0) cpu = Math.Max(0, Math.Min(100, 100.0 * (dt - di) / dt));
            pIdle = idle; pKern = kern; pUser = user;
        }
        MEM mm = new MEM();
        if (GlobalMemoryStatusEx(mm))
        {
            ram = mm.Load;
            ramTotal = mm.TotalPhys / 1073741824.0;
            ramUsed = (mm.TotalPhys - mm.AvailPhys) / 1073741824.0;
        }
        statAt = DateTime.Now;
        rev++;
    }

    // ---------- ngetik ----------
    // jendela biasanya gak bisa difokus; pas mau ngetik, fokus dibuka dulu
    void BeginEdit()
    {
        if (editing) return;
        editing = true;
        SetWindowLong(Handle, -20, GetWindowLong(Handle, -20) & ~0x08000000);
        Activate();
        rev++;
    }

    void EndEdit()
    {
        if (!editing) return;
        editing = false; selAll = false;
        SetWindowLong(Handle, -20, GetWindowLong(Handle, -20) | 0x08000000);
        SaveData();
        rev++;
    }

    void AddTodo()
    {
        string t = input.ToString().Trim();
        if (t.Length == 0 || todo.Count >= 5) return;
        todo.Add(t); done.Add(false);
        input.Length = 0;
        SaveData();
        rev++;
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (!editing) return;
        e.Handled = true;
        char ch = e.KeyChar;
        System.Text.StringBuilder sb = mode == 2 ? noteText : input;
        int max = mode == 2 ? 1500 : 40;
        if (ch == 27) { EndEdit(); return; }
        if (ch == 1) { selAll = sb.Length > 0; rev++; return; }          // Ctrl+A
        if (selAll && ch != 3)
        {
            // teks terpilih: ketik / tempel / hapus = ganti semuanya
            selAll = false;
            if (ch == 8) { sb.Length = 0; rev++; return; }
            if (ch == 13 || ch == 22 || !char.IsControl(ch)) sb.Length = 0;
        }
        if (ch == 8) { if (sb.Length > 0) sb.Length = sb.Length - 1; }
        else if (ch == 13)
        {
            if (mode == 2) { if (sb.Length < max) sb.Append('\n'); }
            else AddTodo();
        }
        else if (ch == 3) { if (sb.Length > 0) CopyText("note", sb.ToString()); }
        else if (ch == 22)
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    string t = Clipboard.GetText().Replace("\r", "");
                    if (mode != 2) t = t.Replace("\n", " ");
                    sb.Append(t);
                    if (sb.Length > max) sb.Length = max;
                }
            }
            catch { }
        }
        else if (!char.IsControl(ch) && sb.Length < max) sb.Append(ch);
        rev++;
    }

    // ---------- tampilan panel ----------
    RectangleF TBtn(int i)
    {
        RectangleF p = Pill();
        float bw = (p.Width - 48 - 24) / 4;
        return new RectangleF(p.X + 24 + i * (bw + 8), 136, bw, 30);
    }

    static float TodoY(int i) { return 40 + i * 26; }

    void ModeClick(float mx, float y)
    {
        RectangleF p = Pill();
        if (mode == 1)
        {
            for (int i = 0; i < 4; i++)
            {
                RectangleF b = TBtn(i);
                if (mx < b.Left || mx > b.Right || y < b.Top || y > b.Bottom) continue;
                if (i < 2) { if (!tRun) { tSet = Math.Max(60, Math.Min(10800, tSet + (i == 0 ? -300 : 300))); tLeft = tSet; } }
                else if (i == 2) TimerToggle();
                else { tRun = false; tLeft = tSet; }
                rev++;
                return;
            }
        }
        else if (mode == 2)
        {
            if (y < 36 && mx > p.Right - 92) CopyText("note", noteText.ToString());
            else if (y < 36 && mx > p.Right - 184) { BeginEdit(); selAll = noteText.Length > 0; rev++; }
            else if (y > 38 && y < 208) BeginEdit();
        }
        else if (mode == 3)
        {
            for (int i = 0; i < todo.Count; i++)
            {
                float ty = TodoY(i);
                if (y < ty || y >= ty + 24) continue;
                if (mx > p.Right - 56) { todo.RemoveAt(i); done.RemoveAt(i); }
                else done[i] = !done[i];
                SaveData();
                rev++;
                return;
            }
            if (y >= 176 && y <= 206 && todo.Count < 5) BeginEdit();
        }
        else if (mode == 4)
        {
            for (int i = 0; i < clips.Count; i++)
            {
                float cy = 38 + i * 32;
                if (y < cy || y >= cy + 28) continue;
                if (mx > p.Right - 64) CopyClip(clips[i]); else OpenClip(clips[i]);
                return;
            }
        }
        else if (mode == 6 || mode == 7) DetailClick(mx, y);
    }

    void Meter(Graphics g, string name, double pct, string text, float x, float rw, float y)
    {
        Color grey = Color.FromArgb(150, 150, 158);
        Label(g, name, 12, grey, x + 24, y, 60, StringAlignment.Near);
        Label(g, text, 12, Color.White, x + rw - 224, y, 200, StringAlignment.Far);
        float bw = rw - 48;
        Fill(g, Color.FromArgb(60, 60, 66), x + 24, y + 22, bw, 6, 3);
        Fill(g, name != "Baterai" && pct > 85 ? Color.Tomato : Color.FromArgb(80, 220, 120), x + 24, y + 22, Math.Max(6, bw * (float)Math.Min(1, pct / 100)), 6, 3);
    }

    void DrawMode(Graphics g, RectangleF r, Color grey)
    {
        float x = r.X, rw = r.Width, right = x + rw;
        Color green = Color.FromArgb(80, 220, 120);
        Color card = Color.FromArgb(28, 28, 32);
        if (mode == 1)
        {
            Label(g, "Timer", 12, grey, x + 24, 16, 100, StringAlignment.Near);
            double left = TRemain();
            Label(g, Time(left), 44, Color.White, x, 34, rw, StringAlignment.Center);
            float frac = tSet > 0 ? (float)Math.Min(1, left / tSet) : 0;
            float bx = x + 40, bw = rw - 80;
            Fill(g, Color.FromArgb(60, 60, 66), bx, 112, bw, 5, 2.5f);
            Fill(g, tRun ? green : Color.White, bx, 112, Math.Max(5, bw * frac), 5, 2.5f);
            string[] names = { "-5m", "+5m", tRun ? "Jeda" : "Mulai", "Reset" };
            for (int i = 0; i < 4; i++)
            {
                RectangleF b = TBtn(i);
                Color bg = i == 2 ? (tRun ? Color.FromArgb(70, 70, 78) : Color.FromArgb(40, 140, 80)) : Color.FromArgb(38, 38, 42);
                Fill(g, bg, b.X, b.Y, b.Width, b.Height, 15);
                Label(g, names[i], 12, Color.White, b.X, b.Y + 6, b.Width, StringAlignment.Center);
            }
        }
        else if (mode == 2)
        {
            Label(g, "Catatan", 12, grey, x + 24, 16, 100, StringAlignment.Near);
            Label(g, editing ? "Esc = simpan" : "klik buat nulis", 11, grey, right - 296, 17, 110, StringAlignment.Far);
            Fill(g, selAll ? Color.FromArgb(60, 120, 220) : Color.FromArgb(38, 38, 42), right - 176, 12, 84, 22, 11);
            Label(g, selAll ? "Terpilih" : "Pilih semua", 11, Color.White, right - 176, 15, 84, StringAlignment.Center);
            Fill(g, Copied("note") ? Color.FromArgb(40, 140, 80) : Color.FromArgb(38, 38, 42), right - 84, 12, 60, 22, 11);
            Label(g, Copied("note") ? "Tersalin ✓" : "Salin", 11, Color.White, right - 84, 15, 60, StringAlignment.Center);
            RectangleF box = new RectangleF(x + 20, 38, rw - 40, 170);
            Fill(g, card, box.X, box.Y, box.Width, box.Height, 12);
            string txt = noteText.ToString();
            if (txt.Length == 0 && !editing)
                Label(g, "Tulis catatan di sini...", 13, grey, box.X + 12, box.Y + 10, box.Width - 24, StringAlignment.Near);
            else
            {
                if (editing && !selAll && (Environment.TickCount / 500) % 2 == 0) txt += "|";
                using (Font f = new Font("Segoe UI", 13, FontStyle.Regular, GraphicsUnit.Pixel))
                using (SolidBrush br = new SolidBrush(Color.White))
                using (Bitmap tmp = new Bitmap(1, 1))
                using (Graphics mg = Graphics.FromImage(tmp))
                {
                    float tw2 = box.Width - 24, avail = box.Height - 20;
                    float th2 = mg.MeasureString(txt, f, (int)tw2).Height;
                    float ty = th2 > avail ? box.Bottom - 10 - th2 : box.Y + 10;
                    GraphicsState st = g.Save();
                    g.SetClip(new RectangleF(box.X + 6, box.Y + 6, box.Width - 12, box.Height - 12), CombineMode.Intersect);
                    if (selAll)
                        using (StringFormat sf = new StringFormat())
                        {
                            sf.SetMeasurableCharacterRanges(new CharacterRange[] { new CharacterRange(0, txt.Length) });
                            Region[] sel = mg.MeasureCharacterRanges(txt, f, new RectangleF(box.X + 12, ty, tw2, th2 + 4), sf);
                            using (SolidBrush hb = new SolidBrush(Color.FromArgb(120, 60, 130, 255))) g.FillRegion(hb, sel[0]);
                        }
                    g.DrawString(txt, f, br, new RectangleF(box.X + 12, ty, tw2, th2 + 4));
                    g.Restore(st);
                }
            }
        }
        else if (mode == 3)
        {
            Label(g, "To-do", 12, grey, x + 24, 16, 100, StringAlignment.Near);
            Label(g, todo.Count + "/5", 12, grey, right - 124, 16, 100, StringAlignment.Far);
            for (int i = 0; i < todo.Count; i++)
            {
                float ty = TodoY(i);
                Fill(g, done[i] ? green : Color.FromArgb(60, 60, 66), x + 24, ty + 3, 18, 18, 5);
                if (done[i])
                    using (Pen pen = new Pen(Color.Black, 2))
                        g.DrawLines(pen, new PointF[] { new PointF(x + 28, ty + 12), new PointF(x + 32, ty + 16), new PointF(x + 38, ty + 8) });
                Label(g, todo[i], 13, done[i] ? grey : Color.White, x + 52, ty + 3, rw - 112, StringAlignment.Near);
                Label(g, "×", 15, grey, right - 44, ty + 2, 20, StringAlignment.Center);
            }
            Fill(g, card, x + 20, 176, rw - 40, 30, 12);
            string t = input.ToString();
            if (todo.Count >= 5) Label(g, "Penuh (maks 5)", 13, grey, x + 32, 182, rw - 64, StringAlignment.Near);
            else if (editing) Label(g, t + ((Environment.TickCount / 500) % 2 == 0 ? "|" : ""), 13, Color.White, x + 32, 182, rw - 64, StringAlignment.Near);
            else Label(g, t.Length == 0 ? "Tambah tugas..." : t, 13, grey, x + 32, 182, rw - 64, StringAlignment.Near);
        }
        else if (mode == 4)
        {
            Label(g, "Clipboard", 12, grey, x + 24, 16, 100, StringAlignment.Near);
            Label(g, "ketuk buat buka, ikon buat salin", 11, grey, right - 244, 17, 220, StringAlignment.Far);
            if (clips.Count == 0) Label(g, "Belum ada. Copy teks atau gambar dulu.", 13, grey, x, 100, rw, StringAlignment.Center);
            for (int i = 0; i < clips.Count; i++)
            {
                Clip c = clips[i];
                float cy = 38 + i * 32;
                Fill(g, Color.FromArgb(38, 38, 42), x + 20, cy, rw - 40, 28, 10);
                if (c.Img != null)
                {
                    float tk = Math.Min(22f / c.Thumb.Width, 22f / c.Thumb.Height);
                    float tw3 = c.Thumb.Width * tk, th3 = c.Thumb.Height * tk;
                    g.DrawImage(c.Thumb, x + 30 + (22 - tw3) / 2, cy + 3 + (22 - th3) / 2, tw3, th3);
                    Label(g, "Gambar  " + c.Img.Width + "×" + c.Img.Height, 12, Color.White, x + 62, cy + 6, rw - 140, StringAlignment.Near);
                }
                else Label(g, c.Text.Replace("\r", " ").Replace("\n", " "), 12, Color.White, x + 32, cy + 6, rw - 110, StringAlignment.Near);
                bool ok = Copied(c);
                Icon_(g, ok ? "\uE73E" : "\uE8C8", 14, ok ? green : grey, right - 42, cy + 14);
            }
        }
        else if (mode == 5)
        {
            Label(g, "Sistem", 12, grey, x + 24, 16, 100, StringAlignment.Near);
            Meter(g, "CPU", cpu, (int)cpu + "%", x, rw, 44);
            Meter(g, "RAM", ram, (int)ram + "%   " + ramUsed.ToString("0.0") + " / " + ramTotal.ToString("0.0") + " GB", x, rw, 90);
            string bt = Battery();
            if (bt != "") Meter(g, "Baterai", SystemInformation.PowerStatus.BatteryLifePercent * 100, bt + (charging ? "  ⚡" : ""), x, rw, 136);
        }
        else if (mode == 6 && detail != null) DrawThread(g, r, grey);
        else if (mode == 7 && clipSel != null) DrawClipView(g, r, grey);
    }

    [STAThread]
    static void Main()
    {
        bool first;
        using (Mutex mx = new Mutex(true, "DynamicCyae", out first))
        {
            if (!first) return;
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.Run(new Island());
        }
    }
}
