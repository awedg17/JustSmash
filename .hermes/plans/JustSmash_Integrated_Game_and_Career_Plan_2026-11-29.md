# JUST SMASH — Rencana Implementasi Terpadu

> Arsip R2. Untuk eksekusi gunakan [runbook R3](2026-11-30_JustSmash_R3_Runbook_Eksekusi.md), [koreksi R3](JustSmash_Correction_Plan_R3_2026-11-30.md) dan [master asli](JustSmash_Master_Asli_2026-11-29.md). Instruksi lama tentang tema, tribun, tes input native serta rilis tidak berlaku.

**Tanggal:** 29 November 2026 (Asia/Jakarta)  
**Revisi 2:** Olimpiade, BWF World Tour/Finals/World Championships dan Thomas Cup menjadi scope aktif; simulasi tanggal dapat dihentikan manual. Dunia diperluas ke 48 negara/NOC dan 800 atlet.  
**Tujuan:** satu game badminton Android yang nyaman dimainkan, dengan atlet natural, pertandingan yang terbaca, UI untuk layar kecil, dan karier tunggal yang benar-benar berjalan sampai peringkat dunia nomor satu.  
**Untuk:** coding agent/integrator proyek `awedg17/JustSmash`.  
**Status:** spesifikasi implementasi dan keputusan desain baru atas permintaan pemilik; bukan patch yang telah dijalankan, bukan APK yang telah diuji, dan bukan klaim bahwa angka balancing sudah terbukti enak dimainkan.

## 0. Cara memakai dokumen ini

Gabungkan pekerjaan gameplay, aset, animasi, arena, UI, penyimpanan, dan karier dalam satu sasaran akhir. Urutan internal mengikuti dependensi; jangan berhenti setelah mengganti warna, mengimpor FBX, atau menyelesaikan satu turnamen demo. Jangan meminta pemilik memeriksa setiap tombol atau satu pose. Agent mengerjakan implementasi, inspeksi, dan perbaikan sampai pengalaman terintegrasi siap direview.

Semua angka bertanda **keputusan v1** di bawah adalah pilihan desain game yang kini ditetapkan untuk implementasi. Angka itu bukan aturan resmi BWF atau hasil playtest. Jika pengujian menunjukkan masalah konkret, ubah konfigurasi yang relevan, catat sebab dan dampaknya; jangan membuka ulang seluruh desain atau mengubah batas yang sudah dikunci pemilik.

### 0.1 Dasar sumber dan batas audit

Source yang benar-benar dibaca adalah `origin/main` commit **`e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f`**, tanggal 24 November 2026, 18:15 WIB. Repo dapat diambil melalui Git; tampilan GitHub pada mesin pencarian tidak dapat dibuka. Tidak ada runtime atau device test yang dilakukan dalam penyusunan plan ini.

Dokumen yang ditelaah: `docs/01_GDD.md`, `PRD.md`, `05_DECISION_REGISTER.md`, `DESIGN.md`, `UI_REFERENSI.md`, `ARCHITECTURE.md`, `02_ROADMAP.md`, `04_LEGAL_AND_ASSETS.md`, bagian terkait `TESTING.md`/`ERROR_LOG.md`/`SESSION_HANDOFF.md`, `Brain/Scope-D064.md`, dan plan overhaul lama. Source UI, pertandingan, animasi, arena, persistence, tes, serta manifest package juga dibaca. Screenshot Home/Rally dan referensi visual pemilik diperiksa kembali; video lama bukan bukti kondisi APK terbaru.

**Temuan penting:** riset dan implementasi karier pernah dilakukan, kemudian dicabut. `ARCHITECTURE.md` masih mencatat CareerStore, world/calendar/ranking, progression, finance, life, archive, migrasi sampai schema 5, dan hasil pengujian historis. Kode Career tidak ada dalam published HEAD. Backup `.backups/remove-career_20261115_010535/` disebut dokumen tetapi tidak ditemukan sebagai file terlacak dalam HEAD ini. Jadi jangan menyatakan "belum pernah dibuat" atau "backup pasti tersedia".

Keputusan percakapan yang lebih baru memulihkan Career: tunggal dahulu, multi-slot, avatar kosmetik, kalender/season, bracket, ranking, hasil/hadiah, latihan dan peningkatan atlet, jalur lokal hingga dunia. Sponsor, kehidupan, pensiun, serta Career Ganda masih ditunda. Permintaan sekarang menggabungkan seluruh plan tersebut dan memberi mandat untuk menetapkan bagian yang belum jelas. Header historis `no-career`/`zero-crowd` bukan keputusan desain terkini.

### 0.2 Matriks keputusan yang berlaku

| Area | Ketetapan yang dibawa ke implementasi |
|---|---|
| Platform | Android, offline, landscape, single-player; minimum perangkat RAM 4 GB, target 30 FPS. Ukuran keseluruhan game terpasang + aset/data skenario uji maksimal 1 GB; bukan sekadar APK. |
| Biaya | Rp 0. Gunakan Quaternius Standard dan aset/font yang jelas hak penggunaannya. Tidak membeli paket Pro/Source, layanan, atau aset pengganti. |
| Core rules | Official 15: best-of-three, target 15, deuce 14, cap 21, ganti sisi pada game penentuan saat pemimpin mencapai 8. Quick 16 tetap dibuang. |
| Input | Analog kiri untuk gerak sekaligus arah enam sektor; lima teknik, backhand otomatis; tanpa aim assist/preview lintasan. Teknik tap tetap segera; jump hold-swipe dan servis hold-release tetap. |
| Grade | D-049 tetap: Timing/Contact 50:50; batas 85/65/40. Jangan mengubah ini diam-diam saat mengganti animasi. |
| Stamina pertandingan | D-050 tetap: sekitar 30 poin berkurang dalam rally lob 30 detik; gerak/berjalan/lari tidak menguras stamina; recovery antargame terbatas. Tidak menambah regenerasi pasif saat rally. |
| Arena dan crowd | Latihan memakai GOR pada gambar pertama: tribun sederhana di ujung jauh. Pada pertandingan Exhibition dan Career, penonton lebih dekat ke lapangan daripada di Latihan dan menempati minimal dua tribun berbeda. Tempatkan wasit yang terlihat di kursi dekat net, papan sponsor fiktif di samping lapangan, serta kursi atau meja atlet dengan tas olahraga di atasnya. Tas hanya dekorasi statis: tanpa animasi, angin, getaran, fisika atau interaksi. Semua properti di luar area permainan. |
| Arena | GOR beberapa lapangan; sisi kiri-kanan berisi lapangan dekoratif. Lapangan utama dan physics yang sudah benar dipertahankan. |
| Character | Quaternius sebagai sumber terpilih; sportswear dan animasi badminton tetap pekerjaan nyata, bukan dianggap sudah disediakan ZIP. |
| Career aktif | Tunggal putra, satu atlet per slot, beberapa slot independen, avatar kosmetik, kompetisi/ranking/latihan/progres/rekam jejak sampai dunia nomor 1; BWF World Tour dan Finals, World Championships, Olimpiade, serta seleksi tim nasional dan Thomas Cup. |
| Doubles | Exhibition ganda putra dipertahankan dan ikut regresi; pengembangan khusus Career Ganda tidak ikut scope aktif. |
| Audio | Impact raket, langkah, gesekan sepatu, ruang indoor dan crowd ringan. Tidak menambah musik atau komentator. Penyiar tidak menjadi blocker. |
| Pengujian perangkat | Target tetap mobile. Batas PC-only sebelumnya tidak otomatis menjadi izin mengakses HP. Selesaikan seluruh validasi yang diizinkan dan pisahkan hasil Android nyata yang belum diuji. |

Perbaiki tiga konflik prompt lama: (1) gerak tidak diberi biaya stamina baru; (2) crowd tidak dihapus total; (3) karakter baru tidak boleh menunda hit sampai backswing selesai. Tidak mereset save, menimpa kerja lokal, menghapus mode ganda, atau melakukan push/release hanya karena plan ini dibuat.

### 0.3 Riset yang sudah ada dan keputusan penutupnya

| Topik | Bukti/keadaan | Keputusan dalam plan ini |
|---|---|---|
| Sistem 15 poin | GDD dan sumber PBSI mencatat transisi mulai 4 Januari 2027. | Career mulai 4 Januari 2027; Official 15 tetap default. Classic 21 baru dapat dipilih untuk event belum dimulai setelah kalender slot mencapai 2028. |
| Ranking | Dokumen menyebut best 10/52 minggu; PDF BWF yang ditautkan beredisi 2018. | Gunakan mekanisme ledger best 10/364 hari; tabel poin game fiktif ditetapkan di §3, jangan menyebutnya tabel BWF 2026. |
| Start umur/jalur | Masih PROPOSED dalam GDD. | Pilihan dan umur game ditetapkan di §3; tidak diklaim batas universal atlet profesional dunia nyata. |
| Entry/qualifying | Riwayat implementasi menyatakan belum lengkap. | Ada deadline, jalur lisensi kualifikasi, main draw, qualifier, reserve, dan alasan penolakan yang eksplisit. |
| Simulasi dunia | Sekitar 1000 atlet masih usulan. | Baseline 800 atlet pada 48 negara/NOC; uji beban 1024. Tidak membuat 800 GameObject. |
| Quaternius | Free Standard yang pernah diaudit hanya Superhero male/female. | Adaptasi proporsi dan outfit dari file yang benar-benar tersedia. Tidak menjanjikan Regular/Teen gratis. |
| Audio | Katalog 57 kategori sebagian berdasarkan metadata/inferensi; listening belum seluruhnya terbukti. | Prioritaskan event audio inti dan dengarkan hasil nyata; jangan jadikan 57 angka sebagai syarat mengunduh 57 file. |
| Referensi UI | Sebagian referensi berasal dari konsol; docs sendiri mengakui belum membuktikan ergonomi Android. | Tentukan layout menurut dp, jangkauan ibu jari, dan data yang dibutuhkan; jangan mengecilkan dashboard konsol. |

## 1. Arah visual dan batas kepadatan layar

### 1.1 Identitas

Identitas Just Smash: GOR badminton, lapangan hijau, atlet stylized yang proporsinya manusia, kostum olahraga, tipografi tegas namun mudah dibaca. Pertahankan akar biru/kuning yang telah dipilih, dengan saturasi panel besar lebih tenang. Referensi foto pemilik dipakai untuk kesederhanaan siluet crowd dan fokus pada atlet; tidak menyalin kepala besar, toko, hadiah, atau tata letak portrait game sepak bola itu.

**Token v1:** background/menu navy `#142536`, surface `#203B50`, teks utama `#F3F4EE`, teks sekunder `#B8C5CC`, aksen aksi `#E8C85B`. Lapangan mempertahankan material hijau yang sudah benar. Warna gagal/sukses selalu disertai teks atau ikon, bukan warna saja. Terapkan contrast test pada pasangan nyata, bukan menganggap hex ini otomatis lolos.

Gunakan dua keluarga font: **Anton existing hanya logo/judul pendek**, **Inter Regular/SemiBold untuk isi, nama, tombol dan skor tabular**. Tambahkan file font statis yang diperlukan beserta OFL; jangan mengambil font melalui CDN saat runtime. Tidak menambah Barlow sebagai font ketiga. Angka skor memiliki lebar sel tetap agar panel tidak bergeser dari 9 ke 10.

### 1.2 Ukuran mobile

| Elemen | Baseline desain v1 |
|---|---|
| Area uji terkecil | Safe content kira-kira 640×360 dp landscape; lanjutkan ke 16:9/18:9/20:9, notch kedua sisi dan skala teks 130%. |
| Tombol menu | Target sentuh minimal 48×48 dp, jarak antartarget sekitar 8 dp. |
| Tombol pukulan/jump | Diameter/tinggi 56–64 dp; bisa diperbesar pengguna tanpa overlap. |
| Joystick | Ukuran 104–120 dp sebagai awal; pengaturan ukuran dan preset posisi. |
| Teks isi | Baseline 16 sp-equivalent, label sekunder 14 sp-equivalent; jangan auto-shrink terus sampai muat. |
| Header/CTA | Header sekitar 44–48 dp; CTA 48–56 dp. Informasi sekunder yang tidak muat dipindahkan ke detail. |
| Career rail | Lebar 72 dp, empat tujuan berlabel; hilang selama pertandingan. |

`CanvasScale=min(width/1280,height/720)` tidak menjamin ukuran fisik. Ukur `resolvedPixels / AndroidDisplayMetrics.density` untuk dp. Untuk skala teks, perhitungkan font scale/platform setting secara terpisah. Jangan memakai `Screen.dpi` sebagai satu-satunya sumber density; nilainya bisa tidak andal. Pada layout test dapat diinjeksi density yang diketahui; pada device rekam density aktual.

UI harus reflow, memakai scroll satu arah, atau mengurangi detail yang sedang terbuka ketika ruang berkurang. Bukan mengecilkan semua panel secara seragam. Cek juga 320 dp tinggi sebagai uji sempit, dengan detail panjang dapat discroll.

### 1.3 Aturan komposisi

- Satu layar memiliki satu aksi utama yang paling menonjol. Navigasi sekunder tidak memakai aksen kuning yang sama besar.
- Beranda Career: satu kegiatan berikutnya, satu baris peringkat/kondisi, maksimal satu kabar relevan. Tidak menampilkan uang, prestige, sponsor, statistik 7 kolom, atau seluruh kalender sekaligus.
- Satu kolom konten utama pada area sempit. Portrait atlet boleh berdampingan hanya saat masih ada ruang sentuh dan teks yang cukup.
- Bracket tampil per ronde, maksimal sekitar 4 fixture terlihat; tidak memaksa pohon 32 peserta masuk satu layar.
- Tombol punya label tindakan: `Daftar`, `Mainkan perempat final`, `Lanjutkan pertandingan`, `Simpan & keluar`. Hindari `OK`/`Main` untuk seluruh konteks.
- Semua label utama berbahasa Indonesia. Istilah badminton seperti smash/drop/lift tetap boleh. Tidak ada paragraf ALL CAPS, icon-only tanpa label untuk navigasi utama, panel diagonal di setiap layar, shadow berlapis, atau ticker dekoratif.
- Transisi menu 150–220 ms, dapat dipercepat/dinonaktifkan. Tidak memakai cutscene wajib atau animasi menu lama setiap kembali dari detail.

### 1.4 Target visual yang disetujui pemilik

Pada revisi ini pemilik menyetujui dua mockup: gameplay rally dan Career saat simulasi kalender. Gunakan sebagai acuan arah visual: atlet pria stylized dari basis Quaternius Standard, tubuh lean atletis, rambut hitam pendek, wajah dengan mata/alis/hidung yang terbaca, jersey navy dengan aksen kuning pada bahu, shorts navy, kaus kaki putih dan sepatu court putih. Pertahankan lunge dengan lutut tertekuk dan lengan bebas untuk keseimbangan. Referensi asli: `%APPDATA%/Hermes/composer-images/image_1b0a87.png` (Latihan) dan `image_699db7.png` di folder yang sama (susunan Career). Gambar kedua hanya acuan susunan Beranda Career: header atas, navigasi Beranda/Turnamen/Atlet/Peringkat di kiri, preview atlet di tengah, panel kegiatan atau simulasi beserta aksi utama di kanan. Pertahankan warna, tipografi, ikon dan gaya komponen Career yang sekarang; jangan menyalin tema gambar. Pada layar sempit, kecilkan preview sebelum mengorbankan tanggal atau tombol Hentikan.

Persetujuan ini mengunci arah model, pakaian, warna kostum, arena Latihan dan susunan UI Career, bukan tema UI baru; bukan menyatakan mesh, rig, animasi, perhitungan dp atau performa sudah diterapkan. Ukuran dan garis lapangan tetap dari geometry/config, bukan ditelusuri dari gambar generatif. Ukur touch targets pada runtime; geser framing/kontrol jika menutup garis legal. Mockup adalah simulasi target yang diberi label, bukan screenshot APK atau bukti animasi berjalan mulus. Jangan memakai gambar mockup sebagai latar statis untuk mengaku implementasi 3D selesai.

## 2. Navigasi, layar, dan perilaku UI

### 2.1 Struktur Home

Home memiliki tiga tujuan: **Karier**, **Tanding cepat**, **Latihan bebas**. Pengaturan berada pada tombol kecil yang tetap memenuhi target sentuh; Kredit berada di dalam Pengaturan. Karier berubah menjadi `Mulai karier` atau `Lanjutkan karier` berdasarkan slot aktif.

Jika ada pertandingan tertunda, tampilkan baris resume jelas dengan asalnya, misalnya `Lanjutkan karier — semifinal 1–0` atau `Lanjutkan tanding cepat`. Baris ini mengambil posisi utama tanpa menghilangkan tiga tujuan. Jangan meminta pengguna membuat pertandingan baru dahulu agar tombol Muat tersedia. Resume Career membuka sesi yang tepat, bukan membuat match baru dengan lawan default.

### 2.2 Empat tujuan Career

| Tujuan | Isi tetap | Detail yang dibuka saat perlu |
|---|---|---|
| Beranda | Tanggal, aksi berikutnya, nama event/ronde/lawan, status kondisi singkat | Hasil terakhir atau kabar terkait pemain. |
| Turnamen | Daftar agenda; tanggal, tingkat, status entry; filter `Bisa diikuti`, `Terdaftar`, `Semua` | Syarat, deadline, peserta, hadiah, bracket per ronde. |
| Atlet | Identitas; lima atribut nilai/cap; poin tersedia | Program latihan, tujuh subskill Teknik, kosmetik, ganti gaya, rekam jejak. |
| Peringkat | Domestik/Dunia; baris pemain dipin dan pemain di sekitarnya | Top 10, rincian 10 hasil pembentuk poin, poin yang kedaluwarsa. |

