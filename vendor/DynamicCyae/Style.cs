using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

// tampilan yang diatur lewat ARS Launcher (file tampilan.txt)
partial class Island
{
    static Color clockColor = Color.FromArgb(75, 170, 255);
    static string clockFont = "", menuFont = "Segoe UI";      // clockFont kosong = jam pixel
    string introFont = "Segoe Script", helloText = "hello", byText = "created by", nameText = "ARS";
    DateTime styleAt;
    Dictionary<string, string> sv = new Dictionary<string, string>();      // isi tampilan.txt
    string lyricFont = "Segoe UI", lyricMode = "album", posApplied = "";
    Color lyricColor = Color.White;
    float lyricSize = 16, colorK = 0.8f, glassK = 0.6f, userScale = 1f, dpiScale = 1f;
    int hideSecs = 5;
    double noteSecs = 5;
    string introStamp = "0";
    bool styleChecked;

    void LoadStyle()
    {
        try
        {
            bool first = !styleChecked;
            styleChecked = true;
            string file = Path.Combine(dataDir, "tampilan.txt");
            if (!File.Exists(file) || File.GetLastWriteTime(file) == styleAt) return;
            styleAt = File.GetLastWriteTime(file);
            string stamp = "";
            foreach (string line in File.ReadAllLines(file, System.Text.Encoding.UTF8))
            {
                int i = line.IndexOf('=');
                if (i < 0) continue;
                string k = line.Substring(0, i), v = line.Substring(i + 1);
                sv[k] = v;
                if (k == "warnajam") clockColor = ColorTranslator.FromHtml(v);
                else if (k == "fontjam") clockFont = v;
                else if (k == "fontmenu") menuFont = v;
                else if (k == "fontintro") introFont = v;
                else if (k == "halo") helloText = v;
                else if (k == "atas") byText = v;
                else if (k == "nama") nameText = v;
                else if (k == "putar") stamp = v;
            }
            // tombol "Putar intro" di launcher mengubah angka ini
            if (!first && stamp != introStamp) StartHello();
            introStamp = stamp;
            ApplyStyle();
            rev++;
        }
        catch { }
    }

    float Num(string key, float def, float lo, float hi)
    {
        string v; float f;
        if (!sv.TryGetValue(key, out v) || !float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) return def;
        return Math.Max(lo, Math.Min(hi, f));
    }

    // auto hide & garis tepi: nilai dari launcher menang atas atur.txt
    void StyleFlags()
    {
        string v;
        if (sv.TryGetValue("autohide", out v)) autoHide = v == "1";
        if (sv.TryGetValue("garis", out v)) rgb = v == "1";
    }

    // setelan yang diubah dari island (klik kanan / tombol Auto hide) ditulis balik biar launcher ikut
    void SetStyle(string key, string val)
    {
        sv[key] = val;
        try
        {
            string file = Path.Combine(dataDir, "tampilan.txt");
            List<string> rows = File.Exists(file) ? new List<string>(File.ReadAllLines(file, System.Text.Encoding.UTF8)) : new List<string>();
            bool done = false;
            for (int i = 0; i < rows.Count; i++)
                if (rows[i].StartsWith(key + "=")) { rows[i] = key + "=" + val; done = true; }
            if (!done) rows.Add(key + "=" + val);
            File.WriteAllLines(file, rows.ToArray(), System.Text.Encoding.UTF8);
            styleAt = File.GetLastWriteTime(file);
        }
        catch { }
    }

