# ARS 11.0.0 — Adaptive Responsive Shell

![Logo ARS](assets/ARS.png)

Shell desktop eksperimental untuk Windows 11 x64. ARS mengembangkan ABRA 0.6.1 dengan Dock, Menu Bar, Control Center, widget, pencarian, dan pengalih aplikasi dari proyek asli. Kode shell menggunakan Rust, Win32, WinRT, dan Windows Composition. Dynamic Island bawaan adalah **DynamicCyae v6_0** dari arsip pengguna, dijalankan sebagai program C# WinForms terpisah dengan modifikasi untuk ARS 10.

## ARS 10

- **Settings → Umum → Menu klik kanan kustom ARS**. Aktifkan untuk membuka menu ARS di area kosong desktop, termasuk saat ikon terlihat. Matikan untuk kembali ke menu Windows. Shift + klik kanan melewati menu ARS sementara. Pilihan ini tidak mengubah registry.
- **Menu Windows** mengatur pilihan Windows 11 atau Classic secara terpisah. Mulai ulang Explorer atau masuk ulang setelah mengubah pilihan ini. ARS hanya mengubah nilai default kosong di `HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32`. Pilihan tetap berlaku setelah ARS ditutup.
- **Tombol Windows** membuka Search dan menampilkan Dock selama pencarian aktif. Aktifkan Dock dan pintasan Windows untuk Search. Aplikasi yang meminta perhatian atau terdeteksi macet memicu pantulan ikon, kecuali saat gerakan dikurangi. Sinyal yang dipakai adalah HSHELL_FLASH dan IsHungAppWindow. Warna merah pada indikator progres aplikasi saja belum tentu memicu pantulan.
- **Settings → ARS Drop → Teks, font & ukuran Island**. Isi hingga 18 karakter, atur font, ukuran, warna, siklus 12–60 detik dan visibilitas, lalu klik Simpan. Aktifkan DynamicCyae untuk melihat hasilnya ketika Island sedang menganggur. Pengaturan ini terpisah dari layanan transfer.
- **ARS Files** memakai kembali jendela browser dan tab folder saat diluncurkan ulang. Dialog buka/simpan dan perintah eksplisit jendela baru tetap terpisah. Indeks nama berkas latar nonaktif secara bawaan untuk profil baru. Perubahan ini berlaku pada ARS Files. Explorer bawaan tetap tersedia.

## ARS 8.0

Buka ARS dari Start atau ikon tray. Pengaturan umum menyatukan pintasan ke Dynamic Island, tampilan dan ARS Files. Atur sembunyi otomatis Menu Bar melalui tab terakhir Auto-hide. Saat jendela bertumpang tindih, arahkan pointer ke tepi atas untuk melihat Menu Bar kembali.

Aktifkan Jalankan saat login untuk menggunakan tugas login Windows tanpa penundaan tambahan. Windows menentukan urutan proses terhadap Explorer. Tekan Esc untuk melewati animasi pembuka. Izin notifikasi Windows diperlukan untuk membaca pengirim. Jika aplikasi tidak menyediakan ikon, ARS menampilkan inisial. Saat beberapa aktivitas berjalan, lingkaran di tepi kapsul menunjukkan musik, timer, dan jumlah berkas yang ditampung.

## Memperbarui ARS

Tutup ARS dari tray, tutup jendela Launcher dan ARS Files jika terbuka, lalu jalankan installer atau ganti seluruh folder portable. Konfigurasi lama tetap dipakai. Menu Bar kini menempatkan DynamicCyae di atas latar bar ketika pengguna berpindah jendela. ARS menyesuaikan ruang untuk kapsul ringkas dari posisi jendela dan skala island. Menempatkan island di tengah atas memberikan ruang paling banyak untuk menu dan jam.

## Memulai