Turnamen menambahkan filter jenis `Tur`, `Kejuaraan`, `Tim nasional` tanpa menambah tab utama. Road to Olympics, Race to Finals, pemanggilan tim dan detail Thomas dibuka dari agenda yang relevan; Beranda hanya menyorot satu kebutuhan berikutnya.

Scroll position dan filter dipertahankan ketika kembali dari detail. Calendar menggunakan agenda vertikal, bukan grid 31 kotak kecil. Jangan menambahkan tab Sponsor/Kehidupan/Partner/Pensiun yang belum aktif atau tombol `Coming soon`.

### 2.3 Pembuatan Career

Tiga langkah pendek dengan Kembali yang tidak menghapus isian:

1. **Identitas:** nama tampilan, negara dari daftar berlabel/search bila panjang, umur dan jalur awal. Nama bukan ID save.
2. **Atlet:** preset wajah/rambut/kulit/kostum lalu gaya bermain. Cap lima atribut terlihat; detail Teknik dibuka untuk melihat subcap.
3. **Mulai:** ringkasan aturan, tanggal, turnamen/kegiatan awal, tombol `Buat karier`. Tidak perlu memilih sponsor, kontrak, atau seluruh jadwal setahun.

Sediakan multi-slot dengan ID opaque. UI menampilkan 3 slot pertama dan daftar scroll untuk tambahan; tidak membatasi jumlah total hanya karena layar menampilkan 3 baris. Ubah nama/hapus berada pada tindakan sekunder; menghapus slot memerlukan konfirmasi yang menyebut atlet/slot yang benar. Jangan membuat slot baru setiap kali tombol Lanjut ditekan.

Langkah Atlet mempunyai subpanel bergantian **Penampilan** dan **Gaya bermain**; jangan menampilkan seluruh rambut/warna/baju, lima cap dan tujuh subcap serentak. Negara dipilih saat membuat Career dan terkunci untuk slot v1, karena mengubah negara dapat memengaruhi eligibility; bukan pilihan kosmetik yang bebas diubah di tengah turnamen.

### 2.4 CTA Beranda sesuai state

| Keadaan | Aksi utama dan perilaku |
|---|---|
| Match tersimpan belum selesai | `Lanjutkan pertandingan`; restore snapshot + identitas + aturan, waktu belum berjalan sampai pengguna siap. |
| Belum memilih event | `Pilih turnamen`; buka daftar yang benar-benar eligible. |
| Sudah mendaftar; deadline belum lewat | `Lanjut ke pengumuman peserta`; berhenti di tanggal terdekat yang memerlukan keputusan. |
| Diterima; pertandingan belum tiba | `Lanjut ke hari pertandingan`; jelaskan berapa hari lewat dan kegiatan terjadwal yang terkena. |
| Ronde siap | `Mainkan [nama ronde]`; satu layar persiapan lawan lalu mulai. |
| Simulasi tanggal berjalan | Tanggal committed + strip 5 tanggal; tombol `Hentikan` selalu terlihat. |
| Stop sedang diselesaikan | `Menghentikan…` / `Menuntaskan [tanggal]…`; tidak memulai tanggal berikut. |
| Berhenti manual | `Lanjutkan simulasi`; pengguna bisa mengatur agenda terlebih dahulu. |
| Pemanggilan tim/kuota diterima | Tampilkan status dan tindakan `Lihat pemanggilan`/`Konfirmasi keikutsertaan`; jangan auto-accept. |
| Sedang menunggu hasil save | `Menyimpan…`; cegah klik yang menggandakan transaksi, UI tetap hidup. |
| Gagal menyimpan | `Coba simpan lagi`; pesan tetap ada ketika pindah halaman. Jangan menampilkan status tersimpan. |
| Gugur/menang turnamen | `Lihat hasil turnamen`, lalu kembali ke jadwal. Gugur tidak menutup karier. |

### 2.5 Tanding cepat, latihan, jeda, dan hasil

- Tanding cepat: satu layar memilih Tunggal/Ganda, kesulitan, bantuan gerak, dengan ringkasan aturan. Pertahankan semua mode yang sudah ada. Tekan `Mulai pertandingan` sekali; Warmup/Ready boleh berupa state internal tanpa tiga klik berulang.
- Latihan bebas: pelajari servis, gerak, lima pukulan dan jump. Tidak memajukan kalender dan tidak memberi poin Career. Petunjuk bertahap dapat dilewati. `Coba kontrol` dari Settings memakai sesi terisolasi dan kembali ke Settings tanpa mengubah Career.
- Pause Exhibition: Lanjutkan; Pengaturan; Simpan & keluar. Muat/Ulangi berada pada aksi sekunder dan memberi peringatan hanya jika mengganti progres aktif.
- Pause Career: Lanjutkan; Pengaturan; Simpan & keluar; Menyerah sebagai tindakan sekunder dengan akibat jelas. Tidak ada Rematch yang menulis ulang bracket atau reward.
- Hasil Exhibition: menang/kalah jelas, skor tiap game, Tanding ulang, Home.
- Hasil Career: hasil+skor game, ronde berikut/gugur, hadiah/poin yang sudah committed, CTA Lanjutkan karier. Perubahan ranking baru disebut final setelah proses ranking berjalan; sebelum itu tulis `Poin diperoleh`/`Peringkat diperbarui Senin`.
- Antargame: satu layar ringkas skor dan sisa stamina, satu tombol Lanjut. Change-ends berjalan pada transisi yang sama. Window challenge yang memang eligible tetap diberi kesempatan dan tidak terlewati otomatis.
- Android Back: tutup dialog dahulu; detail→parent dengan konteks sama; Settings→asal; Playing→Pause; Pause→match; root→konfirmasi keluar bila relevan. Background tidak otomatis me-resume match.

### 2.6 HUD pertandingan dan pengaturan kontrol

HUD hanya memuat dua nama+skor, marker servis, games won, bar stamina tipis, Pause, joystick, lima teknik dan Jump. Nama event/ronde besar tampil pada persiapan/hasil, bukan memenuhi rally. Panel arena memakai sumber skor yang sama tetapi ukurannya sekunder. Status seperti grade/debug tidak menjadi teks permanen di tengah lapangan.

Semua teknik tetap tersedia dan posisinya stabil. Konteks servis boleh mengganti label/guide area teknik sesuai mekanik existing, tanpa tombol berteleport selama rally. Jump guide hanya muncul saat hold aktif. Jangkauan sentuh tidak boleh menutupi garis legal, pemain, dan area kok kritis; kamera harus memperhitungkan area UI yang dicadangkan.

Settings dibagi tiga: **Kontrol**, **Pertandingan**, **Audio & Tampilan**. Kontrol berisi Manual/Bantuan gerak, Tetap/Mengikuti jari, sensitivitas gerak, dead zone, ukuran kontrol, preset posisi, reset, serta Coba kontrol. Mode bantuan dijelaskan dengan kalimat pendek; pemain tetap menentukan pukulan dan arahnya.

**Sensitivitas v1:** slider 0.5–1.5, default 0.8; dead zone 0.12, rentang 0.05–0.25. Kurva `m = Clamp01((rawMagnitude-deadZone)/(1-deadZone)); response=Pow(m,2-sensitivity)`. Hasil memengaruhi respons magnitude gerak, tidak max speed atau jangkauan. Arah enam sektor tetap membaca arah analog asli melalui jalur aim terpisah. Preferensi ditulis saat drag selesai/keluar, tidak menulis file pada setiap piksel slider.

Update aim hanya bila magnitude melewati `deadZone+0.03`; pertahankan arah valid terakhir bila turun di bawah `deadZone`. Histeresis ini mencegah aim bergeser karena noise jari di pusat, tanpa mengganti enam sektor arah. Sesi baru memakai arah netral baseline yang sudah ditetapkan game, bukan nilai acak dari pointer lain.

Implementasikan **Coba kontrol sebagai preview input dengan dummy terisolasi**. Jangan memanggil `EnterTraining()` existing terhadap session aktif, karena fungsi itu membersihkan Match/replay/flow. Sesi paused, RNG, pending receipt dan replay Career tetap utuh; preview tidak menulis hasil/kalender.

### 2.7 Dua bug UI yang wajib ditutup

1. `OnApplicationPause(true)` sekarang menyimpan lalu membuka Pause; `OpenUi()` menghapus `menuNotice`. Dengan alur itu error autosave dapat hilang. Buat `SaveStatusModel` terpisah dari route; kesalahan tetap terlihat sampai save berhasil atau pengguna memahami statusnya. Ini temuan alur kode, bukan klaim reproduksi Android.
2. `UiPointerDown()`/gerakan input menulis satu `menuPoint` global, dan `UiPointerUp()` memakainya untuk commit. Ganti dengan ownership per-pointer; jari kedua tidak boleh mengubah posisi release atau keputusan klik jari pertama. Menu commit-on-release; pukulan tetap on-down segera.

## 3. Sistem Career yang ditetapkan

### 3.1 Lingkup lengkap yang aktif

Karier aktif harus menyediakan loop **buat atlet → pilih event → daftar/kualifikasi → pertandingan → hasil dan hadiah → ranking → latihan/upgrade → event berikutnya → dunia nomor 1**. Satu turnamen pertama hanyalah checkpoint internal. Tidak cukup mengganti label Exhibition menjadi Career atau memakai counter kemenangan tanpa kalender, peserta, ranking dan save.

Yang ditunda tetap mempunyai kontrak dalam §3.12, tanpa muncul sebagai menu kosong: sponsor/kontrak, coach/kehidupan, pensiun, Career Ganda yang dikendalikan pemain, dan kompetisi multinegara selain Olimpiade/Thomas Cup. Olimpiade dan Thomas Cup sekarang aktif sesuai instruksi terbaru pemilik; nomor ganda rekan satu tim Thomas disimulasikan tanpa membuka Career Ganda pemain. Rekam jejak, gelar dan riwayat pemain sudah tersedia sekarang walaupun tombol pensiun belum aktif.

### 3.2 Kalender, dunia, dan awal karier

- Tanggal awal slot: **4 Januari 2027**. Musim memakai tahun Gregorian, 1 Januari–31 Desember, termasuk tahun kabisat. Jangan lagi menghitung season dengan interval 364 hari; 364 hari tetap dapat menjadi window rolling ranking. Simpan ordinal hari dari epoch agar aturan tanggal konsisten. Peralihan 2028 untuk Classic 21 memakai tahun tanggal sebenarnya; aturan sebuah match tetap dibekukan sampai selesai.
- Tidak ada penantian dunia nyata. Satu sesi latihan/istirahat memajukan satu hari virtual. `Lanjut ke agenda berikutnya` menjalankan tick tanggal bertahap yang terlihat dan bisa dihentikan manual. Tombol Hentikan selalu tersedia selama running; auto-stop juga berlaku untuk keputusan pengguna, match siap, background atau gagal save. Kontrak lengkap di §3.14.
- Baseline dunia **800 atlet aktif termasuk pemain pada 48 negara/NOC**; NPC berupa data. Alokasi awal: 48 atlet di negara pemain +16 pada masing-masing 47 negara lain =800. Uji beban 1024. Terdapat 96 atlet junior global sebagai subset, bukan tambahan; jalur Pembinaan menjamin sedikitnya 8 junior eligible di negara pemain. Populasi diisi deterministik berdasarkan seed. Perluasan ini menyediakan cukup NOC untuk kuota Olimpiade dan membuat kualifikasi 24 tim Thomas benar-benar mempunyai seleksi.
- Katalog 48 negara/NOC: IDN, MYS, SGP, THA, VNM, PHL, CHN, JPN, KOR, IND, DNK, SWE, FIN, GBR, FRA, DEU, ESP, NLD, USA, CAN, BRA, EGY, AUS, NZL, TPE, HKG, PAK, BGD, SRI, NEP, KHM, LAO, ITA, BEL, CHE, AUT, POL, CZE, IRL, TUR, MEX, PER, ARG, CHL, ZAF, NGA, KEN, FIJ. Pakai ID internal stabil dengan mapping kode federasi/NOC terpisah; nama dilokalkan dan dikelompokkan ke lima konfederasi. Default Indonesia dapat diganti. Ini kurasi dunia game, bukan klaim daftar seluruh anggota BWF atau tingkat kekuatan negara.
- Negara tidak memberi bonus atribut, diskon training, atau batas kemenangan. Distribusi talenta sirkuit awal memakai kurva yang sama bagi semua pilihan negara. Identitas atlet fiktif ditulis konsisten; jangan membuat plesetan atlet nyata yang penampilannya juga meniru.
- Simulasikan 52 minggu pramusim untuk menghasilkan hasil dan ranking NPC yang dapat dijelaskan. Pemain baru tidak diberi gelar atau poin hasil palsu. Hasil NPC ditandai sebagai hasil simulasi dunia fiktif, bukan kejadian badminton nyata.
- Pertahankan identitas/style tiap lawan di sepanjang karier; jangan mengganti nama lawan setiap loading. Minimal 8 lawan awal mempunyai profil dan kebiasaan bermain yang ditulis sengaja agar perjalanan memiliki kontinuitas.

**Generator NPC v1:** bagi 799 NPC awal menjadi 96 junior, 256 regional, 240 nasional, 144 internasional, dan 63 elite. Jika pemain memilih junior, gunakan 95 NPC junior dan 257 regional agar jumlah junior termasuk pemain tetap 96. Rentang stat awal tiap kelompok berturut-turut 55–75, 60–76, 72–84, 80–91, dan 90–98; generate empat atribut fisik serta tujuh subskill dengan seed tetap, lalu batasi setiap nilai pada cap gaya. Umur NPC junior 13–18; NPC senior 19–35. Alokasikan kelompok secara berimbang antarnegara sambil memenuhi minimum populasi di atas, tanpa modifier kemampuan berdasarkan negara. NPC nasional ke atas membawa akses qualifying nasional sebagai latar; NPC internasional/elite juga membawa akses qualifying internasional. Ranking tetap dibentuk hasil pramusim, bukan angka ranking yang dikarang. Kemampuan awal dipertahankan selama simulasi pramusim agar rentang itu tetap menggambarkan awal slot.

Sesudah slot dimulai, NPC memperoleh SP match dengan aturan yang sama. Pada Senin, NPC membelanjakan SP pada nilai dengan rasio nilai/cap terendah; tie-break memakai urutan target gaya yang tetap. Pada minggu tanpa event terdaftar, NPC menjadwalkan satu latihan Normal jika fatigue <40; selain itu Istirahat. Gunakan transaksi/biaya/fatigue yang sama dengan pemain, tanpa bonus tersembunyi. Pada akhir musim, NPC berumur ≥40 keluar setelah semua match pending diselesaikan; pengganti berasal dari negara yang sama, umur 17–19, rentang stat 60–76, ID baru, dan akses lokal. Pertahankan jumlah total 800 serta riwayat NPC lama. Aturan pergantian NPC ini tidak memaksa atlet pengguna pensiun dan tidak membuka menu pensiun yang masih ditunda.

| Jalur awal | Umur game yang tersedia | Akses awal |
|---|---|---|
| Pembinaan | 13–18 | Sirkuit junior/lokal; belum berperingkat dunia. |
| Sirkuit lokal | 17–40; default 18 | Local Open senior; belum berperingkat dunia. |
| Kualifikasi nasional | 18–40 | Lisensi ikut qualifying nasional; tidak mendapat gelar/ranking dunia otomatis. |

Semua jalur memakai baseline atribut 70. Perbedaan jalur adalah konteks dan akses awal, bukan peningkatan stat tersembunyi. Umur tidak membuat biaya upgrade lebih mahal. Ini pilihan desain, bukan klaim batas umur legal universal untuk berkarier di badminton.

Junior eligible jika `gameYear - birthYear < 19`. Junior punya ledger terpisah; saat age-out, hasil tetap ada di arsip, poin junior tidak ditransfer menjadi poin senior. Prestasi yang sudah memberi akses kualifikasi tetap menjadi sertifikat akses, sehingga perpindahan kategori tidak membuat pemain buntu. Pemain junior dapat mengikuti jalur open senior yang sudah memenuhi aksesnya; tidak harus menunggu umur tertentu hanya untuk melanjutkan progres game.

### 3.3 Tingkat kompetisi, hadiah, dan jalur masuk

Sesuai permintaan terbaru, gunakan nama kategori **BWF World Tour**, **BWF World Tour Finals**, **BWF World Championships**, **Olimpiade**, dan **Thomas Cup** pada Career. Pakai identitas visual Just Smash dan ikon olahraga sederhana pada prototipe; penambahan nama kompetisi tidak berarti game telah berlisensi resmi. Nama atlet tetap fiktif. Format dan ketentuan baru berada di §3.13 dan menggantikan tabel event elite lama.

| Tingkat | Main draw | Akses/seleksi | Domain poin | Poin juara | Kredit juara |
|---|---:|---|---|---:|---:|
| Local Open | 8 | Terbuka; event junior/senior sesuai kategori | Domestik atau junior | 100 | 1.000 |
| National Circuit | 16 | 12 main berdasarkan ranking pendaftar +4 qualifier dari 8 | Domestik | 500 | 5.000 |
| International Open / BWF feeder | 16 | 8 main berdasarkan ranking dunia +8 qualifier dari 16 | Dunia | 2.000 | 20.000 |
| BWF World Tour, Finals, Worlds | Sesuai edisi | Akses/ranking/grup/qualifying sesuai §3.13 | Dunia dan Race yang relevan | §3.13 | §3.13 |
| Olimpiade | 38 tunggal | Kuota NOC dan ledger kualifikasi khusus | Dunia; medal archive | §3.13 | §3.13 |
| Thomas Cup | 24 negara | Negara lolos, seleksi skuad dan lineup | Tim terpisah dari hasil individu | §3.13 | §3.13 |

`Kredit` adalah uang game yang diperoleh dari hasil, tidak bisa dibeli dengan uang asli. Tidak ada biaya masuk atau perjalanan wajib yang membuat pemain miskin terjebak. Hadiah kualifikasi yang gagal: tidak mendapat poin turnamen/prize, tetapi match sah yang dimainkan tetap memberi SP sesuai aturan.

