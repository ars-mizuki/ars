using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

partial class Island
{
    [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint mode);
    bool glass;
    Bitmap behind, artBlur, artOld, artSource;
    DateTime grabbed = DateTime.MinValue;
    float fade = 1, slide;
    static Color accent = Color.White;
    Dictionary<int, float> hover = new Dictionary<int, float>();

    // blur butuh jendela ini tidak ikut tertangkap (Windows 10 2004 ke atas)
    void SetGlass(bool on)
    {
        bool ok = SetWindowDisplayAffinity(Handle, on ? 0x11u : 0u);
        glass = on && ok;
    }

    static void Stretch(Graphics g, Image img, RectangleF to, float alpha)
    {
        using (ImageAttributes a = new ImageAttributes())
        {
            ColorMatrix cm = new ColorMatrix(); cm.Matrix33 = alpha;
            a.SetColorMatrix(cm);
            a.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(img, Rectangle.Round(to), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, a);
        }
    }

    static Bitmap Shrink(Image src, int wd, int ht)
    {
        Bitmap b = new Bitmap(wd, ht);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            Stretch(g, src, new RectangleF(0, 0, wd, ht), 1);
        }
        return b;
    }

    void Grab()
    {
        if (!glass || (DateTime.Now - grabbed).TotalMilliseconds < (open ? 180 : 3000)) return;
        grabbed = DateTime.Now;
        try
        {
            using (Bitmap shot = new Bitmap(Width, Height))
            {
                using (Graphics g = Graphics.FromImage(shot)) g.CopyFromScreen(Left, Top, 0, 0, shot.Size);
                using (Bitmap mid = Shrink(shot, Width / 6, Height / 6))
                {
                    if (behind != null) behind.Dispose();
                    behind = Shrink(mid, Width / 18, Height / 18);
                }
            }
        }
        catch { }
    }

    // Idle eye and label animation share the same glass until its source changes.
    TextureBrush idleGlass;
    RectangleF idleGlassBounds;
    DateTime idleGlassGrab;
    float idleGlassStrength;
    bool idleGlassEnabled;

    void ClearIdleGlass()
    {
        if (idleGlass != null) { idleGlass.Dispose(); idleGlass = null; }
    }

    void Backdrop(Graphics g, GraphicsPath path, RectangleF r, Media m)
    {
        Grab();
        Bitmap art = m == null ? null : m.Art;
        if (art != artSource)
        {
            artSource = art;
            if(artOld!=null)artOld.Dispose();
            artOld = artBlur;
            artBlur = art == null ? null : Shrink(art, 10, 10);
            fade = 0;
        }
        fade = Math.Min(1, fade + 0.08f);
        accent = art == null ? Color.FromArgb(120, 190, 255) : m.Accent;
        bool cache = !open && !helloOn && m == null && fade >= 1 && r.Height <= 56;
        if (cache && idleGlass != null && idleGlassBounds == r && idleGlassGrab == grabbed
            && idleGlassStrength == glassK && idleGlassEnabled == glass)
            g.FillPath(idleGlass, path);
        else {
            ClearIdleGlass();
            int bw = Math.Max(1, (int)r.Width), bh = Math.Max(1, (int)r.Height);
            using (Bitmap bg = new Bitmap(bw, bh, PixelFormat.Format32bppPArgb))
            {
                using (Graphics b = Graphics.FromImage(bg))
                {
                    b.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    if (glass && behind != null) Stretch(b, behind, new RectangleF(-r.X, -r.Y, W, H), 1);
                    double t = Environment.TickCount / 2400.0;
                    float side = bw * 1.3f;
                    RectangleF cover = new RectangleF((bw - side) / 2 + (float)Math.Sin(t) * 40, (bh - side) / 2 + (float)Math.Cos(t) * 40, side, side);
                    float artA = 0.30f + 0.65f * colorK;      // makin tinggi, warna album makin kelihatan
                    if (artOld != null && fade < 1) Stretch(b, artOld, cover, artA * (1 - fade));
                    if (artBlur != null) Stretch(b, artBlur, cover, artA * fade);
                    int baseTint = glass ? (int)(235 - 130 * glassK) : 242;     // makin kuat kaca, makin tembus
                    int tintA = art == null ? (glass ? Math.Min(250, baseTint + 38) : 242) : Math.Max(30, baseTint - (int)(85 * colorK));
                    using (var tint = new SolidBrush(Color.FromArgb(tintA, 10, 11, 14))) b.FillRectangle(tint, 0, 0, bw, bh);
                    if (art != null) using (var wash = new SolidBrush(Color.FromArgb((int)(46 * colorK), m.Accent))) b.FillRectangle(wash, 0, 0, bw, bh);
                    using (var shine = new LinearGradientBrush(new Rectangle(0, 0, bw, bh), Color.FromArgb((int)(12 + 34 * glassK), 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 75f)) b.FillRectangle(shine, 0, 0, bw, bh);
                }
                using (TextureBrush tb = new TextureBrush(bg, WrapMode.Clamp))
                {
                    tb.TranslateTransform(r.X, r.Y);
                    g.FillPath(tb, path);
                    if (cache) {
                        idleGlass = (TextureBrush)tb.Clone();
                        idleGlassBounds = r;
                        idleGlassGrab = grabbed;
                        idleGlassStrength = glassK;
                        idleGlassEnabled = glass;
                    }
                }
            }
        }
        using (Pen rim = new Pen(Color.FromArgb((int)(22 + 36 * glassK), 255, 255, 255), 1f)) g.DrawPath(rim, path);
    }

    // panel kaca: gradasi terang di atas, garis tepi tipis, kilau di sisi atas; warnanya ikut album
    // lvl: tebal tipisnya (0.5 kartu, 0.9 ubin, 1+ tombol disorot)
    void Pane(Graphics g, float x, float y, float wd, float ht, float rad, float lvl)
    {
        if (wd < 2 || ht < 2) return;
        float k = 0.55f + 0.9f * glassK;
        int top = Math.Min(110, (int)(30 * lvl * k)), bot = Math.Min(80, (int)(10 * lvl * k));
        Color tint = Mix(Color.White, accent, 0.5f * colorK);
        using (GraphicsPath p = Round(x, y, wd, ht, rad))
        {
            using (LinearGradientBrush br = new LinearGradientBrush(new RectangleF(x, y - 1, wd, ht + 2), Color.FromArgb(top, tint), Color.FromArgb(bot, tint), 90f)) g.FillPath(br, p);
            using (Pen rim = new Pen(Color.FromArgb((int)(18 + 40 * glassK), 255, 255, 255), 1f)) g.DrawPath(rim, p);
        }
        if (ht > 14 && wd > 24)
            using (Pen hi = new Pen(Color.FromArgb((int)(14 + 56 * glassK), 255, 255, 255), 1f)) g.DrawLine(hi, x + rad * 0.8f, y + 1, x + wd - rad * 0.8f, y + 1);
    }

    static void Icon_(Graphics g, string glyph, float size, Color c, float cx, float cy)
    {
        using (Font f = new Font("Segoe MDL2 Assets", size, GraphicsUnit.Pixel))
        using (SolidBrush b = new SolidBrush(c))
        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = sf.LineAlignment = StringAlignment.Center;
            g.DrawString(glyph, f, b, new PointF(cx, cy), sf);
        }
    }

    static readonly string[,] Glyphs = {
        { "Layar", "\uE722", "#5AC8FA" }, { "Area", "\uE7A8", "#64D2A6" }, { "Rekam", "\uE714", "#FF6B6B" },
        { "Teks", "\uE8D2", "#FFD166" }, { "Pilih warna", "\uE790", "#C792EA" }, { "Timer", "\uE916", "#FFA552" },
        { "Catatan", "\uE70B", "#FFD166" }, { "To-do", "\uE9D5", "#64D2A6" }, { "Riwayat", "\uE77F", "#5AC8FA" },
        { "Bersihkan", "\uEA99", "#64D2A6" }, { "Pilih output", "\uE7F5", "#C792EA" }, { "Wi-Fi", "\uE701", "#5AC8FA" },
        { "Bluetooth", "\uE702", "#6C8CFF" }, { "Fokus", "\uE708", "#C792EA" }, { "Lainnya", "\uE70D", "#FFFFFF" }, { "Hapus", "\uE74D", "#FF6B6B" }, { "Buka izin", "\uE713", "#5AC8FA" }, { "⏮", "\uE892", "#FFFFFF" },
        { "▶", "\uE768", "#FFFFFF" }, { "⏸", "\uE769", "#FFFFFF" }, { "⏭", "\uE893", "#FFFFFF" } };

    void Button(Graphics g, string text, string sub, float x, float y, float wd, float ht, Do d)
    {
        int key = page * 1000000 + (int)x * 1000 + (int)y;
        Point p = PointToClient(System.Windows.Forms.Cursor.Position);
        bool over = new RectangleF(x, y, wd, ht).Contains(p.X / scale, p.Y / scale);
        float a; hover.TryGetValue(key, out a);
        a += ((over ? 1 : 0) - a) * 0.25f; hover[key] = a;
        float grow = 1.8f * a;
        Pane(g, x - grow, y - grow, wd + grow * 2, ht + grow * 2, text.Length == 1 ? ht / 2 : 14, 0.55f + 0.9f * a);
        string glyph = "\uE8A5"; Color c = Color.White;
        for (int i = 0; i < Glyphs.GetLength(0); i++)
            if (text.StartsWith(Glyphs[i, 0])) { glyph = Glyphs[i, 1]; c = Glyphs[i, 0] == "Rekam" ? Color.FromArgb(255, 105, 97) : Color.FromArgb(230, 255, 255, 255); break; }
        if (text == "Internet")
        {
            glyph = netName == "Ethernet" ? "\uE839" : netName == "Wi-Fi" ? "\uE701" : "\uE774";
            c = netName == "Offline" ? Color.FromArgb(130, 130, 138) : Color.FromArgb(90, 200, 250);
        }
        if (text == "Bluetooth") c = btOn ? Color.FromArgb(108, 140, 255) : Color.FromArgb(130, 130, 138);
        if (text.Length == 1) Icon_(g, glyph, 15, c, x + wd / 2, y + ht / 2);
        else if (ht > 60)
        {
            Icon_(g, glyph, 24, c, x + wd / 2, y + ht / 2 - 11);
            Label(g, text, 11, Color.White, x + 2, y + ht - 27, wd - 4, StringAlignment.Center);
        }
        else
        {
            Icon_(g, glyph, 16, c, x + 21, y + ht / 2);
            float ty = sub == null ? y + ht / 2 - 9 : y + ht / 2 - 16;
            Label(g, text, 12, Color.White, x + 40, ty, wd - 44, StringAlignment.Near);
            if (sub != null) Label(g, sub, 10, Dim, x + 40, ty + 17, wd - 44, StringAlignment.Near);
        }
        hits.Add(new Hit { R = new RectangleF(x, y, wd, ht), D = d });
    }

    void Ring(Graphics g, string name, double pct, float cx, float cy, Color c)
    {
        using (Pen back = new Pen(Color.FromArgb(40, 255, 255, 255), 7))
        using (Pen front = new Pen(c, 7))
        {
            front.StartCap = front.EndCap = LineCap.Round;
            g.DrawArc(back, cx - 32, cy - 32, 64, 64, 0, 360);
            g.DrawArc(front, cx - 32, cy - 32, 64, 64, -90, Math.Max(1, (float)pct * 3.6f));
        }
        Label(g, (int)pct + "%", 13, Color.White, cx - 30, cy - 10, 60, StringAlignment.Center);
        Label(g, name, 11, Dim, cx - 30, cy + 40, 60, StringAlignment.Center);
    }
}
