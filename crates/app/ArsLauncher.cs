// ARS Studio edition, derived from the supplied DynamicCyae v6_0 launcher.
using System.Drawing.Drawing2D;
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
    static readonly Color Bg = Color.FromArgb(14, 19, 30), Box = Color.FromArgb(34, 44, 62), Dim = Color.FromArgb(168, 184, 207), Head = Color.FromArgb(114, 218, 236);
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

    Holder clock, lyricCol, badgeColor;
    TextBox badge;
    ComboBox badgeFace;
    TrackBar badgeSize;
    int currentPage;
    ComboBox fontClock, fontIntro, fontMenu, fontLyric, lyricMode;
    TextBox hello, by, name;
    TrackBar lyricSize, colorPct;

    readonly List<Panel> pages = new List<Panel>();
    readonly List<Button> tabs = new List<Button>();
    Label pageTitle = new Label();
    Panel rail = new Panel();
    static readonly Color Surface = Color.FromArgb(23, 31, 47);

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x8000 + 333 && pages.Count == 6)
        {
            if (m.WParam.ToInt64() == 1) ActivatePage(5);
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            return;
        }
        base.WndProc(ref m);
    }

    void ActivatePage(int index)
    {
        for (int i=0; i<pages.Count; i++)
        {
            bool current = i == index;
            pages[i].Visible = current;
            tabs[i].BackColor = current ? Color.FromArgb(32, 65, 87) : rail.BackColor;
            tabs[i].ForeColor = current ? Head : Color.FromArgb(205, 215, 233);
        }
        currentPage=index;
        pageTitle.Text = tabs[index].Text.Trim();
        preview.Invalidate();
    }
    void Round(Control c, int radius)
    {
        Action update = delegate {
            if (c.Height < 2 || c.Width < 2) return;
            int d = Math.Min(c.Height, Math.Max(2, (int)(radius * 2 * c.Height / 36f)));
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(0,0,d,d,180,90);
                path.AddArc(c.Width-d,0,d,d,270,90);
                path.AddArc(c.Width-d,c.Height-d,d,d,0,90);
                path.AddArc(0,c.Height-d,d,d,90,90);
                path.CloseFigure();
                Region old = c.Region;
                c.Region = new Region(path);
                if(old!=null) old.Dispose();
            }
        };
        c.Resize += delegate { update(); };
        update();
    }
    ArsLauncher()
    {
        Text = "ARS · Studio Island";
        ClientSize = new Size(766, 556);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Bg;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);
        AutoScaleMode = AutoScaleMode.None;
        rail.SetBounds(0,0,209,556);
        rail.BackColor = Color.FromArgb(18,25,39);
        Controls.Add(rail);
        rail.Controls.Add(new Label { Text = "ARS", Font = new Font("Segoe UI", 21,FontStyle.Bold), AutoSize = true, Location = new Point(18, 19) });
        rail.Controls.Add(new Label { Text="STUDIO", ForeColor=Head,Font=new Font("Segoe UI Semibold",9),AutoSize=true,Location=new Point(90,35)});
        rail.Controls.Add(new Label { Text="DYNAMIC ISLAND", ForeColor=Dim, Font=new Font("Segoe UI Semibold",8), AutoSize=true,Location=new Point(21,93)});
        pageTitle.SetBounds(232,18,500,39);
        pageTitle.Font=new Font("Segoe UI Semibold",17);
        Controls.Add(pageTitle);
        preview.SetBounds(235,69,504,105);
        preview.BackColor = Color.FromArgb(5,9,17);
        Round(preview,6);
        preview.Paint += Preview;
        Controls.Add(preview);

        Section("Jam dan sambutan");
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

        Section("Waktu dan visibilitas");
        CheckRow("Auto hide (jadi garis)", "autohide", false);
        SliderRow("Jeda sebelum hide", "jedahide", 1, 60, 5, 1, " dtk");
        SliderRow("Lama notifikasi", "lamanotif", 2, 20, 5, 1, " dtk");
        SliderRow("Tahan buat mode atur", "tahan", 4, 30, 12, 10, " dtk");
        body.Controls.Add(new Label { Location = new Point(0, cy), Size = new Size(1, 10) });

        Section("ARS Drop · Teks");
        badge=TextRow("Teks Island", "badgetext", "ARS");
        badgeFace=FontRow("Font", "badgeface", false, "Segoe UI");
        badgeSize=SliderRow("Ukuran teks", "badgesize", 10, 26, 18, 1, " px");
        badgeColor=ColorRow("Warna", "badgecolor", "#83DFFF");
        SliderRow("Siklus pergantian", "badgecycle", 12, 60, 34, 1, " dtk");
        CheckRow("Tampilkan teks", "badgevisible", true);
        Button save = Btn("Simpan", 604, 492, 135);
        save.BackColor = Color.FromArgb(94,211,235);
        save.ForeColor = Bg;
        save.Font = new Font("Segoe UI Semibold",10);
        save.Click += delegate { Save(false); };
        Button play = Btn("Simpan dan putar intro", 414, 492, 178);
        play.Click += delegate { Save(true); };
        Button reset = Btn("Pulihkan bawaan", 17, 433, 175);
        reset.Click += delegate
        {
            foreach (Opt o in opts) o.Set(o.Def);
            Changed();
        };
        Button run = Btn("Jalankan island", 17, 483, 175);
        rail.Controls.Add(reset); rail.Controls.Add(run);
        run.Click += delegate { StartIsland(); };
        status.SetBounds(234,488,174,48);
        status.TextAlign=ContentAlignment.MiddleLeft;
        status.ForeColor = Dim;
        Controls.Add(status);

        ActivatePage(0);
        Load_();
        Activated += delegate { SyncAutoHide(); };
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
        int index=pages.Count;
        body=new Panel {AutoScroll=true, BackColor=Surface};
        body.SetBounds(235,194,504,277);
        pages.Add(body);
        Controls.Add(body);
        Button tab=Btn(text,15,124+index*48,180);
        tab.Height=40;
        tab.TextAlign=ContentAlignment.MiddleLeft;
        tab.Padding=new Padding(12,0,0,0);
        tab.Click += delegate { ActivatePage(index); };
        tabs.Add(tab);
        rail.Controls.Add(tab);
        cy=16;
    }

    void RowLabel(string text) { body.Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(16, cy + 4) }); }

    Button Btn(string text, int x, int y, int w)
    {
        Button b = new Button { Text = text, FlatStyle = FlatStyle.Flat, BackColor = Box, ForeColor = Color.White };
        b.FlatAppearance.BorderSize = 0;
        b.SetBounds(x, y, w, 36);
        Round(b,9);
        b.Cursor = Cursors.Hand;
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
        b.SetBounds(202, cy, 278, 28);
        Action paint = delegate { b.BackColor = h.C; b.ForeColor = Contrast(h.C); b.Text = Hex(h.C); };
        paint();
        b.Click += delegate
        {
            using (ColorDialog d = new ColorDialog { Color = h.C, FullOpen = true })
                if (d.ShowDialog(this) == DialogResult.OK) { h.C = d.Color; paint(); Changed(); }
        };
        body.Controls.Add(b);
        Add(key, def, delegate { return Hex(h.C); }, delegate(string v) { try { h.C = ColorTranslator.FromHtml(v); } catch { } paint(); });
        cy += 36;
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
        c.SetBounds(202, cy, 278, 28);
        if (pixel) c.Items.Add(Pixel);
        c.Items.AddRange(fontNames);
        Pick(c, pixel && def == "" ? Pixel : def);
        c.SelectedIndexChanged += delegate { Changed(); };
        body.Controls.Add(c);
        Add(key, def, delegate { return pixel && (string)c.SelectedItem == Pixel ? "" : (string)c.SelectedItem; },
            delegate(string v) { Pick(c, pixel && v == "" ? Pixel : v); });
        cy += 36;
        return c;
    }

    TextBox TextRow(string label, string key, string def)
    {
        RowLabel(label);
        TextBox t = new TextBox { Text = def, MaxLength = 18, BackColor = Box, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        t.SetBounds(202, cy, 278, 26);
        t.TextChanged += delegate { Changed(); };
        body.Controls.Add(t);
        Add(key, def, delegate { return t.Text.Trim(); }, delegate(string v) { t.Text = v; });
        cy += 36;
        return t;
    }

    void CheckRow(string label, string key, bool def)
    {
        CheckBox c = new CheckBox { Text = label, AutoSize = true, Checked = def, ForeColor = Color.White, Location = new Point(16, cy + 2) };
        c.CheckedChanged += delegate { Changed(); };
        body.Controls.Add(c);
        Add(key, def ? "1" : "0", delegate { return c.Checked ? "1" : "0"; }, delegate(string v) { c.Checked = v == "1"; });
        cy += 30;
    }

    ComboBox ChoiceRow(string label, string key, string[] values, string[] shown, int def)
    {
        RowLabel(label);
        ComboBox c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Box, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        c.SetBounds(202, cy, 278, 28);
        c.Items.AddRange(shown);
        c.SelectedIndex = def;
        c.SelectedIndexChanged += delegate { Changed(); };
        body.Controls.Add(c);
        Add(key, values[def], delegate { return values[Math.Max(0, c.SelectedIndex)]; },
            delegate(string v) { int i = Array.IndexOf(values, v); c.SelectedIndex = i >= 0 ? i : def; });
        cy += 36;
        return c;
    }

    // nilai disimpan bulat; div > 1 = ditampilkan dibagi (mis. 12 = 1,2 detik)
    TrackBar SliderRow(string label, string key, int min, int max, int def, int div, string unit)
    {
        RowLabel(label);
        TrackBar t = new TrackBar { Minimum = min, Maximum = max, Value = def, TickStyle = TickStyle.None, AutoSize = false, BackColor = Surface };
        t.SetBounds(198, cy, 213, 26);
        Label val = new Label { AutoSize = false, Size = new Size(56, 20), Location = new Point(418, cy + 4), ForeColor = Dim };
        Action show = delegate { val.Text = (div > 1 ? (t.Value / (float)div).ToString("0.0", CultureInfo.InvariantCulture) : t.Value.ToString()) + unit; };
        show();
        t.ValueChanged += delegate { show(); Changed(); };
        body.Controls.Add(t);
        body.Controls.Add(val);
        Add(key, def.ToString(), delegate { return t.Value.ToString(); },
            delegate(string v) { int n; if (int.TryParse(v, out n)) t.Value = Math.Max(min, Math.Min(max, n)); });
        cy += 36;
        return t;
    }

    void Changed() { preview.Invalidate(); status.Text = "Belum disimpan"; }

    // ---------------- pratinjau: kiri jam + intro, kanan contoh lirik ----------------
    void Preview(object sender, PaintEventArgs e)
    {
        if (fontLyric == null || colorPct == null) return;
        Graphics g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(preview.Width/504f,preview.Height/105f);
        using(LinearGradientBrush backdrop=new LinearGradientBrush(new Rectangle(0,0,504,105),Color.FromArgb(12,39,63),Color.FromArgb(30,23,51),25f))
            g.FillRectangle(backdrop,0,0,504,105);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using(GraphicsPath pill=new GraphicsPath()){
            pill.AddArc(25,8,56,56,90,180); pill.AddArc(197,8,56,56,270,180); pill.CloseFigure();
            g.FillPath(Brushes.Black,pill);
        }
        if(currentPage==5 && badge!=null && badgeColor!=null) {
            using(Font f=new Font(badgeFace.SelectedItem as string ?? "Segoe UI",badgeSize.Value,FontStyle.Regular,GraphicsUnit.Pixel))
            using(SolidBrush brush=new SolidBrush(badgeColor.C))
            using(StringFormat fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}) {
                string text=badge.Text.Trim();
                if(text.Length==0)text="ARS";
                g.TranslateTransform(139,36);
                float fit=Math.Min(1,176f/Math.Max(1,g.MeasureString(text,f).Width));
                g.ScaleTransform(fit,fit);
                g.DrawString(text,f,brush,0,0,fmt);
                g.ResetTransform();
                g.ScaleTransform(preview.Width/504f,preview.Height/105f);
                g.DrawString("Pratinjau teks",Font,Brushes.White,383,37,fmt);
                g.DrawString("Saat Island idle",Font,Brushes.LightBlue,383,65,fmt);
            }
            return;
        }
        float half = 278f, mid = half / 2;
        string font = fontClock.SelectedItem == null ? Pixel : (string)fontClock.SelectedItem;
        using (SolidBrush b = new SolidBrush(clock.C))
        using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            if (font == Pixel)
            {
                float px = 4.6f, x = mid - 12.5f * px, top = 20;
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
                    g.DrawString(DateTime.Now.ToString("HH:mm"), f, b, mid, 36, sf);
            if (fontIntro.SelectedItem != null)
                using (Font f = new Font((string)fontIntro.SelectedItem, 12, FontStyle.Regular, GraphicsUnit.Pixel))
                    g.DrawString(hello.Text + " | " + by.Text + " " + name.Text, f, Brushes.White, mid, 82, sf);

            // separuh kanan: lirik (tanpa bubble)
            using (Pen line = new Pen(Color.FromArgb(40, 255, 255, 255))) g.DrawLine(line, half, 10, half, 95);
            Color album = Color.FromArgb(255, 150, 190), main = Color.White;
            string mode = lyricMode.SelectedIndex == 1 ? "putih" : lyricMode.SelectedIndex == 2 ? "sendiri" : "album";
            if (mode == "album") main = MixC(Color.White, album, Math.Max(0.4f, colorPct.Value / 100f));
            else if (mode == "sendiri") main = lyricCol.C;
            string face = fontLyric.SelectedItem == null ? "Segoe UI" : (string)fontLyric.SelectedItem;
            float big = Math.Min(20, lyricSize.Value * 0.85f), small = Math.Max(8, big * 0.78f);
            RectangleF col = new RectangleF(half + 8, 0, 504 - half - 16, 105);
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
            if (!kv.ContainsKey("badgetext") && kv.ContainsKey("nama")) badge.Text=kv["nama"];
            if (kv.ContainsKey("autohide")) savedHide = kv["autohide"];
            if (kv.ContainsKey("putar")) stamp = kv["putar"];
            status.Text = "";
        }
        catch { status.Text = "Pengaturan lama gagal dibaca"; }
    }

    // Reconcile the Island menu without resetting unsaved Studio controls.
    void SyncAutoHide()
    {
        try {
            string file = Path.Combine(dir, "tampilan.txt");
            if (!File.Exists(file)) return;
            Opt option = opts.Find(delegate(Opt o) { return o.Key == "autohide"; });
            if (option == null || option.Get() != savedHide) return;
            foreach (string line in File.ReadAllLines(file, System.Text.Encoding.UTF8))
                if (line == "autohide=1" || line == "autohide=0") {
                    savedHide = line.Substring(9);
                    option.Set(savedHide);
                }
        } catch (IOException) { }
          catch (UnauthorizedAccessException) { }
    }
    string savedHide = "0";

    void Save(bool play)
    {
        try
        {
            if (play) stamp = DateTime.Now.Ticks.ToString();
            List<string> rows = new List<string>();
            foreach (Opt o in opts) rows.Add(o.Key + "=" + o.Get());
            rows.Add("putar=" + stamp);
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "tampilan.txt");
            // Keep settings written by the Island's own context menu.
            if (File.Exists(file)) {
                foreach (string line in File.ReadAllLines(file, System.Text.Encoding.UTF8)) {
                    int i = line.IndexOf('=');
                    if (i < 1) continue;
                    string key = line.Substring(0, i);
                    if (key != "putar" && !opts.Exists(delegate(Opt o) { return o.Key == key; })) rows.Add(line);
                }
            }
            string temp = file + ".new";
            File.WriteAllLines(temp, rows.ToArray(), System.Text.Encoding.UTF8);
            if (File.Exists(file)) File.Replace(temp, file, null);
            else File.Move(temp,file);
            savedHide = opts.Find(delegate(Opt o) { return o.Key == "autohide"; }).Get();
            status.Text = "Perubahan tersimpan";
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
    static void Main(string[] args)
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        ArsLauncher f = new ArsLauncher();
        if(Array.IndexOf(args,"--island-text")>=0)f.ActivatePage(5);
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) {
            Rectangle area=Screen.PrimaryScreen.WorkingArea;
            float scale=Math.Min(g.DpiX/96f,Math.Min((area.Width-32)/766f,(area.Height-64)/556f));
            f.Scale(new SizeF(scale,scale));
            f.Font=new Font("Segoe UI",Math.Max(7f,9.5f*scale*96/g.DpiY));
        }
        Application.Run(f);
    }
}
