using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Island
{
    bool rgb = true;
    DateTime idleAt = DateTime.Now;
    List<string> sys = new List<string> { "Internet", "Bluetooth", "Fokus" };
    List<string> ctl = new List<string> { "Volume", "Kecerahan", "Output" };
    static readonly string[] AllCtl = { "Volume", "Kecerahan", "Output" };
    // tambahan detik ARS ditahan di layar sebelum terbang jadi tetes air
    const float ArsHold = 4f;
    string badgeText="ARS", badgeFace="Segoe UI";
    float badgeSize=18, badgeCycle=34;
    bool badgeEnabled=true;
    Color badgeInk=Color.FromArgb(131,223,255);

    static readonly Color ClockBlue = Color.FromArgb(75, 170, 255);
    static readonly string[] Digits = {
        "01110100011001110101110011000101110", "00100011000010000100001000010001110", "01110100010000100010001000100011111",
        "11110000010000101110000010000111110", "00010001100101010010111110001000010", "11111100001111000001000011000101110",
        "00110010001000011110100011000101110", "11111000010001000100010000100001000", "01110100011000101110100011000101110",
        "01110100011000101111000010001001100" };

    // lebar total = 25 kotak
    static void PixelClock(Graphics g, float cx, float top, float px, Color c)
    {
        GraphicsState st = g.Save();
        g.SmoothingMode = SmoothingMode.None;
        float x = cx - 12.5f * px, dot = px > 4 ? px - 1 : px;
        using (SolidBrush b = new SolidBrush(c))
            foreach (char ch in DateTime.Now.ToString("HHmm").Insert(2, ":"))
            {
                if (ch == ':')
                {
                    g.FillRectangle(b, x, top + 2 * px, dot, dot);
                    g.FillRectangle(b, x, top + 4 * px, dot, dot);
                    x += 2 * px;
                    continue;
                }
                string bits = Digits[ch - '0'];
                for (int i = 0; i < 35; i++)
                    if (bits[i] == '1') g.FillRectangle(b, x + i % 5 * px, top + i / 5 * px, dot, dot);
                x += 6 * px;
            }
        g.Restore(st);
    }

    void DrawSys(Graphics g, float x)
    {
        float ht = sys.Count == 0 ? 0 : (172 - 5 * (sys.Count - 1)) / (float)sys.Count;
        for (int i = 0; i < sys.Count; i++)
        {
            string id = sys[i];
            string page_ = id == "Internet" ? "network-status" : id == "Bluetooth" ? "bluetooth" : "notifications";
            float by = 30 + i * (ht + 5), bh = Math.Min(ht, 60);
            Button(g, id, id == "Internet" ? netName : null, x + 346, by, 120, bh, delegate { Open("ms-settings:" + page_); });
            Reg(g, "sys", id, new RectangleF(x + 346, by, 120, bh));
        }
    }

    static float CtlH(string id) { return id == "Output" ? 38 : 32; }

    // kartu tengah halaman Sistem: urutan bisa digeser, sisa ruang dibagi rata
    // jadi urutan apa pun tetap muat dan rapi
    void DrawCtl(Graphics g, float x)
    {
        float total = 0;
        foreach (string id in ctl) total += CtlH(id);
        float gap = Math.Max(4, (160 - total) / (ctl.Count + 1)), y = 36 + gap;
        foreach (string id in ctl)
        {
            float ht = CtlH(id);
            if (id == "Volume")
                Slider(g, "Volume " + (int)Math.Round(vol * 100) + "%", vol, x + 194, y, 132,
                    delegate(float v) { try { Speaker().SetScalar(v, IntPtr.Zero); vol = v; } catch { } });
            else if (id == "Kecerahan")
            {
                int b = bright;
                if (b >= 0) Slider(g, (brightKind == 3 ? "Redupkan " : "Kecerahan ") + b + "%", b / 100f, x + 194, y, 132, delegate(float v) { SetBright((int)(v * 100)); });
                else Label(g, "Kecerahan: n/a", 11, Dim, x + 194, y + 8, 132, StringAlignment.Near);
            }
            else Button(g, "Pilih output", null, x + 194, y, 132, 38, delegate { Open("ms-settings:sound"); });
            Reg(g, "ctl", id, new RectangleF(x + 188, y - 4, 144, ht + 8));
            y += ht + gap;
        }
    }

    static Color Hsv(float h, float s, float v)
    {
        float c = v * s, hh = h / 60f, xx = c * (1 - Math.Abs(hh % 2 - 1)), m = v - c, r = 0, gg = 0, b = 0;
        if (hh < 1) { r = c; gg = xx; } else if (hh < 2) { r = xx; gg = c; } else if (hh < 3) { gg = c; b = xx; }
        else if (hh < 4) { gg = xx; b = c; } else if (hh < 5) { r = xx; b = c; } else { r = c; b = xx; }
        return Color.FromArgb((int)((r + m) * 255), (int)((gg + m) * 255), (int)((b + m) * 255));
    }

    static Color Mix(Color a, Color b, float k)
    {
        return Color.FromArgb((int)(a.A + (b.A - a.A) * k), (int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));
    }

    class IdleFx
    {
        public float C, Split, Look, EyeW = 1, EyeH = 1, Clock = 1, Gather;
    }

    static float Ease(float u) { u = Math.Max(0, Math.Min(1, u)); return u * u * (3 - 2 * u); }
    static float Clamp01(float u) { return Math.Max(0, Math.Min(1, u)); }
    static float Back(float u) { u = Clamp01(u) - 1; return 1 + 2.70158f * u * u * u + 1.70158f * u * u; }

    // tengok kanan-kiri pelan, tiap berhenti ada jeda panjang biar mata gak capek
    static readonly float[] LookT = { 0, 7.2f, 7.9f, 10f, 10.7f, 12.6f, 13.3f, 15.4f, 16f };
    static readonly float[] LookV = { 0, 0, -1, -1, 0, 0, 1, 1, 0 };

    static float LookAt(float c)
    {
        for (int i = 1; i < LookT.Length; i++)
            if (c < LookT[i]) return LookV[i - 1] + (LookV[i] - LookV[i - 1]) * Ease((c - LookT[i - 1]) / (LookT[i] - LookT[i - 1]));
        return 0;
    }

    // satu siklus 30 detik (mulai dari saat pil idle):
    //  0-4    badan Cyae di kiri, jam di tengah
    //  4-5.4  mata lepas dari badan, badan ilang, mata ke kiri & kanan
    //  6-16   mata tengok kanan-kiri (banyak jeda)
    //  16-19.5  mata jadi A . S, jam jadi R, ARS ditahan ArsHold detik lebih lama
    //  19.5-23  ARS terbang ke pojok atas -> jadi tetes air -> nyatu ke bezel
    //  23-26  mata muncul lagi, jam balik
    //  26-27.4 mata balik ke badan
    IdleFx Idle()
    {
        IdleFx f = new IdleFx();
        // waktu efektif: berhenti di 19.5 selama ArsHold, jadi ARS tampil lebih lama
        float raw = (float)((DateTime.Now - idleAt).TotalSeconds % badgeCycle) * (30+ArsHold)/badgeCycle;
        if(!badgeEnabled && raw>=16) raw=0;
        float c = raw < 19.5f ? raw : Math.Max(19.5f, raw - ArsHold);
        f.C = c;
        f.Split = c < 4 ? 0 : c < 5.4f ? Ease((c - 4) / 1.4f) : c < 26 ? 1 : c < 27.4f ? 1 - Ease((c - 26) / 1.4f) : 0;
        f.Look = LookAt(c);
        if (c >= 16 && c < 16.5f) { float m = Ease((c - 16) / 0.5f); f.EyeW = 1 + 0.5f * m; f.EyeH = 1 - 0.9f * m; }
        else if (c >= 16.5f && c < 23.7f) { f.EyeW = 0; f.EyeH = 0; }
        else if (c >= 23.7f && c < 24.8f) { float b = Back((c - 23.7f) / 1.1f); f.EyeW = b; f.EyeH = b; }
        f.Clock = c < 16.3f ? 1 : c < 17 ? 1 - Ease((c - 16.3f) / 0.7f) : c < 22.2f ? 0 : c < 23.2f ? Ease((c - 22.2f) / 1f) : 1;
        f.Gather = Clamp01((c - 19.5f) / 2.2f);
        return f;
    }

    // titik di bezel pojok kanan atas tempat tetes air nyatu
    PointF DropSpot(RectangleF r, out float ang)
    {
        if (docked)
        {
            float e = Math.Max(1, Math.Min(12, r.Height / 2));
            ang = (float)(-45 * Math.PI / 180);
            return new PointF(r.Right + e * 0.29f, r.Y + e * 0.29f);
        }
        float rad = Math.Min(40, (r.Height - 3) / 2);
        ang = (float)(-50 * Math.PI / 180);
        float cx = r.Right - 1.5f - rad, cy = r.Y + 1.5f + rad;
        return new PointF(cx + (float)Math.Cos(ang) * rad, cy + (float)Math.Sin(ang) * rad);
    }

    // Stable frames are keyed by the visible pose, not a continuously ticking clock.
    string IdlePose(){
        if(hideLine)return "hidden";
        IdleFx f=Idle();
        float c=f.C;
        if((c>=16.3f && c<17.3f) || (c>19.5f && c<24.8f))
            return "fx"+(int)(c*30);
        if(c>=17.3f && c<=19.5f)return "badge";
        return "eyes"+(int)(f.Split*100)+":"+ (int)(f.Look*100)+":"+ Mood();
    }

    void DrawIdle(Graphics g, RectangleF r)
    {
        IdleFx f = Idle();
        float cy = r.Height / 2 + 1, mid = r.X + r.Width / 2, lx = r.X + 24, rx = r.Right - 24;
        // jam selalu di tengah
        if (f.Clock > 0.01f) DrawClock(g, mid, 10, 2, Color.FromArgb((int)(255 * f.Clock), clockColor));
        // badan mengecil lalu ilang waktu mata lepas
        float shrink = 1 - Ease(f.Split / 0.6f);
        if (shrink > 0.08f) Mascot(g, lx, cy, 26 * shrink, false, f.Split <= 0);
        if (f.Split <= 0 || f.EyeW < 0.02f || f.EyeH < 0.02f) return;

        Point lk = Look();
        float s0 = 26f / 30f, e = Ease(f.Split);
        bool sleepy = DateTime.Now.Hour >= 23 || DateTime.Now.Hour < 5;
        float shut = Blink() ? 0.22f : sleepy ? 0.45f : 1f;
        Color cyan = Color.FromArgb(110, 235, 255);
        for (int side = -1; side <= 1; side += 2)
        {
            // mulai dari posisi mata di badan, berakhir di sisi kiri / kanan pil
            float sx = lx + (side * 4.5f + lk.X * 0.6f) * s0, sy = cy + (-0.5f + lk.Y * 0.5f) * s0;
            float x = sx + ((side < 0 ? lx : rx) - sx) * e, y = sy + (cy - sy) * e;
            if (side > 0) y -= (float)Math.Sin(Math.PI * e) * 7;
            x += f.Look * 6 * e;
            float far = side * f.Look < 0 ? 1 - 0.25f * Math.Abs(f.Look) : 1 + 0.08f * Math.Abs(f.Look);
            float w = (3.6f * s0 + (6f - 3.6f * s0) * e) * f.EyeW * far;
            float h = Math.Max(1.5f, (6f * s0 + (11f - 6f * s0) * e) * f.EyeH * shut);
            Fill(g, Color.FromArgb(38, cyan), x - w / 2 - 2, y - h / 2 - 2, w + 4, h + 4, (w + 4) / 2);
            Fill(g, cyan, x - w / 2, y - h / 2, w, h, w / 2);
        }
    }

    void Deco(Graphics g, RectangleF r)
    {
        g.ResetClip();
        if (hideLine) return;
        IdleFx fx = r.Height > 40 || view != null ? null : Idle();
        if ((rgb || custOn) && r.Width > 8 && r.Height > 8)
        {
            RectangleF box = new RectangleF(r.X + 1.5f, r.Y + 1.5f, r.Width - 3, r.Height - 3);
            Color core = Color.FromArgb(210, 60, 150, 255), halo = Color.FromArgb(40, 60, 150, 255);
            float lw = 1.6f, gw = 5;
            if (custOn)
            {
                // mode atur: biru berubah jadi RGB yang muter pelan, terangnya naik-turun halus
                int t = Environment.TickCount & int.MaxValue;
                float k = Clamp01((float)(DateTime.Now - custAt).TotalMilliseconds / 250f);
                Color hue = Hsv((t / 40) % 360, 0.75f, 1);
                int pulse = 215 + (int)(40 * Math.Sin(t % 3000 / 3000.0 * 2 * Math.PI));
                core = Mix(core, Color.FromArgb(pulse, hue), k);
                halo = Mix(halo, Color.FromArgb(pulse * 2 / 5, hue), k);
                lw = 1.6f + 0.8f * k; gw = 5 + 3 * k;
            }
            else if (pending && System.Windows.Forms.Control.MouseButtons == System.Windows.Forms.MouseButtons.Left)
            {
                // lagi ditahan: glow naik pelan sampai masuk mode atur
                float f = Clamp01((float)((DateTime.Now - downAt).TotalMilliseconds - 250) / (HoldMs - 250));
                halo = Color.FromArgb(40 + (int)(110 * f), 60, 150, 255);
                gw = 5 + 3 * f;
            }
            using (GraphicsPath path = Shape(r, 0, 1.2f, !docked))
            {
                using (Pen line = new Pen(core, lw)) g.DrawPath(line, path);
                using (Pen glow = new Pen(halo, gw)) g.DrawPath(glow, path);
                if (fx != null) Ripple(g, path, r, fx.C);
            }
        }
        if (fx != null) Letters(g, r, fx);
    }

    // tetes air masuk ke bezel: bezel menggembung sebentar, lalu riak menjalar ke dua arah
    void Ripple(Graphics g, GraphicsPath path, RectangleF r, float c)
    {
        if (c < 22.1f || c > 24.3f) return;
        float ang;
        PointF d = DropSpot(r, out ang);
        float mm = (c - 22.1f) / 2.1f;
        float bump = (float)Math.Sin(Math.PI * Clamp01((c - 22.1f) / 1.2f));
        float rb = 1.5f + 3.5f * bump;
        using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(230 * bump), 120, 200, 255)))
            g.FillEllipse(b, d.X - rb, d.Y - rb, rb * 2, rb * 2);
        using (GraphicsPath band = (GraphicsPath)path.Clone())
        using (Pen wide = new Pen(Color.Black, 10))
        {
            band.Widen(wide);
            GraphicsState st = g.Save();
            g.SetClip(band, CombineMode.Intersect);
            for (int k = 0; k < 3; k++)
            {
                float q = mm - k * 0.14f;
                if (q <= 0 || q >= 1) continue;
                float rad = 4 + q * 70;
                using (Pen ring = new Pen(Color.FromArgb((int)(200 * (1 - q)), 170, 225, 255), 4))
                    g.DrawEllipse(ring, d.X - rad, d.Y - rad, rad * 2, rad * 2);
            }
            g.Restore(st);
        }
    }

    // A (mata kiri), R (jam), S (mata kanan) muncul membal, lalu terbang jadi satu tetes air
    void Letters(Graphics g, RectangleF r, IdleFx f)
    {
        float c = f.C, cy = r.Height / 2 + 1, mid = r.X + r.Width / 2;
        float ang;
        PointF d = DropSpot(r, out ang);
        float ca = (float)Math.Cos(ang), sa = (float)Math.Sin(ang);
        PointF t = new PointF(d.X - ca * 7, d.Y - sa * 7);   // tetes terbentuk 7px di dalam bezel
        if (c >= 16.5f && c < 21.9f)
        {
            float pop=Back((c-16.5f)/0.7f), gather=Ease(f.Gather);
            if(pop>0.01f && gather<0.98f) {
                GraphicsState state=g.Save();
                try {
                    using(Font face=new Font(badgeFace,badgeSize,FontStyle.Regular,GraphicsUnit.Pixel))
                    using(SolidBrush brush=new SolidBrush(Color.FromArgb((int)(255*(1-gather)),badgeInk)))
                    using(StringFormat fmt=new StringFormat { Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap }) {
                        SizeF measure=g.MeasureString(badgeText,face);
                        float fit=Math.Min(1,Math.Min((r.Width-24)/Math.Max(1,measure.Width),(r.Height-3)/Math.Max(1,measure.Height)));
                        float factor=fit*pop*(1-.85f*gather);
                        g.TranslateTransform(mid+(t.X-mid)*gather,cy+(t.Y-cy)*gather-5*(float)Math.Sin(gather*Math.PI));
                        g.ScaleTransform(factor,factor);
                        g.DrawString(badgeText,face,brush,0,0,fmt);
                    }
                } catch(ArgumentException) { badgeFace="Segoe UI"; }
                finally { g.Restore(state); }
            }
        }
        if (c >= 20.6f && c < 23f)
        {
            float grow = Ease((c - 20.6f) / 0.9f);
            float mv = Ease((c - 21.5f) / 0.8f);
            float soak = Ease((c - 22.3f) / 0.7f);
            float rad = 4.4f * grow * (1 - soak);
            if (rad > 0.3f)
            {
                float off = 7 * (1 - mv);
                float stretch = 1 + 0.5f * (float)Math.Sin(Math.PI * Clamp01((c - 21.5f) / 0.8f));
                GraphicsState gs = g.Save();
                g.TranslateTransform(d.X - ca * off, d.Y - sa * off);
                g.RotateTransform((float)(ang * 180 / Math.PI));
                g.ScaleTransform(stretch, 1 / (float)Math.Sqrt(stretch));
                using (SolidBrush b = new SolidBrush(Color.FromArgb(235, 110, 195, 255))) g.FillEllipse(b, -rad, -rad, rad * 2, rad * 2);
                using (SolidBrush hl = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) g.FillEllipse(hl, -rad * 0.55f, -rad * 0.6f, rad * 0.5f, rad * 0.4f);
                g.Restore(gs);
            }
        }
    }
}
