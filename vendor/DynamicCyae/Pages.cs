using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;

[Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IVol
{
    int a(); int b(); int c(); int d();
    int SetScalar(float v, IntPtr ctx);
    int e();
    int GetScalar(out float v);
}
[Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDev { int Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevEnum { int a(); int GetDefault(int flow, int role, out IDev d); }
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class DevEnum { }

class Picker : Form
{
    public Rectangle Area;
    public Color Picked;
    Bitmap shot; Point from; bool down, point;
    public Picker(bool pickColor)
    {
        point = pickColor;
        Rectangle b = Screen.PrimaryScreen.Bounds;
        shot = new Bitmap(b.Width, b.Height);
        using (Graphics g = Graphics.FromImage(shot)) g.CopyFromScreen(b.Location, Point.Empty, b.Size);
        FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual;
        Bounds = b; TopMost = true; ShowInTaskbar = false; DoubleBuffered = true; KeyPreview = true;
        Cursor = Cursors.Cross;
    }
    public Bitmap Crop() { return shot.Clone(Area, shot.PixelFormat); }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.DrawImageUnscaled(shot, 0, 0);
        if (down) using (Pen p = new Pen(Color.DeepSkyBlue, 2)) e.Graphics.DrawRectangle(p, Area);
    }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel; }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) { DialogResult = DialogResult.Cancel; return; }
        if (point) { Picked = shot.GetPixel(e.X, e.Y); DialogResult = DialogResult.OK; return; }
        down = true; from = e.Location;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!down) return;
        Area = Rectangle.FromLTRB(Math.Min(from.X, e.X), Math.Min(from.Y, e.Y), Math.Max(from.X, e.X), Math.Max(from.Y, e.Y));
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (down) DialogResult = Area.Width > 5 && Area.Height > 5 ? DialogResult.OK : DialogResult.Cancel;
    }
    protected override void Dispose(bool d) { if (d) shot.Dispose(); base.Dispose(d); }
}

partial class Island
{
    delegate void Do(float mx);
    class Hit { public RectangleF R; public Do D; }
    List<Hit> hits = new List<Hit>();
    int page;
    float vol;
    volatile int bright = -1;
    const float PageW = 480, PageH = 214;

    static readonly Color Card = Color.FromArgb(12, 255, 255, 255), Tile = Color.FromArgb(26, 255, 255, 255), Dim = Color.FromArgb(190, 200, 200, 215);

    [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr h);

    void BarScroll(int d)
    {
        if (mode == 6 || mode == 7) { detailScroll += d * 40; rev++; return; }
        if (mode != 0) { EndEdit(); mode = 0; rev++; return; }
        SetPage(Math.Max(0, Math.Min(order.Count - 1, page + d)));
    }

    void SetPage(int p)
    {
        if (p == page) return;
        slide = p > page ? 1 : -1; page = p; rev++; timer.Interval = 15;
        if (order[p] != 4) return;
        pKern = 0; statAt = DateTime.MinValue;
        ThreadPool.QueueUserWorkItem(delegate { ReadBright(); });
    }

    static IVol Speaker()
    {
        IDev dev; object o; Guid id = typeof(IVol).GUID;
        ((IDevEnum)new DevEnum()).GetDefault(0, 1, out dev);
        dev.Activate(ref id, 23, IntPtr.Zero, out o);
        return (IVol)o;
    }
    void ReadVolume() { try { Speaker().GetScalar(out vol); } catch { } }

