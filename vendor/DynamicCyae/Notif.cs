using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Island
{
    class Past { public string App, Title, Body; public DateTime At; public uint Id; }
    List<Past> history = new List<Past>();
    volatile bool notifOk;
    int histAt;

    // Id yang sama = notifikasi yang sama diperbarui (chat baru masuk), bukan baris baru
    Past Remember(string app, string title, string body, DateTime at, uint id)
    {
        Past p = null;
        lock (history)
        {
            if (id != 0) foreach (Past h in history) if (h.Id == id) { p = h; break; }
            if (p == null) { p = new Past { Id = id }; history.Add(p); }
            p.App = app; p.Title = title; p.Body = body; p.At = at;
            history.Sort(delegate(Past a, Past b) { return b.At.CompareTo(a.At); });
            if (history.Count > 100) history.RemoveAt(100);
        }
        rev++;
        return p;
    }

    void DrawHistory(Graphics g, float x)
    {
        Past[] all;
        lock (history) all = history.ToArray();
        histAt = Math.Max(0, Math.Min(histAt, all.Length - 4));
        if (all.Length == 0)
        {
            Pane(g, x + 14, 30, 452, 172, 14, 0.5f);
            Icon_(g, "\uEA8F", 34, accent, x + 240, 80);
            Label(g, notifOk ? "Belum ada notifikasi" : "Akses notifikasi belum diizinkan", 13, Dim, x + 14, 112, 452, StringAlignment.Center);
            if (!notifOk) Button(g, "Buka izin", null, x + 170, 148, 140, 36, delegate { Open("ms-settings:privacy-notifications"); });
            return;
        }
        for (int i = histAt; i < all.Length && i < histAt + 4; i++)
        {
            Past n = all[i];
            float y = 30 + (i - histAt) * 35;
            bool ok = Copied(n);
            Pane(g, x + 14, y, 452, 32, 9, 0.9f);
            Fill(g, AppColor(n.App), x + 22, y + 6, 20, 20, 10);
            Label(g, Initial(n.App), 11, Color.White, x + 22, y + 10, 20, StringAlignment.Center);
            Label(g, n.Title, 12, Color.White, x + 50, y + 8, 120, StringAlignment.Near);
            Label(g, (n.Body ?? "").Replace("\r", " ").Replace("\n", " "), 11, Dim, x + 176, y + 9, 190, StringAlignment.Near);
            Label(g, n.At.ToString("HH:mm"), 10, Dim, x + 368, y + 9, 42, StringAlignment.Far);
            Icon_(g, ok ? "\uE73E" : "\uE8C8", 14, ok ? Color.FromArgb(80, 220, 120) : Dim, x + 440, y + 16);
            // ikon salin dulu (menang kalau tumpang tindih), sisanya buka isi chat
            hits.Add(new Hit { R = new RectangleF(x + 416, y, 50, 32), D = delegate { CopyText(n, BodyOf(n)); } });
            hits.Add(new Hit { R = new RectangleF(x + 14, y, 402, 32), D = delegate { OpenDetail(n); } });
        }
        // sisanya digulir pakai roda mouse / touchpad; ada garis kecil penanda posisi
        if (all.Length > 4)
        {
            float trackH = 137, th = Math.Max(14, trackH * 4 / all.Length);
            Fill(g, Color.FromArgb(70, 255, 255, 255), x + 459, 30 + (trackH - th) * histAt / (all.Length - 4), 3, th, 1.5f);
        }
        // satu tombol tong bulat di tengah: hapus semua riwayat
        float cx = x + 240, cy = 187;
        Point mp = PointToClient(System.Windows.Forms.Cursor.Position);
        bool over = new RectangleF(cx - 16, cy - 16, 32, 32).Contains(mp.X / scale, mp.Y / scale);
        Fill(g, Color.FromArgb(over ? 90 : 34, 255, 90, 90), cx - 16, cy - 16, 32, 32, 16);
        using (GraphicsPath ring = Round(cx - 16, cy - 16, 32, 32, 16))
        using (Pen pen = new Pen(Color.FromArgb(over ? 190 : 90, 255, 120, 120), 1.2f)) g.DrawPath(pen, ring);
        Icon_(g, "\uE74D", 16, Color.FromArgb(255, 120, 120), cx, cy);
        hits.Add(new Hit { R = new RectangleF(cx - 16, cy - 16, 32, 32), D = delegate { lock (history) history.Clear(); histAt = 0; } });
    }

    // roda mouse di halaman Riwayat: gulir daftar dulu, kalau sudah mentok baru pindah halaman
    bool HistoryScroll(int d)
    {
        if (mode != 0 || Cur != 3) return false;
        int n;
        lock (history) n = history.Count;
        int to = histAt + d;
        if (to < 0 || to > Math.Max(0, n - 4)) return false;
        histAt = to; rev++;
        return true;
    }

    // lirik dibungkus ke baris berikutnya, tidak pernah dipotong
    float PillPx() { return Math.Max(10, lyricSize - 4); }

    void Wrapped(Graphics g, string s, float px, Color c, RectangleF box)
    {
        using (Font f = new Font(lyricFont, px, FontStyle.Bold, GraphicsUnit.Pixel))
        using (SolidBrush b = new SolidBrush(c))
        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = sf.LineAlignment = StringAlignment.Center;
            g.DrawString(s ?? "", f, b, box, sf);
        }
    }

    float LyricPillHeight(Media m)
    {
        Lyric l = m == null ? null : Current();
        if (l == null) return 34;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
        using (Font f = new Font(lyricFont, PillPx(), FontStyle.Bold, GraphicsUnit.Pixel))
        {
            g.PageUnit = GraphicsUnit.Pixel;
            return Math.Max(34, g.MeasureString(Line(l, LineAt(l, m)), f, 205).Height + 16);
        }
    }
}
