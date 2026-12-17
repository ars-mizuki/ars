using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

// animasi "hello" saat baru dibuka + polesan visual
partial class Island
{
    bool helloOn = false;
    DateTime helloAt = DateTime.MinValue, openAt = DateTime.MinValue, tapAt = DateTime.MinValue;
    bool wasOpen;
    RectangleF tapRect;

    const float HelloW = 340, HelloH = 132, HelloEnd = 9.2f;

    // satu goresan sambung: titik awal, lalu tiap 3 titik = 1 kurva bezier
    static readonly PointF[] HelloPts = MakePoints(new float[] {
        10,72,
        22,66, 48,30, 46,16,   44,4, 32,10, 30,30,     28,48, 27,64, 26,78,
        28,62, 38,44, 50,44,   62,44, 58,58, 56,66,    54,76, 60,80, 68,76,
        80,70, 96,60, 94,50,   92,40, 76,42, 74,58,    72,74, 84,82, 98,76,
        112,68, 136,32, 134,16,  132,4, 120,10, 117,32,  114,54, 110,80, 126,78,
        142,74, 166,32, 164,16,  162,4, 150,10, 147,32,  144,54, 140,80, 156,78,
        166,76, 170,46, 188,45,  204,44, 208,74, 190,78,  174,82, 168,52, 188,45,
        194,54, 206,56, 216,50 });

    static PointF[] MakePoints(float[] v)
    {
        PointF[] p = new PointF[v.Length / 2];
        for (int i = 0; i < p.Length; i++) p[i] = new PointF(v[i * 2], v[i * 2 + 1]);
        return p;
    }

    void StartHello() { helloOn = true; helloAt = DateTime.MinValue; rev++; timer.Interval = 15; }
    void SkipHello() { helloOn = false; rev++; }

    float HelloTime()
    {
        if (helloAt == DateTime.MinValue) helloAt = DateTime.Now;
        return (float)(DateTime.Now - helloAt).TotalSeconds;
    }

    // dipanggil dari Step(); true = lagi animasi, tampilan normal ditahan dulu
    bool HelloStep()
    {
        if (!helloOn) return false;
        if (HelloTime() > HelloEnd) { SkipHello(); return false; }
        open = false; activeAt = idleAt = DateTime.Now; hideLine = false;
        vw = (vw + (HelloW - w) * 0.16f) * 0.68f;
        vh = (vh + (HelloH - h) * 0.16f) * 0.68f;
        w += vw; h += vh;
        timer.Interval = 15;
        Render();
        return true;
    }

    static string Greeting()
    {
        int j = DateTime.Now.Hour;
        return j >= 4 && j < 11 ? "Selamat pagi" : j >= 11 && j < 15 ? "Selamat siang" : j >= 15 && j < 18 ? "Selamat sore" : "Selamat malam";
    }

    static Color HelloColor(float k)
    {
        Color a = Color.FromArgb(255, 110, 150), b = Color.FromArgb(180, 130, 255), c = Color.FromArgb(80, 200, 255);
        return k < 0.5f ? Mix(a, b, k * 2) : Mix(b, c, k * 2 - 1);
    }

    // ---------- "created by ..... A R S", gaya goresan yang sama ----------
    // huruf sambung: tiap huruf = kurva bezier, x dihitung dari ujung huruf sebelumnya
    static readonly float[] Lc = { 3,58, 18,42, 32,50,  28,43, 8,46, 8,64,  6,82, 28,84, 40,74 };
    static readonly float[] Lr = { 6,66, 10,52, 12,44,  16,52, 24,46, 30,48,  28,58, 22,76, 28,78,  32,80, 36,78, 38,74 };
    static readonly float[] Le = { 12,68, 28,60, 26,50,  24,40, 8,42, 6,58,  4,76, 22,84, 34,74 };
    static readonly float[] La = { 10,66, 24,50, 32,50,  24,40, 8,50, 8,66,  8,82, 26,84, 32,50,  30,64, 26,80, 36,78,  40,78, 42,76, 44,74 };
    static readonly float[] Lt = { 8,66, 20,40, 22,18,  20,40, 14,70, 20,78,  24,82, 30,78, 34,74 };
    static readonly float[] Ld = { 10,66, 24,50, 32,50,  24,40, 8,50, 8,66,  8,82, 26,84, 32,50,  36,36, 38,20, 38,10,  36,30, 26,78, 36,78,  40,78, 42,76, 44,74 };
    static readonly float[] Lb = { 10,66, 28,34, 28,16,  28,2, 14,6, 12,30,  10,50, 8,70, 10,78,  14,60, 20,46, 30,48,  40,50, 36,80, 20,79,  26,80, 34,66, 44,64 };
    static readonly float[] Ly = { 8,60, 10,48, 12,46,  14,58, 8,78, 18,78,  26,78, 32,60, 34,46,  32,70, 28,108, 14,106,  6,104, 10,88, 44,74 };

    static PointF[] Word(float x, params float[][] letters)
    {
        List<PointF> p = new List<PointF> { new PointF(x, 74) };
        foreach (float[] l in letters)
        {
            for (int i = 0; i < l.Length; i += 2) p.Add(new PointF(x + l[i], l[i + 1]));
            x += l[l.Length - 2];
        }
        return p.ToArray();
    }

    static readonly PointF[][] CreatedBy = {
        Word(0, Lc, Lr, Le, La, Lt, Le, Ld),
        MakePoints(new float[] { 164,42, 172,41, 180,40, 188,39 }),     // palang t
        Word(290, Lb, Ly) };

