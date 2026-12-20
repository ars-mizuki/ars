<div align="center">

<img src="assets/ARS.png" alt="Logo ARS" width="160" />

# ARS — Adaptive Responsive Shell

**Shell desktop premium untuk Windows 11 x64 — Dock, Menu Bar, dan Dynamic Island dalam satu pengalaman yang hidup, cepat, dan responsif.**

[![Platform](https://img.shields.io/badge/Platform-Windows%2011%20x64-0078D4?style=for-the-badge&logo=windows11&logoColor=white)](https://github.com/ars-mizuki/ars/releases/latest)
[![Bahasa](https://img.shields.io/badge/Bahasa-Rust-DEA584?style=for-the-badge&logo=rust&logoColor=white)](https://github.com/ars-mizuki/ars)
[![Versi terbaru](https://img.shields.io/badge/Versi-v11.0.1-2ea44f?style=for-the-badge)](https://github.com/ars-mizuki/ars/releases/latest)

[**⬇ Download ARS 11.0.1**](https://github.com/ars-mizuki/ars/releases/latest) · [Semua rilis](https://github.com/ars-mizuki/ars/releases)

</div>

---

ARS adalah shell desktop eksperimental untuk **Windows 11 x64** yang dibangun dengan **Rust, Win32, WinRT, dan Windows Composition**. ARS menghadirkan Dock, Menu Bar, Control Center, widget, pencarian, dan pengalih aplikasi — dirancang agar desktop terasa lebih modern, tenang, dan sigap, tanpa meninggalkan Windows yang Anda kenal.

## ✨ Fitur utama

| Fitur | Sorotan |
| --- | --- |
| **🏝️ Dynamic Island** | Kapsul hidup di bagian atas layar untuk musik, lirik, timer, notifikasi, dan aktivitas lain. Mesin bawaan **DynamicCyae v6_0**, dengan opsi mesin **Visor** (Rust). Klik kanan island untuk menu aslinya; teks, font, ukuran, warna, dan siklus tampil dapat diatur dari Settings. |
| **🚀 Dock** | Peluncur aplikasi dengan pratinjau jendela saat penunjuk diarahkan ke ikon aplikasi yang berjalan, pantulan ikon untuk aplikasi yang meminta perhatian atau terdeteksi macet, dan penutupan jendela langsung dari pratinjau. |
| **🧭 Menu Bar** | Bar atas dengan menu, jam, dan ruang yang menyesuaikan kapsul Dynamic Island. Mendukung sembunyi otomatis (auto-hide) — arahkan pointer ke tepi atas untuk menampilkannya kembali saat jendela bertumpang tindih. |
| **🗂️ ARS Files** | Pengelola berkas ber-UI GPUI yang membuka kembali jendela dan tab folder saat diluncurkan ulang. Buka lewat Dock, Quick Search, atau `ARS.exe --files`; folder tertentu dapat dibuka dengan `ARS.exe --files "C:\Program Files"`. |
| **📡 ARS Drop** | Kirim berkas ke perangkat lain di jaringan lokal yang sama: pilih atau seret berkas, pindai QR, lalu penerima mengunduh per berkas. Sesi berakhir otomatis setelah 10 menit. Gunakan hanya di LAN tepercaya. |
| **⚙️ Settings dengan live preview** | Pengaturan umum menyatukan pintasan Dynamic Island, tampilan, dan ARS Files. Editor **ARS Launcher** menyediakan lima kategori dengan pratinjau jam serta lirik sebelum perubahan disimpan. |
| **🎬 Animasi startup** | Animasi pembuka yang halus saat ARS dimulai — tekan **Esc** untuk melewatinya. Opsi *Jalankan saat login* memakai tugas login Windows tanpa penundaan tambahan. |
| **⚡ Mode performa** | Tiga profil — **Eco**, **Balanced**, dan **Ultra** — mengatur blur, efek kaca, durasi transisi, dan interval pemeriksaan sinyal, dilengkapi slider kecepatan transisi shell. |

### Dan masih banyak lagi

- **Quick Search** — tekan tombol **Windows** sendiri, atau `Ctrl+Shift+Space`, untuk mencari dan membuka aplikasi; `Ctrl+1` untuk mode Aplikasi, `Ctrl+Esc` untuk Start Windows.
- **Menu klik kanan kustom ARS** di area kosong desktop, dengan `Shift+klik kanan` untuk menu Windows sementara.
- **Pilihan Menu Windows** 11 atau Classic yang diatur terpisah dan tetap berlaku setelah ARS ditutup.
- **Control Center, widget, dan pengalih aplikasi** terpadu dalam shell.
- Konfigurasi dan log tersimpan rapi di `%APPDATA%\ARS`, dengan ekspor, impor, dan reset `settings.cfg` dari **Umum → Konfigurasi**.

## ⬇ Download

Unduh versi terbaru, **ARS 11.0.1 untuk Windows x64**, dari halaman rilis:

### 👉 [github.com/ars-mizuki/ars/releases/latest](https://github.com/ars-mizuki/ars/releases/latest)

| Paket | Keterangan |
| --- | --- |
| **ARS-Setup.exe** | Installer per pengguna — cara termudah untuk memulai. |
| **ARS-11.0.1-win-x64.zip** | Paket portable; ekstrak seluruh ZIP dan pertahankan folder `Files` di samping `ARS.exe`. |

> Installer dan paket portable belum ditandatangani. Windows 11 memerlukan runtime .NET Framework 4.8 atau lebih baru.

## 🚀 Memulai

1. Tutup shell dan island lain agar hanya satu aplikasi yang mengatur taskbar dan island.
2. Jalankan **ARS-Setup.exe** untuk instalasi per pengguna, atau **ARS.exe** untuk mode portable. Untuk uji pertama yang mempertahankan taskbar Windows:

   ```powershell
   ARS.exe --keep-taskbar --open-settings
   ```

3. Pada pertanyaan **Install ARS Drop?**, pilih **Install** atau **Maybe Later**. Tidak ada layanan LAN yang berjalan sebelum berkas dibagikan.
4. Klik ikon ARS di tray untuk pengaturan; klik kanan untuk menu ARS Drop, Launcher, pengaturan taskbar, dan keluar.
5. Untuk keluar, pilih **Keluar dari ARS**.

**Memperbarui:** tutup ARS dari tray serta jendela Launcher dan ARS Files bila terbuka, lalu jalankan installer baru atau ganti seluruh folder portable. Konfigurasi lama tetap dipakai.

## 🛠 Build dari source

Prasyarat: **Rust stable MSVC x64**, Visual Studio Build Tools dengan *Desktop development with C++*, Windows SDK, dan Inno Setup 6 untuk installer. Jalankan dari akar proyek dengan PowerShell:

```powershell
cargo fmt --all -- --check
cargo check --workspace --locked
cargo clippy --workspace --all-targets --locked
cargo test --workspace --locked --no-fail-fast
cargo build --workspace --release --locked
./installer/build-installer.ps1
```

Workflow GitHub Actions **ARS Windows x64** juga membangun paket lengkap melalui Windows MSVC — jalankan lewat *Run workflow*, lalu unduh artefak `ARS-Windows-x64` berisi installer, ZIP portable, dan source.

## 🗂 Struktur proyek

```text
ars/
├── assets/              # Logo dan aset visual
├── crates/              # Kode Rust (workspace)
│   ├── app/             # Aplikasi utama shell
│   ├── core/            # Logika inti
│   ├── guard/           # Penjaga pemulihan taskbar
│   ├── platform/        # Integrasi platform Windows
│   └── ui/              # Antarmuka pengguna
├── docs/                # Dokumentasi
├── installer/           # Skrip build installer
├── tools/bench/         # Perkakas pengukuran
├── vendor/              # Komponen pendamping
├── .github/workflows/   # CI GitHub Actions (Windows x64)
├── Cargo.toml           # Definisi workspace Rust
└── README.md            # Dokumen ini
```

---

<div align="center">

**ARS — Adaptive Responsive Shell**

*Desktop Windows 11 yang terasa hidup kembali.*

</div>