**Akses yang bertahan:**

1. Qualifying nasional terbuka setelah satu final Local Open **atau** peringkat domestik≤16. Jalur awal Kualifikasi nasional sudah membawa akses ini.
2. Qualifying internasional terbuka setelah satu final National Circuit **atau** peringkat domestik≤8.
3. Sertifikat akses nasional/internasional tidak kedaluwarsa ketika poin ranking habis. Pemain yang jatuh dari ranking bisa membangun ulang melalui International Open.
4. Overall tidak pernah menjadi syarat entry. Atlet yang statnya rendah tetapi prestasinya layak tetap boleh masuk dan mencoba menang.
5. Nomor 1 dunia adalah pencapaian; karier berlanjut untuk mempertahankan ranking dan gelar. Tidak ada layar tamat otomatis saat mencapai nomor 1.

Semua syarat ranking membutuhkan ranking valid dengan poin>0. `Unranked` tidak boleh diwakili 0 lalu lolos pemeriksaan `rank<=16`. Gunakan status unranked eksplisit. Hindari kelaparan entry: Local Open membuat draw 8 tambahan bila pendaftar melebihi kapasitas, dengan ID event berbeda. Qualifying nasional 8 slot mengalokasikan 4 slot menurut ranking dan 4 slot untuk pemegang akses yang belum berperingkat menurut urutan tunggu. Qualifying internasional 16 slot mengalokasikan 12 menurut ranking dan 4 untuk eligible unranked/finalis domestik yang paling lama menunggu. Slot cadangan yang tidak terisi boleh dialihkan; bukan mengurangi jalur kembali bagi pemain yang poinnya habis. Daftar tunggu dan waktu request tersimpan.

**Profil domestik Local/National — poin dan prize hanya berdasarkan posisi akhir, sekali per event:** juara 100%, finalis 60%, semifinal 35%, perempat final 18%, babak 16 besar 8%, babak 32 besar 4%. Pembulatan ke integer terdekat dengan aturan yang sama dalam seluruh aplikasi. Tidak menjumlahkan hadiah setiap ronde sebagai hadiah penempatan terpisah. Contoh National Circuit: 500/300/175/90/40 poin. International feeder dan kompetisi baru memakai profil InternationalV2 pada §3.13. Satu event menyimpan `rewardProfileId` agar migrasi tidak menghitung ulang hadiah historis. Semua tabel ini aturan balancing Just Smash, bukan tabel BWF.

### 3.4 Jadwal dan pendaftaran

Local/junior, National dan International feeder tetap tersedia melalui pola empat minggu: Local pada pekan pertama, National pekan kedua, feeder pekan ketiga. Event elite memakai kalender tahunan §3.15, bukan event Elite generik otomatis setiap pekan keempat. Worlds tidak diadakan pada tahun Olimpiade. Konflik diperiksa dengan rentang tanggal penuh dari qualifying sampai final, termasuk event 11 hari, bukan sekadar nomor minggu. NPC dan pemain tidak boleh memegang dua entry atau tugas tim nasional yang bertumpang tindih.

Event memakai template tahunan+instanceID unik. Default entry open biasa dibuka 14 hari sebelum tanggal mulai dan ditutup 2 hari sebelum qualifying; invitation, roster lock dan qualification cutoff kompetisi khusus memakai aturan §3.13. Event knockout biasa memakai qualifying hari 1/main draw mulai hari 2, maksimal satu match per atlet per hari. Local 8 tanpa qualifying cukup 3 hari. Grup/league dan event besar memakai rentang tersendiri, sehingga tidak dipaksa selesai tujuh hari.

NPC mengevaluasi entry sekali ketika jendela event dibuka dan kembali setelah penolakan. Dari event yang masih menerima permintaan, pilih tingkat tertinggi yang aksesnya terpenuhi dan tidak bentrok; pada tingkat sama pilih rasio jumlah pendaftar terhadap kapasitas paling rendah, lalu eventID sebagai tie-break. Jika ditolak, pertimbangkan event lain yang deadline-nya belum lewat, termasuk tingkat lebih rendah. Seleksi final tetap mengikuti ranking/slot qualifying; NPC tidak mengambil slot reserved dengan aturan khusus. Otomasi ini hanya milik NPC, bukan pendaftaran otomatis pemain.

Minimal satu event feeder yang telah dibuka tersedia lagi dalam 4 minggu virtual; event elite mengikuti jadwal dan tidak harus tersedia setiap empat minggu. Sistem rekomendasi menunjukkan tiga event masuk akal, tetapi **tidak mendaftarkan pemain secara otomatis**.

Event pembuka slot baru dibuat khusus pada 7 Januari 2027, deadline 5 Januari, berupa Local Open 8 yang sesuai kategori; jalur Kualifikasi nasional ditawari feeder yang setara. Jangan merekomendasikan event 4 Januari yang pendaftarannya sudah tutup sebelum slot dibuat. Onboarding memilih event melalui aksi pengguna dan kemudian boleh melompati hari kosong.

State entry: `NotRegistered → Requested → MainAccepted / QualifyingAccepted / Reserve / Rejected / Withdrawn`. Alasan harus spesifik: belum punya akses, ranking belum memenuhi, sudah penuh, deadline lewat, bentrok tanggal, atau kategori umur tidak sesuai. UI menampilkan syarat yang kurang dan jalan memperbaikinya.

Saat deadline:

- Ambil snapshot ranking yang sudah efektif; urutkan pendaftar, alokasikan main/qualifier/reserve, tetapkan seeds dan match seeds.
- Kunci draw setelah dipublikasikan. Seed 1 dan 2 di sisi berbeda; seed 3/4 di quarter berbeda. Sisanya ditempatkan dengan RNG tersimpan.
- Main draw menampung placeholder stabil `Q1…Q4` atau `Q1…Q8` yang masing-masing terhubung ke satu match qualifying. Kunci main seeds dan qualifying draw secara terpisah pada deadline. Pemenang qualifying mengisi placeholder yang telah ditentukan; tidak mengundi main draw lagi atau membuat matchID/seed baru.
- Atlet kurang dari jumlah draw menghasilkan bye yang benar; bye tidak memberi SP partisipasi/menang. Tidak membuat lawan hantu hanya agar bracket penuh.
- Sebelum draw terkunci, peserta yang mundur dapat diganti reserve sesuai urutan. Sesudah draw terkunci, withdrawal adalah walkover, tidak mengocok ulang pasangan.
- Kekalahan pada fase knockout mengakhiri partisipasi; fase grup/league tetap menjalankan jadwal sampai status kelolosan final, termasuk rubber liga Thomas yang masih memberi poin tim. Pengguna yang tereliminasi bisa melihat bagan selesai dan memilih event lain. Tidak ada prompt wajib me-restart karier.

**Kontrak maju waktu:** `AdvanceToNextAction` menampilkan tanggal tujuan dan konsekuensi sebelum commit. Setelah disetujui, proses pekerjaan otomatis sampai batas tujuan tepat sekali, lalu berhenti pada permintaan Hentikan, keputusan pemain, match siap, target tercapai, background atau gagal save. Jangan menjalankan seluruh rentang sebagai satu loop blocking; gunakan service §3.14. Urutan per hari: terapkan recovery hari sebelumnya/expiry kondisi → update ranking bila Senin → tutup pendaftaran dan publikasikan entry/draw → proses ronde NPC yang jatuh tempo. Sisa ronde/hadiah yang selesai pada hari itu diproses sebelum pindah hari berikutnya. Simpan cursor fase dan token event; membuka ulang hari yang sama tidak memprosesnya dua kali. Hasil entry pemain ditampilkan sekali sebagai keputusan berikutnya. Saat draw dikunci, reserve yang belum memperoleh tempat menjadi Rejected dengan alasan penuh; tidak dibiarkan menunggu tanpa akhir. Jangan berhenti terus-menerus pada deadline yang sama tanpa menutup pendaftaran.

### 3.5 Ranking yang dapat dijelaskan

Ledger hasil menyimpan `athleteId, eventInstanceId, rankingDomain, finalPlacement, points, resultDay`. Ranking mingguan menggunakan **10 hasil bernilai tertinggi dengan umur kurang dari 364 hari** pada domain yang sama. Umur tepat 364 hari sudah kedaluwarsa. Poin domestik/junior tidak ditambahkan ke ranking dunia.

Update setiap Senin dalam kalender virtual. Hasil akhir baru masuk update yang berikutnya; jika penutupan event tepat sebelum tick ranking, masukkan dalam update itu dengan urutan deterministik. Seed event menggunakan snapshot yang dibekukan pada deadline, bukan ranking yang berubah di tengah turnamen.

Tie-break game v1: total poin → hasil terbaik pertama/kedua/dst → jumlah kekalahan lebih sedikit dalam window yang sama → ID stabil untuk urutan tampilan terakhir. Penanda ikatan poin tetap boleh ditampilkan; jangan mengklaim tiebreak ini regulasi BWF.

UI Peringkat menunjukkan pemain sendiri dan 5–7 baris sekitar posisi, pilihan Top 10, lalu rincian 10 hasil yang dihitung. Saat poin berkurang, jelaskan event yang kedaluwarsa. Jangan sekadar mengganti ranking dari #40 ke #51 tanpa sebab.

### 3.6 Atribut, cap, overall dan dampaknya

Lima inti: **Power, Speed, Stamina, Technique, Balance/Recovery**. Reaction/Athleticism tidak ditambahkan lagi. Tujuh subskill Teknik: Smash, Clear, Drop, Net, Lift, Backhand, Serve.

Yang dapat dibeli: empat atribut fisik dan tujuh subskill. **Technique adalah rata-rata tujuh subskill**, tidak dibeli lagi secara terpisah. Tampilan boleh membulatkan nilai, tetapi perhitungan memakai rata-rata presisi agar tidak ada rounding exploit.

| Gaya | Power | Speed | Stamina | Rata-rata cap Technique | Balance |
|---|---:|---:|---:|---:|---:|
| Seimbang | 96 | 96 | 96 | 96 | 96 |
| Penyerang | 100 | 92 | 96 | 98 | 94 |
| Cepat di net | 90 | 100 | 92 | 100 | 98 |
| Counter | 92 | 96 | 96 | 98 | 98 |
| Rally panjang | 94 | 94 | 100 | 96 | 96 |

Jumlah potensi lima inti masing-masing 480. Jadi memilih gaya tidak diam-diam memberi total potensi lebih besar. Urutan subcap mengikuti Smash/Clear/Drop/Net/Lift/Backhand/Serve:

- Seimbang: `[96,96,96,96,96,96,96]`.
- Penyerang: `[100,100,95,95,98,98,100]`.
- Cepat di net: `[100,100,100,100,100,100,100]`.
- Counter: `[94,98,98,98,100,100,98]`.
- Rally panjang: `[92,100,96,94,100,94,96]`.

Overall v1:

```csharp
// Rumus desain baru, bukan source existing atau statistik olahraga.
float technique = (smash + clear + drop + net + lift + backhand + serve) / 7f;
int overall = Mathf.Clamp(Mathf.FloorToInt(
    (power + speed + stamina + technique + balance - 5f) * 99f / 475f), 0, 99);
```

Baseline semua purchasable stat 70 menghasilkan overall 71. Full cap tiap gaya mencapai 99 tanpa mewajibkan setiap atribut bernilai 99. Overall dipakai untuk ringkasan; bukan gate entry dan bukan probabilitas kemenangan saat pengguna bermain.

**Kontrak dampak stat:** baseline 70 menghasilkan multiplier 1 terhadap model gameplay bersama. Movement/stamina tetap identik dengan baseline lama saat stat 70/kondisi segar. Model respons contact pada §4.2a adalah perubahan flight baru yang disengaja untuk Exhibition dan Career, sehingga jangan mengklaim flight baru identik dengan source lama. Speed memengaruhi batas kecepatan gerak Career secara gradual; Power mengubah flight dengan solver drag yang sama; Stamina mengikuti capacity/recovery D-035; Technique mengurangi penyimpangan geometri contact yang terukur; Balance memperbaiki pemulihan postur dan pengereman. Tidak ada stat yang menjamin point, auto-aim, memperpanjang tulang, menggandakan input window, atau membuat miss paksa.

Baseline kurva v1 baru yang disimpan sebagai config, diterapkan simetris pada pemain dan lawan Career:

- Speed: `Clamp(1 + .003*(Speed-70), .79, 1.09)` dikalikan batas kecepatan dasar; kontrol sensitivitas tidak mengubah batas ini.
- Power: `Clamp(1 + .0035*(Power-70), .7585, 1.105)`; bagi durasi flight dasar dengan faktor ini lalu solve ke target yang telah dipilih beserta error contact. Pertahankan batas waktu stroke. Tidak mencari jalur yang pasti melewati net/IN, menggeser target kembali ke dalam, atau menambah kecepatan setelah solver. Fault yang terjadi secara fisik tetap sah.
- Stamina: `capacity=100*(1+(Stamina-70)*.01)`, `intergameRecovery=8*(1+(Stamina-70)*.01)`; biaya gerak tetap 0 dan perilaku D-050 tidak diganti.
- Technique: scale penyimpangan deterministik akibat contact `Clamp(1-.005*(relevantSkill-70), .85, 1.345)`. Contact ideal tetap tidak mendapat error acak hanya karena stat rendah. Tidak mengubah bobot/threshold grade atau arah enam sektor.
- Balance: scale durasi visual pemulihan `Clamp(1-.004*(Balance-70), .88, 1.276)`. Untuk efek gameplay nyata, kalikan koefisien braking ground existing 16.666667 dengan `Clamp(1+.005*(Balance-70), .655, 1.15)`; akselerasi normal dan koefisien air tidak ikut dikalikan. Baseline 70 tetap sama, tidak menghitung efek Speed dua kali. Blend tetap menerima input sah berikutnya; tidak ada input lock, jatuh random, atau teleport recovery.

Pemetaan subskill harus eksplisit: forehand memakai skill teknik yang dipilih; backhand otomatis memakai rata-rata `(skillTeknik + Backhand)/2`. Serve mempunyai jalur sendiri karena `ServeWithPower()` tidak memiliki incoming-contact timing: pertahankan hold satu detik, target dan interpolasi power existing, lalu kalikan durasi flight servis dengan `Clamp(1-.002*(Serve-70), .94, 1.138)` sebelum solver. Power tidak diterapkan lagi pada servis. Ini menghasilkan servis sedikit lebih datar pada skill tinggi dan lebih melambung pada skill rendah, tetap melalui collision/net yang sama. Stat 70 netral; jangan merekayasa closestAt untuk kok servis yang belum bergerak atau memberi fault acak. Kurva servis ini keputusan baru yang harus dikalibrasi bersama short/drive/flick agar tidak menghilangkan variasinya.

Semua kurva ini keputusan balancing baru. Verifikasi bahwa penambahan stat Career tetap netral pada nilai 70/kondisi segar terhadap model bersama yang sudah diperbarui. Movement, stamina dan reach dibandingkan pula dengan baseline lama; flight baru dinilai sebagai perubahan terpisah sesuai §4.2a. Catat dampak sebelum/sesudah pada situasi terkontrol, bukan menganggap formula menjamin feel bagus.

### 3.7 Skill points dan program latihan

Match sah yang selesai memberi 6 SP umum; kemenangan memberi tambahan 2 SP. Reward sama untuk dimainkan atau disimulasikan. Walkover/bye/menyerah sebelum ada match sah tidak memberi SP partisipasi. ResultID yang sudah diterapkan tidak pernah memberi reward lagi. Tidak memberi bonus karena memilih kesulitan mudah, memperpanjang rally, atau melakukan spam input.

Forfeit tidak memberi SP match, termasuk setelah sebagian rally dimainkan. Poin/prize posisi akhir baru eligible setelah setidaknya satu match selesai dimainkan/disimulasikan; menang karena walkover lawan tetap dapat memajukan bracket. Pemain yang mengundurkan diri/tidak hadir sebelum match pertamanya tidak mendapat hadiah partisipasi. Kasus juara karena semua lawan walkover dicatat khusus dan tetap sah sebagai gelar, tidak membuat callback reward berulang.

Harga naik satu poin atribut: `Ceil((currentValue/25f)^2)` (pembagian floating point). Contoh 70→71=8 SP; 80→81=11 SP; 90→91=13 SP. Tampilkan biaya dan nilai/cap sebelum commit. SP target dipakai lebih dahulu untuk target yang sesuai; kekurangannya dapat memakai SP umum. Ledger menyimpan jumlah dari tiap bank.

| Aktivitas | Hari virtual | SP target | Perubahan fatigue Career |
|---|---:|---:|---:|
| Ringan | 1 | 4 | +5 |
| Normal | 1 | 8 | +15 |
| Intensif | 1 | 12 | +25 |
| Istirahat | 1 | 0 | −20 |

Tidak ada mini-game Career, quota sesi harian dunia nyata, premium refill, atau biaya uang wajib. Pengguna memilih atribut/subskill yang dilatih; hasil otomatis dihitung setelah hari virtual berlalu. Pengguna boleh melanjutkan latihan selama mau, dengan konsekuensi waktu dan kondisi yang terlihat.

Jika suatu aktivitas melewati deadline atau match yang sudah terikat, tampilkan konsekuensi sebelum commit. Jangan diam-diam mendaftarkan, melewatkan pertandingan, atau memberikan walkover akibat tombol Latihan. Ketika match sudah siap, pengguna harus menyelesaikan/menyerah atau membatalkan entry sesuai state dahulu.

### 3.8 Fatigue Career, cedera ringan dan usia

Fatigue Career adalah kondisi antarhari; stamina pertandingan adalah energi selama rally/game. Keduanya field terpisah dan tidak boleh saling menggantikan. Fatigue 0–100: 0–39 Segar, 40–69 Lelah, 70–100 Sangat lelah. Menampilkan label saja di hub cukup; angka/detail tersedia pada Atlet.

