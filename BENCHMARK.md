# Laporan pengukuran ARS

## ARS 10.0.0

Workflow Windows mengukur hasil instalasi menggunakan `installer/measure-idle.ps1`. Buka `idle.json` pada artefak ARS-Windows-x64 untuk data mentah, hash executable, rata-rata serta puncak. Sampel awal pengembangan (run 49994089182, sebelum cache latar dan optimasi tangkapan jendela) mencatat CPU rata-rata 1,04% dengan puncak 3,51%, dan working set rata-rata 80,98 MB dengan puncak 82,89 MB.

Pengujian di Windows Server 2025 menggunakan konfigurasi shell baru, Island aktif, penjaga taskbar aktif dan ARS Files tertutup. Timer keluar otomatis melewati pembuka dan pertanyaan pertama. Setelah 30 detik pemanasan, 30 interval sekitar dua detik mengukur waktu CPU gabungan dibagi waktu nyata dan jumlah prosesor logis. Working set dijumlahkan lintas proses dalam MB desimal, sehingga halaman bersama bisa dihitung lebih dari sekali. Puncak CPU merupakan rata-rata interval tertinggi. Hasil tidak menjamin batas di Windows 11, saat pemutaran media, atau saat membuka ARS Files.

## Verifikasi ARS 0.7.0

Pemeriksaan format, cargo check dan Clippy berhasil dengan peringatan. Di Wine, 394 tes lulus dan 2 diabaikan, termasuk 63 tes lulus pada mesin berkas. Pengujian mencakup enumerasi Win32, riwayat, pengurutan, filter ekstensi, pola pencarian dan pembatalan. Dock dan Quick Search dengan Windows Composition perlu diuji di Windows 11 asli. Belum ada pengukuran performa baru.

## Verifikasi ARS 0.6.6

Uji Wine pada 1366×768 menunjukkan tanda × tetap terlihat saat kursor berada di luar kontrol. Klik tombol merah menutup jendela ARS Files. Registrasi global Ctrl+Spasi dihapus dari Quick Search. Perilaku pintasan saat ARS aktif masih perlu diperiksa pada Windows 11. Pemeriksaan format, check, Clippy dan pengujian workspace berhasil dengan peringatan. Ada 332 tes lulus dan 2 diabaikan. Tidak ada benchmark performa baru.

## Verifikasi ARS 0.6.5

Build release Windows GNU x64, fmt --check, check dan Clippy berhasil dengan peringatan compiler dan lint. Di Wine, 332 tes lulus, 0 gagal dan 2 diabaikan pada pengulangan serial dan paralel. Pengujian awal menemukan perbedaan pemisah jalur di tes shortcut dan penantian saat menghentikan thread hook. Perbandingan memakai Path dan thread membuat antrean pesan sebelum memberi tahu pemanggil.

Di Xvfb dan Wine, ARS Files membuka folder hasil pencarian, kembali, menerima Ctrl+L, mencari subfolder dan meluncurkan Notepad lewat pintasan .lnk. Jendela merespons setelah 24 klik navigasi cepat. Ini tidak memastikan penyebab crash di komputer pengguna. Periksa di Windows 11 dengan folder asli, ekstensi Shell dan monitor DPI campuran. Quick Search, aktivasi aplikasi Store, hotkey serta komposisi Dock belum diuji menyeluruh di Windows. Tidak ada pengukuran performa baru.

## Verifikasi ARS 0.6.4

Build release Windows x64 GNU, fmt, check dan Clippy berhasil dengan peringatan. Di Wine 330 tes lulus, 2 diabaikan. Tombol sidebar membuka folder aktif di jendela Explorer terpisah pada Wine. Uji unit memeriksa lokasi explorer.exe dan batas klik × pada tiga ukuran. Uji Dock secara langsung, penutupan jendela dengan perubahan belum tersimpan, dan Win+E masih memerlukan Windows 11. Belum ada pengukuran performa baru.

## Verifikasi ARS 0.6.3

Build release Windows x64 GNU berhasil di Linux. cargo fmt --all -- --check, cargo check dan cargo clippy lulus dengan peringatan kompilasi dan lint. cargo test --workspace dijalankan melalui Wine dengan 328 lulus, 0 gagal dan 2 diabaikan. Dua tes baru memeriksa deteksi ketukan Windows, kombinasi tombol, pencarian subfolder dan pembatalan.

Pada build release di Wine/Xvfb 1366×768, pencarian “down” dari Beranda menyaring folder Downloads. Menu klik kanan membuka folder tersebut. Navigasi kembali dan Ctrl+L berhasil. Ctrl+F menemukan explorer.exe di dua lokasi dalam tampilan daftar. Tombol merah menutup aplikasi.

