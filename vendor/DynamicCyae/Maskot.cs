using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Island
{
    // ---------- notif koneksi ----------
    string evTitle, evSub, evGlyph, lastNet;
    Color evColor;
    DateTime evAt;
    bool lastBt, lastPlug, evReady;

    void Event(string title, string sub, string glyph, Color color)
    {
        evTitle = title; evSub = sub; evGlyph = glyph; evColor = color;
        evAt = DateTime.Now; notifyUntil = evAt.AddSeconds(3.2); rev++;
    }

    void WatchEvents()
    {
        bool plug = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Online;
        Color green = Color.FromArgb(80, 220, 120), blue = Color.FromArgb(90, 200, 250), grey = Color.FromArgb(150, 150, 158);
        if (evReady)
        {
            if (plug != lastPlug) Event(plug ? "Mengisi daya" : "Charger dicabut", "Baterai " + Battery(), "\uE945", plug ? green : grey);
            if (netName != lastNet)
            {
                if (netName == "Offline") Event("Terputus", "Internet offline", "\uE774", Color.FromArgb(255, 105, 97));
                else Event("Terhubung", "Internet lewat " + netName, netName == "Ethernet" ? "\uE839" : "\uE701", blue);
            }
            if (btOn != lastBt) Event(btOn ? "Aktif" : "Mati", "Bluetooth", "\uE702", btOn ? Color.FromArgb(108, 140, 255) : grey);
        }
        // pembacaan pertama cuma dicatat
        if (netAt != DateTime.MinValue) { evReady = true; lastPlug = plug; lastNet = netName; lastBt = btOn; }
    }

    void DrawEvent(Graphics g, RectangleF r)
    {
        float t = (float)(DateTime.Now - evAt).TotalSeconds;
        float cx = r.X + 30, cy = r.Height / 2;
        for (int i = 0; i < 2; i++)
        {
            float p = (t * 0.9f + i * 0.5f) % 1;
            float rad = 16 + p * 14;
            using (Pen ring = new Pen(Color.FromArgb((int)(110 * (1 - p)), evColor), 2)) g.DrawEllipse(ring, cx - rad, cy - rad, rad * 2, rad * 2);
        }
        // ikon muncul membal
        float pop = 1 - (float)(Math.Exp(-t * 9) * Math.Cos(t * 16));
        Fill(g, Color.FromArgb(55, evColor), cx - 16 * pop, cy - 16 * pop, 32 * pop, 32 * pop, 16 * pop);
        Icon_(g, evGlyph, Math.Max(1, 16 * pop), evColor, cx, cy);
        float slideIn = 14 * (float)Math.Exp(-t * 8);
        Label(g, evTitle, 11, evColor, r.X + 60 + slideIn, cy - 17, r.Width - 110, StringAlignment.Near);
        Label(g, evSub, 13, Color.White, r.X + 60 + slideIn, cy - 1, r.Width - 110, StringAlignment.Near);
        Mascot(g, r.Right - 30, cy + 2, 30);
    }

    // ---------- maskot "Cyae": tetes kecil bertunas ----------
    // arah pandang: ikut kursor kalau dekat, kalau jauh lirik-lirik sendiri
    Point Look()
    {
        Point c = Cursor.Position;
        int dx = c.X - (Left + Width / 2), dy = c.Y - Top;
        if (Math.Abs(dx) < 500 && dy < 350) return new Point(Math.Sign(dx) * Math.Min(3, Math.Abs(dx) / 40), Math.Min(2, dy / 80));
        int step = (Environment.TickCount / 2200) % 5;
        return new Point(step == 1 ? -3 : step == 3 ? 3 : 0, step == 4 ? 1 : 0);
    }

    static bool Blink() { return (Environment.TickCount & int.MaxValue) % 3700 < 170; }
    string Mood() { Point p = Look(); return p.X + "," + p.Y + Blink(); }

    void Mascot(Graphics g, float cx, float cy, float size, bool walking = false, bool eyes = true)
    {
        float s = size / 30f;
        GraphicsState st = g.Save();
        g.TranslateTransform(cx, cy);
        g.ScaleTransform(s, s);
        double beat = Environment.TickCount / 110.0;
        if (walking) g.RotateTransform((float)Math.Sin(beat) * 7);
        Color white = Color.FromArgb(238, 240, 252), cyan = Color.FromArgb(110, 235, 255);
        Fill(g, Color.FromArgb(165, 150, 255), -16, -4, 5, 10, 2.5f);
        Fill(g, Color.FromArgb(165, 150, 255), 11, -4, 5, 10, 2.5f);
        Fill(g, white, -13.5f, -11, 27, 22, 10);
        Fill(g, Color.FromArgb(22, 24, 40), -10.5f, -7, 21, 13, 6);
        if (walking)
        {
            float k = (float)Math.Sin(beat) * 2;
            Fill(g, white, -8, 10 + Math.Min(0, k), 6, 3, 1.5f);
            Fill(g, white, 2, 10 + Math.Min(0, -k), 6, 3, 1.5f);
        }
        Point look = Look();
        bool surprised = DateTime.Now < notifyUntil && (DateTime.Now - evAt).TotalSeconds < 1.2;
        bool happy = DateTime.Now < notifyUntil && !surprised;
        bool sleepy = DateTime.Now.Hour >= 23 || DateTime.Now.Hour < 5;
        for (int side = -1; side <= 1 && eyes; side += 2)
        {
            float ex = side * 4.5f + look.X * 0.6f, ey = -0.5f + look.Y * 0.5f;
            float ew = surprised ? 5 : 3.6f, eh = Blink() ? 1.2f : surprised ? 6.5f : sleepy ? 2 : 6;
            if (happy) using (Pen lid = new Pen(cyan, 1.8f)) g.DrawArc(lid, ex - 2.5f, ey - 1.5f, 5, 5, 200, 140);
            else Fill(g, cyan, ex - ew / 2, ey - eh / 2, ew, eh, ew / 2);
        }
        g.Restore(st);
    }
}