- Hari tanpa aktivitas saat kalender dipercepat dihitung recovery 12 fatigue/hari. Aktivitas Istirahat memakai 20, bukan 12+20. Hari training/match tidak menerima recovery pasif sekaligus.
- Match selesai menambah `Min(12, 6 + Ceil(activeSeconds/300))` fatigue. Durasi aktif match dimainkan tidak mencakup Pause/menu/replay. Simulasi memakai `5*totalPointsPlayed + 30*completedGames` detik ekuivalen, disimpan bersama hasil; bukan durasi CPU simulasi.
- Fatigue sendiri menurunkan Speed/Power/Balance efektif maksimal 8%: `condition=1-.08*Clamp01((fatigue-40)/60)`. StaminaStat, kapasitas dan recovery tetap membaca stat stamina terlatih menurut D-035; biaya D-050 tidak berubah. Nilai dasar/cap tetap; UI menjelaskan efek sementara. Tidak membuat kok otomatis out.
- Risiko cedera training 0 bila fatigue awal<60. Bila≥60: `Min(.05,(fatigue-59)*.001*intensityFactor)`, faktor Ringan=.5, Normal=1, Intensif=1.5. Tampilkan persentase sebelum pengguna konfirmasi; roll memakai seed activityID tetap sehingga reload tidak mereroll.
- Cedera v1 hanya cedera ringan selama 3 hari virtual, tanpa visual ekstrem atau kehilangan karier. Selama cedera, hasil training 50% dibulatkan ke bawah dan faktor tambahan .92 pada Speed/Power/Balance; semua efek terlihat. Bila digabung fatigue maksimal, faktor total .8464; batas 8% di atas hanya fatigue, bukan total cedera. StaminaStat tetap. Tidak roll cedera baru selama masih cedera. Istirahat gratis selalu tersedia; tidak ada biaya penyembuhan wajib.
- Atlet muda tidak mendapat auto-growth. Mulai umur>35, review tiap 90 hari: jika tidak ada latihan atau match sah selama 90 hari, satu atribut fisik turun 1; teknik tidak turun otomatis. Training atau kompetisi aktif melindungi. Simpan penurunan pada ageingDelta terpisah; respec tidak boleh menghapus penurunan usia/inaktivitas atau menggandakan refund. Jangan menurunkan overall puluhan poin hanya karena bertambah umur.

Aturan fatigue/cedera di atas adalah balancing game, bukan nasihat latihan dunia nyata. Pastikan warning tidak berupa modal berulang saat risiko 0; cukup ringkasan kondisi, lalu konfirmasi untuk risiko yang nyata.

### 3.9 Ganti gaya bermain

Ganti gaya mereset atribut ke baseline slot yang tersimpan ditambah ageingDelta yang masih berlaku, kemudian memakai cap gaya baru. Refund `Floor(spentBank*.9)` dihitung **per bank poin** dari ledger biaya asli. SP yang belum dipakai tidak ikut dipotong. Jangan menghitung refund dari jumlah kenaikan atribut atau memakai harga upgrade versi terbaru.

Tampilkan satu konfirmasi: cap baru, atribut setelah reset, SP kembali, SP hilang. Tidak menambah biaya kredit kedua yang tidak pernah diminta. Untuk slot lama dengan ledger tidak lengkap, jangan mengarang riwayat pengeluaran; migrasi harus mempertahankan data dan menjelaskan keterbatasan respec secara eksplisit sampai basis refund dapat dipulihkan.

Ledger mempunyai `respecEpoch` dan token transaksi. Refund hanya untuk pengeluaran aktif sejak reset terakhir; pengeluaran yang sudah direfund diarsipkan dan tidak dihitung lagi. Ganti gaya dua kali tanpa membelanjakan SP lagi menghasilkan refund kedua 0, bukan menggandakan refund pertama.

### 3.10 Uang, kosmetik, gelar dan riwayat

Kredit diperoleh sekali dari posisi akhir event, memakai tabel §3.3 dan profil kompetisi §3.13. Saldo/ledger tersimpan; tidak perlu mendominasi header Career. Preset awal wajah/rambut/jersey/raket selalu gratis. Variasi pola jersey tambahan dapat dibuka dari gelar atau dibeli 500/1500/3000 kredit sesuai tier kosmetik; hanya tampilkan item yang asetnya benar-benar sudah ada. Tidak ada lootbox, harga acak, item countdown, atau stat equipment.

Semua kosmetik tersimpan sebagai ID stabil, bukan link asset filesystem atau nama tampilan. Raket, warna senar, grip, sepatu dan kostum tidak memberi boost stat atau reach. Hasil memakai nama dan avatar yang sama di hub, lapangan, replay dan result.

Riwayat menyimpan match, skor pergame yang diketahui, lawan, event/ronde, mode Played/Simulated/Walkover, SP, prize, poin dan gelar. Filter Semua waktu/Tahun ini/Tahun lalu. Hasil lama yang tidak punya skor lengkap tetap diberi label data tidak tersedia, tidak diisi skor tebakan.

### 3.11 Dunia yang berjalan dan simulasi pertandingan

Simulasi pertandingan lain dijalankan ketika kalender benar-benar maju, bukan saat tab dibuka, pada setiap render frame, atau saat pengguna hanya melihat preview. Athlete selection mempertimbangkan akses, jadwal dan ranking; satu athlete tidak masuk dua event bersamaan. Simulasikan per ronde agar lawan, bracket dan berita tetap konsisten. Worker/yield mengolah DTO murni; presenter menerima tanggal yang sudah committed, bukan menjalankan simulasi sendiri. UI memakai waktu unscaled agar tombol Hentikan tetap responsif walau match dipause.

Gunakan hasil poin demi poin dengan `SinglesMatch`/rule set yang sama. Probabilitas poin NPC diturunkan dari atribut dan kondisi efektif, bukan skor yang sudah ditentukan berdasarkan siapa pemain. Default model v1:

`strength = .20*Power + .20*Speed + .20*Stamina + .25*Technique + .15*Balance`; `p = Clamp(1/(1+Exp(-(strengthA-strengthB)/12)), .15, .85)`. Tidak ada matchup bonus tersembunyi v1; gaya sudah tercermin pada distribusi atribut dan taktik saat dimainkan. Kondisi/fatigue masuk kemampuan efektif yang relevan; kesulitan pemain tidak menaikkan stats lawan. Formula ini hanya untuk hasil offscreen/simulasi, bukan menentukan hasil rally yang dimainkan.

Pisahkan PRNG untuk world, draw, match, injury dan cosmetics. Seed match diturunkan dari worldSeed+eventID+matchID, disimpan sebelum main/sim. Jika game lama memiliki hasil simulasi yang valid, pertahankan hasilnya saat migrasi, tidak dihitung ulang dengan rumus baru.

`Simulasikan sisa pertandingan` mulai dari checkpoint skor/game/server yang ada. Tidak restart 0–0. Simulasi tersimpan dan tidak dapat direroll dengan membuka dialog lagi. Beri konfirmasi karena hasil akan memajukan bracket. Progres/reward tetap mengikuti satu transaksi hasil yang sama.

NPC dapat masuk/keluar populasi secara data; jadwalkan regenerasi tahunan untuk mempertahankan jumlah 800. ID tidak pernah digunakan ulang. Simpan semua riwayat pemain; ledger detail NPC minimal window ranking+aggregate historis. Keberhasilan 10 tahun simulasi harus diuji dari kalender/turnamen nyata, bukan hanya memanggil loop tambahhari tanpa event.

### 3.12 Kontrak untuk fitur yang ditunda

Fitur ini tidak dihapus dari visi GDD, tetapi bukan syarat membuat menu kosong sekarang:

- **Coach:** nanti masuk Atlet→Dukungan, pilihan none gratis, bonus biaya/hasil latihan yang dijelaskan. Tidak memberi kemenangan atau stat boost premium; slot dan ledger disiapkan agar tidak memutus save lama.
- **Sponsor/kontrak:** nanti teks penawaran singkat, masa berlaku, pembayaran/bonus, tuntutan dan risiko penolakan; setiap pembayaran punya transactionID. Tidak cutscene negosiasi atau sponsor bermerek nyata.
- **Kehidupan:** kegiatan teks singkat dan opsional, hanya konsekuensi reputasi/popularitas/uang/waktu yang ditampilkan; selalu opsi gratis/skip. Tidak menjadi tugas harian wajib.
- **Pensiun:** nanti tersedia mulai umur 20, sukarela, konfirmasi eksplisit; slot menjadi archive read-only, bukan dihapus. Nomor 1 tidak memaksa pensiun.
- **Career Ganda:** nanti satu atlet milik pengguna + partner AI; pasangan ID stabil, ranking pair terpisah, split prize, pemilihan/rotasi/hubungan partner sesuai GDD. Exhibition ganda sekarang tidak dianggap sudah memenuhi semua itu.
- **Kompetisi multinegara tambahan:** Asian Games, Sudirman Cup, atau event lain di luar permintaan terbaru tetap ditunda. Olimpiade dan Thomas Cup sudah aktif pada §3.13; jangan menggolongkannya sebagai placeholder atau menunda keduanya karena Career Ganda pemain belum dibuat.

### 3.13 Kompetisi internasional aktif: aturan implementasi JustSmash

Bagian ini menggantikan kompetisi elite generik, penundaan event multinegara, populasi 512/24 negara, dan kalender musim 364 hari. Career tetap satu atlet tunggal putra. **BWF World Tour, World Tour Finals, World Championships, Olimpiade, dan Thomas Cup menjadi fitur aktif**, dengan lawan fiktif. Sponsor, kehidupan, pensiun pengguna, dan Career Ganda tetap ditunda. Pemain tidak mengelola pasangan atau memainkan nomor ganda Thomas; hasil rekan setim disimulasikan.

#### A. Dunia, tanggal, dan aturan per edisi

Gunakan populasi 800, katalog 48 negara/NOC, pembagian kelompok kemampuan, dan aturan regenerasi pada §3.2 sebagai satu sumber data. Tidak membuat roster kedua untuk kompetisi internasional atau menambah atlet di luar total tersebut.

Tanggal memakai Gregorian, termasuk tahun kabisat; musim berjalan Januari–Desember. Nomor minggu hanya label. Event menyimpan interval qualifying sampai final; seluruh interval memblokir pendaftaran yang bentrok. Atlet yang gugur boleh memasuki event berikutnya setelah tanggal kepulangannya, yaitu sehari sesudah match terakhir, bila deadline masih terbuka. Semua aturan dibekukan pada `competitionRulesetVersion` per edisi dan disimpan dalam slot. Pembaruan aplikasi tidak mengganti draw atau kualifikasi event yang sedang berjalan. Default semua event memakai Official15 yang sudah dikunci. Pilihan Classic21 yang terbuka pada 2028 tetap disimpan sebagai varian aturan game bila dipilih sebelum event dimulai, bukan diklaim sebagai perubahan regulasi BWF.

#### B. Tangga World Tour dan jalur masuk

International Open/feeder tetap menjadi akses terbuka menuju ranking dunia melalui sertifikat nasional. Tambahkan jenjang Super 100, 300, 500, 750, dan 1000. Super 100/300/500 memakai draw 32: 28 entry berdasarkan World Ranking pendaftar dan empat pemenang qualifying 16. Qualifying 16→4 memakai dua ronde pada hari 1–2; main draw 32 memakai lima ronde pada hari 3–7. Total minimum tujuh hari, satu pertandingan per atlet per hari. Qualifying menerima 12 berdasarkan ranking dan empat berdasarkan antrean eligible tanpa ranking; aksesnya sertifikat internasional. Tidak ada batas overall. Super 750 memakai 32 entry berperingkat tertinggi tanpa qualifying, lima ronde dalam jendela enam hari. Super 1000 menerima 48 entry tertinggi tanpa qualifying. Ranking nol tetap `Unranked`, bukan peringkat terbaik.

Entry memakai snapshot pada deadline. Kandidat tidak boleh ditolak hanya karena rankingnya belum mencapai angka buatan seperti top 100 bila masih ada tempat. Untuk event tanpa qualifying, kandidat wajib memiliki setidaknya satu hasil dunia positif. Reserve bergerak sesuai ranking lalu waktu permintaan dan athleteID. Sistem menawarkan alternatif feeder setelah penolakan; tidak mendaftarkan pengguna diam-diam.

Super 1000 memakai **16 grup tiga atlet**, round-robin sekali, kemudian 16 juara grup ke R16. Fase pertandingan disebar dalam interval 11 hari: tiga hari grup, satu hari istirahat, R16, QF, satu hari istirahat, SF, final; dua hari sisanya untuk kedatangan dan publikasi hasil. Maksimal satu match per atlet per hari. Jumlah event dan penempatan tanggal tahunan mengikuti kalender sintetis §3.15; tidak menganggap distribusi perjenjang tersebut kalender resmi. Penempatan unggulan dan negara memakai algoritme grup di bawah. Format 48/grup/11 hari mengikuti arah BWF 2027; pembagian grup, slot, dan kalender rinci di sini merupakan keputusan game.

#### C. World Tour Finals dan World Championships

World Tour Race menyimpan hasil Super 100–1000 dalam tahun kalender, terpisah dari World Ranking. **Sepuluh hasil Tour terbaik** dihitung; ini penyederhanaan JustSmash. Feeder, Worlds, Olimpiade, Thomas, dan Finals tidak menambah Race. Pada deadline 14 hari sebelum Finals, ambil delapan atlet terbaik dengan maksimal dua per NOC. Undangan ditawarkan selama dua hari; yang menolak diganti kandidat berikutnya dengan batas negara tetap. Tidak ada wildcard juara otomatis dalam ruleset game ini.

Finals dimainkan dalam dua grup empat; dua terbaik tiap grup ke SF. Seeds 1/2 dipisah,3/4 diundi dengan seed tersimpan. Semifinal A1–B2 dan B1–A2, kemudian final, tanpa playoff perunggu. Semua grup memainkan round-robin penuh. Hasil Finals memberi World Ranking dan kredit, bukan Race pada tahun berikutnya.

World Championships berlangsung setiap tahun **kecuali tahun Olimpiade**. Edisi 2027 berlangsung 14–25 Juli; tidak ada edisi 2028. Draw 48,16 grup tiga, juara grup ke R16, lalu knockout. Seleksi memakai World Ranking pada deadline 28 hari sebelum mulai, maksimum empat atlet per NOC; asosiasi game memilih kandidat tertinggi yang eligible, kemudian pengguna menerima/menolak undangan. Tidak ada biaya masuk atau lisensi berbayar. Dua semifinalis kalah mendapat perunggu; tidak ada perebutan tempat ketiga. Format grup dan batas negara mengikuti pengumuman baru; aturan juara grup maju dan proses undangan dikunci sebagai adaptasi JustSmash karena laporan detail advancement yang ditemukan tidak konsisten.

#### D. Olimpiade: kualifikasi dan 38 peserta

Edisi pertama 2028; edisi berikutnya setiap empat tahun. Ledger khusus mencatat hasil qualifying **3 Mei 2027 sampai 30 April 2028 inklusif**, berdasarkan tanggal final event. Snapshot penentu 2 Mei 2028 menggunakan sepuluh hasil terbaik dalam jendela tersebut. Atlet membutuhkan tiga event berbeda yang selesai secara sah dan ranking positif. Feeder internasional, World Tour, Worlds, serta hasil tunggal kompetisi beregu kontinental/Thomas dapat dihitung. Satu turnamen tetap satu event walaupun atlet memainkan beberapa rubber.

Alokasikan 35 tempat ranking, satu host, dua universality. Maksimal satu atlet per NOC; boleh dua bila keduanya top 16 Olympic Ranking. Ambil 35 kandidat terbaik lalu penuhi sedikitnya dua wakil tiap konfederasi yang berada dalam top 250: masukkan kandidat eligible tertinggi dan keluarkan kandidat terendah yang pengeluarannya tidak merusak minimum konfederasi lain. Batas NOC tetap berlaku. Jika suatu konfederasi tidak memiliki dua kandidat eligible, tempat tersisa diisi melalui ranking umum; catat alasan pada receipt.

Host 2028 adalah Amerika Serikat. Jika host belum terwakili, pilih atlet host dengan ranking tertinggi; bila semuanya unranked, gunakan ranking domestik lalu athleteID, dengan pengecualian syarat tiga event. Jika host sudah terwakili, tempat host kembali ke ranking umum. Universality game diberikan kepada dua NOC berbeda tanpa wakil, dari 16 NOC dengan indeks kekuatan terendah pada awal jendela. Kandidat tetap harus memenuhi tiga event dan ranking positif; pilih kandidat berperingkat terbaik dalam kelompok tersebut. Tempat yang tidak terisi kembali ke ranking umum. Ini **kebijakan undangan game**, bukan klaim mekanisme Tripartite resmi.

Urutan alokasi tetap:35 ranking dengan minimum kontinental, host, universality, realokasi. Jangan memberi negara tempat kedua melalui host/universality jika aturan NOC melarang. Undangan memiliki batas dua hari kalender; penolakan diganti kandidat berikutnya sambil mempertahankan jenis kuota bila masih tersedia. UI menjelaskan `Belum memenuhi 3 event`, `Posisi 2 di negara; perlu top 16`, atau `Lolos melalui ranking`, bukan sekadar gembok.

