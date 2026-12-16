using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Island
{
    List<int> order = new List<int> { 0, 1, 2, 3, 4 };
    List<string> tools = new List<string> { "Layar", "Area", "Rekam", "OCR", "Warna" };
    List<string> prod = new List<string> { "Timer", "Catatan", "Todo", "Clipboard" };
    bool popup = true;
    DateTime cfgAt;

    int Cur { get { return order[Math.Min(page, order.Count - 1)]; } }

    // dibaca ulang tiap launcher menyimpan, jadi langsung berubah
    void LoadConfig()
    {
        try
        {
            string file = Path.Combine(dataDir, "config.txt");
            if (!File.Exists(file) || File.GetLastWriteTime(file) == cfgAt) return;
            cfgAt = File.GetLastWriteTime(file);
            foreach (string line in File.ReadAllLines(file))
            {
                string[] kv = line.Split('=');
                if (kv.Length != 2) continue;
                var list = new List<string>(kv[1].Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                if (kv[0] == "pages" && list.Count > 0) order = list.ConvertAll(delegate(string s) { return int.Parse(s); });
                if (kv[0] == "tools") tools = list;
                if (kv[0] == "prod") prod = list;
                if (kv[0] == "popup") popup = kv[1] == "1";
                if (kv[0] == "kaca") SetGlass(kv[1] == "1");
                if (kv[0] == "lirik") { lyricsOn = kv[1] == "1"; lyric = null; lyricKey = ""; }
                if (kv[0] == "pos")
                {
                    Rectangle b = Screen.PrimaryScreen.Bounds;
                    int edge = (int)(80 * scale);
                    Left = kv[1] == "kiri" ? b.Left - edge : kv[1] == "kanan" ? b.Right - Width + edge : b.Left + (b.Width - Width) / 2;
                }
            }
            page = 0; rev++;
        }
        catch { }
    }

    void DrawTools(Graphics g, float x)
    {
        int n = tools.Count, cols = n <= 3 ? n : (n + 1) / 2;
        for (int i = 0; i < n; i++)
        {
            int row = i / cols, inRow = row == 0 ? cols : n - cols;
            float wd = (452 - 7 * (inRow - 1)) / (float)inRow, ht = n > 3 ? 83 : 172;
            string id = tools[i];
            string text = id == "OCR" ? "Teks (OCR)" : id == "Warna" ? "Pilih warna" : id;
            float bx = x + 14 + (i % cols) * (wd + 7), by = 30 + row * 89;
            Button(g, text, null, bx, by, wd, ht, delegate
            {
                if (id == "OCR") Pick(false);
                else if (id == "Warna") Pick(true);
                else Action(id == "Layar" ? 0 : id == "Area" ? 1 : 2);
            });
            Reg(g, "tools", id, new RectangleF(bx, by, wd, ht));
        }
        if (n == 0) Label(g, "Semua tombol dimatikan di launcher", 13, Dim, x + 14, 106, 452, StringAlignment.Center);
    }

    void DrawProd(Graphics g, float x)
    {
        for (int i = 0; i < prod.Count; i++)
        {
            float ht = (172 - 5 * (prod.Count - 1)) / (float)prod.Count;
            string id = prod[i];
            string text = id == "Timer" ? (tRun ? "Timer " + Time(TRemain()) : "Timer") : id == "Todo" ? "To-do (" + todo.Count + ")" : id == "Clipboard" ? "Riwayat clipboard" : id;
            int target = id == "Timer" ? 1 : id == "Catatan" ? 2 : id == "Todo" ? 3 : 4;
            Button(g, text, null, x + 278, 30 + i * (ht + 5), 188, ht, delegate { SetMode(target); });
            Reg(g, "prod", id, new RectangleF(x + 278, 30 + i * (ht + 5), 188, ht));
        }
    }
}
