using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// ARS Launcher: semua pengaturan island ada di sini (disimpan ke tampilan.txt, island membacanya langsung)
class ArsLauncher : Form
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    const string Pixel = "Pixel (bawaan)";
    static readonly Color Bg = Color.FromArgb(18, 19, 24), Box = Color.FromArgb(34, 36, 44), Dim = Color.FromArgb(150, 150, 160), Head = Color.FromArgb(110, 190, 255);
    static readonly string[] Digits = {
        "01110100011001110101110011000101110", "00100011000010000100001000010001110", "01110100010000100010001000100011111",
        "11110000010000101110000010000111110", "00010001100101010010111110001000010", "11111100001111000001000011000101110",
        "00110010001000011110100011000101110", "11111000010001000100010000100001000", "01110100011000101110100011000101110",
        "01110100011000101111000010001001100" };

    // setiap pengaturan: kunci di tampilan.txt, nilai bawaan, cara baca & tulis nilainya
    delegate string GetV();
    delegate void SetV(string v);
    class Opt { public string Key, Def; public GetV Get; public SetV Set; }
    class Holder { public Color C; }

    readonly string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DynamicCyae");
    readonly List<Opt> opts = new List<Opt>();
    static string[] fontNames;
    Panel body = new Panel(), preview = new Panel();
    Label status = new Label();
    int cy = 4;                      // posisi baris berikutnya di dalam panel
    string stamp = "0";

    Holder clock, lyricCol;
    ComboBox fontClock, fontIntro, fontMenu, fontLyric, lyricMode;
    TextBox hello, by, name;
    TrackBar lyricSize, colorPct;

    ArsLauncher()
    {
        Text = "ARS Launcher";
        ClientSize = new Size(380, 520);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Bg;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);
        AutoScaleMode = AutoScaleMode.None;

        Controls.Add(new Label { Text = "ARS Launcher", Font = new Font("Segoe UI Semibold", 15), AutoSize = true, Location = new Point(16, 8) });
        preview.SetBounds(20, 42, 340, 100);
        preview.BackColor = Color.Black;
        preview.Paint += Preview;
        Controls.Add(preview);

        body.SetBounds(12, 150, 356, 262);
        body.AutoScroll = true;
        body.BackColor = Bg;
        body.MouseEnter += delegate { body.Focus(); };
        Controls.Add(body);

        Section("Jam dan intro");
        clock = ColorRow("Warna jam", "warnajam", "#4BAAFF");
        fontClock = FontRow("Font jam", "fontjam", true, "");
        fontIntro = FontRow("Font intro", "fontintro", false, "Segoe Script");
        fontMenu = FontRow("Font menu", "fontmenu", false, "Segoe UI");
        hello = TextRow("Tulisan halo", "halo", "hello");
        by = TextRow("Tulisan atas", "atas", "created by");
        name = TextRow("Nama", "nama", "ARS");

        Section("Lirik");
        CheckRow("Tampilkan lirik", "lirik", true);
        fontLyric = FontRow("Font lirik", "fontlirik", false, "Segoe UI");
        lyricSize = SliderRow("Ukuran lirik", "ukuranlirik", 10, 26, 16, 1, " px");
        lyricMode = ChoiceRow("Warna lirik", "warnalirik", new string[] { "album", "putih", "sendiri" }, new string[] { "Ikut warna album", "Putih", "Pilih sendiri" }, 0);
        lyricCol = ColorRow("Warna lirik sendiri", "warnalirikhex", "#FFFFFF");

        Section("Warna dan kaca");
        colorPct = SliderRow("Warna ikut album", "kuatwarna", 0, 100, 80, 1, " %");
        CheckRow("Efek kaca blur", "kaca", true);
        SliderRow("Kekuatan kaca", "kuatkaca", 0, 100, 60, 1, " %");
        CheckRow("Garis biru di tepi", "garis", true);

        Section("Ukuran dan posisi");
        SliderRow("Ukuran island", "skala", 60, 160, 100, 1, " %");
        ChoiceRow("Posisi", "posisi", new string[] { "tengah", "kiri", "kanan" }, new string[] { "Tengah atas", "Kiri atas", "Kanan atas" }, 0);

        Section("Auto hide dan waktu");
        CheckRow("Auto hide (jadi garis)", "autohide", false);
        SliderRow("Jeda sebelum hide", "jedahide", 1, 60, 5, 1, " dtk");
        SliderRow("Lama notifikasi", "lamanotif", 2, 20, 5, 1, " dtk");
        SliderRow("Tahan buat mode atur", "tahan", 4, 30, 12, 10, " dtk");
        body.Controls.Add(new Label { Location = new Point(0, cy), Size = new Size(1, 10) });

        Button save = Btn("Simpan", 20, 420, 165);
        save.BackColor = Color.FromArgb(50, 110, 230);
        save.Click += delegate { Save(false); };
        Button play = Btn("Simpan + putar intro", 195, 420, 165);
        play.Click += delegate { Save(true); };
        Button reset = Btn("Balik ke bawaan", 20, 456, 165);
        reset.Click += delegate
        {
            foreach (Opt o in opts) o.Set(o.Def);
            Changed();
        };
        Button run = Btn("Jalankan island", 195, 456, 165);
        run.Click += delegate { StartIsland(); };
        status.SetBounds(20, 494, 340, 20);
        status.ForeColor = Dim;
        Controls.Add(status);

        Load_();
        AcceptButton = save;
    }

    // ---------------- pembangun baris ----------------
    Opt Add(string key, string def, GetV get, SetV set)
    {
        Opt o = new Opt { Key = key, Def = def, Get = get, Set = set };
        opts.Add(o);
        return o;
    }

    void Section(string text)
    {
        cy += 6;
        body.Controls.Add(new Label { Text = text.ToUpper(), AutoSize = true, ForeColor = Head, Font = new Font("Segoe UI Semibold", 8.5f), Location = new Point(0, cy) });
        cy += 24;
    }

    void RowLabel(string text) { body.Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(0, cy + 4) }); }

    Button Btn(string text, int x, int y, int w)
    {
        Button b = new Button { Text = text, FlatStyle = FlatStyle.Flat, BackColor = Box, ForeColor = Color.White };
        b.FlatAppearance.BorderSize = 0;
        b.SetBounds(x, y, w, 30);
        Controls.Add(b);
        return b;
    }

    static Color Contrast(Color c) { return c.GetBrightness() > 0.55f ? Color.Black : Color.White; }
    static string Hex(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }

    Holder ColorRow(string label, string key, string def)
    {
        RowLabel(label);
        Holder h = new Holder { C = ColorTranslator.FromHtml(def) };
        Button b = new Button { FlatStyle = FlatStyle.Flat };
        b.FlatAppearance.BorderSize = 0;
        b.SetBounds(130, cy, 190, 28);
        Action paint = delegate { b.BackColor = h.C; b.ForeColor = Contrast(h.C); b.Text = Hex(h.C); };
        paint();
        b.Click += delegate
        {
            using (ColorDialog d = new ColorDialog { Color = h.C, FullOpen = true })
                if (d.ShowDialog(this) == DialogResult.OK) { h.C = d.Color; paint(); Changed(); }
        };
        body.Controls.Add(b);
        Add(key, def, delegate { return Hex(h.C); }, delegate(string v) { try { h.C = ColorTranslator.FromHtml(v); } catch { } paint(); });
        cy += 34;
        return h;
    }

    static void Pick(ComboBox c, string value)
    {
        int i = c.Items.IndexOf(value);
        if (i >= 0) c.SelectedIndex = i;
        else if (c.SelectedIndex < 0 && c.Items.Count > 0) c.SelectedIndex = 0;
    }

    ComboBox FontRow(string label, string key, bool pixel, string def)
    {
        RowLabel(label);
        if (fontNames == null)
        {
            List<string> all = new List<string>();
            foreach (FontFamily f in FontFamily.Families)
                if (f.IsStyleAvailable(FontStyle.Regular)) all.Add(f.Name);
            fontNames = all.ToArray();
        }
        ComboBox c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Box, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        c.SetBounds(130, cy, 190, 28);
        if (pixel) c.Items.Add(Pixel);
        c.Items.AddRange(fontNames);
        Pick(c, pixel && def == "" ? Pixel : def);
        c.SelectedIndexChanged += delegate { Changed(); };
        body.Controls.Add(c);
        Add(key, def, delegate { return pixel && (string)c.SelectedItem == Pixel ? "" : (string)c.SelectedItem; },
            delegate(string v) { Pick(c, pixel && v == "" ? Pixel : v); });
        cy += 34;
        return c;
    }

    TextBox TextRow(string label, string key, string def)
    {
        RowLabel(label);
        TextBox t = new TextBox { Text = def, MaxLength = 18, BackColor = Box, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        t.SetBounds(130, cy, 190, 26);
        t.TextChanged += delegate { Changed(); };
        body.Controls.Add(t);
        Add(key, def, delegate { return t.Text.Trim(); }, delegate(string v) { t.Text = v; });
        cy += 34;
        return t;
    }

    void CheckRow(string label, string key, bool def)
    {
        CheckBox c = new CheckBox { Text = label, AutoSize = true, Checked = def, ForeColor = Color.White, Location = new Point(0, cy + 2) };
        c.CheckedChanged += delegate { Changed(); };
        body.Controls.Add(c);
        Add(key, def ? "1" : "0", delegate { return c.Checked ? "1" : "0"; }, delegate(string v) { c.Checked = v == "1"; });
        cy += 30;
    }

    ComboBox ChoiceRow(string label, string key, string[] values, string[] shown, int def)
    {
        RowLabel(label);
        ComboBox c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Box, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        c.SetBounds(130, cy, 190, 28);
        c.Items.AddRange(shown);
        c.SelectedIndex = def;
        c.SelectedIndexChanged += delegate { Changed(); };
        body.Controls.Add(c);
        Add(key, values[def], delegate { return values[Math.Max(0, c.SelectedIndex)]; },
            delegate(string v) { int i = Array.IndexOf(values, v); c.SelectedIndex = i >= 0 ? i : def; });
        cy += 34;
        return c;
    }

    // nilai disimpan bulat; div > 1 = ditampilkan dibagi (mis. 12 = 1,2 detik)
    TrackBar SliderRow(string label, string key, int min, int max, int def, int div, string unit)
    {
        RowLabel(label);
        TrackBar t = new TrackBar { Minimum = min, Maximum = max, Value = def, TickStyle = TickStyle.None, AutoSize = false, BackColor = Bg };
        t.SetBounds(126, cy, 144, 26);
        Label val = new Label { AutoSize = false, Size = new Size(56, 20), Location = new Point(272, cy + 4), ForeColor = Dim };
        Action show = delegate { val.Text = (div > 1 ? (t.Value / (float)div).ToString("0.0", CultureInfo.InvariantCulture) : t.Value.ToString()) + unit; };
        show();
        t.ValueChanged += delegate { show(); Changed(); };
        body.Controls.Add(t);
        body.Controls.Add(val);
        Add(key, def.ToString(), delegate { return t.Value.ToString(); },
            delegate(string v) { int n; if (int.TryParse(v, out n)) t.Value = Math.Max(min, Math.Min(max, n)); });
        cy += 34;
        return t;
    }

    void Changed() { preview.Invalidate(); status.Text = "Belum disimpan"; }

    // ---------------- pratinjau: kiri jam + intro, kanan contoh lirik ----------------
    void Preview(object sender, PaintEventArgs e)
    {
        if (fontLyric == null || colorPct == null) return;
        Graphics g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        float half = preview.Width / 2f, mid = half / 2;
        string font = fontClock.SelectedItem == null ? Pixel : (string)fontClock.SelectedItem;
        using (SolidBrush b = new SolidBrush(clock.C))
        using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            if (font == Pixel)
            {
                float px = 4.6f, x = mid - 12.5f * px, top = 16;
                foreach (char ch in DateTime.Now.ToString("HHmm").Insert(2, ":"))
                {
                    if (ch == ':') { g.FillRectangle(b, x, top + 2 * px, px - 1, px - 1); g.FillRectangle(b, x, top + 4 * px, px - 1, px - 1); x += 2 * px; continue; }
                    for (int i = 0; i < 35; i++)
                        if (Digits[ch - '0'][i] == '1') g.FillRectangle(b, x + i % 5 * px, top + i / 5 * px, px - 1, px - 1);
                    x += 6 * px;
                }
            }
            else
                using (Font f = new Font(font, 36, FontStyle.Regular, GraphicsUnit.Pixel))
                    g.DrawString(DateTime.Now.ToString("HH:mm"), f, b, mid, 32, sf);
            if (fontIntro.SelectedItem != null)
                using (Font f = new Font((string)fontIntro.SelectedItem, 12, FontStyle.Regular, GraphicsUnit.Pixel))
                    g.DrawString(hello.Text + " | " + by.Text + " " + name.Text, f, Brushes.White, mid, 78, sf);

            // separuh kanan: lirik (tanpa bubble)
            using (Pen line = new Pen(Color.FromArgb(40, 255, 255, 255))) g.DrawLine(line, half, 10, half, preview.Height - 10);
            Color album = Color.FromArgb(255, 150, 190), main = Color.White;
            string mode = lyricMode.SelectedIndex == 1 ? "putih" : lyricMode.SelectedIndex == 2 ? "sendiri" : "album";
            if (mode == "album") main = MixC(Color.White, album, Math.Max(0.4f, colorPct.Value / 100f));
            else if (mode == "sendiri") main = lyricCol.C;
            string face = fontLyric.SelectedItem == null ? "Segoe UI" : (string)fontLyric.SelectedItem;
            float big = Math.Min(20, lyricSize.Value * 0.85f), small = Math.Max(8, big * 0.78f);
            RectangleF col = new RectangleF(half + 8, 0, half - 16, preview.Height);
            using (Font fs = new Font(face, small, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font fb = new Font(face, big, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                using (SolidBrush d = new SolidBrush(Color.FromArgb(110, main))) g.DrawString("I know a place", fs, d, new RectangleF(col.X, 18, col.Width, 20), sf);
                using (SolidBrush m = new SolidBrush(main)) g.DrawString("Somewhere I go when", fb, m, new RectangleF(col.X, 44, col.Width, 24), sf);
                using (SolidBrush d = new SolidBrush(Color.FromArgb(110, main))) g.DrawString("We get married in our heads", fs, d, new RectangleF(col.X, 72, col.Width, 20), sf);
            }
        }
    }

    static Color MixC(Color a, Color b, float k)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));
    }

    // ---------------- simpan / baca ----------------
    void Load_()
    {
        try
        {
            string file = Path.Combine(dir, "tampilan.txt");
            if (!File.Exists(file)) { status.Text = ""; return; }
            Dictionary<string, string> kv = new Dictionary<string, string>();
            foreach (string line in File.ReadAllLines(file, System.Text.Encoding.UTF8))
            {
                int i = line.IndexOf('=');
                if (i > 0) kv[line.Substring(0, i)] = line.Substring(i + 1);
            }
            foreach (Opt o in opts) { string v; if (kv.TryGetValue(o.Key, out v)) o.Set(v); }
            if (kv.ContainsKey("putar")) stamp = kv["putar"];
            status.Text = "";
        }
        catch { status.Text = "Pengaturan lama gagal dibaca"; }
    }

    void Save(bool play)
    {
        try
        {
            if (play) stamp = DateTime.Now.Ticks.ToString();
            List<string> rows = new List<string>();
            foreach (Opt o in opts) rows.Add(o.Key + "=" + o.Get());
            rows.Add("putar=" + stamp);
            Directory.CreateDirectory(dir);
            File.WriteAllLines(Path.Combine(dir, "tampilan.txt"), rows.ToArray(), System.Text.Encoding.UTF8);
            status.Text = "Tersimpan, island langsung ikut berubah";
            if (Process.GetProcessesByName("DynamicCyae").Length == 0) StartIsland();
        }
        catch (Exception ex) { status.Text = "Gagal: " + ex.Message; }
    }

    void StartIsland()
    {
        try
        {
            if (Process.GetProcessesByName("DynamicCyae").Length > 0) { status.Text = "Island sudah jalan"; return; }
            Process.Start(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "DynamicCyae.exe"));
        }
        catch { status.Text = "DynamicCyae.exe tidak ketemu"; }
    }

    [STAThread]
    static void Main()
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        ArsLauncher f = new ArsLauncher();
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) f.Scale(new SizeF(g.DpiX / 96f, g.DpiX / 96f));
        Application.Run(f);
    }
}