Belum ada pengukuran CPU, GPU, RAM atau latensi baru. Windows 11 masih dibutuhkan untuk memeriksa pengalihan Start, konflik dengan aplikasi pintasan lain, menu desktop, fokus, komposisi kaca, tampilan Tentang, aksesibilitas, operasi Explorer dan DPI lintas monitor. Tangkapan layar Wine tidak merepresentasikan komposisi transparan Windows.

## Verifikasi ARS 0.6.2

Build rilis x86_64-pc-windows-gnu, cargo fmt --check, cargo check dan cargo clippy berhasil dengan peringatan compiler dan lint. Di Wine, cargo test --workspace menghasilkan 326 lulus, 0 gagal, 2 diabaikan. Uji antarmuka ARS Files di Xvfb/Wine berhasil membuka Beranda, Unduhan, Kembali, Maju, folder induk dan C:\windows melalui Ctrl+L. Simbol cadangan tampil saat Segoe Fluent Icons tidak tersedia. Di Wine, setelah pindah folder, isi masih tampil sebagai ikon walaupun tombol detail dipilih. Periksa mode tampilan pada Windows Shell asli.

Urutan jendela setelah Alt+Tab, skala lintas monitor, Windows Composition, tampilan Launcher dan performa desktop perlu diuji ulang di Windows 11. Belum ada benchmark performa baru untuk 0.6.2. Seluruh angka di bawah berlaku untuk versi sebelumnya.

## Hasil yang diukur pada ARS 0.6.1

| Pengukuran | ABRA ea3dd97 | ARS | Selisih |
|---|---:|---:|---:|
| Median satu kalkulasi layout Dock saat pointer bergerak | 432 ns | 292 ns | −32,4% |
| Rentang rata-rata per batch | 370–860 ns | 243–593 ns | |
| Alokasi vektor di fungsi layout per gerakan, berdasarkan inspeksi kode | 3 | 0 setelah kapasitas cukup | −3 |

Satu mesin virtual Linux x86-64, Intel Xeon Platinum 8573C, kuota dua CPU, rustc 1.100.1 dengan optimasi -O. Kedua program dipatok ke CPU logis 1. Setiap varian diuji tiga kali dengan urutan ABRA, ARS, ARS, ABRA, ABRA, ARS. Tiap proses menjalankan 11 batch berisi 200.000 panggilan. Setiap nilai adalah durasi batch dibagi jumlah panggilan, dibulatkan ke bawah dalam nanodetik. Median dihitung dari 33 nilai per varian. Lingkungan cloud berbagi sumber daya. Hasil tersebut hanya berlaku untuk fungsi layout.

Sebanyak 24 slot, lebar area 1.920, ikon 48, faktor DPI 1, posisi pointer 0–1.919 berulang. Hasil melewati black_box. Harness tersedia di tools/bench/layout.rs. Untuk baseline, salin harness ke worktree ABRA ea3dd97 dan kompilasi dengan `rustc --edition 2021 -O --cfg before tools/bench/layout.rs`. Di ARS hilangkan `--cfg before`. Data mentah berikut diurutkan per batch dalam setiap proses.

```text
before
[394, 402, 410, 420, 437, 470, 493, 521, 541, 686, 741]
after
[259, 273, 280, 292, 302, 318, 318, 319, 350, 396, 400]
after
[266, 267, 285, 304, 322, 330, 340, 350, 353, 438, 572]
before
[389, 392, 394, 405, 407, 415, 415, 432, 574, 608, 860]
before
[370, 384, 387, 414, 419, 433, 436, 453, 459, 488, 556]
after
[243, 244, 245, 246, 247, 251, 252, 262, 263, 281, 593]
```

## Temuan kode dan batas pengukuran

- nacre-core menyediakan logika murni, tata letak, tema dan konfigurasi. nacre-platform memakai core, windows-rs, WMI dan serde untuk layanan OS. nacre-ui menyediakan permukaan GPU, kaca dan Composition. nacre-app mengoordinasikan ketiganya dengan message loop Win32. Kode pemulihan milik guard dipakai bersama di platform. Tidak ada runtime browser pada UI.
- Dock sebelumnya mengalokasikan vektor skala, lebar dan sel setiap kalkulasi. ARS mengisi ulang buffer sel dan membatasi cache permukaan lama. Animasi magnifikasi tetap memakai Windows Composition.
- Wi-Fi dan Recycle Bin sebelumnya ditanya dari thread UI setiap empat detik. ARS memakai satu worker dengan antrean terbatas, melewati permintaan saat tersembunyi dan merender ulang status yang berubah. Timer status Menu Bar satu menit digabung dengan pembaruan jam. Perubahan preferensi tampilan tidak lagi selalu memulai proses pengecekan autostart.
- DynamicCyae tetap memakai timer aslinya, termasuk interval 50 ms pada sebagian kondisi idle dan 15 ms saat bergerak. Jalur render membuat bitmap untuk gambar baru. Konsumsi CPU dan memori pendamping belum diukur. Menjaga sumber asli membatasi optimasi di dalam island.
- Build mempertahankan opt-level s, fat LTO, satu codegen unit, strip dan panic abort. Profil fast tersedia sebagai pembanding tanpa LTO. Belum ada eksperimen runtime Windows untuk menentukan konfigurasi tercepat.