Model grup game:38 atlet menjadi 12 grup tiga dan satu grup dua. Tiga belas seed tertinggi ditempatkan satu per grup; grup dua ditentukan sekali lewat seed draw. Ketiga belas juara grup maju. Tiga juara grup dengan posisi seed prakejuaraan terbaik mendapat bye ke QF; sepuluh lainnya memainkan lima match R16. Urutkan kembali 13 juara menurut seed prakejuaraan sebagai 1–13; posisi 14–16 adalah bye. Bracket 16 slot memakai pasangan 1–16,8–9,5–12,4–13,3–14,6–11,7–10,2–15; pemenang pasangan bersebelahan bertemu di QF. QF–SF–final berjalan biasa; dua semifinalis kalah memainkan playoff perunggu. Pembagian 38 ini **adaptasi JustSmash**, bukan format grup LA28 yang telah terverifikasi. Edisi 2032 dan seterusnya mengulang kebijakan game, dengan jendela 3 Mei tahun sebelumnya–30 April tahun event; tidak diklaim sebagai aturan resmi edisi mendatang.

#### E. Thomas Cup: negara, skuad, dan pertandingan pengguna

Thomas berlangsung pada tahun genap mulai 2028. Ruleset game memakai 24 negara dan **dua tunggal+satu ganda per tie**. Ini sesuai arah best-of-three 2028 yang dilaporkan; pemilihan pemain, pairing, dan perhitungan kekuatan berikut adalah keputusan JustSmash.

Negara memperoleh tempat melalui host, juara edisi sebelumnya, lima juara kontinental, lalu indeks kekuatan negara sampai 24 unik. Duplikasi tempat langsung dilewati dan diisi lewat indeks; jika belum ada juara sebelumnya pada 2028, tempat itu menjadi tempat indeks. Host 2028 India,2030 Prancis; edisi sesudahnya berputar melalui katalog NOC menurut ID. Kualifikasi kontinental game berlangsung 29 Maret–5 April, skuad dikunci 22 Maret, memakai knockout seluruh anggota konfederasi dan draw power-of-two dengan bye unggulan; tie berhenti saat negara meraih dua kemenangan. Pengguna memainkan tunggalnya jika terpilih. Negara yang tidak juara masih dapat lolos melalui indeks. Thomas utama memakai preset game 8–19 Mei; pemberitahuan skuad 12 April, konfirmasi 19 April, kunci 1 Mei. Atlet yang menerima undangan memblokir interval Thomas; penolakan atau konflik yang sudah terkunci memakai pengganti menurut urutan seleksi. Kalender §3.15 juga harus mencadangkan rentang qualifier.

Indeks negara dihitung dari poin dunia dua tunggal teratas ditambah `20×(overallD1+overallD2)` dari dua NPC terbaik yang tersisa. Tie-break: poin tunggal pertama, kedua, lalu NOC-ID. Ini indeks seleksi game, bukan poin BWF. Pada snapshot skuad, pilih empat tunggal berdasarkan World Ranking, lalu domestik dan athleteID; pilih pasangan ganda dari dua NPC tersisa dengan overall tertinggi. Total enam orang, seluruhnya dari populasi 800, tanpa atlet tambahan. Urutan seleksi dan jenis peran tersimpan; setiap athleteID hanya boleh mengisi satu rubber dalam satu tie. Undangan qualifier diberikan 15 Maret dan harus dijawab sebelum kunci 22 Maret; pemain yang menolak/tidak tersedia diganti kandidat berikutnya. Pengguna hanya dapat menempati posisi tunggal/cadangan.

Untuk setiap tie, dua tunggal eligible tertinggi dari skuad menjadiS1/S2; urutan ditetapkan oleh snapshot, bukan preferensi pengguna. Cadangan mengganti pemain yang tidak tersedia. Urutan rubber S1–D1–S2. Pengguna memainkan hanya rubber miliknya. Rubber rekan dan lawan disimulasikan; kekuatan ganda adalah rerata atribut kedua NPC dengan bonus sinergi nol, memakai simulasi poin sesuai Official 15. Rubber ganda menyimpan dua athleteID per sisi dan discipline Doubles; scoring core yang sama boleh dipakai untuk poin/game, tetapi jangan menulis kemenangan ganda sebagai hasil singles. Tidak membuat UI pemilihan partner atau ranking pasangan. Negara bisa menang saat pengguna kalah, dan sebaliknya.

#### F. Liga Thomas, knockout, dan pemeringkatan grup

Liga Thomas memiliki satu klasemen 24 tim, empat putaran, setiap tim tepat satu tie per putaran. Putaran 1 mengurutkan seed negara dan memasangkan 1–13,2–14, sampai 12–24. Putaran 2–4 mengurutkan klasemen saat itu; solver pairing deterministik memilih 12 pasangan tanpa rematch dengan selisih posisi sekecil mungkin. Gunakan backtracking dengan urutan kandidat selisih terkecil lalu NOC-ID; jika jalan buntu, mundur, bukan memberi walkover. Simpan seluruh pairing putaran sebelum hasil dimainkan. Tidak menyebutnya empat grup round-robin.

Jadwal game Thomas: empat putaran liga pada hari 1,3,5,7; R12 hari 9, QF hari 10, SF hari 11, final hari 12. Semua tiga rubber liga dimainkan: satu poin untuk setiap kemenangan rubber dan dua bonus poin untuk kemenangan tie. Klasemen: total poin, jumlah tie menang, selisih game, selisih poin rally, seed awal, NOC-ID. Dua belas teratas lolos; posisi 1–4 mendapat bye ke QF. R12:5–12,6–11,7–10,8–9. QF:1 melawan pemenang 8–9;4 melawan 5–12;2 melawan 7–10;3 melawan 6–11. SF mengikuti dua pasangan QF pada masing-masing paruh. Kedua semifinalis kalah memperoleh perunggu tim, tanpa playoff. Knockout berhenti pada dua kemenangan; rubber tersisa berstatus `NotNeeded`, tanpa SP atau hasil palsu.

Pada format 48 peserta, 16 seed tertinggi masing-masing mengisi grup 1–16; peserta lainnya diundi berseed. Bracket R16 memakai urutan pasangan template Olimpiade di atas tanpa bye, dengan nomor grup menggantikan nomor seed. Untuk semua grup individu, tie-break: match menang; bila tepat dua sama, head-to-head; bila tiga atau lebih sama, selisih game lalu selisih poin dari semua match grup, seed awal, athleteID. Ini aturan game yang sama pada Tour/Finals/Worlds/Olimpiade. Draw menggunakan shuffle berseed dan backtracking untuk memisahkan NOC dalam grup bila memungkinkan; bila mustahil, minimalkan jumlah bentrok NOC, lalu urutan ID. Tidak melakukan reroll saat membuka layar.

#### G. Poin game, kredit, dan transaksi

Angka berikut **unit balancing JustSmash**, bukan tabel poin atau hadiah resmiBWF.

| Event | Poin juara | Kredit juara |
|---|---:|---:|
| Feeder internasional | 2.000 | 20.000 |
| Super100 /300 /500 | 2.500 /3.500 /5.000 | 25.000 /35.000 /50.000 |
| Super750 /1000 | 6.500 /8.000 | 65.000 /80.000 |
| World Tour Finals | 10.000 | 100.000 |
| Worlds /Olimpiade | 12.000 | 120.000 |

Profil hadiah internasional `InternationalV2` menggantikan persentase lama untuk feeder internasional dan semua event pada tabel ini; Local/National tetap memakai profil domestik §3.3. Runner-up menerima 70%, SF 45%, QF 25%, R16 15%, R32 10%. Gugur grup: posisi kedua 15%, ketiga 10%, keempat 5%; khusus Finals posisi ketiga 25%, keempat 15%. Perunggu Olimpiade 50%, posisi keempat 40%. Gunakan persentase yang sama pada kredit, bulatkan ke bawah. Hanya posisi akhir dihitung, tidak menjumlahkan hadiah tiap ronde. Syarat minimal satu match sah dan aturan forfeit utama tetap berlaku.

Thomas dan qualifier kontinental memberi satu record individu per atlet per event: `Min(2000, 200 * rubberTunggalSah + 300 * rubberTunggalMenang)` untuk World Ranking dan ledger Olympic bila tanggal eligible; tidak masuk Race. SP 6+2 tetap hanya milik atlet yang bermain. **Poin klasemen tim tidak ditambahkan ke ranking individu.** Hadiah kredit Thomas per anggota skuad yang menyelesaikan setidaknya satu tunggal: juara 10.000, runner-up 7.000, SF 4.500, QF 2.500, R12 1.500, liga 500. Qualifier tidak memberi kredit tim. Gelar tim dicatat bagi seluruh skuad terdaftar, termasuk cadangan, dengan peran yang jelas.

Commit rubber, tie, event, ledger, medal, dan kredit memakai ID terpisah serta satu receipt tersimpan; memuat ulang hasil tidak membayar dua kali. Semua layar membaca status domain tersebut. Hub hanya menampilkan aksi berikutnya; detail event memuat tab Pertandingan, Klasemen/Bagan, dan Syarat. Thomas menunjukkan skor negara serta peran `Tunggal 1`, `Tunggal 2`, atau `Cadangan`; tidak menambahkan dashboard ganda.

#### H. Bukti dan batas penerapan

IOC menetapkan kuota/jendela LA28; jadwal LA28 mengonfirmasi grup, knockout, dan playoff perunggu. Newsletter BWF mengonfirmasi Super 1000 tunggal 48/11 hari dan Thomas 24 tim. Badminton Canada mengonfirmasi tanggal Worlds 2027 dan pengecualian tahun Olimpiade. Halaman pengumuman BWF 25 November gagal diambil; laporan Xinhua pada situs Chinese Olympic Committee mengonfirmasi Thomas best-of-three/empat tie/top 12 serta Worlds 48/grup, tetapi detail teknis tidak lengkap. Semua parameter tambahan di atas sengaja merupakan keputusan game yang dapat dijalankan, tanpa menunggu riset lanjutan.

- IOC/BWF LA28: https://stillmed.olympics.com/media/Documents/Olympic-Games/LA28/BDM-LA28-Qualification-System.pdf
- Jadwal LA28: https://la28.org/content/dam/latwentyeight/competition-schedule-imagery/uploaded-nov-12-2025/LA28OlympicGamesCompetitionScheduleByEventV2.pdf
- BWF COC-Tales April2026: https://foyscorepr.blob.core.windows.net/fff882b5-c848-450d-896c-52ac7c056bdd/cc1f67a9-0805-4c39-970f-fc72a3ed972d.pdf
- Badminton Canada: https://badca.tournamentsoftware.com/news/163883/Badminton-Canada-Welcomes-the-World
- Pengumuman BWF: https://bwfbadminton.com/news-single/2026/11/25/new-look-badminton-for-bwf-major-championships/
- Laporan Xinhua/COC: https://en.olympic.cn/news/Sports_News/2026/1126/717681.html

### 3.14 Simulasi tanggal yang dapat dihentikan manual

**Perilaku yang disetujui pemilik:** pengguna menekan Lanjut untuk menjalankan tanggal, dapat menekan **Hentikan** kapan saja untuk kembali mengatur agenda, kemudian melanjutkan lagi. Hari dan hasil yang sudah disimpan tetap berlaku; Hentikan bukan undo atau restart seed. Implementasikan sebagai bagian Career aktif, bukan sekadar animasi kalender di atas loop blocking.

#### State dan respons

State service: `Idle`, `Running`, `Stopping`, `Stopped`, `AwaitingDecision`, `SaveFailed`, `Completed`.

- Start menunjukkan target tanggal/agenda dan konsekuensi, lalu membekukan `jobId`, `slotId`, `startRevision`, `targetDay` dan ruleset. Hanya satu job per slot. Jangan mulai saat ada match aktif, challenge pending, hasil belum committed atau perubahan domain yang belum aman.
- UI selalu menampilkan **tanggal terakhir yang berhasil disimpan**. Tanggal yang sedang dihitung, bila perlu, mempunyai label terpisah `Memproses 13 April…`. Jangan menggerakkan tampilan sampai target akhir sebelum data benar-benar diproses.
- Tombol Hentikan memberi pengakuan visual `Menghentikan…` dalam target **≤100 ms**. Ini target respons input, bukan janji seluruh penulisan disk selesai dalam 100 ms.
- Jika sistem sedang di antara checkpoint, berhenti pada tanggal committed terakhir. Jika satu tanggal sedang dihitung/disimpan, selesaikan snapshot konsisten itu dan **jangan mulai tanggal berikutnya**. Tampilkan `Menuntaskan [tanggal]…`; tanggal final dapat maju maksimal satu hari dari tanggal committed yang terlihat saat tombol ditekan.
- Hentikan tidak membutuhkan konfirmasi. Sesudah berhenti, navigasi dan pengaturan agenda aktif kembali; CTA menjadi `Lanjutkan simulasi`. Resume membaca ulang agenda/target karena pengguna mungkin mengubah entry atau latihan setelah berhenti.
- Bila mencapai keputusan pengguna, CTA berubah menjadi tindakan sebenarnya, misalnya `Lihat pemanggilan tim`, `Konfirmasi Olimpiade`, atau `Mainkan semifinal`. Resume tidak boleh melewati keputusan itu.

#### Tick, determinisme dan pacing

Domain menghitung satu checkpoint pada tanggal yang sedang berjalan. Jika tanggal itu sudah selesai, lanjut satu hari; jika pengguna baru menyelesaikan keputusan pada tanggal yang sama, lanjut dari `dayPhaseCursor`, tidak mengulang fase yang sudah committed. Urutan otomatis mengikuti §3.4. Sebelum match atau keputusan pengguna, simpan `pendingRequiredAction` lalu berhenti. Atomicity berarti tanggal dan efek fase yang dipublish konsisten; tidak berarti seluruh kejadian sehari harus dipaksakan selesai melewati hak pengguna bermain.

Pacing tampilan awal: paling cepat **empat tanggal per detik**, minimal 250 ms untuk satu tick termasuk waktu pengerjaan. Gunakan await/yield yang dapat terbangun oleh stop, bukan `Thread.Sleep` di UI. World simulation yang berat berjalan pada data murni di worker atau dipecah menjadi unit kecil; Unity objects tetap dimutasi di thread yang sesuai. Kalender dan tombol memakai waktu unscaled. Benchmark headless boleh menonaktifkan jeda tampilan tetapi wajib menghasilkan snapshot akhir yang sama.

Jangan memulai komputasi banyak hari ke depan lalu mengaku sudah berhenti hanya karena animasi tanggal diam. Flag stop dibaca sebelum stage baru dan sesudah commit. Transaksi rename/replace yang sedang berlangsung tidak dibatalkan di tengah jalan.

#### Save, background dan error

Stage menghasilkan candidate snapshot yang memuat PRNG, fase, receipt dan date. Simpan candidate secara atomic, baru publish state/tanggal baru. Jika gagal, tahan candidate yang sama untuk Retry, tetap tunjukkan tanggal committed lama, dan tampilkan `Perubahan [tanggal] belum tersimpan`. Tidak menghitung ulang dengan seed lain dan tidak melanjutkan hari berikutnya.

Back saat running meminta stop. Background juga meminta stop, melepas ownership pointer, dan tidak menyebabkan resume otomatis ketika aplikasi kembali. Jika OS membunuh proses sebelum commit selesai, load memilih snapshot valid terakhir. Saat dibuka kembali, pengguna sendiri menekan Lanjutkan simulasi. Callback membawa `jobId/slotId/revision`; hasil job lama tidak boleh memengaruhi slot lain. Pindah slot dan command mutasi lain menunggu checkpoint aman; halaman baca boleh ditampilkan dengan status proses yang jelas.

#### UI kecil yang tetap nyaman

Gunakan layout seperti mockup Career yang disetujui: rail empat tujuan, preview atlet, dan **satu panel simulasi**. Pada safe area yang lebih sempit, preview atlet mengecil atau disembunyikan lebih dahulu; tombol stop dan tanggal tetap terbaca.

Panel memuat tujuan, tanggal committed besar, strip maksimum lima tanggal, satu kabar relevan, dan tombol **HENTIKAN** tinggi 56 dp yang selalu terlihat tanpa scroll. Sesudah stopped, gunakan tanggal yang sama dan tombol Lanjutkan simulasi. Jangan sekaligus menampilkan kalender bulanan, semua ranking, atribut, uang, dan bracket. Label pada mockup `12 April 2028` adalah contoh state UI, bukan bukti simulation engine sudah dijalankan.

Kontrak contoh, gunakan ordinal hari agar tidak bergantung pada dukungan `DateOnly` di profil Unity:

```csharp
public enum AdvanceStatus
{
    Idle, Running, Stopping, Stopped,
    AwaitingDecision, SaveFailed, Completed
}

public interface ICareerTimeAdvance
{
    AdvanceStatus Status { get; }
    int CommittedDay { get; }
    int? WorkingDay { get; }
    bool TryStart(int targetDay);
    void RequestStop(); // flag saja; tidak rollback hasil committed
    bool TryResume();
}
```

```text
while target belum selesai dan stop belum diminta:
  validasi job, slot, revision dan pending action
  stage satu checkpoint dari tanggal/fase terakhir
  jika ada keputusan pemain: candidate menyimpan pendingRequiredAction
  persist candidate atomic
  jika gagal: simpan candidate untuk retry; status SaveFailed; keluar
  publish candidate dan tanggal committed
  jika stop diminta: status Stopped; keluar
  jika ada keputusan: status AwaitingDecision; keluar
  jika target tercapai: status Completed; keluar
  await sisa interval tampilan atau stop
```

### 3.15 Kalender tahunan untuk implementasi awal

Kalender ini menyediakan fixture yang konkret tanpa mengarang klaim bahwa seluruh jadwal game sama dengan kalender resmi yang akan berubah. Pisahkan `sourceConfirmed` dari `gameTemplate` pada data kompetisi. Semua tanggal memakai Gregorian dan interval inklusif `entryStart/entryClose/competitionStart/competitionEnd/rosterLock`; phase mempunyai ID stabil. Perubahan ruleset hanya berlaku untuk instance yang belum dikunci.