    // 1 = layar laptop (WMI), 2 = monitor luar (DDC/CI), 3 = redupkan lewat software
    int brightKind;
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PhysMon { public IntPtr H; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Name; }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, int flags);
    [DllImport("dxva2.dll")] static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr m, int n, [Out] PhysMon[] a);
    [DllImport("dxva2.dll")] static extern bool GetMonitorBrightness(IntPtr h, out int min, out int cur, out int max);
    [DllImport("dxva2.dll")] static extern bool SetMonitorBrightness(IntPtr h, int v);
    [DllImport("dxva2.dll")] static extern bool DestroyPhysicalMonitor(IntPtr h);
    [DllImport("gdi32.dll")] static extern bool SetDeviceGammaRamp(IntPtr dc, ushort[] ramp);

    // v = -1 cuma baca; hasilnya persen, atau -1 kalau monitor gak mendukung DDC/CI
    static int Ddc(int v)
    {
        PhysMon[] p = new PhysMon[1];
        if (!GetPhysicalMonitorsFromHMONITOR(MonitorFromWindow(IntPtr.Zero, 1), 1, p)) return -1;
        try
        {
            int min, cur, max;
            if (!GetMonitorBrightness(p[0].H, out min, out cur, out max) || max <= min) return -1;
            if (v < 0) return (cur - min) * 100 / (max - min);
            return SetMonitorBrightness(p[0].H, min + (max - min) * v / 100) ? v : -1;
        }
        finally { DestroyPhysicalMonitor(p[0].H); }
    }

    static void Gamma(int v)
    {
        ushort[] ramp = new ushort[768];
        for (int i = 0; i < 768; i++) ramp[i] = (ushort)((i % 256) * 257 * v / 100);
        IntPtr dc = GetDC(IntPtr.Zero);
        SetDeviceGammaRamp(dc, ramp);
        ReleaseDC(IntPtr.Zero, dc);
    }

    void ReadBright()
    {
        if (brightKind == 3) return;
        try
        {
            using (var s = new ManagementObjectSearcher("root\\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
                foreach (ManagementObject o in s.Get()) { bright = Convert.ToInt32(o["CurrentBrightness"]); brightKind = 1; return; }
        }
        catch { }
        int d = Ddc(-1);
        if (d >= 0) { bright = d; brightKind = 2; return; }
        bright = 100; brightKind = 3;
        Application.ApplicationExit += delegate { Gamma(100); };
    }

    void SetBright(int v)
    {
        // Windows nolak gamma di bawah 50%
        if (brightKind == 3) v = Math.Max(50, v);
        bright = v; rev++;
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                if (brightKind == 3) Gamma(v);
                else if (brightKind == 2) Ddc(v);
                else
                    using (var s = new ManagementObjectSearcher("root\\wmi", "SELECT * FROM WmiMonitorBrightnessMethods"))
                        foreach (ManagementObject o in s.Get()) o.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, (byte)v });
            }
            catch { Note("Kecerahan", "Monitor ini tidak mendukung", ""); }
        });
    }

    void CleanRam()
    {
        ThreadPool.QueueUserWorkItem(delegate
        {
            foreach (var p in System.Diagnostics.Process.GetProcesses())
                try { EmptyWorkingSet(p.Handle); } catch { }
            Note("RAM", "Memori aplikasi dirapikan", "Efeknya sementara");
        });
    }

    void Open(string uri) { try { System.Diagnostics.Process.Start(uri); } catch (Exception ex) { Note("Gagal", ex.Message, ""); } }

    void Pick(bool color)
    {
        ShowWindow(Handle, 0);
        Thread.Sleep(200);
        try
        {
            using (Picker p = new Picker(color))
            {
                if (p.ShowDialog() != DialogResult.OK) return;
                if (color)
                {
                    string hex = "#" + p.Picked.R.ToString("X2") + p.Picked.G.ToString("X2") + p.Picked.B.ToString("X2");
                    Clipboard.SetText(hex);
                    Note("Pilih warna", hex, "Sudah disalin");
                }
                else
                {
                    string file = Path.Combine(Path.GetTempPath(), "cyae-ocr.png");
                    using (Bitmap crop = p.Crop()) crop.Save(file, ImageFormat.Png);
                    ThreadPool.QueueUserWorkItem(delegate { Ocr(file); });
                }
            }
        }
        catch (Exception ex) { Note("Gagal", ex.Message, ""); }
        finally { ShowWindow(Handle, 4); }
    }

    void Ocr(string file)
    {
        try
        {
            var engine = OcrEngine.TryCreateFromUserProfileLanguages();
            if (engine == null) { Note("OCR", "Paket bahasa OCR belum ada", ""); return; }
            string text;
            var f = Wait(StorageFile.GetFileFromPathAsync(file));
            using (var st = Wait(f.OpenAsync(FileAccessMode.Read)))
            {
                var dec = Wait(BitmapDecoder.CreateAsync(st));
                using (var sb = Wait(dec.GetSoftwareBitmapAsync()))
                    text = Wait(engine.RecognizeAsync(sb)).Text;
            }
            File.Delete(file);
            if (text.Length == 0) { Note("OCR", "Tidak ada teks terbaca", ""); return; }
            BeginInvoke((MethodInvoker)delegate { Clipboard.SetText(text); });
            Note("OCR", "Teks disalin", text);
        }
        catch (Exception ex) { Note("OCR gagal", ex.Message, ""); }
    }

    int ShelfAt(float mx, float y)
    {
        if (!open || mode != 0 || Cur != 2) return -1;
        float x = mx - Pill().X;
        if (x < 14 || x > 268 || y < 36) return -1;
        int i = (int)((y - 36) / 32);
        return i < shelf.Count ? i : -1;
    }

    void Slider(Graphics g, string text, float v, float x, float y, float wd, Do d)
    {
        Label(g, text, 12, Color.White, x, y, wd, StringAlignment.Near);
        Fill(g, Tile, x, y + 22, wd, 8, 4);
        Fill(g, accent, x, y + 22, Math.Max(8, wd * v), 8, 4);
        hits.Add(new Hit { R = new RectangleF(x - 6, y + 14, wd + 12, 24), D = delegate(float mx) { d(Math.Max(0, Math.Min(1, (mx - x) / wd))); rev++; } });
    }

    void Media_(int c) { pressedAt = DateTime.Now; Interlocked.Exchange(ref cmd, c); wake.Set(); }

    void DrawPages(Graphics g, RectangleF r, Media m)
    {
        hits.Clear(); slots.Clear(); ahRect = RectangleF.Empty;
        float x = r.X, pw = PageWidth();
        float dy = 107 - order.Count * 6;
        for (int i = 0; i < order.Count; i++)
        {
            int n = i;
            float len = i == page ? 14 : 5;
            Fill(g, Color.FromArgb(i == page ? 230 : 70, 255, 255, 255), x + pw - 10, dy, 5, len, 2.5f);
            hits.Add(new Hit { R = new RectangleF(x + pw - 16, dy - 3, 16, len + 6), D = delegate { SetPage(n); } });
            Reg(g, "page", order[i].ToString(), new RectangleF(x + pw - 16, dy - 3, 16, len + 6));
            dy += len + 6;
        }
        slide *= 0.78f;
        g.TranslateTransform(0, slide * 60 + Math.Max(0, PageH - h) * 0.25f);
        int id = Cur;
        if (id == 0)
        {
            Color faint = Color.FromArgb(110, 255, 255, 255);
            if (m == null)
            {
                DrawClock(g, x + pw / 2, 50, 10, clockColor);
                Label(g, Greeting(), 13, Dim, x, 22, pw, StringAlignment.Center);
                Label(g, DateTime.Now.ToString("dddd, d MMMM"), 15, Dim, x, 138, pw, StringAlignment.Center);
                Label(g, Battery(), 11, faint, x, 172, pw, StringAlignment.Center);
                Mascot(g, x + 46, 178, 36);
            }
            else
            {
                Lyric l = Current();
                for (int k = 3; k >= 1; k--) Fill(g, Color.FromArgb(22, m.Accent), x + 28 - k * 3, 22 - k * 3, 88 + k * 6, 88 + k * 6, 22 + k * 3);
                Art(g, m, x + 28, 22, 88);
                bool split = l != null;
                float half = split ? pw / 2 : pw;       // ada lirik: kiri = pemutar, kanan = lirik penuh
                float tx = x + 134, tw = split ? half - 134 - 36 : pw - 210;
                Label(g, m.Title, 17, Color.White, tx, 30, tw, StringAlignment.Near);
                Label(g, m.Artist, 12, Dim, tx, 58, tw, StringAlignment.Near);
                Label(g, m.Playing ? "Diputar" : "Dijeda", 11, faint, tx, 80, 120, StringAlignment.Near);
                if (split) Bars(g, m, x + half - 46, 88); else Bars(g, m, x + pw - 60, 42);
                if (m.Len > 0)
                {
                    double pos = Math.Min(m.Len, m.Pos + (m.Playing ? (DateTime.Now - m.At).TotalSeconds : 0));
                    float bx = x + 76, bw = split ? half - 138 : pw - 160, at = bw * (float)Math.Max(0, Math.Min(1, pos / m.Len));
                    Label(g, Time(pos), 11, Dim, x + 24, 120, 46, StringAlignment.Far);
                    Label(g, "-" + Time(m.Len - pos), 11, Dim, bx + bw + 6, 120, 50, StringAlignment.Near);
                    Fill(g, Tile, bx, 127, bw, 4, 2);
                    Fill(g, m.Accent, bx, 127, Math.Max(4, at), 4, 2);
                    Fill(g, Color.White, bx + at - 5, 124, 10, 10, 5);
                    hits.Add(new Hit { R = new RectangleF(bx - 6, 119, bw + 12, 20), D = delegate(float mx) { seekTo = Math.Max(0, Math.Min(1, (mx - bx) / bw)) * m.Len; Media_(4); } });
                }
                float mid = x + half / 2;
                Button(g, "⏮", null, mid - 78, 147, 36, 36, delegate { Media_(1); });
                Button(g, m.Playing ? "⏸" : "▶", null, mid - 23, 142, 46, 46, delegate { Media_(2); });
                Button(g, "⏭", null, mid + 42, 147, 36, 36, delegate { Media_(3); });
                if (split)
                {
                    Fill(g, Color.FromArgb(30, 255, 255, 255), x + half, 26, 1.2f, 170, 0.6f);
                    DrawLyrics(g, l, m, x + half + 14, pw - half - 40, 14, 206);
                }
            }
        }
        else if (id == 1) DrawTools(g, x);
        else if (id == 2)
        {
            Pane(g, x + 14, 30, 254, 172, 14, dragOver ? 0.9f : 0.5f);
            if (shelf.Count == 0)
            {
                Icon_(g, "\uE898", 34, accent, x + 141, 92 + (float)Math.Sin(Environment.TickCount / 350.0) * 5);
                Label(g, "Taruh file di sini", 13, Dim, x + 14, 126, 254, StringAlignment.Center);
            }
            for (int i = 0; i < shelf.Count; i++)
            {
                float y = 36 + i * 32;
                Pane(g, x + 18, y + 1, 246, 29, 8, 0.9f);
                if (icons.ContainsKey(shelf[i])) g.DrawImage(icons[shelf[i]], x + 24, y + 4, 22, 22);
                Label(g, Path.GetFileName(shelf[i]), 11, Color.White, x + 52, y + 7, 186, StringAlignment.Near);
                Label(g, "×", 14, Dim, x + 242, y + 4, 18, StringAlignment.Center);
            }
            DrawProd(g, x);
        }
        else if (id == 3) DrawHistory(g, x);
        else
        {
            Pane(g, x + 14, 30, 160, 172, 14, 0.5f);
            Ring(g, "CPU", cpu, x + 55, 80, Color.FromArgb(90, 200, 250));
            Ring(g, "RAM", ram, x + 133, 80, Color.FromArgb(199, 146, 234));
            Button(g, "Bersihkan", null, x + 24, 152, 140, 38, delegate { CleanRam(); });
            Pane(g, x + 182, 30, 156, 172, 14, 0.5f);
            DrawCtl(g, x);
            DrawSys(g, x);
        }
        if (custOn)
        {
            Label(g, "Mode atur: geser item, ketuk kosong = selesai", 10, Color.FromArgb(150, 255, 255, 255), x + 24, 8, 300, StringAlignment.Near);
            DrawHeld(g);
        }
        AutoHideButton(g, x + pw);
        TapFlash(g);
    }

    void PageClick(float mx, float y)
    {
        foreach (Hit h2 in hits.ToArray())
            if (h2.R.Contains(mx, y)) { tapRect = h2.R.Height > 24 ? h2.R : RectangleF.Empty; tapAt = tapRect.IsEmpty ? DateTime.MinValue : DateTime.Now; h2.D(mx); rev++; timer.Interval = 15; return; }
    }
}