1. Tutup ABRA dan DynamicCyae lain agar hanya satu aplikasi yang mengatur taskbar dan island. Pilih **ARS-Setup.exe** untuk instalasi per pengguna atau **ARS.exe** untuk mode portable. Keduanya belum ditandatangani. Untuk uji pertama yang mempertahankan taskbar Windows, jalankan `ARS.exe --keep-taskbar --open-settings`.
2. Pada pertanyaan **Install ARS Drop?**, pilih **Install** atau **Maybe Later**. Pilihan ini mengaktifkan modul yang sudah disertakan. Tidak ada layanan LAN yang berjalan sebelum berkas dibagikan.
3. Klik ikon ARS di tray untuk pengaturan. Klik kanan untuk menu ARS Drop, Launcher, pengaturan taskbar, dan keluar. Jika ikon disembunyikan, jalankan ARS.exe lagi untuk membuka Settings.
4. Untuk keluar, pilih **Keluar dari ARS**. Jangan menutup seluruh pohon proses saat menguji pemulihan taskbar. Proses ARS kedua dengan argumen `--ars-guard` harus tetap hidup untuk memulihkan keadaan setelah proses utama berhenti mendadak. Jika keduanya terhenti, buka ulang ARS untuk membaca penanda pemulihan.

Mode portable tetap menulis konfigurasi dan berkas pendamping per pengguna. Paket ini menyematkan kedua pendamping x64 yang dikompilasi dari 12 berkas C# island asli dan satu launcher yang diperbarui dengan Roslyn dan referensi .NET Framework 4.8 serta Windows SDK. ARS mengekstrak keduanya saat diperlukan. Windows 11 memerlukan runtime .NET Framework 4.8 atau lebih baru. Skrip PASANG.bat dari arsip tidak dijalankan.

## Pratinjau Dock

Arahkan penunjuk ke ikon aplikasi yang sedang berjalan. Klik × merah di sisi kanan judul pratinjau untuk meminta satu jendela ditutup. Klik gambar untuk mengaktifkannya. Untuk aplikasi dengan beberapa tab dalam satu jendela, × menutup jendela beserta tabnya sesuai aturan aplikasi. Tidak ada penghentian proses secara paksa.

## ARS Files