**Tanggal sumber yang telah diperiksa:** BWF World Championships 2027, Mississauga, 14–25 Juli 2027; Olimpiade LA2028 badminton, 15–24 Juli 2028 menurut jadwal penyelenggara versi 12 November 2025. Snapshot jadwal itu masih dapat berubah di dunia nyata. Dalam game, simpan edition config sehingga update data tidak menggeser pertandingan yang sudah berjalan.

**Template game untuk edisi berikutnya:** Olimpiade pada 2028+4k dengan jendela 15–24 Juli; Worlds pada tahun non-Olimpiade dengan jendela 14–25 Juli. Tahun 2032+ menggunakan ketentuan game yang diwarisi dari edisi 2028, bukan klaim peraturan resmi masa depan. Thomas Cup pada tahun genap mulai 2028, preset game **8–19 Mei**; pengumuman negara/shortlist 12 April, konfirmasi ketersediaan pemain 19 April, skuad terkunci 1 Mei. Qualifier kontinental Thomas berlangsung 29 Maret–5 April dengan skuad qualifier terkunci 22 Maret; undangan awal 15 Maret. Untuk draw maksimal 32, jadwalkan ronde pada 29 Maret, 30 Maret, 1 April, 3 April dan 5 April, dengan bye untuk draw lebih kecil. Tanggal Thomas/qualifier ini keputusan kalender game, bukan tanggal resmi yang sudah diverifikasi.

Template World Tour terdiri atas 35 event reguler +1 Finals. Komposisi di bawah keputusan isi game; sumber primer mendukung total 36 dan lima Super 1000, tidak dianggap memverifikasi pembagian semua tier ini:

| Tier | Jumlah event | Anchor pekan ISO | Durasi awal |
|---|---:|---|---:|
| Super 1000 | 5 | 2, 11, 21, 32, 41 | 11 hari |
| Super 750 | 6 | 6, 16, 25, 35, 44, 46 | 6 hari |
| Super 500 | 9 | 3, 7, 12, 17, 22, 27, 33, 38, 45 | 7 hari |
| Super 300 | 10 | 4, 8, 13, 18, 23, 28, 34, 39, 43, 47 | 7 hari |
| Super 100 | 5 | 5, 15, 20, 30, 40 | 7 hari |
| World Tour Finals | 1 | 50 | 5 hari |

Anchor adalah Senin pada pekan tersebut. World Tour hanya satu kandidat pada setiap anchor; event berbeda boleh overlap karena pengguna memilih jadwal. Sebelum membuka entry musim, blok interval Olimpiade/Worlds/Thomas beserta qualifier kontinental Thomas dan geser event tur yang bertabrakan ke start-date pertama sesudah blok yang seluruh intervalnya bebas dari major tersebut serta belum dipakai start event tur lain. Cadangkan semua start-date event tur yang tidak perlu digeser terlebih dahulu; baru pindahkan event yang terblokir, agar pemindahan tidak mengambil start-date yang masih dibutuhkan event berikutnya. Urutkan pemindahan berdasarkan tanggal awal, tier tertinggi, kemudian eventID. Tidak menggeser event setelah entry/draw terkunci. Finals tetap pada pekan 50; interval tur harus berakhir sebelum cutoff Race yang didefinisikan §3.13. Jika constraint tidak terpenuhi, generation validation gagal sebelum slot dipublish; jangan diam-diam menghapus event atau melewati target musim.

Nama event dan venue disimpan sebagai konten, bukan dibentuk dengan string `Tournament #27` di UI. Slot katalog default memakai kota/negara kurasi yang stabil dan nama tanpa sponsor, misalnya Jakarta Open atau Copenhagen Open dengan label tier BWF; jangan mengklaim level/jadwal/venue itu kalender resmi terkini bila `sourceConfirmed=false`. Bila katalog edisi nyata sudah tersedia, masukkan sebagai data yang menggantikan template pada musim baru, bukan mengubah state turnamen aktif. Nama kategori BWF, Olimpiade dan Thomas Cup tetap terlihat sesuai permintaan pemilik.

Local/junior dan National berjalan tiap 28 hari berdasarkan Senin pertama Januari, National offset tujuh hari. International feeder memakai offset 14 hari dengan empat venue paralel. Event pembuka 7 Januari 2027 tetap sebagai onboarding. Mempercepat waktu selalu melalui service §3.14, sehingga kalender padat tetap bisa dihentikan sebelum pengguna memilih agenda lain.

## 4. Gameplay dan animasi sebagai satu sistem

### 4.1 Pertahankan fondasi yang telah benar

`CourtPrototype.StepVelocity()` sudah memakai drag kuadratik dan `LaunchVelocity()` menyelesaikan lintasan menggunakan integrator yang sama. `MoveAthlete()` sudah mempunyai akselerasi, pengereman dan kendali udara terbatas. Jangan membuang semuanya untuk parabola atau movement baru hanya karena visual belum natural.

Perbaikan diarahkan pada keterbacaan ruang, perbedaan stroke, pengambilan keputusan AI, pose, kaki, dan sinkronisasi. Geometri/collision lapangan utama tetap satu sumber kebenaran untuk IN/OUT/net; kamera atau aset baru tidak mengubah ukuran lapangan.

| Pukulan | Hasil yang harus terbaca | Respons lawan yang masuk akal |
|---|---|---|
| Clear/lob | Tinggi dan dalam; memberi waktu recovery dan mendorong lawan ke belakang | Mundur dengan chasse/crossover, bukan berjalan mundur kaku. |
| Drop | Persiapan overhead lalu jatuh dekat depan | Lawan perlu bergerak maju dan lunge. |
| Net | Sentuhan rendah/pendek dekat net | Lawan memilih net lagi atau lift bila terlambat. |
| Lift | Dari posisi bawah/depan menuju belakang | Membuka kesempatan recovery bagi pengangkat, serangan bagi lawan. |
| Smash | Kontak tinggi, arah menukik, tubuh ikut rotasi dan follow-through | Block/lift defensif sesuai reach; tidak otomatis gagal hanya karena smash. |

Lawan mempunyai style yang stabil: agresif menyerang, sabar rally, kuat counter, atau net. Difficulty Easy/Normal/Hard/Adaptive membedakan waktu observasi, taktik, variasi error dan positioning; tidak menaikkan kecepatan tubuh/jangkauan atau menurunkan stat pengguna. Adaptive hanya mengamati aksi yang sudah terjadi. Integrasikan mode Adaptive sebagai opsi perilaku sesuai GDD, tanpa mengubah identitas/stat lawan Career ketika dropdown diganti. Exhibition mempertahankan tiga profil yang sudah ada; tambahan Adaptive memakai batas fisik sama.

Recovery AI mengikuti posisi kontak terakhir, kemampuan lawan yang terlihat, dan court coverage, bukan selalu kembali ke satu koordinat. Hindari RNG murni untuk memilih semua pukulan; gunakan kandidat legal dengan tujuan taktis dan sedikit variasi seeded. Keputusan dapat dijelaskan lewat state `observe → intercept → choose stroke → contact → recover`.

### 4.2 Kenapa karakter sekarang kaku

Source `AthleteVisual` mematikan Animator sumber; `MakeClips()` membuat legacy curves terutama pada chest/clavicle; `Present()` mengembalikan bind rotations lalu melakukan manual sampling/IK. Lengan bebas memakai target terbatas dan pole yang hampir sama. `PlantFeet()` memakai siklus jarak 2 m serta profil kaki umum lintas arah. Ini perlu diubah pada motion driver; tekstur wajah saja tidak menyelesaikannya.

`CourtMotion` juga menggerakkan skeleton primitive yang renderernya disembunyikan ketika rig asset dipasang. Identifikasi transform/collider yang masih diperlukan; setelah adapter baru berjalan, hentikan jalur pose ganda untuk visual yang sama. **Satu rig harus mempunyai satu pemilik pose.**

### 4.2a Respons contact yang memiliki efek nyata

Source `ReleaseShot()` sekarang menghitung `LastTiming/LastContact/LastGradeScore` tetapi grade tidak masuk ke solve flight. Karena itu jangan menyuruh agent sekadar mengalikan "base error" yang sebenarnya belum ada. Tetapkan `ContactResponseProfile` baru yang dipakai pemain dan AI, Exhibition dan Career, dari geometri contact aktual; grade 50:50 tetap hanya ringkasan kualitas, bukan instruksi paksa membuat kok gagal.

Baseline baru yang deterministik:

- Hit/reach tetap divalidasi dahulu seperti sekarang. Tidak ada random miss di luar physics.
- `timingSigned=Clamp(closestAt/.20,-1,1)` memakai nilai signed closest-approach yang sudah dihitung. `contactDeficit=1-LastContact`.
- Dalam basis arah atlet yang konsisten dengan EndSign, `sideSign=Sign(contactLocal.x)`; bila |x|<.05, nilainya 0. Ideal height/height span memakai definisi stroke existing (overhead 2.1/.7; low 1/.9).
- Error lateral meter: `.25*timingSigned + .10*sideSign*contactDeficit`.
- Error depth meter: `.35*timingSigned - .20*Clamp((idealHeight-contactHeight)/heightSpan,-1,1)`.
- Kalikan kedua error dengan modifier subskill Technique §3.6; tambahkan dalam basis court-right/court-forward ke target yang dipilih analog. Jangan clamp kembali ke area IN. Pertahankan solver drag/collision/net yang sama.
- Contact/timing ideal memberi error 0. Terlambat/terjangkau buruk menyebabkan penyimpangan yang arah dan besarnya dapat ditelusuri. Perbedaan Teknik tidak mengubah target pilihan pengguna atau menjadi aim assist.

Nilai amplitudo ini keputusan gameplay v1 baru, wajib diuji dengan early/ideal/late, forehand/backhand, change-ends, dan AI memakai pengukuran yang sama. Jangan mengganti nilai grade 85/65/40 atau stamina untuk menyamarkan tuning error. Jika pola arah error tidak cocok pada footage badminton, koreksi basis/kalibrasi yang terbukti salah dan catat perubahan; bukan menambahkan outcome lottery.

### 4.3 Pipeline kontak yang wajib dipertahankan

Urutannya: input → validasi posisi/reach/aturan oleh gameplay → satu commit flight → event kontak sah → pose impact/audio/feedback → follow-through/recovery. Jangan memberi otoritas hit pada event AnimationClip.

Teknik tap tetap immediate. Buffer input existing 0.16 detik bukan izin menambah wind-up. Preparation berjalan berdasarkan flight masuk yang sudah terlihat dan posisi atlet; saat hit valid, driver menampilkan contact pose pada frame presentasi yang sama, lalu meneruskan follow-through. Jangan memutar backswing penuh setelah tombol ditekan dan menahan kok menunggu animasi.

IK hanya mengoreksi kontak yang sudah valid di dalam reach. Tidak meregangkan bone, menarik pemain, atau mengubah arah kok sebelum contact yang diterima gameplay. Root position tetap milik simulation controller, bukan sekaligus root motion dan controller.

### 4.4 Motion yang harus dibuat

- Ready stance: lutut lentur, berat badan siap, raket di depan, tangan bebas rileks dan bergerak mengikuti badan. Siku tidak terkunci bertolak pinggang.
- Split-step sebagai reaksi pada pukulan lawan yang terlihat. Tidak menjadi jeda input wajib.
- Shuffle kiri/kanan; langkah maju dan lunge; chasse/crossover ke belakang; push-off, pengereman dan recovery. Kaki dan lutut harus punya siluet berbeda untuk gerakan berbeda.
- Forehand/backhand high strokes, net/lift rendah, short/flick serve. Defensive block boleh menjadi varian pose kontekstual tanpa tombol keenam baru.
- Jump preparation, rotasi pinggul/bahu di udara, follow-through, landing dengan fleksi lutut, recovery. Tidak ada kendali udara tak terbatas atau melayang.
- Free arm mengikuti fase stroke, torso dan akselerasi; elbow hint di torso-local space berubah halus, tidak satu world vector untuk semua arah dan change-ends.
- Foot planting mengikuti kontak dan phase langkah. Jangan menggeser target plant ke posisi baru saat masih terlihat menapak. Jika jarak plant tidak valid, transisikan ke langkah pemulihan yang nyata.

Gunakan clip authored untuk gerakan utama dan IK sebagai koreksi. Blend upper/lower body hanya saat tidak memutus rotasi tubuh yang menyatu; jangan menempelkan smash pada tubuh yang masih menjalankan idle biasa.

### 4.5 Replay dan save pose

Pose snapshot menyimpan state/clipID, normalized phase, movement phase, foot plants, handedness dan versi rig yang diperlukan. Gunakan waktu simulasi/elapsed yang tersimpan, bukan jam sistem. Replay memulihkan pose dan trajectory asli, tidak menjalankan hit, RNG atau reward lagi.

Replay normal ditawarkan setelah game/set selesai sesuai arahan terbaru, bukan memotong tiap rally. Default satu atau dua highlight pendek total≤8 detik per game, dapat dilewati. Pertahankan tiga mode angle existing. Challenge memakai replay ground truth yang terpisah; pengaturan replay OFF tidak menghapus hak challenge.

## 5. Aset karakter gratis dan integrasi

### 5.1 Paket yang dipakai

1. Quaternius Universal Base Characters **Standard**: sumber terpilih, CC0. Gambar Standard resmi menampilkan dua tubuh dan lima gaya rambut gratis. Arsip yang pernah diaudit repo hanya menyediakan tubuh Superhero laki-laki/perempuan; jangan menyatakan Regular/Teen tersedia gratis dari marketing seluruh kit.
2. Quaternius Universal Animation Library **Standard**: CC0, dasar clip umum yang tersedia. Angka 120+ pada halaman mengacu pada keseluruhan library, bukan jumlah gratis yang sudah diverifikasi; tidak mengandung janji paket badminton lengkap.
3. Model/outfit/clip badminton orisinal yang dibuat di Blender dan dipasang ke rig yang sama.
4. Inter gratis/OFL sebagai tambahan font. Anton existing dipertahankan untuk identitas.

Mixamo bukan dependency wajib. Jangan membuat akun/upload model hanya untuk memenuhi plan bila native clip+rig sudah cukup. `com.unity.animation.rigging` juga bukan syarat wajib; current manifest belum memilikinya. Humanoid Animator dengan native IK/fixed-length solver dapat dipakai. Tambahkan sistem rig lain hanya bila ada kebutuhan teknis yang terukur, bukan karena nama package terdengar seperti solusi kualitas.

### 5.2 Pekerjaan mesh yang nyata

Adaptasi proporsi Superhero menjadi atlet secara sengaja, bukan hanya scale seluruh model atau mengganti warna torso. Jaga panjang anggota badan, shoulder width dan siluet lutut/ankle. Buat jersey tertutup dengan leher/lengan yang rapi, shorts olahraga, kaus kaki dan sepatu court; weights harus mengikuti skeleton yang sama.

Riwayat generator outfit pernah gagal pada sambungan bahu, celah depan shorts dan penutup toe. **Jangan menjalankan generator gagal yang sama lalu menyebutnya metode baru.** Gunakan modeling permukaan pakaian yang menyatu, transfer weights yang diperiksa dan koreksi deformasi. Body faces yang tertutup dapat disembunyikan dengan batas aman pada leher/lengan; tidak membuat lubang saat lunge.

Minimum varian pemain: dua identitas wajah/rambut yang terbaca, empat pilihan warna kulit wajar, dua susunan warna jersey dan preset sepatu court. Variasi kosmetik lain hanya muncul jika asetnya sudah jadi. Jangan memasukkan wajah tanpa mata/alis atau foto wajah ditempel pada bentuk kepala yang salah. Avatar preview menu harus memakai model/material yang sama dengan match.

### 5.3 Jangkauan tidak boleh berubah karena penampilan

`AthleteVisual.CanReach()` saat ini memakai panjang arm mesh. Ekstrak hit envelope yang terkalibrasi dari baseline gameplay sebelum mengganti tubuh. Costume/body variations tidak boleh memberi reach lebih panjang atau memendekkan pukulan secara diam-diam. Adapter mengubah visual ke kontak, bukan mengubah hasil aturan berdasarkan pilihan rambut/baju.

Simpan root controller, collider gameplay, actorID dan lawan AI. Ganti child visual melalui `CharacterVisualAdapter`. Humanoid bone mapping dibaca dari Avatar; jangan menyalin hardcoded path skeleton lama ke semua aset baru.

### 5.4 Batas awal aset

Target awal≤25.000 triangle per atlet termasuk pakaian/rambut, tekstur 1K sebagai baseline, material sesedikit yang benar-benar diperlukan (sasaran≤4/atlet), tanpa cloth simulation atau facial simulation berat. Itu budget kerja, bukan jaminan 30 FPS. Profil dua atlet singles **dan empat atlet doubles**; menu mungkin hanya membutuhkan satu atlet aktif.

Validasi front/back/side, idle, overhead, backhand, deep lunge, squat, jump dan landing. Preview diam yang bagus tidak cukup untuk menggantikan karakter aktif. Jika aset belum lolos, pertahankan fallback tanpa menandai task selesai; lanjutkan pekerjaan independen sampai penyebab spesifiknya dapat diselesaikan. Jangan mengganti kandidat berbayar atau mengurangi standar secara diam-diam.

## 6. Arena, kamera, crowd dan atmosfer

### 6.1 GOR beberapa lapangan

Pertahankan ukuran dan collision lapangan utama yang sudah benar: 13.4 m panjang, singles 5.18 m, doubles 6.10 m, garis 40 mm, net 1.524 m tengah/1.55 m tiang. Data/config yang sama dibaca mesh dan physics. Jangan membuat jalur collision kedua untuk lapangan samping.

Rancangan layout v1: hall sekitar 34×38 m, dinding samping sekitar X±17, lapangan dekoratif sejajar di X±10.5. Ini rancangan venue game, bukan klaim standar jarak semua GOR. Sesuaikan linings/beams/barriers existing yang masih berada di X±10 atau±4.7 agar tidak menembus lapangan baru.