    static readonly PointF[][] Ars = {
        MakePoints(new float[] { 0,78, 10,66, 18,30, 24,10,  28,30, 34,60, 40,78 }),
        MakePoints(new float[] { 8,54, 18,52, 26,52, 36,52 }),
        MakePoints(new float[] { 66,10, 66,30, 66,55, 66,78 }),
        MakePoints(new float[] { 66,12, 90,2, 110,18, 96,34,  88,44, 76,44, 68,44,  82,46, 90,72, 106,78 }),
        MakePoints(new float[] { 168,18, 162,4, 136,8, 138,26,  140,44, 168,40, 168,60,  168,82, 140,84, 132,68 }) };

    // gambar goresan sebagian (progress 0..1) dengan warna gradasi
    static void Strokes(Graphics g, PointF[][] strokes, float progress, float x, float y, float zoom, float thick)
    {
        List<PointF[]> flat = new List<PointF[]>();
        float total = 0;
        foreach (PointF[] s in strokes)
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddBeziers(s);
                path.Flatten(new Matrix(), 0.1f);
                PointF[] p = path.PathPoints;
                for (int i = 1; i < p.Length; i++) total += Dist(p[i - 1], p[i]);
                flat.Add(p);
            }

        GraphicsState st = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(zoom, zoom);
        float done = 0, limit = total * progress;
        foreach (PointF[] p in flat)
            for (int i = 1; i < p.Length && done < limit; i++)
            {
                float len = Dist(p[i - 1], p[i]);
                if (len <= 0) continue;
                float k = Math.Min(1, (limit - done) / len);
                PointF end = new PointF(p[i - 1].X + (p[i].X - p[i - 1].X) * k, p[i - 1].Y + (p[i].Y - p[i - 1].Y) * k);
                using (Pen pen = new Pen(HelloColor(done / total), thick))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, p[i - 1], end);
                }
                done += len;
            }
        g.Restore(st);
    }

    void DrawHello(Graphics g, RectangleF r)
    {
        if (r.Width < 200 || r.Height < 80) return;
        float t = HelloTime(), mid = r.X + r.Width / 2;
        Color cover = docked ? Color.Black : Color.FromArgb(10, 11, 14);
        float outf;

        if (t < 3.8f)
        {
            // babak 1: hello
            if (helloText == "hello") Strokes(g, new PointF[][] { HelloPts }, Ease((t - 0.35f) / 2.2f), mid - 113 * 1.2f, 4, 1.2f, 5.5f);
            else WipeText(g, helloText, mid, 56, r.Width - 50, 76, Ease((t - 0.35f) / 2.2f));
            float sub = Clamp01((t - 2.4f) / 0.5f);
            if (sub > 0) Label(g, Greeting(), 13, Color.FromArgb((int)(220 * sub), 255, 255, 255), r.X, 105 + 5 * (1 - sub), r.Width, StringAlignment.Center);
            outf = Clamp01((t - 3.4f) / 0.4f);
        }
        else
        {
            // babak 2: created by ..... A R S
            float x = mid - 130;
            float dots = x + 216;
            if (byText == "created by") Strokes(g, CreatedBy, Ease((t - 3.9f) / 1.8f), x, 8, 0.55f, 5.5f);
            else dots = WipeText(g, byText, mid - 26, 36, r.Width - 110, 40, Ease((t - 3.9f) / 1.8f)) + 8;
            for (int i = 0; i < 5; i++)
                if (t > 5.75f + i * 0.13f) Fill(g, HelloColor(i / 4f), dots + i * 10, 49, 4, 4, 2);
            if (nameText == "ARS") Strokes(g, Ars, Clamp01((t - 6.5f) / 1.3f), mid - 84 * 0.68f, 66, 0.68f, 6.5f);
            else WipeText(g, nameText, mid, 92, r.Width - 60, 48, Clamp01((t - 6.5f) / 1.3f));
            outf = Clamp01((t - 8.7f) / 0.45f);
        }
        if (outf > 0) Fill(g, Color.FromArgb((int)(255 * outf), cover), r.X, r.Y, r.Width, r.Height, 0);
    }

    static float Dist(PointF a, PointF b)
    {
        float x = b.X - a.X, y = b.Y - a.Y;
        return (float)Math.Sqrt(x * x + y * y);
    }

    // bayangan lembut di bawah pil
    void Shadow(Graphics g, RectangleF r)
    {
        for (int i = 6; i >= 1; i--)
            using (GraphicsPath p = Shape(new RectangleF(r.X, docked ? r.Y : r.Y + 3, r.Width, r.Height), i, 0, true))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(10, 0, 0, 0))) g.FillPath(b, p);
    }

    // isi panel muncul pelan (fade in) waktu dibuka
    void Reveal(Graphics g, RectangleF r)
    {
        float k = Clamp01((float)(DateTime.Now - openAt).TotalSeconds / 0.3f);
        if (k < 1) Fill(g, Color.FromArgb((int)(230 * (1 - k)), 10, 11, 14), r.X, r.Y, r.Width, r.Height, 0);
    }

    // kilatan singkat di tombol yang baru diketuk
    void TapFlash(Graphics g)
    {
        float k = (float)(DateTime.Now - tapAt).TotalSeconds / 0.28f;
        if (k >= 1) return;
        float grow = 4 * Ease(k);
        Fill(g, Color.FromArgb((int)(70 * (1 - k)), 255, 255, 255), tapRect.X - grow, tapRect.Y - grow, tapRect.Width + grow * 2, tapRect.Height + grow * 2, 14);
    }
}