UI GPUI dan fitur pengelola berkas berasal dari [RustyFiles 1.2.2](https://github.com/gelenmedya/rustyfiles/tree/da5b1daf228a70c4bf075b9abb3342ad4daa3a74) karya Özer Güzel. Lisensi MIT terdapat di NOTICE.md. Perubahan meliputi nama, About, direktori data, dan pembaruan melalui paket ARS.

Ekstrak seluruh ZIP dan pertahankan folder Files di samping ARS.exe. Buka melalui Dock, Quick Search, atau `ARS.exe --files`. Gunakan `ARS.exe --files "C:\Program Files"` untuk membuka folder tertentu. Tutup kedua aplikasi sebelum memperbarui.

## Pencarian dan desktop

Ctrl+Shift+Space membuka aplikasi langsung. Di Quick Search, klik ikon kisi atau tekan Ctrl+1 untuk memilih mode Aplikasi. Klik hasil atau tekan Enter. Pintasan Start Menu dan katalog AppsFolder dipakai bersama.

Tekan **Windows** sendiri untuk Quick Search. Kombinasi seperti Win+E tetap diteruskan. Untuk mengembalikan perilaku asli, matikan **ARS Studio → Quick Search → Buka Quick Search dengan tombol Windows**. Ctrl+Spasi bebas dipakai aplikasi lain. Ctrl+Esc membuka Start Windows.

Saat ikon desktop disembunyikan lewat ARS, klik kanan desktop membuka menu ARS. Tekan **Shift+klik kanan** untuk menu Windows. Jika ikon desktop ditampilkan, Windows menangani klik kanan agar menu setiap ikon tetap tersedia. Pengaturan ini tidak mengubah menu aplikasi lain.

## Dynamic Island

- **Dynamic Island → DynamicCyae** menggunakan island unggahan. Klik kanan island untuk menu asli. **Robot Avatar → ARS Launcher** membuka editor baru dengan lima kategori dan pratinjau jam serta lirik. Gunakan Simpan untuk menerapkan perubahan. Interaksi, animasi pembuka, ekspresi, musik, lirik, dan desain mengikuti implementasi arsip. Tidak semua fitur robot yang diusulkan ada pada kode tersebut.
- **Dynamic Island → Visor** mengaktifkan kembali island Rust ABRA. Perpindahan mesin memulai ulang ARS. Gunakan Visor bila pendamping C# tidak bisa dijalankan. Pengaturan khusus Visor seperti modul aktivitas, monitor, dan tampilan lirik hanya mengendalikan Visor.
- Opsi startup di island asli terpisah dari pengaturan ARS. Gunakan startup ARS saja untuk menghindari dua peluncuran. Jika island diluncurkan sendiri di luar ARS, tutup melalui menu aslinya.
- Lirik online DynamicCyae dapat mengirim judul dan artis ke LRCLIB. Matikan melalui klik kanan island bila tidak diinginkan. Akses notifikasi bergantung pada izin Windows.

## ARS Drop

Pilih **ARS Drop** di tray atau Settings. Klik jendela untuk memilih berkas atau seret berkas ke jendela tersebut. Di DynamicCyae, seret berkas dari rak island ke jendela ARS Drop. Rak tetap berfungsi seperti aslinya. Pada Visor gunakan zona kirim langsung. Setelah pengirim mengonfirmasi pilihan, pindai QR pada perangkat di jaringan lokal yang sama. Penerima memilih **Unduh** per berkas. Indikator menghitung data terkirim, tanpa memastikan penyimpanan selesai di perangkat penerima.

Gunakan LAN tepercaya. HTTP tidak terenkripsi dan siapa pun yang memegang tautan selama sesi aktif dapat mengunduh berkas terpilih. Folder tidak didukung. Tutup jendela atau pilih **Batalkan** untuk mengakhiri sesi. Jendela ARS Drop menutup sesi setelah 10 menit. Menonaktifkan modul juga menghentikan sesi. Tidak ada unggahan dari perangkat lain ke PC.

## Pengaturan dan data

- Shell menyimpan konfigurasi dan log di `%APPDATA%\ARS`. Variabel `ARS_CONFIG_DIR` dapat mengganti direktori tersebut. **Umum → Konfigurasi** mengekspor, mengimpor, atau mereset settings.cfg. Cadangan ini tidak mencakup pin, catatan, atau preferensi pendamping.
- Pendamping berada di `%LOCALAPPDATA%\ARS\DynamicCyae-v6_0-ars2` dan tetap menggunakan `%APPDATA%\DynamicCyae`. Periksa ARS.log bila pendamping tidak bisa diluncurkan. Data tersebut dapat dipakai bersama instalasi DynamicCyae yang ada. Uninstaller NSIS mempertahankan data pengguna dan cache pendamping.
- Performa **Balanced** membatasi blur dan memeriksa sinyal serta Recycle Bin setiap 10 detik saat terlihat. **Eco** menyederhanakan efek, membatasi durasi transisi, dan menggunakan 30 detik. **Ultra** memakai parameter kaca penuh dan 4 detik. Slider kecepatan mengatur transisi shell yang memakai modul motion. Profil ARS tidak mengubah timer atau efek DynamicCyae.
- Pembaruan otomatis ABRA dinonaktifkan. Pembaruan ARS dilakukan manual. Jangan menimpa instalasi ABRA.

## Build Windows

Pasang Rust stable MSVC x64, Visual Studio Build Tools dengan Desktop development with C++, Windows SDK, dan Inno Setup 6 untuk installer. Jalankan dari akar proyek dengan PowerShell.

```powershell
cargo fmt --all -- --check
cargo check --workspace --locked
cargo clippy --workspace --all-targets --locked
cargo test --workspace --locked --no-fail-fast
cargo build --workspace --release --locked
./installer/build-installer.ps1
```

Workflow GitHub Actions **ARS Windows x64** membangun paket lengkap melalui Windows MSVC. Jalankan melalui Run workflow. Setelah berhasil, unduh artefak ARS-Windows-x64 berisi installer, ZIP portable dan source. Build shell saja tidak menyertakan pengelola berkas.

## Lisensi dan status

**Required Notice: Copyright (c) 2026 Abdee Alfarizi**

Berdasarkan [ABRA](https://github.com/abdeealfarizi/abra) oleh Abdee Alfarizi (kreativa.dev) dan kontributor. Hanya penggunaan yang diizinkan PolyForm Noncommercial License 1.0.0. Lihat LICENSE.md dan NOTICE.md. Panduan ABRA di docs adalah referensi fitur lama. Untuk hasil ukur, batas pengujian dan langkah validasi Windows, lihat BENCHMARK.md.
