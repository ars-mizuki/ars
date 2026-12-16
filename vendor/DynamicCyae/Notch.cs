using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// bentuk "notch": kalau nempel di tepi atas layar, island nyatu sama bezel
partial class Island
{
    bool docked;

    void CheckDock() { docked = Top <= Screen.FromPoint(new Point(Left + Width / 2, Top + 1)).Bounds.Top; }

    // dekat tepi atas = langsung ditempelin
    int SnapTop(int top, Rectangle b) { return top - b.Top <= (int)(20 * scale) ? b.Top : top; }

    // grow: melebar (buat bayangan), inset: mengecil (buat garis), close: false = tanpa garis atas
    GraphicsPath Shape(RectangleF r, float grow, float inset, bool close)
    {
        if (!docked)
            return Round(r.X - grow + inset, r.Y - grow + inset, r.Width + (grow - inset) * 2, r.Height + (grow - inset) * 2,
                Math.Min(40, r.Height / 2) + grow - inset);

        float e = Math.Max(1, Math.Min(12, r.Height / 2));                 // lengkung sambungan ke bezel
        float br = Math.Max(1, Math.Min(34, (r.Height - e * 0.5f) / 2));   // sudut bawah
        float x = r.X - grow + inset, right = r.Right + grow - inset, y = r.Y, bottom = r.Bottom + grow - inset;
        GraphicsPath p = new GraphicsPath();
        p.AddArc(x - 2 * e, y, 2 * e, 2 * e, 270, 90);
        p.AddArc(x, bottom - 2 * br, 2 * br, 2 * br, 180, -90);
        p.AddArc(right - 2 * br, bottom - 2 * br, 2 * br, 2 * br, 90, -90);
        p.AddArc(right, y, 2 * e, 2 * e, 180, 90);
        if (close) p.CloseFigure();
        return p;
    }

    // hitam pekat di atas biar warnanya sama dengan bezel, makin ke bawah makin transparan
    void Merge(Graphics g, GraphicsPath path, RectangleF r)
    {
        if (!docked) return;
        int low = (int)(255 - 180 * Clamp01((r.Height - 40) / 60f));
        RectangleF a = new RectangleF(r.X - 16, -1, r.Width + 32, r.Height + 2);
        using (LinearGradientBrush b = new LinearGradientBrush(a, Color.Black, Color.FromArgb(low, 0, 0, 0), 90f))
        {
            ColorBlend cb = new ColorBlend();
            cb.Positions = new float[] { 0, 0.2f, 1 };
            cb.Colors = new Color[] { Color.Black, Color.Black, Color.FromArgb(low, 0, 0, 0) };
            b.InterpolationColors = cb;
            g.FillPath(b, path);
        }
    }

    // tombol auto hide, selalu kelihatan di pojok kanan atas panel
    void AutoHideButton(Graphics g, float right)
    {
        ahRect = new RectangleF(right - 86, 6, 62, 17);
        Fill(g, autoHide ? Color.FromArgb(40, 140, 80) : Color.FromArgb(40, 255, 255, 255), ahRect.X, ahRect.Y, ahRect.Width, ahRect.Height, 8.5f);
        Label(g, "Auto hide", 10, autoHide ? Color.White : Dim, ahRect.X, ahRect.Y + 2, ahRect.Width, StringAlignment.Center);
        hits.Add(new Hit { R = ahRect, D = delegate { autoHide = !autoHide; activeAt = DateTime.Now; SaveCustom(); SetStyle("autohide", autoHide ? "1" : "0"); } });
    }
}