Lapangan samping cukup lantai, marking dan net sederhana, sedikit lebih redup. Tidak ada pemain AI tambahan, skor, sound emitter, atau collider gameplay. `ArenaPart()` sudah menghapus collider pada dekor, jangan menambah pekerjaan add/remove yang tidak perlu.

### 6.2 Crowd

Mulai 40–60 silhouette kepala/bahu, 2–3 baris, dalam combined mesh/atlas atau beberapa chunk kecil. Budget awal≤3.000 triangle total crowd, shared material, tanpa Animator, SkinnedMeshRenderer, collider, Update individual atau shadow per orang. Variasi warna/tinggi sedikit dengan seed tetap; bukan kumpulan titik melayang atau NPC berkaki lengkap seperti versi lama.

Latihan memakai GOR pada gambar pertama: tribun sederhana di ujung jauh. Pada pertandingan Exhibition dan Career, penonton lebih dekat ke lapangan daripada di Latihan dan menempati minimal dua tribun berbeda. Tempatkan wasit yang terlihat di kursi dekat net, papan sponsor fiktif di samping lapangan, serta kursi atau meja atlet dengan tas olahraga di atasnya. Tas hanya dekorasi statis: tanpa animasi, angin, getaran, fisika atau interaksi. Semua properti di luar area permainan. Di Latihan saja, aktifkan bay seberang saat change-ends tertutup. Tribun pertandingan tetap pada posisi fisiknya saat bertukar sisi.

Arena utama paling terang. Uji tangkapan Latihan dan pertandingan dari kamera bermain yang sama, sebelum dan sesudah change-ends: tribun berbeda, wasit, papan samping, dan tas di atas furnitur terbaca tanpa menutupi kok atau garis legal. Papan bukan sistem sponsor atau kontrak Career.

### 6.3 Kamera dan skor arena

Kamera tetap belakang pemain, bukan diubah ke kamera penonton konsol. Prioritaskan kaki/lunge, net, batas legal dan kok. Kurangi ruang dinding/ceiling yang kosong; side courts dan crowd cukup memperjelas venue. Zoom/damping hanya sejauh menjaga lintasan tinggi/lompatan, tanpa hunting zoom mengikuti setiap pantulan kecil.

Hitung framing bersama exclusion rectangles joystick/tombol/HUD. Frustum test harus mencakup seluruh garis legal, near/far actor dan high-flight envelope, bukan hanya center court. Change-ends memakai orientasi pemain dan tidak mengubah arti analog atas. Tidak ada camera shake besar atau efek yang menyembunyikan kontak buruk.

Ubah ukuran awal scoreboard 3D dari sekitar 7.8×3.4 unit menjadi **3.2×1.2 m**, dua baris nama/skor sederhana pada dinding ujung. Hilangkan panel dekoratif besar di sekitarnya. Nama/event/score bersumber dari `MatchPresentationModel` yang sama dengan HUD; bukan dua formatter berbeda. Font dan spacing konsisten, informasi utama tetap HUD. Ukuran ini keputusan layout venue; ubah hanya bila frustum atau keterbacaan runtime menunjukkan kebutuhan konkret.

### 6.4 Audio dan ritme pertandingan

- Pakai impact rekaman berlisensi yang sudah ada, variasi sesuai teknik/intensitas dan satu event kontak sah.
- Footsteps berasal dari kaki yang benar-benar menapak. Squeak dipicu pengereman/perubahan arah, bukan setiap frame atau setiap langkah tanpa perbedaan.
- Room ambience pelan, reverb ringan, tepuk/cheer pendek pada poin penting. Crowd visual kecil masih dapat memberi suasana tanpa ratusan NPC.
- Pause/replay/restore tidak menggandakan one-shot impact. Replay boleh mempunyai playback audio terpisah dengan eventID/clock yang jelas, bukan memanggil gameplay contact lagi.
- Perkenalan lawan singkat, persiapan servis, jeda poin, pergantian sisi, ekspresi menang/kalah sederhana. Tidak musik, komentator, ledakan partikel, atau voice announcer wajib.
- Dengarkan runtime video bersuara normal speed. Status `AudioSource.isPlaying` atau file WAV ada bukan bukti suara cocok.

## 7. Persistence, transaksi hasil dan kegagalan save

### 7.1 Model penyimpanan

Simpan juga `competitionRulesetId`, kalender Gregorian, World Ranking, Race to Finals, Olympic Qualification ledger, national-team entries, squad/lineup, tie/rubber IDs serta job simulasi tanggal. Pertahankan keterkaitan `athleteId`, `pairId`, `countryId` dan identitas slot; hasil tim tidak ditulis sebagai kemenangan single pemain.

Pisahkan preference global, save Exhibition existing, dan setiap slot Career. Jangan menimpa `singles-v1.json` dengan Career. SlotID bukan nama atlet; satu slot menyimpan worldSeed/PRNG states, tanggal, atlet/appearance, akses event, entry/draw, pending match, ledger hasil/ranking/SP/prize, ageingDelta dan schemaVersion.

Pertahankan jalur `.tmp`/`.bak` dengan validasi. Gunakan satu writer terserialisasi per file target; capture immutable DTO pada titik aman, baru serialisasi/I/O tanpa mengubah Unity objects di worker. Save berikutnya yang masih berisi state lebih baru boleh di-coalesce; transaksi committed tidak boleh dibuang.

Autosave pada konfirmasi entry, perubahan kalender, training/upgrade/kosmetik, checkpoint dead-ball yang stabil, akhir match/event, pause/background. Jangan menulis seluruh buffer replay besar setiap render atau setiap gerakan slider. Simpan minimum state mid-match yang diperlukan untuk restore deterministik; batasi highlight history secara terpisah tanpa merusak kompatibilitas format lama.

### 7.2 Hasil harus exactly-once

Winner yang masih bisa dibalik oleh challenge belum merupakan hasil Career final. Tunggu review window selesai/diakhiri dan game/match resmi final. Token hasil berasal dari matchID, bukan tombol `Lanjut` atau timestamp UI.

```text
PrepareMatch:
  bentuk matchID + seed + context dari bracket terkunci
  simpan pendingMatch secara durable
  baru masuk lapangan / mulai simulasi

CommitCareerResult:
  jika matchID sudah committed: kembalikan receipt yang sama
  jika review masih pending: jangan commit
  copy state career
  masukkan hasil + advance bracket + SP + ledger yang relevan
  jika event selesai: apply placement points/prize/title sekali
  tandai resultID dan eventRewardID
  validasi relasi dan saldo
  persist atomic copy; hanya setelah berhasil publish state baru
```

Hasil final UI, perubahan kalender, dan ranking feed membaca receipt yang tersimpan. Double tap, reload layar hasil, ulang callback atau buka slot lain tidak menggandakan uang/poin/gelar. Simulate remainder memakai checkpoint pending yang sama, bukan seed baru.

Jika save gagal: pertahankan result pending di memori, tampilkan `Hasil belum tersimpan`, Retry, dan akibat keluar tanpa save. Jangan mengumumkan progres aman atau menghapus backup valid. Pada crash sebelum commit berhasil, checkpoint lama dapat dipulihkan; itu rollback ke state terakhir tersimpan, bukan klaim hasil baru sudah aman.

Kunci command domain untuk advance calendar, mulai event/match baru dan ganti slot selama hasil pending belum tersimpan. Membuka halaman baca boleh. Pengguna hanya dapat meninggalkan perubahan belum tersimpan setelah konsekuensinya dijelaskan. SaveStatus/receipt membawa `slotId`, `matchId` dan `revision`; callback save lama tidak boleh menandai slot lain sebagai Saved. Lock berada pada service domain, bukan sekadar membuat satu tombol abu-abu.

### 7.3 Load dan migrasi

Load memvalidasi versi, ukuran, rentang angka, duplicateIDs, bracket, ledger, saldo dan hubungan pending match sebelum memutasi runtime. Load tidak menulis ulang file. Backup/migrasi preserve byte asli sampai salinan baru tervalidasi. Jangan menebak game scores, atribut, spend ledger atau hasil yang tidak terdapat pada save lama.

Untuk pemulihan Career lama, periksa backup/history executor yang benar-benar ada; port domain logic satu per satu. Jangan copy seluruh `CourtPrototype`/`CourtUi` dari backup 15 November karena dapat menimpa perbaikan baru. Skema lama sampai 5 tidak berarti boleh reset ke 1; pilih versi migrasi berikutnya sesuai versi tertinggi yang benar-benar ditemukan.

### 7.4 Bug lock asli

Reproduksi file cadangan terkunci membuktikan mekanisme kegagalan, belum membuktikan proses penyebab kejadian asli. Lakukan satu trace terarah hanya file utama/`.tmp`/`.bak`, dengan budget awal 120 detik dan snapshot operasi open/close/replace/share flags/proses yang tersedia. Tidak menjalankan ratusan tes tanpa hipotesis, mematikan antivirus, force-close proses, atau mengganti atomic save dengan delete-first.

Perbaiki lifecycle/disposal jika terbukti internal handle; serialisasi writer jika terbukti overlap. Retry terbatas hanya bila kelas kegagalan sementara sudah teridentifikasi dan backup tetap aman. Status akar masalah tetap unresolved bila belum tertangkap. Perbaikan `SaveStatusModel` tidak boleh dilaporkan sebagai penyelesaian lock filesystem.

## 8. Pemetaan file dan kontrak kode

### 8.1 Teknologi UI final

Pindahkan seluruh UI pemain ke **uGUI resmi + TextMeshPro**, versi yang kompatibel dengan Unity 6000.3.18f1 tanpa upgrade engine/render pipeline. Ini keputusan teknis baru; manifest sekarang hanya memiliki modules.ui/uielements dan **belum** `com.unity.ugui`. Tambahkan package resmi gratis dan lock versi yang direkomendasikan editor ini. Tidak menambahkan framework UI/navigation/analytics pihak ketiga. Jangan menganggap TMP sudah tersedia karena `modules.ui` ada.

IMGUI tinggal untuk diagnostics developer. Migrasi internal boleh per layar, tetapi final tidak mempunyai dua HUD aktif atau dua pemroses touch pada area yang sama. Jangan mempertahankan IMGUI+UI Toolkit+uGUI sekaligus sebagai tiga sistem untuk pengguna.

### 8.2 File existing yang dimodifikasi

| File existing | Perubahan yang tepat |
|---|---|
| `Assets/Scripts/CourtUi.cs` | Pindahkan tampilan/routing ke presenter baru; hentikan hardcoded `UiActions`/`UiActionRect` untuk UI pemain setelah parity. Pertahankan semantik input/back melalui adapter. `DrawGameHud` lama dimatikan setelah HUD baru aktif. |
| `Assets/Scripts/CourtPrototype.cs` | Bridge session/match/pointer; perbaiki `OnApplicationPause`, SaveMatch/LoadMatch boundary, expose accepted contact dan immutable snapshot. Pertahankan physics/score/reach authority. |
| `Assets/Scripts/CourtFlow.cs` | Satukan klik persiapan/interval; bedakan context Exhibition/Career; jangan commit hasil saat review masih mungkin. |
| `Assets/Scripts/AthleteVisual.cs` | Facade visual/legacy fallback; ganti hardcoded rig binding untuk kandidat baru. Ekstrak ketergantungan `CanReach` pada panjang mesh. |
| `Assets/Scripts/CourtMotion.cs` | Feed displacement/velocity/contact ke satu motion driver. Pensiunkan animasi hidden primitive yang tidak diperlukan setelah dependensi collider diketahui. |
| `Assets/Scripts/CourtOpponent.cs` dan `OpponentProfile.cs` | Pisahkan athlete attributes/tactical identity dari difficulty; contextual recovery, observed-flight anticipation, pilihan pukulan legal. |
| `Assets/Scripts/CourtDoubles.cs` | Terapkan adapter yang sama pada 4 atlet; pertahankan servis/receiving/rotasi, tanpa memperluas Career Ganda. |
| `Assets/Scripts/CourtReplay.cs` | Simpan/restore phase rig baru; highlight setelah game; tidak memanggil hit/audio/reward live ulang. |
| `Assets/Scripts/CourtArena.cs` | Layout GOR, scoreboard lebih kecil, sumber data match yang sama, sambungkan backdrop. |
| `Assets/Scripts/CourtAudio.cs` | Event contact/plant/braking yang benar dan deduplikasi; ambience/crowd ringan. |
| `Assets/Scripts/LocalGameData.cs` | Preferences tetap terpisah; koordinator penulisan aman; jangan menghapus format lama atau mengubah save Exhibition menjadi Career. |
| `Assets/Scripts/SinglesMatch.cs` | Pertahankan skor/game history/aturan; tambahkan akses status final yang diperlukan adapter, tanpa rewrite core scoring. |
| `Assets/Tests/PlayMode/MobileUiTests.cs` | Ganti assertion historis yang melarang Career atau mengunci Rect/label MAIN lama. Pertahankan exhibition round-trip/input/save/rules yang masih relevan. |
| `Packages/manifest.json` dan package lock | Dependency UI resmi yang dipilih saja; versi dipin; tidak upgrade engine/URP. |

### 8.3 File baru atau dipulihkan (nama usulan, bukan klaim sudah ada)

| Lokasi | Tanggung jawab |
|---|---|
| `Assets/Scripts/UI/UiNavigator.cs` | Route stack, return context, modal, restore scroll/filter; ID route terpisah dari string terjemahan. |
| `Assets/Scripts/UI/UiInputRouter.cs` | Ownership pointerId, blok input ke court, menu release, shot down, jump/serve drag/release. |
| `Assets/Scripts/UI/MobileLayout.cs` | Safe area, density/fontscale, ukuran minimum dan layout responsif. |
| `Assets/Scripts/UI/MatchPresentationModel.cs` | Satu model nama/event/ronde/score/server/stamina untuk HUD, arena, replay dan result. |
| `Assets/Scripts/UI/SaveStatusModel.cs` | Status Idle/Saving/Saved/Failed beserta waktu dan retry; hidup melampaui pergantian route. |
| `Assets/Scripts/UI/HomePresenter.cs`, `MatchHudPresenter.cs`, `CareerPresenter.cs`, `SettingsPresenter.cs` | Mengisi view dan meneruskan command; tidak menghitung ranking/reward dari gambar UI. Pisahkan lebih jauh hanya jika memang diperlukan. |
| `Assets/Scripts/Career/CareerState.cs` | Schema data slot, ID, kalender, atlet, appearance, domain ledger; tanpa ketergantungan scene. |
| `Assets/Scripts/Career/CareerStore.cs` | Validasi/migrasi/atomic slot write, transaction receipts, koordinasi pending result. |
| `Assets/Scripts/Career/CareerWorld.cs` | Kalender, populasi, world simulation, weekly ranking dan expiry. |
| `Assets/Scripts/Career/CareerCompetition.cs` | Entry/qualifying/reserve/seed/draw, pending match dan apply result exactly-once. |
| `Assets/Scripts/Career/CareerTimeAdvance.cs` | Tick kalender asinkron, Stop/Resume, fase hari, durable checkpoint, job/slot/revision. |
| `Assets/Scripts/Career/CareerQualification.cs` | World Tour Race, Olympic ledger/quota, invitation, withdrawal dan pengganti. |
| `Assets/Scripts/Career/CareerNationalTeams.cs` | Negara lolos, pemanggilan skuad, lineup, simulasi rekan, tie/league/knockout Thomas dan medal receipt. |
| `Assets/Scripts/Career/CompetitionRuleset.cs` | Definisi format per edisi: jumlah peserta, stages, quota, points, dates, rulesSource dan game adaptations. |
| `Assets/Scripts/Career/CareerProgression.cs` | Stat/caps/SP bank/cost/respec ledger/fatigue/ageing; penghitungan murni yang bisa diuji. |
| `Assets/Scripts/Career/CareerArchive.cs` | View riwayat dan aggregate dari ledger, bukan counter UI kedua. |
| `Assets/Scripts/CourtCareer.cs` | Adapter partial ke runtime saat ini, session origin, mulai/resume/sim/return ke hub. Pulihkan nama lama bila tersedia. |
| `Assets/Scripts/CharacterVisualAdapter.cs` | Bind Humanoid, appearance, racket socket, scale dan validasi bone. |
| `Assets/Scripts/AthleteAnimationDriver.cs` dan `AthleteMotionProfile.cs` | Pemilik pose tunggal, motion families, phase/impact/recovery, foot events, clip/config. |
| `Assets/Scripts/HitEnvelope.cs` | Reach gameplay terkalibrasi yang tidak bergantung baju/mesh kosmetik. |
| `Assets/Scripts/ContactResponseProfile.cs` | Model error contact bersama §4.2a; basis stroke/end, parameter terversi, telemetry dan parity player/AI. |
| `Assets/Scripts/ArenaBackdrop.cs` | Profil Latihan/pertandingan, tribun dan properti statis sesuai §6.2, tanpa gameplay logic. |
| `Assets/Content/Career/` | Tabel tiers/calendar/caps/prizes/roster/countries/rulesV1 sebagai data versi; tidak di-hardcode berulang dalam UI. |
| `Assets/Art/Characters/`, `Assets/Animations/Badminton/`, `Assets/UI/`, `Assets/Resources/Fonts/Inter/` | Aset produksi, controller/clip, prefab view, font+license. Gunakan lokasi existing yang setara bila ada; jangan menduplikasi aset. |

File yang dipulihkan dari backup boleh mempertahankan nama historisnya. Tidak perlu membuat class kosong untuk setiap nama tabel; buat hanya modul yang mempunyai fungsi. Hindari memindah seluruh repo hanya untuk memenuhi struktur folder baru.

### 8.4 Kontrak integrasi

Contoh kontrak berikut adalah rancangan, bukan patch yang sudah dikompilasi. Pakai tipe equivalent existing bila benar-benar ada.