## Verifikasi

Build silang release, cargo check, cargo fmt dan Clippy dijalankan dari Linux untuk x86_64-pc-windows-gnu. Ada peringatan kompilasi dan lint. Tes nacre-core di Linux lulus 276, satu diabaikan. Tes workspace x64 di Wine 10 lulus 324, dua diabaikan, termasuk uji server lokal dan pembatalan. Uji ZIP awal gagal karena Wine tidak memiliki tar.exe. Pengulangan menggunakan bsdtar 3.5.3 khusus lingkungan Wine. Dua tes yang diabaikan adalah ekspor QR diagnostik dan perubahan clipboard nyata. Beberapa tes perangkat di upstream dijaga variabel lingkungan sehingga tidak menguji perangkat fisik pada run standar. Sumber DynamicCyae dan ARS Launcher berhasil dikompilasi ke PE .NET x64. Peringatan Roslyn termasuk CS1690 pada akses Picker.Picked di Pages.cs. Berkas asli tetap utuh.

## Validasi yang masih memerlukan Windows 11 x64

CPU idle, RAM, GPU, latensi input, FPS aktif, dan durasi startup ABRA maupun ARS **belum diukur**. Target 0,5%, 20–50 MB, GPU mendekati nol, 50 ms, 60 FPS dan 2 detik belum terverifikasi.

1. Pada PC yang sama catat build OS, CPU, GPU, RAM, driver, refresh rate, monitor dan skala. Matikan aplikasi pengganggu. Uji ABRA dan ARS secara bergantian. Samakan modul dan daya. Pisahkan ARS dengan Visor dari ARS dengan DynamicCyae.
2. Tunggu satu menit setelah startup. Di PowerShell jalankan `./tools/bench/measure.ps1 -Product ABRA -Scenario idle -Seconds 120`, lalu ganti produk menjadi ARS. Ulang tiga kali per profil. Skrip mencakup proses pendamping, membagi CPU dengan jumlah prosesor logis dan mencatat working set, private bytes serta handle. Working set gabungan bisa menghitung halaman bersama dua kali.
3. Ulangi untuk gerakan pointer di Dock, musik, layar penuh dan transfer. Rekam WPR/WPA untuk CPU, GPU, input dan presentasi frame. Catat median serta p95 input-ke-frame, frame terlambat, startup dingin dan hangat. Lakukan uji panjang untuk melihat pertumbuhan memori dan handle.
4. Uji seluruh tombol, keyboard, pratinjau Launcher, LRCLIB, media session, izin notifikasi, dua perangkat LAN, pembatalan saat unduhan berjalan, serta kondisi offline. Periksa 1366×768 hingga 4K, skala 100–200%, perubahan monitor utama dan pencabutan layar.
5. Di sesi uji Windows terisolasi, verifikasi pemulihan taskbar sesudah keluar normal dan penghentian hanya PID shell utama. Periksa monitor sekunder, posisi, auto-hide dan penanda taskbar_hidden.flag. Uji juga restart Explorer, autostart, installer dan uninstall. Workflow Windows belum dijalankan.

## Pemeriksaan paket di Wine

Instalasi NSIS x64 secara senyap berhasil. SHA-256 ARS.exe terpasang sama dengan executable portable. Uninstaller menghapus executable dari direktori pemasangan uji. Pemeriksaan biner menemukan kedua assembly pendamping lengkap, keempat font Inter, teks lisensi dan atribusi. Keempat belas berkas dalam vendor/DynamicCyae cocok byte demi byte dengan ZIP masukan, termasuk skrip batch yang tidak dijalankan.

Uji peluncuran terbatas memakai `--no-dock --no-island --keep-taskbar --exit-after 3` mencapai inisialisasi host. Wine mencatat CreateDispatcherQueueController sebagai stub, ARS melaporkan Not implemented (0x80004001) dan keluar sebelum UI muncul. Kode keluar nol pada percobaan itu tidak membuktikan UI berjalan. Pemasangan di Windows 11 dan pengujian antarmuka masih diperlukan.