    void ApplyStyle()
    {
        string v;
        badgeText=sv.TryGetValue("badgetext",out v) && !String.IsNullOrWhiteSpace(v) ? v.Trim() : "ARS";
        if(!sv.ContainsKey("badgetext") && !String.IsNullOrWhiteSpace(nameText))badgeText=nameText;
        badgeFace=sv.TryGetValue("badgeface",out v) && !String.IsNullOrWhiteSpace(v) ? v : "Segoe UI";
        badgeSize=Num("badgesize",18,10,26);
        badgeCycle=Num("badgecycle",34,12,60);
        badgeEnabled=!sv.TryGetValue("badgevisible",out v) || v=="1";
        if(sv.TryGetValue("badgecolor",out v)){try{badgeInk=ColorTranslator.FromHtml(v);}catch{}}
        lyricSize = Num("ukuranlirik", 16, 10, 26);
        colorK = Num("kuatwarna", 80, 0, 100) / 100f;
        glassK = Num("kuatkaca", 60, 0, 100) / 100f;
        hideSecs = (int)Num("jedahide", 5, 1, 60);
        noteSecs = Num("lamanotif", 5, 2, 20);
        HoldMs = (int)Num("tahan", 12, 4, 30) * 100;
        if (sv.TryGetValue("fontlirik", out v) && v != "") lyricFont = v;
        if (sv.TryGetValue("warnalirik", out v)) lyricMode = v;
        if (sv.TryGetValue("warnalirikhex", out v)) { try { lyricColor = ColorTranslator.FromHtml(v); } catch { } }
        StyleFlags();
        if (sv.TryGetValue("lirik", out v) && (v == "1") != lyricsOn) { lyricsOn = v == "1"; lyric = null; lyricKey = ""; }
        if (sv.TryGetValue("kaca", out v)) SetGlass(v == "1");
        float us = Num("skala", 100, 60, 160) / 100f;
        if (Math.Abs(us - userScale) > 0.001f) ApplyScale(us);
        if (sv.TryGetValue("posisi", out v) && v != posApplied)
        {
            posApplied = v;
            Rectangle b = Screen.FromPoint(new Point(Left + Width / 2, Top + 1)).Bounds;
            int center = v == "kiri" ? b.Left + (int)(316 * scale) : v == "kanan" ? b.Right - (int)(316 * scale) : b.Left + b.Width / 2;
            Location = new Point(center - Width / 2, Top);
        }
    }

    // ukuran island dari launcher: ukuran jendela + semua gambar ikut berubah, titik tengahnya tetap
    void ApplyScale(float us)
    {
        userScale = us;
        int cx = Left + Width / 2, top = Top;
        scale = dpiScale * us;
        Size = new Size((int)(W * scale), (int)(H * scale));
        Location = new Point(cx - Width / 2, top);
        rev++; timer.Interval = 15;
    }

    // warna lirik: ikut warna album (makin kuat makin berwarna), putih, atau pilihan sendiri
    Color LyricColor(Media m)
    {
        if (lyricMode == "putih") return Color.White;
        if (lyricMode == "sendiri") return lyricColor;
        return Mix(Color.White, m == null ? Color.White : m.Accent, Math.Max(0.4f, colorK));
    }

    static void DrawClock(Graphics g, float cx, float top, float px, Color c)
    {
        if (clockFont == "") { PixelClock(g, cx, top, px, c); return; }
        using (Font f = new Font(clockFont, px * 8, FontStyle.Regular, GraphicsUnit.Pixel))
        using (SolidBrush b = new SolidBrush(c))
        using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
        {
            sf.Alignment = sf.LineAlignment = StringAlignment.Center;
            g.DrawString(DateTime.Now.ToString("HH:mm"), f, b, new PointF(cx, top + px * 3.5f), sf);
        }
    }

    // tulisan bebas: muncul dari kiri ke kanan seperti ditulis; hasil = tepi kanan tulisan
    float WipeText(Graphics g, string text, float cx, float cy, float maxW, float height, float progress)
    {
        if (string.IsNullOrEmpty(text)) return cx;
        using (GraphicsPath p = new GraphicsPath())
        using (Font f = new Font(introFont, 40, FontStyle.Regular, GraphicsUnit.Pixel))
        {
            p.AddString(text, f.FontFamily, (int)FontStyle.Regular, 40, PointF.Empty, StringFormat.GenericDefault);
            RectangleF b = p.GetBounds();
            if (b.Width < 1 || b.Height < 1) return cx;
            float k = Math.Min(maxW / b.Width, height / b.Height);
            using (Matrix m = new Matrix())
            {
                m.Translate(cx, cy);
                m.Scale(k, k);
                m.Translate(-(b.X + b.Width / 2), -(b.Y + b.Height / 2));
                p.Transform(m);
            }
            b = p.GetBounds();
            if (progress > 0)
                using (LinearGradientBrush br = new LinearGradientBrush(new RectangleF(b.X - 1, b.Y, b.Width + 2, b.Height), HelloColor(0), HelloColor(1), 0f))
                {
                    ColorBlend cb = new ColorBlend();
                    cb.Positions = new float[] { 0, 0.5f, 1 };
                    cb.Colors = new Color[] { HelloColor(0), HelloColor(0.5f), HelloColor(1) };
                    br.InterpolationColors = cb;
                    GraphicsState st = g.Save();
                    g.SetClip(new RectangleF(b.X - 2, b.Y - 2, (b.Width + 4) * Math.Min(1, progress), b.Height + 4), CombineMode.Intersect);
                    g.FillPath(br, p);
                    g.Restore(st);
                }
            return b.Right;
        }
    }
}