```csharp
public enum MatchOrigin { Exhibition, Career, Training }

[System.Serializable]
public sealed class MatchSessionContext
{
    public MatchOrigin origin;
    public string slotId;       // null untuk Exhibition/Training
    public string eventId;
    public string roundId;
    public string matchId;
    public string ruleSetId;    // dibekukan selama match
    public string athleteId;
    public string opponentId;
}

// Emit hanya setelah aturan/reach dan trajectory benar-benar committed.
public struct StrokeContact
{
    public string actorId;
    public string strokeId;
    public long simulationTick;
    public UnityEngine.Vector3 point;
    public UnityEngine.Vector3 outgoingVelocity;
}

public interface IAthletePresentation
{
    void PresentContact(in StrokeContact contact);
    // Movement dan pose snapshot menggunakan DTO rig-versioned yang sama
    // untuk live, replay dan restore; tidak menjalankan hit authority.
}
```

Command UI memanggil service domain dengan ID stabil; domain mengembalikan receipt/view state. Nama tombol/tulisan pemain tidak dipakai sebagai key. `MatchPresentationModel` disusun dari `MatchSessionContext` + match state + athlete appearance, menggantikan `EventName/OpponentName/TeamName` hardcoded di CourtUi.

**Kontrak sentuhan:** `pointerId → owner` ditetapkan saat down. Owner menyimpan posisi terakhirnya sendiri; up memakai koordinat release jari itu. Menu klik-on-release; stroke meneruskan `TapShot` saat down; jump/serve mempertahankan hold/drag/release. Pointer yang memulai scroll tidak berubah menjadi klik saat selesai. Pindah route/pause/focus-lost membatalkan semua owner dan charge. Raw touch lama dimatikan setelah adapter mencakup seluruh jalur; keyboard debug tetap dapat memakai input adapter terpisah.

### 8.5 Update dokumentasi dan tes lama

Tambahkan satu keputusan terkini dalam `05_DECISION_REGISTER.md` dengan ID berikutnya yang masih kosong pada executor; jangan menganggap D-065 pasti tersedia karena local repo mungkin lebih baru. Nyatakan bagian yang digantikan: no-career, zero-crowd, sumber font lama dan perombakan UI yang kini direncanakan. Pertahankan riwayat; jangan menulis ulang keputusan lama seolah dahulu tidak pernah berlaku.

Selaraskan header aktif PRD/GDD/DESIGN/ROADMAP dengan satu scope terkini, pindahkan detail historis ke bagian riwayat. Jangan mengedit `AI_RULES.md` atau file instruksi hanya untuk melewati pembatasan. Tidak membuat banyak WORKFLOW/worklog paralel yang isinya saling bertentangan. Revisi terbaru ini juga mengganti penundaan Olimpiade/Thomas, populasi 512/24 negara, season 364 hari, Worlds tahunan tanpa pengecualian, dan proses maju waktu yang tidak dapat dihentikan. Catat perubahan tersebut sebagai supersession; jangan mempertahankan dua spesifikasi aktif.

Tes `ExhibitionOnlyHomeHasNoCareerAndBothFormatsStillRoundTrip` dipecah: assertion no-career dicabut karena spesifikasi berubah, sedangkan round-trip tunggal/ganda dipertahankan. Tes yang mengunci layout MAIN/Rect lama diganti dengan tests fungsi, dp minimum, nonoverlap, input ownership, dan correct routing. Jangan sekadar menghapus semua tes gagal.

## 9. Eksekusi paralel dengan satu integrator

Gunakan maksimal 3 pekerjaan anak aktif bersamaan jika hanya ada 4 slot termasuk integrator. Banyak task tidak berarti banyak Unity Editor. Main agent menguasai shared core/persistence integration dan satu editor/test runner.

| Pemilik | Area | Tidak boleh saling ditimpa |
|---|---|---|
| Agent Character & Motion | Model/outfit/rig, motion profiles, driver baru | Tidak mengubah skor, file Career, atau max reach gameplay. |
| Agent UI & UX | UI prefabs, fonts, navigator, presenters, mobile layout | Tidak menghitung reward/ranking sendiri, tidak mengedit core match tanpa interface. |
| Agent Career Domain | Schema/store/world/entry/progression/ranking | Tidak mengedit prefab visual, Animator atau layout; gunakan session contract. |
| Main integrator | Shared CourtPrototype/CourtFlow/replay/contact/persistence/arena dan QA | Review semua diff, resolve ownership, jaga compatibility. |

Arena/audio dapat didelegasikan saat satu slot selesai; jangan membuat subagent kelima bersamaan lalu menganggap semua sedang aktif. Kerja internal berjalan menurut dependensi berikut:

1. Bekukan interface session/contact/appearance/save receipt dan audit dirty work tanpa reset.
2. UI membuat flow dengan data contoh terisolasi; Career membangun fungsi domain; Character mengerjakan model/gerak terhadap kontrak rig. Semua paralel pada file masing-masing.
3. Integrator menghubungkan data nyata. Placeholder tampilan tidak boleh tertinggal di build final.
4. Arena/audio/camera diintegrasikan terhadap kontrol/HUD dan motion yang sudah nyata.
5. Lakukan satu pengalaman menyeluruh, perbaiki masalah yang ditemukan, lalu ulang hanya skenario yang terdampak dan gate yang diwajibkan.

Ini satu scope final. Checkpoint internal tidak menjadi alasan menutup pekerjaan setelah satu batch kosmetik. Bila satu blocker aset tidak dapat diselesaikan setelah pendekatan berbeda yang wajar, laporkan defect spesifik dan lanjut area independen; jangan menghabiskan berulang kali waktu pada generator identik atau mengklaim karakter selesai.

## 10. Validasi dan Definition of Done

### 10.1 Skenario perilaku yang wajib dilalui

| ID | Skenario | Hasil yang harus terlihat/terbukti |
|---|---|---|
| UX01 | Fresh install → buat Career → daftar → qualifying/main → satu turnamen sampai selesai → hub | Langkah jelas; hasil/gelar/prize/ranking sinkron; tidak menjadi Exhibition berlabel Career. |
| UX02 | Kalah ronde pertama | Tetap ada jalan ke event berikutnya; kekalahan disimpan tanpa tombol rematch pembalik hasil. |
| UX03 | Home → resume match tersimpan | Tidak membuat match baru dahulu; nama/avatar/skor/server/ruleSet sama. |
| UX04 | Pause→Settings→Coba kontrol→kembali→resume | Tidak kehilangan konteks, waktu Career tidak maju, gesture tidak nyangkut. |
| UX05 | Sentuh menu dengan jari 1, gerakkan jari 2; joystick+stroke; joystick+jump-swipe; background saat charge | Tidak salah klik, tidak ada hit bocor/charge nyangkut; shot down tetap immediate. |
| UX06 | Text scale 130%, safe area 640×360 dp dan layar memanjang/notch | Touch ≥48 dp, kontrol rally 56–64 dp; teks tidak overlap/diperkecil tak terbaca. |
| UX07 | Nama panjang, slot kosong, tak ada save, entry ditolak/reserve/full | Tidak ada tombol mati tanpa alasan atau teks terpotong yang menghilangkan keputusan. |
| CR01 | Final point dibalik challenge | Tidak ada reward atau bracket advancement prematur. |
| CR02 | Double tap Lanjut/reload hasil/callback duplikat | Saldo, SP, poin, gelar dan ronde diterapkan sekali. |
| CR03 | Ranking umur hasil 363→364 hari | Hasil keluar pada batas tepat; junior/domestik/dunia tidak tercampur. |
| CR04 | Unranked masuk qualifying setelah lisensi; poin dunia habis | Tidak dianggap rank 0; tetap ada entry feeder yang sungguh dapat diperoleh. |
| CR05 | Training→upgrade→respec→respec lagi | Cap/harga benar; refund 90% per bank/epoch; unspent SP tidak dipotong; refund kedua tanpa belanja=0. |
| CR06 | Ganti kosmetik/body variant; bandingkan country pada creation fixtures | Kosmetik tidak mengubah stat/reach. Country dipilih saat creation dan terkunci di slot v1; eligibility tidak berubah karena wardrobe. Identitas konsisten hub/match/replay/result. |
| CR07 | Switch slot dan reopen app | Seed, kalender, avatar, pending match dan ledger independen. |
| CR08 | Simulasi ≥10 musim, 800 atlet; stress 1024 | Tidak duplikat ID, roster kurang, overlap entry, bracket rusak, ranking stuck, ukuran data tak terbatas. |
| CR09 | Lewati deadline, isi Q1…Q8, reload pada fase hari yang sama | Entry diputuskan sekali; qualifier mengisi slot tetap; seed/matchID tidak berubah; tidak macet pada tanggal yang sama. |
| CR10 | Olimpiade 38 peserta, kuota negara/konfederasi, decline/realokasi | Tidak overquota, tidak mengisi memakai atlet tanpa syarat; group 38→13→8→4→2 dan bronze konsisten. |
| CR11 | World Ranking, Race to Finals, Olympic ledger | Event masuk hanya ke ledger yang tepat; tidak memakai World top8 sebagai Race top8; tidak double count event. |
| CR12 | Tahun 2028/2032 dan 2029 | Olimpiade tiap 4 tahun; Worlds absen pada tahun Olimpiade; Thomas hanya tahun genap; leap day dan deadline tetap tepat. |
| CR13 | Thomas: kalah tunggal tetapi negara menang; menang tunggal tetapi negara kalah; cadangan | Skor negara, role, poin individu, gelar dan reward berbeda dengan benar; rubber NotNeeded tidak dibuat sebagai match palsu. |
| CR14 | Thomas 24 tim, 4 putaran lalu 12 knockout | Setiap tim4 tie tanpa rematch; setiap putaran12 tie; 4 bye menghasilkan8 QF; total stage/medal tetap. |
| TIME01 | Stop ketika tick dihitung atau disimpan | Respons status ≤100 ms; maksimal current tick selesai; tidak memulai hari baru dan tidak rollback. |
| TIME02 | Advance 10 hari dibanding stop hari 4 lalu resume | Snapshot/PRNG/hasil/ranking/ledger akhir identik; hanya pacing berbeda. |
| TIME03 | Background/kill sebelum atau sesudah commit | Restore snapshot valid terakhir; tidak auto-resume; callback tidak mengubah slot lain. |
| TIME04 | Save tick gagal lalu Retry | Tanggal committed tetap; candidate/seed sama; tidak reroll atau skip. |
| TIME05 | Deadline, undangan tim, match pemain, challenge pending | Auto-stop tepat sebelum keputusan; tidak autoaccept atau menyimulasikan pertandingan pengguna tanpa perintah. |
| GP01 | Serve/clear/drop/net/lift/smash dalam rally normal | Perbedaan lintasan/pose terbaca, kontak sekali, free elbow dan kaki natural. |
| GP02 | 14–14,20–20,game penentu 8; change sides; challenge; pause/replay/restore | Aturan Official 15 dan input orientasi tidak regresi. |
| GP03 | Rig lama vs baru pada contact points sama | HitEnvelope tidak berubah karena outfit; tidak ada bone stretch/rescue teleport. |
| GP04 | Ganda exhibition 4 atlet | Semua actor/camera/servis/rotasi/pose/replay tetap berfungsi; bukan diuji 2 atlet saja. |
| SV01 | Save gagal/open backup terkunci; pindah Pause/background | Error tidak hilang; save valid terakhir aman; retry tidak menggandakan hasil. |
| SV02 | Terputus sebelum/selama/setelah atomic commit; malformed/migrasi save | Tidak korup live state; restore/migrasi tidak menebak data; token konsisten. |

Skenario dapat digabung dalam tes terfokus; tabel bukan perintah menjalankan seluruh suite untuk setiap perubahan warna. Unit/property tests bermanfaat untuk ledger/idempotence/expiry/scoring/input ownership. Penilaian pakaian/siku/gerak membutuhkan video normal-speed dan inspeksi visual, bukan assertion beberapa sudut tulang saja.

### 10.2 Bukti yang diserahkan agent

- Daftar file yang benar-benar diubah dengan tujuan singkat, dependency/asset provenance dan commit/source snapshot yang dipakai.
- Screenshot Home, CareerHub, TournamentEntry, BracketRound, Athlete, Ranking, Setup, HUD, Pause, Result pada ukuran mobile yang sama. Mockup terpisah diberi label; jangan dipakai sebagai screenshot runtime.
- Video normal-speed satu perjalanan Career utuh dari hub hingga match/result/kembali, dengan audio; tambahan closeup idle/lateral/lunge/overhead/jump untuk melihat mesh dan sendi.
- Hasil test terfokus dan edgecase yang relevan. Tes historis tidak dipakai sebagai bukti source baru.
- Profil CPU/GPU frame time, pacing, memory peak, dua/empat atlet, jumlah batches/triangles, size package+installedassets+data, sesi cukup lama untuk melihat stabilitas.
- Bukti Android fisik hanya dilabeli lulus jika benar-benar dijalankan pada perangkat sesuai izin. Target 30 FPS berarti budget sekitar 33.3 ms per frame, bukan angka `Application.targetFrameRate=30`. PC tidak membuktikan 30 FPS di HP 4 GB.
- Semua blocker tersisa disebut dengan status tepat: belum dibuat, belum diuji, gagal, atau memang ditunda. Tidak menutup task hanya karena build berhasil.

### 10.3 Standar kualitas untuk menghindari tampilan dan gameplay generik

1. Dari Home pengguna tahu cara melanjutkan bermain tanpa membaca panduan panjang.
2. Hub Career memiliki satu kegiatan nyata berikutnya; tidak disesaki kartu metrik kosong.
3. Pengguna bisa menjelaskan mengapa eligible, ditolak, gugur, naik ranking atau kehilangan poin.
4. Karakter terlihat sebagai atlet berjersey/shorts/sepatu court; muka terbaca di menu; tubuh, lutut dan free arm ikut stroke.
5. Animasi tidak sekadar loop jalan sama yang diputar segala arah; impact tidak menunggu animasi.
6. Clear/drop/net/lift/smash menghasilkan keputusan ruang yang berbeda; AI tidak memukul dari luar reach atau membaca input masa depan.
7. Latihan mempertahankan latar jauh; pertandingan memakai beberapa tribun lebih dekat dan properti tepi lapangan sesuai §6.2.
8. Tipografi, komposisi, spacing, warna dan ikon konsisten; tidak menambahkan glow, gradient, panel atau badge hanya untuk mengisi layar.
9. Hasil kompetisi punya akibat yang tersimpan, bukan confetti dan teks motivasi tanpa perubahan world state.
10. Pengguna memegang kendali: tidak ada autoentry, waiting dunia nyata, popup spam, upgrade wajib atau uang premium.

**Selesai** berarti seluruh scope aktif di dokumen ini telah terhubung dan playable, masalah yang terlihat telah diperbaiki, dan bukti jujur tersedia. Quality review pemilik tetap pada pengalaman lengkap; bukan pembuktian bahwa agent bisa membuat daftar task panjang.

## 11. Referensi

### Repo yang benar-benar ditelaah

Semua link berikut dipin ke commit yang diperiksa, sehingga keputusan baru tidak tercampur dengan perubahan branch sesudahnya:

- [GDD](https://github.com/awedg17/JustSmash/blob/e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f/docs/01_GDD.md)
- [Decision Register](https://github.com/awedg17/JustSmash/blob/e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f/docs/05_DECISION_REGISTER.md)
- [Architecture dan riwayat Career](https://github.com/awedg17/JustSmash/blob/e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f/docs/ARCHITECTURE.md)
- [Design](https://github.com/awedg17/JustSmash/blob/e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f/docs/DESIGN.md)
- [Referensi UI](https://github.com/awedg17/JustSmash/blob/e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f/docs/UI_REFERENSI.md)
- [Testing dan audit aset historis](https://github.com/awedg17/JustSmash/blob/e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f/docs/TESTING.md)
- [CourtUi.cs](https://github.com/awedg17/JustSmash/blob/e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f/Assets/Scripts/CourtUi.cs)
- [CourtPrototype.cs](https://github.com/awedg17/JustSmash/blob/e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f/Assets/Scripts/CourtPrototype.cs)
- [AthleteVisual.cs](https://github.com/awedg17/JustSmash/blob/e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f/Assets/Scripts/AthleteVisual.cs)
- [Packages manifest](https://github.com/awedg17/JustSmash/blob/e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f/Packages/manifest.json)

### Sumber primer tambahan yang diperiksa

- [Quaternius Universal Base Characters](https://quaternius.itch.io/universal-base-characters): Standard gratis; CC0; marketing keseluruhan kit tidak sama subset free yang pernah diaudit.
- [Quaternius Universal Animation Library](https://quaternius.itch.io/universal-animation-library): Standard gratis; clip generik, bukan jaminan badminton mocap.
- [Android: Make apps more accessible](https://developer.android.com/guide/topics/ui/accessibility/apps): target 48 dp dan dasar keterbacaan/kontras.
- [Unity: IMGUI](https://docs.unity3d.com/6000.0/Documentation/Manual/GUIScriptingGuide.html): terutama programmer/debug; bukan pilihan umum untuk UI pemain.
- [Unity UI/uGUI](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/index.html): Canvas dan sistem UI berbasis GameObject.
- [Inter](https://rsms.me/inter/): font terbuka/OFL, angka tabular.
- [PBSI: persetujuan 3×15, mulai 4 Januari 2027](https://pbsi.id/2026/04/26/bwf-resmi-setujui-sistem-skor-15-x-3-berlaku-mulai-4-januari-2027/): konteks tanggal aturan; tabel kompetisi/ranking dalam plan tetap desain fiktif JustSmash.

Referensi BWF ranking 2018 yang ada di GDD adalah sumber historis untuk riset mekanisme, bukan verifikasi tabel poin 2026. Rencana ini sengaja menetapkan tabel balancing sendiri dengan label yang jelas. Tidak ada klaim game/aplikasi/aset pihak ketiga sudah dijalankan hanya berdasarkan listing atau source.
