using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// notifikasi yang bisa diketuk, isi chat satu kapsul, clipboard teks + gambar, lirik 3 panel
partial class Island
{
    class Clip { public string Text, Sig; public Bitmap Img, Thumb; public DateTime At = DateTime.Now; }

    volatile Past noteRef;       // notifikasi asli yang lagi muncul (null = pesan sistem biasa)
    bool noteDown, selAll;
    Past detail;
    Clip clipSel;
    float detailScroll;
    object copiedKey;
    DateTime copiedAt = DateTime.MinValue;
    List<Clip> clips = new List<Clip>();

    // ---------- salin (dengan retry + tanda "Tersalin" yang kelihatan) ----------
    bool Copied(object key) { return copiedKey != null && copiedKey.Equals(key) && (DateTime.Now - copiedAt).TotalMilliseconds < 1600; }

    void CopyText(object key, string text)
    {
        try
        {
            Clipboard.SetDataObject((text ?? "").Replace("\r", "").Replace("\n", "\r\n"), true, 10, 50);
            copiedKey = key; copiedAt = DateTime.Now;
        }
        catch { Note("Gagal menyalin", "Clipboard lagi dipakai aplikasi lain", "", 3); }
        rev++;
    }

    void CopyClip(Clip c)
    {
        if (c.Img == null) { CopyText(c, c.Text); return; }
        try
        {
            Clipboard.SetDataObject(new Bitmap(c.Img), true, 10, 50);
            copiedKey = c; copiedAt = DateTime.Now;
        }
        catch { Note("Gagal menyalin", "Clipboard lagi dipakai aplikasi lain", "", 3); }
        rev++;
    }

