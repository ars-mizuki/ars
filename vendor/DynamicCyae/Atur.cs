using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Island
{
    // ---------- status internet & bluetooth (dicek tiap 2 detik) ----------
    DateTime netAt;
    string netName = "Offline";
    bool btOn;
    [DllImport("bthprops.cpl")] static extern IntPtr BluetoothFindFirstRadio(ref int size, out IntPtr radio);
    [DllImport("bthprops.cpl")] static extern bool BluetoothFindRadioClose(IntPtr find);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

    void CheckLinks()
    {
        if ((DateTime.Now - netAt).TotalSeconds < 2) return;
        netAt = DateTime.Now;
        string found = "Offline";
        try
        {
            foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.GetIPProperties().GatewayAddresses.Count == 0) continue;
                // kabel didahulukan dari Wi-Fi
                if (n.NetworkInterfaceType == NetworkInterfaceType.Ethernet) { found = "Ethernet"; break; }
                if (n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) found = "Wi-Fi";
            }
            int size = 4; IntPtr radio;
            IntPtr find = BluetoothFindFirstRadio(ref size, out radio);
            btOn = find != IntPtr.Zero;
            if (btOn) { CloseHandle(radio); BluetoothFindRadioClose(find); }
        }
        catch { }
        netName = found;
    }

    // ---------- mode atur: tahan 1,2 detik di mana aja ----------
    // gak ada panel pengaturan lagi: tombol / slider langsung digeser buat pindah urutan,
    // area kosong digeser buat mindahin island. Tata letak menyesuaikan sendiri.
    int HoldMs = 1200;
    bool custOn, custDrag, pending, custLoaded, custTap;
    DateTime downAt, custAt, custAway, swapAt;
    Point downPt, grab;
    string heldGroup, heldId;
    bool autoHide, hideLine;
    DateTime activeAt = DateTime.Now;
    RectangleF ahRect;     // tombol Auto hide di mode atur
    static readonly string[] PageNames = { "Home", "Alat", "Rak", "Riwayat", "Sistem" };

    class Slot { public string Group, Id; public RectangleF R; }
    List<Slot> slots = new List<Slot>();

    string CustomFile { get { return Path.Combine(dataDir, "atur.txt"); } }

    void EnterCustom()
    {
        EndEdit();
        custOn = true; custAt = DateTime.Now;
        custAway = DateTime.Now.AddSeconds(3);
        pending = false; heldId = heldGroup = null;
        if (mode != 0) { slots.Clear(); mode = 0; }
        rev++;
    }

    void ExitCustom()
    {
        custOn = custDrag = false;
        heldId = heldGroup = null;
        SaveCustom();
        rev++;
    }

    // dipanggil setelah ditahan HoldMs: yang ada di bawah kursor langsung "dipegang"
    void StartCustom()
    {
        Point cp = PointToClient(downPt);
        Slot s = mode == 0 ? SlotAt(cp.X / scale, cp.Y / scale) : null;
        EnterCustom();
        custTap = false;
        if (s != null) { heldGroup = s.Group; heldId = s.Id; }
        else { custDrag = true; grab = new Point(Cursor.Position.X - Left, Cursor.Position.Y - Top); }
    }

    Slot SlotAt(float mx, float y)
    {
        foreach (Slot s in slots) if (s.R.Contains(mx, y)) return s;
        return null;
    }

    // daftarin satu item yang bisa digeser; di mode atur digambar bergaris putus-putus
    void Reg(Graphics g, string grp, string id, RectangleF r)
    {
        slots.Add(new Slot { Group = grp, Id = id, R = r });
        if (!custOn || r.Width < 20) return;
        bool mine = heldId == id && heldGroup == grp;
        if (mine) Fill(g, Color.FromArgb(170, 10, 11, 14), r.X, r.Y, r.Width, r.Height, 14);
        using (GraphicsPath p = Round(r.X, r.Y, r.Width, r.Height, 14))
        using (Pen pen = new Pen(Color.FromArgb(mine ? 210 : 95, 255, 255, 255), 1.2f))
        {
            pen.DashStyle = DashStyle.Dash;
            g.DrawPath(pen, p);
        }
    }

    static string SlotName(string grp, string id)
    {
        if (grp == "page") return PageNames[int.Parse(id)];
        return id == "Output" ? "Pilih output" : id == "OCR" ? "Teks (OCR)" : id == "Warna" ? "Pilih warna"
            : id == "Todo" ? "To-do" : id == "Clipboard" ? "Riwayat clipboard" : id;
    }

    List<string> ListOf(string grp) { return grp == "tools" ? tools : grp == "sys" ? sys : grp == "prod" ? prod : ctl; }

    // item yang dipegang dipindah ke posisi item yang lagi dilewati kursor
    void MoveItem(string grp, string id, string over)
    {
        if (grp == "page")
        {
            int cur = Cur, a = int.Parse(id), ia = order.IndexOf(a), ib = order.IndexOf(int.Parse(over));
            if (ia < 0 || ib < 0) return;
            order.RemoveAt(ia); order.Insert(ib, a);
            page = Math.Max(0, order.IndexOf(cur));
            return;
        }
        List<string> l = ListOf(grp);
        int i1 = l.IndexOf(id), i2 = l.IndexOf(over);
        if (i1 < 0 || i2 < 0) return;
        l.RemoveAt(i1); l.Insert(i2, id);
    }

    void CustomDown(float mx, float y)
    {
        if (ahRect.Contains(mx, y)) { autoHide = !autoHide; activeAt = DateTime.Now; custTap = false; SaveCustom(); SetStyle("autohide", autoHide ? "1" : "0"); rev++; return; }
        Slot s = SlotAt(mx, y);
        custTap = true; downPt = Cursor.Position;
        if (s != null) { heldGroup = s.Group; heldId = s.Id; }
        else { custDrag = true; grab = new Point(Cursor.Position.X - Left, Cursor.Position.Y - Top); }
    }

    void CustomMove()
    {
        if (Math.Abs(Cursor.Position.X - downPt.X) + Math.Abs(Cursor.Position.Y - downPt.Y) > 6) custTap = false;
        if (custDrag) { Place(Cursor.Position.X - grab.X, Cursor.Position.Y - grab.Y); return; }
        if (heldId == null || custTap || (DateTime.Now - swapAt).TotalMilliseconds < 150) return;
        Point c = PointToClient(Cursor.Position);
        Slot over = SlotAt(c.X / scale, c.Y / scale);
        if (over == null || over.Group != heldGroup || over.Id == heldId) return;
        MoveItem(heldGroup, heldId, over.Id);
        swapAt = DateTime.Now; rev++;
    }

    void CustomUp()
    {
        bool tapEmpty = custTap && custDrag;      // ketuk area kosong = selesai
        if (heldId != null && custTap && heldGroup == "page") SetPage(order.IndexOf(int.Parse(heldId)));
        heldId = heldGroup = null; custDrag = false;
        SaveCustom();
        if (tapEmpty) ExitCustom();
        rev++;
    }

    // keluar sendiri kalau kursor udah lama pergi dari island
    void CustomWatch(Point c)
    {
        if (!custOn) return;
        if (Pill().Contains(c.X / scale, c.Y / scale) || custDrag || heldId != null || MouseButtons != MouseButtons.None) custAway = DateTime.Now;
        else if ((DateTime.Now - custAway).TotalMilliseconds > 1500) ExitCustom();
    }

    // bayangan item yang lagi digeser, ngikut kursor
    void DrawHeld(Graphics g)
    {
        if (heldId == null || custTap) return;
        Point c = PointToClient(Cursor.Position);
        string name = SlotName(heldGroup, heldId);
        float wd = 40 + name.Length * 7, cx = c.X / scale, cy = c.Y / scale;
        Fill(g, Color.FromArgb(70, 255, 255, 255), cx - wd / 2, cy - 15, wd, 30, 15);
        using (GraphicsPath p = Round(cx - wd / 2, cy - 15, wd, 30, 15))
        using (Pen pen = new Pen(Color.FromArgb(200, 255, 255, 255), 1.4f)) g.DrawPath(pen, p);
        Label(g, name, 12, Color.White, cx - wd / 2, cy - 9, wd, StringAlignment.Center);
    }

    void Place(int left, int top)
    {
        Rectangle b = Screen.FromPoint(Cursor.Position).Bounds;
        int half = Width / 2, edge = (int)(70 * scale);
        int center = Math.Max(b.Left + edge, Math.Min(b.Right - edge, left + half));
        if (Math.Abs(center - (b.Left + b.Width / 2)) < 20 * scale) center = b.Left + b.Width / 2;
        Location = new Point(center - half, SnapTop(Math.Max(b.Top, Math.Min(b.Bottom - (int)(230 * scale), top)), b));
        rev++;
    }

    void ToCenter()
    {
        Rectangle b = Screen.FromPoint(Cursor.Position).Bounds;
        Location = new Point(b.Left + (b.Width - Width) / 2, b.Top);
        SaveCustom();
    }

    void SaveCustom()
    {
        try
        {
            string[] ids = order.ConvertAll(delegate(int i) { return i.ToString(); }).ToArray();
            File.WriteAllLines(CustomFile, new string[] { Left + "," + Top, string.Join(",", ids), string.Join(",", tools.ToArray()), string.Join(",", sys.ToArray()), rgb ? "1" : "0",
                string.Join(",", prod.ToArray()), string.Join(",", ctl.ToArray()), autoHide ? "1" : "0" });
        }
        catch { }
    }

    // pengaturan dari launcher yang lebih baru tetap menang
    void LoadCustom()
    {
        try
        {
            string cfg = Path.Combine(dataDir, "config.txt");
            if (!File.Exists(CustomFile) || (File.Exists(cfg) && File.GetLastWriteTime(cfg) > File.GetLastWriteTime(CustomFile))) return;
            string[] rows = File.ReadAllLines(CustomFile);
            string[] p = rows[0].Split(',');
            Point at = new Point(int.Parse(p[0]), int.Parse(p[1]));
            // abaikan posisi kalau monitornya udah gak ada
            if (Screen.FromPoint(new Point(at.X + Width / 2, at.Y)).Bounds.Contains(at.X + Width / 2, at.Y)) Location = new Point(at.X, SnapTop(at.Y, Screen.FromPoint(new Point(at.X + Width / 2, at.Y)).Bounds));
            order = new List<string>(rows[1].Split(',')).ConvertAll(delegate(string s) { return int.Parse(s); });
            page = 0; rev++;
            if (rows.Length > 4)
            {
                tools = new List<string>(rows[2].Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                sys = new List<string>(rows[3].Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                rgb = rows[4] == "1";
            }
            if (rows.Length > 6)
            {
                prod = new List<string>(rows[5].Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                List<string> c = new List<string>(rows[6].Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                // urutan kontrol harus lengkap: yang hilang ditambah, yang asing dibuang
                foreach (string id in AllCtl) if (!c.Contains(id)) c.Add(id);
                c.RemoveAll(delegate(string s) { return Array.IndexOf(AllCtl, s) < 0; });
                ctl = c;
            }
            if (rows.Length > 7) autoHide = rows[7] == "1";
            StyleFlags();
        }
        catch { }
    }
}
