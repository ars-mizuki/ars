## 11.0.1

- Dock langsung memulihkan jendela saat diklik, tanpa menunggu animasi. Klik pratinjau selalu menampilkan jendela yang dipilih.
- Tombol kuning (−) meminimalkan satu jendela. Saat sudah diminimalkan, tombol hijau (+) memulihkannya. Tombol merah (×) tetap menutup jendela itu.

## 11.0.0

Pembaruan versi aplikasi, installer dan paket portable untuk rilis ARS 11. Pengaturan dan fitur versi 10.0.1 tetap tersedia.

## 10.0.1

Klik kanan Dynamic Island untuk mengaktifkan atau menonaktifkan Auto-hide. Pengaturan ini juga tersedia di Studio.

Ikon dan label Launcher, ARS Files dan Quick Search di Dock mengikuti desain website ARS.

Sakelar menu klik kanan ARS dapat dipakai saat ikon desktop terlihat maupun tersembunyi. Pilihan Windows 11 dan Classic tetap terpisah.

## 10.0.0

- Tambahkan pilihan klik kanan klasik dan bawaan Windows 11, serta tampilkan Dock saat Search terbuka.
- Tampilkan pantulan untuk aplikasi yang meminta perhatian atau tidak merespons.
- Tambahkan editor teks Dynamic Island di ARS Drop, pratinjau, pengaturan siklus dan warna.
- Gunakan kembali buffer gambar Island dan lewati penggambaran ulang saat ekspresi tidak berubah.
- Perbarui palet ARS Files, gunakan kembali jendela dan tab saat diluncurkan ulang, serta jadikan indeks latar opsional.
- Tambahkan uji registry terisolasi dan pengukuran proses idle di Windows.

## 8.0.1

Layar pembuka Win32 dimulai sebelum inisialisasi shell, dengan pemuatan island secara paralel dan transisi berdasarkan kesiapan UI. Installer mendaftarkan tugas login tanpa jeda bila autostart dipilih.

## 8.0.0

Launcher terpadu, pembukaan saat login, avatar aplikasi pengirim, indikator aktivitas tambahan dan tab Auto-hide untuk Menu Bar.

## 0.7.1

ARS Files memakai antarmuka GPUI asli dan dibuka dari Dock serta Quick Search sebagai aplikasi terpisah. Paket portable harus diekstrak lengkap.

# ARS 0.7.0 · Windows x64

- Mesin daftar berkas dan riwayat baru dengan pengurutan angka alami, filter ekstensi, pola wildcard dan ekspresi reguler.
- Akses dari Dock, Quick Search, hasil folder dan pintasan Start Menu.
- Installer memeriksa jendela ARS Files serta menyiapkan executable sementara sebelum mengganti versi lama.

# ARS 0.6.6 · Windows x64

- ARS melepas pintasan Ctrl+Spasi. Ctrl+Shift+Spasi tetap membuka Aplikasi.
- Tanda ×, − dan + di kiri atas ARS Files selalu terlihat. Tombol membesar saat penunjuk berada di atasnya.

# ARS 0.6.5 · Windows x64

- ARS Files menjadi pilihan utama ikon folder Dock. Windows Explorer tetap tersedia melalui klik kanan dan Win+E.
- Galeri memiliki navigasi dan riwayat sendiri. Operasi Shell dibuka di jendela Explorer terpisah. Tampilan galeri lebih bersih, daftar bergaris selang-seling dan jalur folder ditampilkan di bawah.
- Quick Search langsung menampilkan pintasan mode. Ctrl+1 membuka Aplikasi. Indeks membaca pintasan Start Menu dan peluncuran aplikasi Shell menggunakan identitas item Windows.
- Tombol × pada pratinjau Dock dipertahankan.

# ARS 0.6.4 · Windows x64

- Klik kiri ikon Explorer membuka Windows Explorer atau berpindah ke jendela yang sudah ada. Klik kanan masih menyediakan ARS Files.
- Tombol Windows Explorer di sidebar ARS Files membuka folder aktif secara terpisah.
- Tombol × di setiap pratinjau Dock menargetkan satu jendela. Ukuran kartu menyesuaikan lebar monitor.

# ARS 0.6.3 · Pratinjau Windows x64

- Galeri dan daftar gelap transparan, kontrol jendela terintegrasi, pencarian folder di latar, menu klik kanan dan akses terpisah ke operasi Shell.
- Quick Search dengan efek kaca, pengaturan tombol Windows dan menu desktop saat ikon disembunyikan.
- Pengantar dan ucapan terima kasih pada halaman Tentang.
- Tidak mengubah DynamicCyae.

# ARS 0.6.2 · Pratinjau Windows x64

- Memperbaiki urutan jendela Menu Bar dan DynamicCyae setelah perpindahan fokus. Ruang menu mengikuti posisi dan skala kapsul. Kode island asli tetap utuh.
- Menata ulang pengaturan menjadi ARS Studio, menyederhanakan navigasi, serta menambahkan pintasan ARS Files. Atribusi dan tautan dukungan tetap ada di Tentang.
- Menata ulang Launcher menjadi lima kategori dengan pratinjau tetap. Menambahkan bidang pencarian beraksen dan ikon lebih besar di peluncur aplikasi Dock.
- Menambahkan pengelola berkas Rust dengan sidebar, navigasi riwayat, kolom lokasi, tampilan ikon dan detail. Explorer bawaan tetap tersedia.
- Gunakan installer atau executable portable setelah keluar dari versi lama. Tidak perlu menghapus pengaturan.

# ARS 0.6.1 · Pratinjau Windows x64

Basis pengembangan adalah basis awal 0.6.1 pada commit ea3dd97. Versi kode mengikuti basis untuk menjaga kompatibilitas.

- Menambahkan identitas, logo, ikon multiukuran, metadata PE, direktori data, kunci startup, mutex, dan installer ARS. Menonaktifkan pemutakhiran dari kanal basis awal.
- Mempertahankan DynamicCyae v6_0 dan ARS Launcher tanpa perubahan sumber, menambahkan pilihan mesin Visor dan pengelolaan masa hidup pendamping.
- Menambahkan 16 kategori Settings, termasuk Performa, ARS Drop, Robot Avatar, dan Tentang. Menambahkan kecepatan transisi, ekspor, impor dan reset settings.cfg.
- Mengurangi alokasi layout Dock, membatasi cache ikon lama, menambahkan fallback gambar transparan, dan memindahkan pemeriksaan WLAN serta Recycle Bin dari thread UI ke satu worker.
- Menambahkan pilihan awal ARS Drop, jendela berbagi berkas dengan QR, persetujuan pengirim, kemajuan dan pembatalan. Mempertahankan alur kirim langsung Visor.
- Menyematkan Inter dan lisensi. Proses pemulihan taskbar memakai executable yang sama. ARS membatalkan penyembunyian taskbar jika guard gagal diluncurkan.
- Menyediakan skrip pengukuran, build silang MinGW, installer NSIS dan workflow Windows MSVC/Inno Setup.