    // ---------- clipboard: teks dan gambar ----------
    static string ImageSig(Bitmap b)
    {
        int h = b.Width * 31 + b.Height;
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 8; j++)
                h = h * 31 + b.GetPixel((b.Width - 1) * i / 7, (b.Height - 1) * j / 7).ToArgb();
        return "i:" + b.Width + "x" + b.Height + ":" + h;
    }

    void FreeClip(Clip c)
    {
        if (clipSel == c) { clipSel = null; if (mode == 7) mode = 0; }
        if (c.Img != null) c.Img.Dispose();
        if (c.Thumb != null) c.Thumb.Dispose();
    }

    void CaptureClip()
    {
        try
        {
            Clip c = new Clip();
            if (Clipboard.ContainsText())
            {
                string t = Clipboard.GetText();
                if (string.IsNullOrWhiteSpace(t) || t.Length > 20000) return;
                c.Text = t; c.Sig = "t:" + t;
            }
            else if (Clipboard.ContainsImage())
            {
                using (Image src = Clipboard.GetImage())
                {
                    if (src == null) return;
                    float k = Math.Min(1f, 1280f / Math.Max(src.Width, src.Height));
                    c.Img = new Bitmap(src, Math.Max(1, (int)(src.Width * k)), Math.Max(1, (int)(src.Height * k)));
                }
                float tk = Math.Min(44f / c.Img.Width, 44f / c.Img.Height);
                c.Thumb = new Bitmap(c.Img, Math.Max(1, (int)(c.Img.Width * tk)), Math.Max(1, (int)(c.Img.Height * tk)));
                c.Sig = ImageSig(c.Img);
            }
            else return;
            // sama persis: cukup naikin ke atas, objek lama tetap dipakai
            foreach (Clip old in clips)
                if (old.Sig == c.Sig)
                {
                    clips.Remove(old); clips.Insert(0, old);
                    if (c.Img != null) { c.Img.Dispose(); c.Thumb.Dispose(); }
                    rev++;
                    return;
                }
            clips.Insert(0, c);
            while (clips.Count > 5) { Clip last = clips[clips.Count - 1]; clips.RemoveAt(clips.Count - 1); FreeClip(last); }
            rev++;
        }
        catch { }
    }

    // ---------- warna & inisial aplikasi ----------
    static Color AppColor(string app)
    {
        string a = (app ?? "").ToLower();
        if (a.Contains("whatsapp")) return Color.FromArgb(37, 211, 102);
        if (a.Contains("telegram")) return Color.FromArgb(42, 171, 238);
        if (a.Contains("instagram")) return Color.FromArgb(225, 48, 108);
        if (a.Contains("messenger") || a.Contains("facebook")) return Color.FromArgb(0, 132, 255);
        if (a.Contains("discord")) return Color.FromArgb(88, 101, 242);
        if (a.Contains("mail")) return Color.FromArgb(234, 67, 53);
        int h = 7;
        foreach (char ch in a) h = unchecked(h * 31 + ch);
        return Hsv((uint)h % 360, 0.55f, 0.95f);
    }

    static string Initial(string app) { return string.IsNullOrEmpty(app) ? "?" : app.Substring(0, 1).ToUpper(); }

    static void Lines(Graphics g, string s, float px, bool bold, Color c, RectangleF box, StringAlignment h, StringAlignment v)
    {
        using (Font f = new Font("Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        using (SolidBrush b = new SolidBrush(c))
        using (StringFormat sf = new StringFormat(StringFormatFlags.LineLimit))
        {
            sf.Alignment = h; sf.LineAlignment = v;
            sf.Trimming = StringTrimming.EllipsisWord;
            g.DrawString(s ?? "", f, b, box, sf);
        }
    }

    // ---------- popup notifikasi ----------
    bool NoteLive() { return mode == 0 && noteRef != null && DateTime.Now < noteUntil; }
    float NoteH() { Past p = noteRef; return p == null ? 68 : string.IsNullOrEmpty(p.Body) ? 60 : 88; }

    void DrawNotif(Graphics g, RectangleF r)
    {
        Past p = noteRef;
        if (p == null) return;
        float x = r.X, rw = r.Width;
        Color ac = AppColor(p.App), grey = Color.FromArgb(150, 150, 158);
        Fill(g, ac, x + 18, 14, 34, 34, 17);
        Label(g, Initial(p.App), 16, Color.White, x + 18, 21, 34, StringAlignment.Center);
        Label(g, p.App, 11, ac, x + 62, 10, rw - 200, StringAlignment.Near);
        Label(g, "ketuk buat buka", 10, Dim, x + rw - 150, 11, 110, StringAlignment.Far);
        Label(g, "×", 16, grey, x + rw - 34, 7, 20, StringAlignment.Center);
        Label(g, p.Title, 13, Color.White, x + 62, 26, rw - 100, StringAlignment.Near);
        if (!string.IsNullOrEmpty(p.Body))
            Lines(g, p.Body, 12, false, Dim, new RectangleF(x + 62, 46, rw - 90, 34), StringAlignment.Near, StringAlignment.Near);
    }

    void NoteClick(float mx)
    {
        Past p = noteRef;
        if (mx > Pill().Right - 40) { noteUntil = DateTime.MinValue; rev++; return; }
        if (p == null || DateTime.Now >= noteUntil) return;
        noteUntil = DateTime.MinValue;
        OpenDetail(p);
    }

    // ---------- kapsul isi chat / isi salinan ----------
    void OpenDetail(Past p)
    {
        EndEdit();
        detail = p; mode = 6; detailScroll = float.MaxValue;   // langsung ke pesan terbaru
        rev++; timer.Interval = 15;
    }

    void OpenClip(Clip c)
    {
        EndEdit();
        clipSel = c; mode = 7; detailScroll = 0;
        rev++; timer.Interval = 15;
    }

    // semua pesan dari pengirim / grup yang sama, lama ke baru
    List<Past> ThreadOf(Past d)
    {
        List<Past> th = new List<Past>();
        lock (history) foreach (Past p in history) if (p.App == d.App && p.Title == d.Title) th.Add(p);
        if (th.Count == 0) th.Add(d);
        th.Sort(delegate(Past a, Past b) { return a.At.CompareTo(b.At); });
        if (th.Count > 15) th.RemoveRange(0, th.Count - 15);
        return th;
    }

    static string BodyOf(Past p) { return string.IsNullOrEmpty(p.Body) ? p.Title : p.Body; }

    string ThreadText(Past d)
    {
        List<string> rows = new List<string>();
        foreach (Past p in ThreadOf(d)) rows.Add(BodyOf(p));
        return string.Join("\n", rows.ToArray());
    }

    RectangleF DBtn(int i)
    {
        RectangleF p = Pill();
        return i == 0 ? new RectangleF(p.X + 24, 190, 150, 30) : new RectangleF(p.Right - 24 - 110, 190, 110, 30);
    }

    void DrawDBtns(Graphics g, object key)
    {
        bool ok = Copied(key);
        for (int i = 0; i < 2; i++)
        {
            RectangleF b = DBtn(i);
            Fill(g, i == 0 ? (ok ? Color.FromArgb(40, 140, 80) : Color.FromArgb(235, 255, 255, 255)) : Color.FromArgb(38, 38, 42), b.X, b.Y, b.Width, b.Height, 15);
            Label(g, i == 0 ? (ok ? "Tersalin ✓" : "Salin") : "Tutup", 12, i == 0 && !ok ? Color.Black : Color.White, b.X, b.Y + 7, b.Width, StringAlignment.Center);
        }
    }

    void DetailClick(float mx, float y)
    {
        for (int i = 0; i < 2; i++)
        {
            if (!DBtn(i).Contains(mx, y)) continue;
            if (i == 1) { mode = 0; rev++; return; }
            if (mode == 6 && detail != null) CopyText(detail, ThreadText(detail));
            else if (mode == 7 && clipSel != null) CopyClip(clipSel);
            return;
        }
    }

    // teks panjang yang bisa digulir (roda mouse / touchpad)
    void DrawScroll(Graphics g, RectangleF box, List<string> heads, List<string> bodies)
    {
        Fill(g, Color.FromArgb(28, 28, 32), box.X, box.Y, box.Width, box.Height, 12);
        float tw = box.Width - 28, total = 0, view = box.Height - 12;
        float[] hh = new float[bodies.Count];
        using (Font fb = new Font("Segoe UI", 13, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Font ft = new Font("Segoe UI", 10, FontStyle.Regular, GraphicsUnit.Pixel))
        using (SolidBrush wb = new SolidBrush(Color.White))
        using (SolidBrush gb = new SolidBrush(Color.FromArgb(150, 150, 158)))
        {
            for (int i = 0; i < bodies.Count; i++)
            {
                hh[i] = g.MeasureString(bodies[i], fb, (int)tw).Height;
                total += (heads[i].Length > 0 ? 15 : 0) + hh[i] + 8;
            }
            float max = Math.Max(0, total - view);
            detailScroll = Math.Max(0, Math.Min(max, detailScroll));
            GraphicsState st = g.Save();
            g.SetClip(new RectangleF(box.X + 4, box.Y + 6, box.Width - 8, view), CombineMode.Intersect);
            float y = box.Y + 8 - detailScroll;
            for (int i = 0; i < bodies.Count; i++)
            {
                if (heads[i].Length > 0) { g.DrawString(heads[i], ft, gb, box.X + 14, y); y += 15; }
                g.DrawString(bodies[i], fb, wb, new RectangleF(box.X + 14, y, tw, hh[i] + 4));
                y += hh[i] + 8;
            }
            g.Restore(st);
            if (max > 0)
            {
                float th = Math.Max(16, view * view / total);
                Fill(g, Color.FromArgb(90, 255, 255, 255), box.Right - 8, box.Y + 6 + (view - th) * detailScroll / max, 3, th, 1.5f);
            }
        }
    }

    void DrawThread(Graphics g, RectangleF r, Color grey)
    {
        Past d = detail;
        float x = r.X, rw = r.Width;
        Fill(g, AppColor(d.App), x + 24, 10, 32, 32, 16);
        Label(g, Initial(d.App), 16, Color.White, x + 24, 17, 32, StringAlignment.Center);
        Label(g, d.Title, 14, Color.White, x + 66, 10, rw - 100, StringAlignment.Near);
        Label(g, d.App, 11, grey, x + 66, 30, rw - 100, StringAlignment.Near);
        List<string> heads = new List<string>(), bodies = new List<string>();
        foreach (Past p in ThreadOf(d)) { heads.Add(p.At.ToString("HH:mm")); bodies.Add(BodyOf(p)); }
        DrawScroll(g, new RectangleF(x + 20, 50, rw - 40, 132), heads, bodies);
        DrawDBtns(g, d);
    }

    void DrawClipView(Graphics g, RectangleF r, Color grey)
    {
        Clip c = clipSel;
        float x = r.X, rw = r.Width;
        Label(g, "Clipboard", 12, grey, x + 24, 16, 100, StringAlignment.Near);
        Label(g, c.Img != null ? "Gambar  " + c.Img.Width + "×" + c.Img.Height : c.Text.Length + " huruf", 11, grey, x + rw - 224, 17, 200, StringAlignment.Far);
        RectangleF box = new RectangleF(x + 20, 40, rw - 40, 142);
        if (c.Img != null)
        {
            Fill(g, Color.FromArgb(28, 28, 32), box.X, box.Y, box.Width, box.Height, 12);
            float k = Math.Min(1f, Math.Min((box.Width - 16) / c.Img.Width, (box.Height - 16) / c.Img.Height));
            float iw = c.Img.Width * k, ih = c.Img.Height * k;
            g.DrawImage(c.Img, box.X + (box.Width - iw) / 2, box.Y + (box.Height - ih) / 2, iw, ih);
        }
        else DrawScroll(g, box, new List<string> { "" }, new List<string> { c.Text });
        DrawDBtns(g, c);
    }

    // ---------- lirik: separuh kanan panel, tanpa kotak/bubble ----------
    // baris sekarang di tengah (tebal, berwarna), dua baris sebelum & sesudahnya makin pudar; pindah baris menggeser halus
    int lyLast = -2;
    DateTime lyAt = DateTime.MinValue;
    float lyOff;

    void DrawLyrics(Graphics g, Lyric l, Media m, float x, float wd, float y0, float y1)
    {
        int i = LineAt(l, m);
        if (i != lyLast) { lyOff = i == lyLast + 1 ? 26 : 0; lyLast = i; lyAt = DateTime.Now; }
        float t = Clamp01((float)(DateTime.Now - lyAt).TotalMilliseconds / 380f), e = 1 - (1 - t) * (1 - t) * (1 - t);
        float shift = lyOff * (1 - e), mid = (y0 + y1) / 2;
        Color main = LyricColor(m);
        using (Font fb = new Font(lyricFont, lyricSize, FontStyle.Bold, GraphicsUnit.Pixel))
        using (Font fs = new Font(lyricFont, Math.Max(9, lyricSize * 0.78f), FontStyle.Regular, GraphicsUnit.Pixel))
        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Near;
            GraphicsState st = g.Save();
            g.SetClip(new RectangleF(x - 4, y0, wd + 8, y1 - y0), CombineMode.Intersect);
            string cur = Line(l, i);
            float hc = cur.Length == 0 ? 0 : g.MeasureString(cur, fb, (int)wd, sf).Height;
            float top = mid - hc / 2 + shift;
            if (hc > 0)
            {
                Color cc = Mix(Color.FromArgb(150, main), main, e);
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.DrawString(cur, fb, sh, new RectangleF(x, top + 1, wd, hc + 4), sf);
                using (SolidBrush br = new SolidBrush(cc)) g.DrawString(cur, fb, br, new RectangleF(x, top, wd, hc + 4), sf);
            }
            float yy = top;
            for (int k = 1; k <= 2; k++)
            {
                int idx = i - k;
                if (idx < 0) break;
                string s = l.L[idx];
                if (s.Length == 0) continue;
                float h = g.MeasureString(s, fs, (int)wd, sf).Height;
                yy -= h + 8;
                using (SolidBrush br = new SolidBrush(Color.FromArgb(k == 1 ? 150 : 70, main))) g.DrawString(s, fs, br, new RectangleF(x, yy, wd, h + 4), sf);
            }
            yy = top + hc + 8;
            for (int k = 1; k <= 2; k++)
            {
                string s = Line(l, i + k);
                if (s.Length == 0) continue;
                float h = g.MeasureString(s, fs, (int)wd, sf).Height;
                using (SolidBrush br = new SolidBrush(Color.FromArgb(k == 1 ? 150 : 70, main))) g.DrawString(s, fs, br, new RectangleF(x, yy, wd, h + 4), sf);
                yy += h + 8;
            }
            g.Restore(st);
        }
    }

    // halaman Home yang ada liriknya dilebarkan biar lirik muat di kanan judul
    float PageWidth()
    {
        return mode == 0 && Cur == 0 && view != null && Current() != null ? 600 : PageW;
    }
}
