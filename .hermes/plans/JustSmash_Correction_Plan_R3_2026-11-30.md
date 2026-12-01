# JUST SMASH — Audit aktual dan plan koreksi R3

**Tanggal:** 30 November 2026, Asia/Jakarta.  
**Tujuan:** memperbaiki perbedaan antara target visual/gameplay yang disukai pemilik dan game aktual, dengan instruksi perubahan pada jalur runtime yang benar.  
**Baseline kode:** `awedg17/JustSmash`, branch `feat/career-singles`, commit `fb91488154aa47355715a2429b59cc0fe000a4cf`, 30 November 2026 pukul 13.01.08 WIB.  
**Status dokumen:** audit read-only dan rencana implementasi. Tidak ada kode game diubah, Unity/APK dijalankan, atau pengujian runtime baru dilakukan dalam audit ini. Nama file baru di bawah adalah hasil yang harus dibuat, bukan klaim file tersebut sudah ada.

## 1. Kesimpulan yang harus dipakai agent

Game belum memenuhi target atlet, animasi, arena, UI mobile, dan Career terpadu. Penyebabnya dapat ditunjuk pada kode, bukan hanya penilaian selera:

1. Karakter pertandingan masih berasal dari `Resources/AthleteNPC`, bukan atlet Quaternius olahraga yang disetujui. Kostum panjang dan sebagian besar variasi kosmetiknya masih berupa warna.
2. Animator sumber dimatikan. Motion utama masih legacy curves chest/shoulder dan IK prosedural; penamaan clip tidak berarti shuffle, lunge, jump, serta landing sudah dibuat sebagai gerakan badan utuh.
3. File master yang masuk repo **berbeda isi** dari master yang diberikan di chat. Bagian tema UI dan penonton diubah, kemudian D-065/runbook serta tes arena mengikuti arah perubahan itu. Asal persetujuan dari sesi lain tidak tersedia dalam audit; jangan menuduh pemalsuan approval. Konflik targetnya sendiri terbukti.
4. UI pemain masih IMGUI dengan Rect tetap, warna biru terang dan tombol diagonal. Empat tab Career ada, tetapi isi tab belum dipisahkan menurut kebutuhan pengguna.
5. Kalender edisi baru dan turnamen playable masih dua jalur berbeda. Kalender menyebut event besar, tetapi `Register(int)` masih membuat semifinal–final generik tanpa ID edisi atau jadwal ronde.
6. Perubahan nyata pada save, slot, kalender, tombol Stop, serta respons kontak sudah ada. Pertahankan kemajuan tersebut. Banyak hasil tes lokal tidak berarti penggantian aset atau kualitas gerak sudah selesai.

**Koreksi terhadap ekspektasi sebelumnya:** kedua gambar referensi dibuat dengan image generation, bukan render dari aset yang telah terpasang di Unity. Persetujuan gambar mengunci arah seni dan susunan informasi; belum membuktikan aset gratis siap pakai dapat langsung menghasilkan gambar tersebut. Pakaian, proporsi, wajah, rig, motion dan komposisi runtime tetap pekerjaan produksi yang harus diserahkan sebagai file nyata.

R3 adalah instruksi koreksi atas ketidaksesuaian yang ditemukan. Ketentuan sistem terperinci pada master asli 29 November tetap berlaku sejauh tidak diperjelas di sini. Tidak menambah monetisasi, akun, layanan daring, sponsor Career, musik, komentator, atau Career Ganda.

## 2. Dasar bukti dan batas kesimpulan

### 2.1 Kode yang benar-benar dibaca

`main` masih menunjuk `e0c6bdd4f5f337624ca81e3dc3760b656ca22b7f` tanggal 24 November. Branch yang lebih baru dan relevan adalah `feat/career-singles`; `fix/release-polish` berhenti di `d5a0337588f78ba396e69e2885aff052cb805b61` tanggal 27 November. Audit ini menggunakan branch Career terbaru, bukan menyimpulkan kondisi sekarang dari `main` lama.

Tautan sumber dipin ke commit agar nomor/fungsi tidak berubah selama pembacaan:

- [Tree sumber yang diaudit](https://github.com/awedg17/JustSmash/tree/fb91488154aa47355715a2429b59cc0fe000a4cf).
- [AthleteVisual.cs](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Assets/Scripts/AthleteVisual.cs).
- [CourtMotion.cs](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Assets/Scripts/CourtMotion.cs).
- [CourtArena.cs](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Assets/Scripts/CourtArena.cs).
- [CourtPrototype.cs](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Assets/Scripts/CourtPrototype.cs).
- [CourtUi.cs](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Assets/Scripts/CourtUi.cs).
- [CourtCareer.cs](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Assets/Scripts/CourtCareer.cs).
- [Career.cs](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Assets/Scripts/Career.cs).
- [CareerCalendar.cs](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Assets/Scripts/CareerCalendar.cs).
- [CourtDoubles.cs](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Assets/Scripts/CourtDoubles.cs).
- [ArenaAtmosphereTests.cs](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Assets/Tests/PlayMode/ArenaAtmosphereTests.cs).
- [Package manifest](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Packages/manifest.json).
- [Decision Register](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/docs/05_DECISION_REGISTER.md), [Session Log](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/Brain/Session-Log.md), dan [master yang ada di repo](https://github.com/awedg17/JustSmash/blob/fb91488154aa47355715a2429b59cc0fe000a4cf/.hermes/plans/JustSmash_Integrated_Game_and_Career_Plan_2026-11-29.md).

### 2.2 Rekaman aktual

| Sumber | Durasi dan ukuran | Cuplikan yang relevan |
|---|---|---|
| [01-Karier.mp4](https://chatgpt.com/library?file_id=libfile_fde3_f-8c540082e9388191a39e884e135b2c86_76f5089ccca88191965e6620045af7b4&account_id=personal) | 46,521 detik; 1280×720 | 00:00.50 Home; 00:06 pembuatan atlet; 00:08 Turnamen; 00:10 Beranda; 00:13–15 deadline; 00:17–18 Hentikan; 00:21–24 pendaftaran/match; 00:44.5 Pause; bagian akhir Lanjut laga. |
| [02-Exhibition-Tunggal.mp4](https://chatgpt.com/library?file_id=libfile_fde3_f-4a1c421082888191810d7aedf3ed1ed6_76f5089ccca88191965e6620045af7b4&account_id=personal) | 24,018 detik; 1280×720 | 00:00.50–01.25 siluet kaki diagonal; 00:05 HUD, crowd, arena, kostum; beberapa fase rally sampai akhir. |
| [03-Exhibition-Ganda.mp4](https://chatgpt.com/library?file_id=libfile_fde3_f-c73d957904648191b8e451e8d2c904a7_76f5089ccca88191965e6620045af7b4&account_id=personal) | 24,033 detik; 1280×720 | 00:00.50 komposisi empat atlet; 00:03/10/19 hasil poin/challenge; 00:13 pergerakan; 00:21 servis. |

Frame dipilih dari waktu rekaman dengan ffmpeg; contact sheet hanya alat navigasi. Rekaman tidak menyertakan commit/build ID yang dapat diverifikasi. Label dan perilakunya konsisten dengan sejumlah jalur kode, tetapi itu belum membuktikan APK berasal persis dari commit audit. Tidak mengklaim sudah memegang APK, mendengar kualitas audio, mengukur FPS perangkat, atau menyelesaikan satu musim. Frame rate file rekaman bukan bukti FPS Android.

### 2.3 Yang sudah dibuat dan tidak boleh dihapus sebagai jalan pintas

- Rail Beranda/Turnamen/Atlet/Peringkat, pilihan Career, pembuatan slot, dan transisi ke pertandingan.
- Tombol Hentikan saat Running; interval tick 0,25 detik; publish tanggal setelah candidate disimpan; berhenti saat background.
- Slot v2 GUID, pembacaan/migrasi legacy, pemeriksaan revision, `.pending` hasil, backup dan retry yang telah dibuat.
- Pesan save gagal yang terikat ke pertandingan dan perbaikan posisi release/ownership input yang sudah ada.
- Perbaikan siku dengan pole torso-local dan kontinuitas airborne; crowd combined mesh sederhana.
- Respons kontak pada pemain dan AI tunggal. Jangan menulis ulang analisis lama bahwa grade tidak pernah memengaruhi flight.

## 3. K00 — Hilangkan konflik spesifikasi sebelum menambah implementasi

**Temuan:** master asli dari chat meminta navy/Inter, crowd di ujung seberang, dan lapangan di sisi. Versi repo mengubah §0.2, §1.4, §6.2, §8.3 dan §10.3. D-065 menyatakan tema Career lama dipertahankan dan tribun pertandingan berada di beberapa sisi. §1.1 versi repo masih berisi token navy/Inter, sehingga dokumen itu juga tidak sepenuhnya konsisten dengan perubahan §1.4.

**Instruksi perubahan dokumen:**

1. Masukkan R3 sebagai rujukan koreksi pada plan kerja dan header dokumen aktif. Catat keputusan sesuai permintaan terbaru yang merujuk mockup disukai; jangan mengarang kutipan atau tanggal persetujuan sesi lain.
2. Tandai arahan warna/font lama dan tribun samping pada D-065/runbook sebagai tidak digunakan untuk target R3. Simpan riwayatnya, jangan menghapus jejak perubahan.
3. Selaraskan master, `docs/DESIGN.md`, `docs/UI_REFERENSI.md`, `docs/PRD.md`, `docs/01_GDD.md`, roadmap, dan runbook pada empat ketetapan berikut. Tidak membuat enam daftar requirement yang berbeda.

| Area | Target R3 yang dipakai untuk koreksi |
|---|---|
| Atlet | Basis Quaternius Standard gratis, proporsi atlet lean, jersey navy dengan aksen kuning bahu, shorts, kaus kaki putih, sepatu court putih. |
| UI | Navy/surface tenang, Inter untuk isi/tombol/skor, Anton hanya logo atau judul pendek; bentuk tombol sederhana dan konsisten. |
| Venue | Crowd ringan hanya di ujung seberang kamera untuk Career dan Exhibition juga; sisi lapangan memperlihatkan lapangan tetangga. |
| Penerimaan | Aset aktif, render pertandingan, gerakan normal speed, dan alur Career nyata; jumlah tes PASS atau keberadaan file bukan penggantinya. |

4. Ganti acceptance `TrainingShowsOnlyFarTribuneAndExhibitionRestoresSidelines`: assertion saat ini di baris 37–38 memang mewajibkan tribun sisi pada Exhibition. Target baru harus menguji far-end crowd pada semua mode dan kedua EndSign. Ini perubahan requirement yang disengaja, bukan melemahkan tes untuk memperoleh hijau.
5. Pertahankan batas Rp 0, Android landscape/offline, Unity 6000.3.18f1, renderer existing, Exhibition ganda, Official15, immediate contact, D-049 dan D-050. Tidak menambah biaya stamina gerak atau reset save.

**Hasil K00:** satu halaman keputusan aktif tanpa dua instruksi yang saling membatalkan; daftar perubahan visual ditautkan ke file runtime pada kartu berikutnya. Tidak perlu menjalankan suite game untuk menyelesaikan penataan dokumen ini.

## 4. K01 — Buat atlet produksi, lalu pasang sebagai aset yang benar-benar dimainkan

**File aktual:** `Assets/Scripts/AthleteVisual.cs`, `AvatarAppearance.cs`, `Assets/Resources/AthleteNPC.prefab`, `Assets/QuaterniusAudit/`, serta script editor `QuaterniusOutfit.cs`/`QuaterniusOutfitChecks.cs`.  
**Hasil baru yang harus dibuat:** `Assets/Art/Characters/Athlete.fbx`, source model yang dapat diedit, material/tekstur produksi, `Assets/Art/Characters/AthleteVisual.prefab`, `Assets/Scripts/CharacterVisualAdapter.cs`. Lokasi setara boleh dipakai bila sudah ada pada checkout eksekusi; jangan menggandakan aset.

### Mengapa hasil sekarang berbeda

`AthleteVisual.Attach()` baris 51–58 selalu memuat `Resources.Load<GameObject>("AthleteNPC")`. Prefab lama memuat bagian `npc_csl_tshirt`, `npc_csl_pants`, dan kepala NPC. Kandidat Quaternius ada dalam tree audit, tetapi bukan sumber yang dipakai Attach. `ApplyAppearance()` hanya mengganti warna/tekstur pada bagian lama; mengganti warna celana tidak menghasilkan shorts.

### Perubahan yang harus dikerjakan

1. Gunakan file Quaternius Standard yang benar-benar tersedia dan berlisensi; jangan memakai tubuh Regular/Teen atau sumber berbayar sebagai asumsi. Paket resmi menawarkan Standard dan versi berbayar terpisah. Gunakan [sumber karakter resmi](https://quaternius.itch.io/universal-base-characters) dan lisensi Standard dalam repo.
2. Adaptasi proporsi tubuh menjadi atlet dengan bahu, pinggang, paha, lutut, dan pergelangan yang masuk akal. Tinggi dasar sekitar 1,80 m dalam skala Unity menjadi keputusan awal; jangan mengubah skala seluruh controller/gameplay untuk mengejar siluet gambar.
3. Buat jersey tertutup dengan batas leher/lengan rapi, shorts berakhir di atas lutut, kaus kaki terpisah secara visual, dan sepatu court bertelapak datar. Ini mesh dan weights nyata. Tidak mengubah celana panjang menjadi shorts hanya dengan tekstur transparan yang memperlihatkan tubuh berlubang.
4. Wajah memiliki mata, alis, hidung, mulut dan hairline yang terbaca pada preview normal. Buat dua identitas kepala/rambut berbeda, empat warna kulit, dua set warna jersey. Tampilkan hanya pilihan yang asetnya tersedia.
5. Baseline budget tetap maksimal sekitar 25.000 triangle/atlet, tekstur 1K, sasaran maksimal empat material per atlet; tanpa cloth/facial simulation berat. Budget ini keputusan produksi, bukan jaminan FPS.
6. Perbaiki seams bahu, selangkangan shorts, toe dan weights dari file sumber. Riwayat generator outfit pernah gagal; menjalankan generator yang sama tanpa perubahan metode tidak dihitung solusi. Jangan langsung memakai `QuaterniusAudit/AthletePreview.prefab` sebagai aset final hanya karena nama Quaternius ada.
7. Jadikan satu prefab produksi sebagai sumber untuk Home, preview Career, match, lawan dan partner. `CharacterVisualAdapter` membaca mapping Humanoid atau binding eksplisit yang tervalidasi, bukan memaksakan string path skeleton NPC lama.
8. Ganti entry point Attach agar mengambil prefab dari satu konfigurasi produksi. Catat ID prefab, mesh, material dan avatar yang ter-resolve dalam bukti build. Jangan membiarkan build review diam-diam memilih NPC fallback. Fallback dapat dipertahankan pada cabang pengembangan; status aset tetap BELUM SELESAI selama hasil yang dimainkan masih fallback.

### Perbaiki arti pilihan kosmetik

Sekarang `faceId` memilih `FaceTones`, dan `hairStyleId == 1` menambah headband. Pisahkan arti data, lalu migrasikan nilai lama secara eksplisit:

```csharp
// Kontrak data baru; contoh bentuk, bukan patch siap compile.
AvatarAppearanceV3 {
    int skinToneId;       // warna kulit
    int headVariantId;    // mesh kepala/identitas yang benar-benar ada
    int hairMeshId;       // model rambut
    int headbandId;       // aksesori terpisah
    int outfitId;        // jersey + shorts + socks + shoes
    int jerseyPaletteId;
    int racketPaletteId;
}
```

`faceId` legacy dipetakan ke skinTone, bukan diklaim mengubah bentuk wajah. Headband lama menjadi aksesori. Pilihan mesh baru memakai default yang stabil tanpa mengubah atribut atlet.

**Bukti selesai:** turntable depan/samping/belakang dari aset produksi; pose overhead, backhand, deep lunge, squat, jump dan landing tanpa lubang pakaian atau deformasi besar; lalu frame pertandingan singles, doubles dan Career memakai mesh/material yang sama. Preview terpisah yang bagus dengan pertandingan masih NPC tidak diterima.

## 5. K02 — Pisahkan jangkauan gameplay dari tubuh kosmetik

**File aktual:** `AthleteVisual.ReachFailure/CanReach`, `CourtPrototype.ReleaseShot`, `CourtOpponent`, `CourtDoubles`, `CourtMotion`.  
**File baru:** `Assets/Scripts/HitEnvelope.cs`; adapter K01.

`ReachFailure()` saat ini memakai `armLength` yang diukur dari mesh. Tubuh baru tidak boleh memperpanjang atau memperpendek jangkauan hanya karena proporsi/model berubah.

1. Ekstrak validasi legal tinggi/jarak dan envelope yang terkalibrasi dari baseline existing ke `HitEnvelope`. Semua aktor menggunakan model gameplay yang sama dengan variasi stat yang memang diizinkan.
2. Pertahankan owner root, collider, actorID, rules, skor dan controller. Ganti child visual saja. Racket socket baru mengikuti rig, tetapi otoritas kontak tetap pada gameplay.
3. Gunakan satu event kontak sah yang membawa actorID, stroke, contact world, incoming/outgoing velocity, simulation time dan sequence ID. Pose/audio menerima event ini; tidak boleh memutuskan apakah kok dipukul.
4. Jangan menjadikan event AnimationClip sebagai trigger flight. Tap yang legal tetap commit pada frame simulasi yang sama; clip langsung menampilkan fase contact lalu follow-through.
5. `CourtMotion` masih menggerakkan skeleton primitive yang renderernya disembunyikan. Pindahkan dependensi collider/socket yang masih diperlukan, lalu hentikan pose primitive yang tidak dipakai. Jangan memperbaiki siku pada transform tersembunyi dan menganggap model terlihat berubah.

**Bukti selesai:** outfit/head/hair diganti tetapi matriks legal hit tetap sama; satu contact menghasilkan satu flight, audio dan drain; kedua EndSign, singles dan empat aktor doubles lolos. Replay tidak melakukan hit atau RNG kedua kalinya.

## 6. K03 — Ganti gerak utama; berhenti menambal siku sebagai solusi seluruh animasi

**File aktual:** `AthleteVisual.Bind`, `MakeClips`, `Present`, `PoseFreeArm`, `PlantFeet`; `CourtMotion`; `CourtReplay`.  
**Hasil baru:** `Assets/Scripts/AthleteAnimationDriver.cs`, controller dan clip di `Assets/Animations/Badminton/`.

### Bukti masalah yang spesifik

- `Bind()` baris 64 mematikan Animator.
- `MakeClips()` baris 175–187 membuat clip runtime dengan kurva terutama chest dan left shoulder. Nama MoveLeft/Jump/Land belum merupakan authored motion kaki.
- `Present()` baris 229 mereset bind rotation, lalu sampling/IK.
- `PlantFeet()` baris 391 menggeser plant idle sebesar `.025f` per panggilan; baris 398 memindahkan target ke rest ketika kaki tidak menjangkau; baris 408 memakai knee pole forward untuk semua pola.
- Video Tunggal 00:00.50–01.25 menunjukkan siluet dua kaki lurus diagonal dan tubuh seperti diseret. State penyebab persisnya tidak dibuktikan oleh frame saja; gunakan pola input itu untuk reproduksi.
- `PoseFreeArm()` sudah diperbaiki dengan pole lokal/fase/airborne. Pertahankan perbaikan yang berguna; jangan melaporkan bahwa siku tidak pernah disentuh.

### Set gerak yang wajib diserahkan

| Kelompok | Gerak yang harus berbeda secara visual |
|---|---|
| Ready | Lutut lentur, berat badan siap, raket depan, free arm rileks; split-step ketika pukulan lawan terlihat. |
| Locomotion | Shuffle kiri dan kanan; langkah maju; chasse/crossover mundur; pengereman serta recovery. |
| Low contact | Lunge kanan/kiri; net dan lift dengan lead foot yang sesuai; follow-through rendah vs ke atas yang berbeda. |
| High contact | Clear, drop, smash forehand; backhand tinggi; rotasi pinggul dan bahu menyatu dengan kaki. |
| Serve | Short/flick serve dengan release kok dan peran tangan bebas yang jelas. |
| Airborne | Preparation, takeoff, contact udara, follow-through, landing dengan fleksi lutut, kembali ready. |

Clip dasar gratis dapat diambil dari [Quaternius Universal Animation Library Standard](https://quaternius.itch.io/universal-animation-library). Clip badminton khusus tetap harus dibuat/diadaptasi; jangan menganggap nama paket atau angka total katalog berarti semua motion olahraga ini tersedia gratis.

### Perubahan driver yang wajib

1. Pakai Animator/clip sampling sebagai pemilik base pose tunggal. Controller gameplay tetap pemilik root; pakai locomotion in-place atau pisahkan root motion secara eksplisit.
2. Gunakan kecepatan/arah lokal untuk blend locomotion; jangan satu gait yang diputar ke empat arah. Fase langkah disimpan supaya pause/replay tidak mengubah kaki yang menapak.
3. Foot contact memiliki fase toe-off → swing → plant. Kaki plant tetap pada titik world selama fase menapak. Saat perlu melangkah, mulai recovery step; jangan snap langsung ke rest atau menggeser target plant diam-diam.
4. Knee bend plane mengikuti arah kaki/gerak. Lunge mengubah pelvis, lutut depan, kaki belakang, torso dan lengan bersama; bukan tangan panjang pada badan tegak.
5. Free arm berasal dari clip stroke/torso. IK dengan hint torso-local dipakai untuk koreksi, dengan blend halus. Ready tidak bertolak pinggang; overhead mengangkat tangan secara wajar; lunge memberi counterbalance tanpa menembus torso.
6. Jump landing memperlihatkan penyerapan beban dan recovery. Hindari frame tubuh kaku di atas dua kaki lurus. Perubahan visual tidak menambah jeda kontrol atau mengubah flight/jump physics tanpa sebab yang terukur.
7. Simpan clip/state ID, phase, plant state dan rig version yang perlu di snapshot/replay. Hasil replay harus mengikuti pose asal; tidak memakai clock global yang berjalan sendiri.

**Bukti selesai:** satu klip normal speed yang memuat maju, mundur, lateral, low lunge, overhead, backhand, jump dan landing pada kedua ends; tambahan sudut dekat untuk siku/kaki. Rekaman pose statis dan tes panjang bone tidak cukup. Tujuan utamanya gerak terbaca dan natural; toleransi numerik tidak boleh dipakai untuk mengabaikan skating atau clipping yang terlihat.

## 7. K04 — Bangun GOR dengan lapangan samping dan crowd hanya seberang

**File aktual:** `CourtPrototype.BuildCourt`, `CourtArena.BuildArena/BuildAudience/UpdateArena`, `ArenaAtmosphereTests`.  
**File baru bila diperlukan:** `Assets/Scripts/ArenaBackdrop.cs`.

### Ganti layout sebagai satu pekerjaan koordinat

| Elemen | Current source | Target koreksi |
|---|---|---|
| Hall floor | 24×38 m | Baseline 34×38 m. |
| Sidewall | X = ±10 m | X = ±17 m; sesuaikan beams/lining/caps bersama. |
| Side courts | Tidak dibuat pada jalur arena ini | Dua lapangan dekoratif sejajar, pusat X = ±10,5 m, Z = 0. |
| Tribun sisi | Empat section di X sekitar ±6,45 | Hapus pembuatan side sections untuk pertandingan dan Career. |
| Crowd ujung | Dua section di world +Z | Dua bay ujung statis; aktifkan hanya bay yang seberang kamera saat transition change-ends tertutup. |
| Scoreboard dunia | 7,8×3,4 m | Baseline 3,2×1,2 m, dua skor dan game; update text scale/position bersama. |

Angka layout adalah keputusan implementasi awal, bukan pengukuran dari gambar generatif. Garis legal/net/collider lapangan utama tetap memakai config geometry existing; jangan merentangkannya mengikuti gambar.

1. Hapus barrier panjang yang membuat lapangan seperti koridor di X ±4,7. Bila papan identitas kecil dipertahankan, letakkan di luar play/runoff dan jangan menutup pandangan ke lapangan samping.
2. Side courts hanya permukaan, marking dan net sederhana; tanpa pemain AI, simulator, line judge atau collider permainan tambahan. Warna/light lebih tenang dari court utama.
3. Pertahankan metode silhouette combined mesh dan shared material. Baseline 40–60 kepala/bahu, 2–3 baris, total sekitar ≤3.000 triangle crowd, tanpa Animator, collider, Update atau shadow per orang. Jangan menghapus crowd total atau mengembalikannya menjadi NPC detail.
4. Ofisial sederhana dekat net boleh dipertahankan. Kurangi tulisan venue besar yang bersaing dengan HUD/kok; tidak perlu memperbanyak dekorasi untuk mengisi bidang kosong.
5. Buat mode training/pertandingan melalui aktivitas prop yang relevan, bukan aturan crowd yang bertentangan. Ganti sisi tidak membuat crowd tiba-tiba hilang di belakang kamera atau berpindah saat rally.

**Bukti selesai:** frame singles, doubles, dan Career sebelum/sesudah change-ends; training pada orientasi kamera training: crowd ada hanya seberang, lapangan samping terbaca, batas permainan tidak tertutup. Profil scene tidak bertambah pemain/physics samping; jangan mengklaim Android 30 FPS dari render Editor.

## 8. K05 — Selesaikan UI mobile yang nyata, termasuk tema dan ukuran fisik

**File aktual:** `CourtUi.OnGUI`, `EnsureUiStyles`, `DrawUiButton`, `DrawControl`, `DrawGameHud`, `UiActionRect`; `CourtCareer.DrawCareer`; package manifest/lock.  
**Hasil baru:** uGUI/TMP prefab di `Assets/UI/`, font Inter+OFL, `UI/MobileLayout.cs`, `UiInputRouter.cs`, `UiNavigator.cs`, presenter dan model UI sesuai kebutuhan.

### Perubahan langsung

1. Tambahkan uGUI resmi yang kompatibel dengan Unity 6000.3.18f1 melalui package resolver editor tersebut; commit lock yang ter-resolve. Manifest sekarang belum mendeklarasikannya. Jangan upgrade engine/render pipeline untuk pekerjaan UI ini.
2. Pindahkan UI pemain ke uGUI + TextMeshPro sesuai master. IMGUI hanya diagnostics. Ketika prefab layar aktif, cabang gambar/input IMGUI layar itu harus nonaktif; jangan dua HUD atau dua pemroses touch aktif.
3. Terapkan token: background `#142536`, surface `#203B50`, primary text `#F3F4EE`, secondary `#B8C5CC`, accent `#E8C85B`. Hilangkan panel cobalt fullscreen, tombol miring berulang dan shadow tebal dari layar produksi.
4. Inter Regular/SemiBold untuk body, tombol, nama dan skor. Anton hanya logo/judul pendek. Gunakan angka tabular/fixed cells pada skor. Font didistribusikan lokal dengan lisensinya; [Inter resmi](https://rsms.me/inter/) tersedia gratis/OFL.
5. Body awal 16 sp-equivalent, secondary 14, page title 22–24, tanggal 28–32, skor 20–24. Jangan auto-shrink seluruh teks sampai muat. Nama panjang dipotong pada komponen yang relevan dengan detail lengkap tersedia, bukan mengecilkan semua layar.
6. Resolve safe area serta density Android. Target sentuh menu minimal 48×48 dp, controls rally minimal 56 dp tinggi. `CanvasScale=min(w/1280,h/720)` saja tidak cukup. Dengan fixture desain640×360, tombol menu64unit current menjadi 32 dp dan shot 92×80 menjadi 46×40 dp; ini perhitungan fixture, bukan pengukuran density perangkat pada video.
7. Font scale 130%, layar 320 dp tinggi dan notch kedua sisi harus reflow. Preview atlet/detail sekunder dikurangi lebih dahulu; CTA utama dan ukuran touch tetap.
8. Pakai satu owner per pointer: joystick, shot, UI atau modal. Saat uGUI menangkap pointer, raw touch court tidak boleh memprosesnya kembali. Shot tetap on-down; menu aktif pada release valid; background/cancel melepaskan ownership.

### Layout Career pasti pada safe content 640×360 dp

Koordinat menggunakan origin kiri atas di dalam safe content; bukan pixel screenshot.

| Komponen | Rect baseline (x, y, w, h) | Aturan |
|---|---|---|
| Header | (0, 0, 640, 48) | Judul 22–24 sp, Back/Settings target 48 dp. |
| Rail | Area X8–80, Y64–312 | Empat tombol 64×56 dp dengan gap 8; label 14 sp. |
| Konten | (88, 64, 536, 280) | Satu topik utama per halaman. |
| Preview atlet Beranda | (88, 64, 144, 280) | Model produksi yang sama, wajah tidak tenggelam dalam overlay gelap. |
| Panel aktivitas/simulasi | (248, 64, 376, 280) | Padding 16 dp; satu tanggal/agenda/CTA. |
| CTA pada panel | (264, 272, 344, 56) | Hentikan saat Running; selalu terlihat. |

Panel sim memuat judul 18 sp, tanggal 28–32 sp, strip maksimal 5 tanggal, satu nama agenda dan satu status. Buang baris gabungan Hari–Dunia–Gelar–Poin–Hadiah dari bagian atas panel. Pada tinggi 320 dp atau teks 130% yang memerlukan ruang tambahan, sembunyikan strip/preview terlebih dahulu dan perluas panel ke area konten; detail dapat scroll, CTA tetap di bawah. Jika label Peringkat memerlukan rail 88 dp pada textscale, ambil ruang dari preview, bukan mengecilkan label.

### Layout HUD pertandingan

| Komponen | Baseline 640×360 dp |
|---|---|
| Scorecard | X12, Y12; sekitar 188×84 dp. Dua baris nama/skor, server marker, game; hindari semua micro-label sekaligus. |
| Stamina | Satu bar di bawah scorecard, label 14 sp; persentase opsional, tanpa duplikasi angka. |
| Pause | X576, Y12; 48×48 dp. |
| Joystick | X16, Y232; 112×112 dp. |
| Cluster pukulan | X488, Y160; 136×184 dp. Dua kolom 64×56 dp, gap 8, tiga baris. |
| Urutan | Smash/Lob; Drop/Net; Lift/Lompat. Label 14–16 sp sesuai lebar terukur. |

Koordinat tabel adalah baseline, bukan Y tetap untuk semua layar. Gunakan anchor ke safe-content kanan/bawah: `clusterX=W−16−clusterWidth`, `clusterY=H−16−clusterHeight`, `joystickY=H−16−112`; CTA Career memakai `panel.yMax−16−56`. Pada tinggi 320 dp, cluster mulai Y120 dan joystick Y192. Jika label seperti Lompat tidak muat pada text scale 130% beserta padding, lebarkan kolom sesuai measured text, bukan menurunkan font. Contoh kolom 80 dp menghasilkan cluster 168 dp; ruang kamera mengikuti ukuran final.

Cluster tidak bergeser antarstroke. Tekan memberi feedback visual segera. Layar sempit tidak memindahkan Jump sendirian ke bawah sebagai tombol kecil. Zona kontrol menjadi input pada pemilihan framing kamera, bukan ditumpangkan setelah kamera selesai.

**Bukti selesai:** capture runtime pada safe 640×360 dan tinggi 320, text 100/130%, notch kiri/kanan; bounds touch terukur; angka 9→10 tidak menggeser scorecard. Menu/rally masing-masing hanya satu UI aktif. Current video tidak mengukur ergonomi perangkat, jadi jangan klaim pengujian sentuh Android telah selesai.

## 9. K06 — Ubah isi dan alur menu, bukan hanya warna empat tab

**File aktual:** `CourtUi.UiActions/UiActionRect/HandleBack`, `CourtCareer.CareerActions/ActOnCareer/DrawCareer/LeaveCareerMatch`.  
**Hasil baru:** `UI/HomePresenter.cs`, `CareerPresenter.cs`, `UiNavigator.cs`, prefab view per tujuan. Folder tidak otomatis harus menjadi namespace baru; hindari bentrok dengan tipe `JustSmash.Career` existing.

### Home

- Tampilkan tiga tujuan jelas: Mulai/Lanjutkan karier, Tanding cepat, Latihan bebas. Karier tidak lagi menjadi tombol kecil terpisah di pojok kanan bawah.
- Jika ada match pending, CTA utama menjelaskan asalnya: Lanjutkan karier — semifinal, atau Lanjutkan tanding cepat. Tidak membuat match baru dahulu agar dapat memuat save.
- Pengaturan tetap tersedia dengan target 48 dp. Kredit pindah ke Pengaturan.

### Career

| Tujuan | Isi yang harus muncul | Pindahkan keluar |
|---|---|---|
| Beranda | Tanggal, kondisi singkat, satu event/ronde/lawan atau keputusan, satu CTA. | Baris semua statistik dan administrasi slot. |
| Turnamen | Agenda scroll, tanggal, tingkat, status entry; filter Bisa diikuti/Terdaftar/Semua dan jenis kompetisi. Detail syarat/deadline/bracket per ronde. | Latihan, penampilan, rename, hapus slot. |
| Atlet | Lima atribut/cap/SP, latihan, penampilan, rekam jejak; subskill dibuka sebagai detail. | Pendaftaran event sebagai tombol kategori generik. |
| Peringkat | Domestik/Dunia, baris pemain dipin, sekitar pemain, Top 10/detail poin. Race/Olympic melalui filter/detail relevan. | Tiga angka ringkas yang diklaim leaderboard dunia lengkap. |

1. Buka slot dan selesai membuat karakter menuju Beranda. Judul halaman konsisten dengan tab Turnamen; jangan tab Turnamen tetapi header Kalender dan isinya action dump.
2. Hapus Rename/Delete dari halaman pertandingan/Turnamen. Letakkan pada overflow kartu slot; konfirmasi hapus menyebut nama yang benar.
3. Ubah pembuatan Career dari tombol yang memutar preset menjadi langkah Identitas → Atlet → Mulai. Label field, nama pengguna, negara, umur/jalur, gaya dan penampilan terlihat. Back mempertahankan draft.
4. CTA harus berasal dari state domain: pendingMatch→Mainkan ronde/Lanjutkan pertandingan; pendingDecision→Lihat turnamen/undangan; tanpa entry→Pilih turnamen; acceptedEntry→Simulasikan ke agenda berikutnya.
5. Pertahankan filter/scroll/selected edition pada route stack. Back dari detail kembali ke konteks asal, bukan jalur hardcoded Beranda→Kalender→slot.
6. Pause Career menyediakan Lanjut, Pengaturan, Simpan & keluar. Setelah commit berhasil, Beranda menampilkan pending match yang sama. Bila gagal, pesan dan Retry tetap tersedia; jangan menyatakan save berhasil hanya karena layar berpindah.
7. Hasil pertandingan menyebut event, ronde, skor, progres/imbalan yang benar-benar sudah committed, lalu satu CTA ke tahap berikutnya. Jangan menambah badge atau confetti untuk menggantikan data progres.

**Bukti selesai:** rekaman Home→slot→Beranda→agenda/filter→detail→kembali dengan konteks utuh; Career→match→pause/simpan→Beranda→resume pada matchID/skor/server yang sama. Tidak meminta pemilik mengetes tiap tombol; agent menguji alur ini sendiri.

## 10. K07 — Sambungkan entry, kalender, bracket dan pertandingan Career

**File aktual:** `Career.cs`, `CareerCalendar.cs`, `CourtCareer.cs`, adapter session di `CourtPrototype/CourtFlow`.  
**Hasil baru/ekstraksi:** `Career/CareerState.cs`, `CareerCompetition.cs`, `CompetitionRuleset.cs`, data versi di `Assets/Content/Career/`.

### Mengapa Career sekarang terasa tidak jelas

`Career.Events` masih tiga nama: Open Kota, Sirkuit Nasional, World Circuit. `Seeds` menyediakan tiga lawan per tier. `Register(int)` hanya `AdvanceDays(1); tier=entry; round=0; eventNumber++`. `round` 0/1 ditampilkan sebagai semifinal/final. Sebaliknya `CareerCalendar.BuildSeason()` sudah mempunyai edisi dengan tanggal dan event besar. Dua jalur ini belum menjadi satu turnamen.

Pada video 21–22 detik pemain belum terdaftar Hari 9; sekitar23 detik langsung menjadi Hari 10 dan semifinal. Pada5 Januari, Beranda menawarkan Lewati pendaftaran sebagai aksi utama. Kode juga menolak `AdvanceDays()` ketika deadline pending; jalur Register lama memanggilnya sehingga pendaftaran tidak menyelesaikan deadline dengan benar.

### Kontrak data minimum yang harus diwujudkan

```csharp
// Kontrak domain yang harus diimplementasikan/migrasikan, bukan patch drop-in.
CareerEntry {
    string eventInstanceId;
    string athleteId;
    EntryStatus status; // Requested/MainAccepted/QualifyingAccepted/Reserve/Rejected/Withdrawn
    int requestedDay;
    string reasonCode;
}

CareerPendingMatch {
    string matchId;
    string eventInstanceId;
    string stageId;
    string roundId;
    string playerId;
    string opponentId;
    int scheduledDay;
    string rulesetId;
    MatchStatus status;
}

PendingRequiredAction {
    string actionId;
    RequiredActionKind kind; // EntryDeadline/Invitation/PlayerMatch/LineupDecision
    string eventInstanceId;
    int dueDay;
}
```

### Perubahan wajib

1. Ganti command UI `Register(int tier)` dengan `RequestEntry(eventInstanceId)`. Meminta entry tidak mengubah tanggal. Validasi eligibility, deadline, overlap, request duplikat dan pending action melalui ID edisi yang sama.
2. Pada deadline, tutup selection setelah keputusan pemain yang relevan selesai. Daftar/Lewati tidak mengulang tick hari itu. Tampilkan alasan diterima/qualifying/reserve/ditolak secara konkret.
3. Pending deadline menampilkan Lihat turnamen atau Daftar sebagai CTA utama jika masih dapat diputuskan; Lewati menjadi sekunder. Event yang sudah ditutup tidak boleh dibuat ulang dengan tombol kategori.
4. Draw menyimpan peserta, seed, ronde, fixtures dan matchID. UI tidak membuat draw baru setiap membuka bracket. Bye/walkover dicatat terpisah, tidak mengarang skor pertandingan.
5. Local pembuka 7 Januari 2027 mempunyai 8 peserta: QF→SF→Final. Daftar 4 Januari, keputusan deadline 5 Januari, pertandingan pertama 7 Januari. Semifinal hanya muncul setelah QF/bye yang sah. Jika event terlewat, tawarkan edisi berikutnya sesuai kalender, bukan semifinal instan pada hari bebas.
6. Pending match dibuat berdasarkan jadwal ronde yang sudah tiba. Session pertandingan membaca nama, event, stage, ruleset dan IDs dari data ini. Result kembali melalui matchID yang sama.
7. Reward penempatan memakai kunci `eventInstanceId + athleteId + rewardProfileId`; hasil match memakai matchID. Membuka layar, replay, callback dua kali atau retry tidak menggandakan hasil.
8. `tier/eventNumber/round` legacy dipertahankan untuk compatibility/migrasi, bukan menjadi identitas penuh edisi baru. Selesaikan pending lama dengan aturan lamanya; jangan mengarang tanggal/hasil yang tidak tersimpan.

**Bukti selesai:** satu slot baru melewati 4→5→7 Januari, entry sah tanpa skip paksa, QF dan bracket nyata, kalah/menang menghasilkan state yang bertahan setelah load. Buat satu match lewat UI asli, bukan hanya unit test domain.

## 11. K08 — Lengkapi simulasi tanggal yang dapat dihentikan manual

**File aktual:** `CourtCareer.TickCareerCalendar/ActOnCareer`, `CareerStore.AdvanceV2Day/SaveV2`, `Career.AdvanceDays`, `CourtPrototype.Update/OnApplicationPause`.  
**Hasil baru/ekstraksi:** `Career/CareerTimeAdvance.cs`; status UI pada presenter.

### Pertahankan yang sudah benar

Hentikan sudah terlihat di video 17–18 detik. Tick current menunggu 0,25 detik. `AdvanceV2Day` membuat candidate, menyimpan, lalu memublikasikan tanggal. Background menghentikan proses. Jangan menghapus mekanisme ini lalu mengklaim membuat Stop dari nol.

### Ubah bagian yang masih kurang

1. Ganti satu bool menjadi state `Idle/Running/Stopping/Stopped/AwaitingDecision/SaveFailed/Completed`. Status UI berbeda dari status transaksi penyimpanan.
2. Pindahkan pekerjaan berat dan disk I/O dari frame input. Update saat ini memanggil tick/save sinkron sebelum ReadInput; tombol terlihat tidak membuktikan bisa merespons selama save lambat.
3. `RequestStop` langsung mengubah presentasi menjadi Menghentikan… dengan target feedback ≤100 ms. Hentikan sebelum hari berikut dimulai; transaksi hari aktif yang sudah berjalan boleh selesai. Jangan membatalkan rename/replace di tengah operasi atau rollback hari yang telah committed.
4. Buat job dengan `jobId/slotId/revision/committedDay/dayPhaseCursor/target/pendingAction`. Callback lama tidak dapat menulis slot lain. Load dari background/crash kembali ke keadaan berhenti, tidak auto-resume.
5. Tick memproses fase domain yang nyata: event/entry/round NPC/ranking/undangan sesuai hari tersebut. Pisahkan checkpoint keputusan pemain supaya tanggal tidak diputar ulang untuk menyelesaikan deadline.
6. Target berasal dari agenda/keputusan berikutnya. Jendela `day+7` boleh menjadi batas pilihan pengguna bila ditampilkan jelas, bukan satu-satunya pengganti event scheduling.
7. Saat save gagal, tahan candidate dan RNG state yang sama untuk retry. Tampilkan Gagal menyimpan tanggal + Ulangi; jangan mengganti dengan Lanjutkan yang membuat sebab kegagalan hilang.
8. Generate musim berikutnya satu kali sebelum entry tahun berikut dibuka. `InitialEditions` current hanya mengisi 2027; `AdvanceDays` tidak membuat 2028 otomatis. Kalender 2028/Olimpiade/Thomas harus masuk slot yang benar-benar dimainkan.
9. World simulation murni boleh berjalan pada worker atau dibagi unit kecil; Unity object tetap pada thread yang sesuai. API async yang masih menjalankan seluruh kerja blocking sebelum await tidak dianggap menyelesaikan responsivitas.

Skenario Stop manual memakai slot terpisah tanpa pertandingan/keputusan wajib sebelum target. Skenario lain wajib membuktikan peserta Local otomatis berhenti sebelum match 7 Januari; jangan menonaktifkan auto-stop hanya agar fixture manual lolos.

**Bukti selesai:** sim menuju 12 Januari; pengguna menekan Stop pada 8 Januari; feedback segera, tanggal terakhir 8 atau 9 sesuai tick aktif, tidak maju lagi. Resume menghasilkan world/RNG/ledger identik dengan proses tanpa stop. Ulangi dengan disk latency terinjeksi dan background. Tidak perlu menjalankan ratusan tes untuk kasus ini; jalankan skenario transaksi yang menyelesaikan risiko tersebut.

## 12. K09 — Terapkan progres Career yang diputuskan, bukan mengganti label tier lama

**File aktual:** `Career.TierRank/CompleteMatch/Train/Upgrade`, `CourtCareer.CareerRequirementLabel/DrawCareer`, `CareerCalendar`.  
**Hasil baru/ekstraksi:** `CareerWorld.cs`, `CareerProgression.cs`, `CareerQualification.cs`, `CareerNationalTeams.cs`, `CareerArchive.cs` dalam folder Career; konfigurasi versi di Content.

| Area | Kode current | Perubahan langsung |
|---|---|---|
| Dunia | Lawan dari array kecil; rank terhadap 64 ambang tetap | Populasi 800 atlet/48 NOC dengan ID persisten; NPC data murni, bukan 800 GameObject. |
| Akses nasional | Juara Local baru unlock | Satu final Local atau domestik ≤16, tiket akses permanen sesuai master. |
| Akses internasional | Juara nasional baru unlock | Satu final National atau domestik ≤8. |
| Ranking | `TierRank` menghitung ambang angka | Urutkan hasil atlet nyata. Domestik/Dunia: best 10 berumur <364 hari. Race: best 10 World Tour dalam tahun kalender. Olympic: best 10 pada jendela edisi (LA2028: 3 Mei 2027–30 April 2028 inklusif). Eligibility event mengikuti master; ledger terpisah. |
| SP match | Menang 2/kalah 1 | Match sah 6, bonus menang 2; tidak untuk bye; satu reward perresult. |
| Hadiah | `160/100/40 << tier`, kredit×5 | Profil domestik/InternationalV2 dari master, terkunci peredisi. |
| Atribut | Stamina/Technique saja, biaya 3 flat | Power/Speed/Stamina/Technique/Balance, tujuh subskill Teknik, gaya/cap/kurva biaya dan spend ledger. Technique adalah rata-rata tujuh subskill, tidak dibeli terpisah. |
| Latihan | Hari +1, SP +2/+3 | Ringan/normal/intensif/istirahat dengan SP/fatigue sesuai master; tidak melewati match/keputusan. |
| Identitas | Tiga nama preset, dua start | Nama pengguna, negara, umur/jalur dan gaya; appearance terpisah dari statistik. |

Nilai lengkap tetap mengacu tabel master asli, bukan angka baru dalam UI. Jangan menggandakan rumus dalam presenter. Kemenangan/kekalahan harus mengubah data yang dijelaskan pengguna: entry yang terbuka, poin yang sah, SP, hadiah, fatigue dan agenda berikutnya.

### Hubungkan kompetisi besar ke gameplay yang sama

Nama event besar sudah ada di `BuildSeason`; pekerjaan yang tersisa adalah entry/qualification/draw/fixtures/results/ledger yang playable:

- BWF World Tour: tier 100/300/500/750/1000 menggunakan edisi dan format game yang ditetapkan master; Finals membaca Race, bukan sekadar World top 8.
- World Championships: invitation/entry dan format edisi sesuai master; bukan tombol generik World Circuit.
- Olimpiade: qualification ledger, cutoff, kuota NOC, peserta/grup/knockout/perunggu sesuai master. Uji edisi 2028 dan 2032, jangan cuma kemunculan teks Olimpiade.
- Thomas Cup: undangan/skuad/lineup, negara/tie/rubber, peran pemain; pengguna memainkan nomor tunggalnya, rekan disimulasikan sesuai format game pada master. Result tim tidak dicatat sebagai kemenangan individual yang tidak dimainkan.

**Bukti selesai:** kalah final Local tetap membuka jalur nasional yang benar; ranking dapat dijelaskan dari hasil nyata; tahun 2028 dibuat dan dapat dimainkan; masing-masing event besar diuji melalui fixture slot seeded menuju qualification→entry→match→result. Fixture cepat boleh dipakai untuk menguji event jauh, diberi label fixture; tidak diklaim rekaman perjalanan natural dua tahun.

## 13. K10 — Rapikan parity gameplay, kamera dan presentasi pertandingan

### Respons kontak

`CourtPrototype.ReleaseShot()` baris 754–756 dan `CourtOpponent` sudah memakai `ContactResponseProfile`. `CourtDoubles` baris 286–302 langsung memilih target/LaunchVelocity tanpa profil yang sama. Itu gap pemanggilan yang nyata; belum membuktikan besar unfairness dari video.

1. Ekstrak satu evaluator contact response untuk human, singles AI, partner dan dua lawan doubles. Inputnya actorID, stroke, relative contact, incoming velocity, orientasi actor/EndSign, dan skill yang relevan. Relative contact dan incoming velocity harus memakai basis yang sama. Jika memilih actor-local, transform keduanya ke actor-local dan konversi offset ke world tepat sekali; jangan mencampur local/world atau menerapkan EndSign dua kali.
2. Pakai hasil evaluasi sebelum satu commit flight. Pertahankan reach, grade 50:50, batas 85/65/40, stamina gerak 0, immediate hit dan physics existing.
3. Case early/ideal/late, forehand/backhand serta kedua ends menghasilkan transform yang konsisten. Bot tidak mendapat pengecualian hanya karena jalur doubles terpisah.
4. Jangan mengaktifkan kandidat smash lama yang ditahan atau membuat kok auto-IN untuk menyamarkan kualitas pose.

### Kamera dan keterbacaan

1. Kerjakan `ApplyGameplayCamera` bersama HUD baru. Default sekarang berbasis slider dist/FOV/height dan jump; ukuran kontrol belum menjadi constraint komposisi.
2. Gunakan kamera elevated rear yang stabil. Seed tuning awal dapat memakai posisi sekitar `(0,5.4,-12.2)`, look-at `(0,0.8,0)`, FOV 44 pada end dasar. Ini titik awal untuk render, bukan angka yang diklaim lolos. Mirror melalui EndSign.
3. Framing final harus memperlihatkan semua garis legal, net, kaki pemain, lawan, dan shuttle tinggi; proyeksi mereka tidak boleh masuk rect kontrol yang opak. Atur kamera berdasarkan safe area/rasio layar, bukan memperlebar court atau mengecilkan model untuk menghindari tombol.
4. Default kamera tidak perlu mengikutkan bob jump pemain. Transisi end dilakukan ketika tertutup, tidak melintasi net/atlet. Preset Tinggi/Dekat boleh tetap tersedia, tetapi default harus nyaman tanpa pengguna memperbaikinya sendiri.
5. Sederhanakan scoreboard dunia, tulisan venue dan trails yang bersaing dengan shuttle. Jangan mengganti bentuk/physics kok yang telah diterima hanya karena background belum rapi.
6. MatchPresentationModel menjadi sumber bersama nama/event/ronde/skor/server/games untuk HUD, arena dan hasil; jangan tiga string hardcoded terpisah.

### Vibes pertandingan

Pertahankan impact, langkah, squeak dan ambience indoor/crowd ringan. Selaraskan footstep dengan plant, impact dengan contact, crowd pendek dengan hasil poin. Jangan menambahkan musik/komentator. Audit ini tidak menilai audio karena belum melakukan listening; bukti akhir harus satu rekaman normal speed dengan suara asli game, tanpa musik pengganti atau retiming yang mengubah feel.

**Bukti selesai:** rally tunggal dan ganda terbaca pada default camera, respons input tidak ditunda, tidak ada garis/pemain tertutup kontrol, suara mengikuti event yang benar; same-input contact cases menunjukkan parity aktor. Profil perangkat nyata dilaporkan terpisah jika belum tersedia.

## 14. Cara membagi pekerjaan ke subagent tanpa merusak integrasi

Maksimal tiga worker dan satu integrator aktif. Tidak semua kartu dijalankan serial, dan tidak semua orang mengedit `CourtPrototype`/`CourtCareer` bersama.

| Pemilik | Scope eksklusif awal | Handoff yang harus berupa hasil nyata |
|---|---|---|
| Worker A — karakter/motion | FBX/source model, material, prefab visual, AvatarAppearance, AthleteVisual/animation driver, clip/controller, uji pose terkait | Aset olahraga + mapping bone + motion pada rig produksi, daftar file dan bukti gerak. |
| Worker B — UI mobile | `CourtUi`, file `UI/`, prefabUI, font, layout/input UI, uji UI terkait | Home/HUD/Career views yang memakai model data kontrak; ukuran/safe-area dan screenshots runtime. |
| Worker C — Career domain | `Career.cs`, `CareerCalendar.cs`, folderCareer, dataContent, uji domain/store terkait | Entry/edition/pendingMatch/advance/ledger yang tersimpan dan contoh DTO untuk presenter. |
| Integrator | `CourtPrototype`, `CourtCareer` adapter, CourtArena/Motion/Replay/Flow/Doubles/Opponent/Audio, shared package/scene/build/docs | Wiring satu jalur runtime, arena/kamera, migrasi, targeted integration, bukti build yang dapat dilacak. |

Kontrak event kontak, visual adapter, Career entry/pendingMatch, dan viewmodel dibekukan lebih dahulu sebagai tipe minimum. Jangan membangun interface/scaffolding yang tidak dipakai. Worker UI boleh memakai fixture data untuk membangun layout; statusnya belum integrasi selesai sampai terhubung state nyata. Worker Career tidak menambah tombol sendiri pada file UI.

File scene/prefab root, package manifest/lock, runner Unity dan index Git milik integrator. Worker menyerahkan diff pada basis yang tercatat; jangan overwrite hasil worker lain atau kerja pengguna. Satu Editor/runner pada satu project; bekukan source saat capture/test. Pembagian tugas bukan izin push, reset, clear data, mengakses HP atau mengirim pesan ke pihak lain.

### Urutan penyelesaian yang terlihat

1. **K00 dan kontrak integrasi:** hilangkan target bertentangan, tentukan satu prefab dan model state produksi.
2. **Paralel:** A mengerjakan K01–03, B K05–06, C K07–09, integrator K04 dan parity contact. Dependensi akhir diselesaikan lewat kontrak yang sama.
3. **Bukti visual pertama:** satu rally 60–90 detik dengan atlet olahraga baru, gerak utuh, arena dan HUD baru. Sertakan satu Beranda dengan model sama. Jangan menunggu seluruh multi-musim selesai sebelum menemukan bahwa build masih memakai NPC.
4. **Integrasi Career:** entry lokal→bracket→match→result→save/resume, Stop, lalu fixture kompetisi besar dan pergantian tahun. Kewajiban Career penuh tetap aktif; langkah 3 bukan pengurangan scope.
5. **Review modul utuh:** hasil akhir dilaporkan per pengalaman pemain, bukan daftar puluhan test case dan jam kerja.

Tidak ada estimasi bahwa seluruh art/motion/Career selesai dalam beberapa jam. Jika modeling menemukan batas kemampuan nyata, tampilkan defect dan file sumber spesifik; pertahankan fallback dengan status terbuka. Jangan diam-diam menurunkan standar menjadi recolor NPC atau mengganti dengan asset berbayar.

## 15. Bukti penerimaan yang membuat task benar-benar boleh ditutup

Gunakan status terpisah: **kode terpasang**, **terlihat pada runtime**, **perilaku teruji**, **Android diuji/belum**, dan **review pemilik**. Tidak menulis DONE seluruh kartu karena satu tesnya hijau.

| Paket bukti | Isi wajib | Menutup risiko apa |
|---|---|---|
| B01 — identitas build | Commit, dirty/source manifest jika perlu, versiUnity, platform, buildID, SHA APK, resolusi/safe area/density, prefab/mesh/rig yang aktif | Tidak menilai video lama atau prefab preview sebagai hasil baru. |
| B02 — sebelum/sesudah visual | Kamera/pose/state yang sebanding, Home, Beranda, rally tunggal, ganda, change-ends; gambar dari runtime | Membuktikan karakter, tema, arena, scoreboard dan crowd benar-benar berubah. |
| B03 — motion | Video 1× berisi 8 arah/lowstroke/overhead/backhand/jump/landing, plus close-up siku/kaki | Skating, snap, siku aneh, clipping dan gerak tubuh kaku. |
| B04 — UI kecil | Safe 640×360 dp serta tinggi 320, text 100/130%, notch, bounds 48/56 dp, dua jari | Bukan UI konsol yang diperkecil; tidak double-input/overlap. |
| B05 — Career entry |4 Jan daftar tanpa hari maju;5 Jan keputusan;7 Jan QF Local 8; hasil/bracket tersimpan | Kalender dan kompetisi tidak lagi terpisah. |
| B06 — Stop | Running→tekan Stop→Stopping→Stopped, kandidat hari aktif, save latency/background, resume deterministik | Stop terlihat tetapi UI terblokir atau kalender terus menghitung diam-diam. |
| B07 — save/result | Keluar/resume match sama, failure/retry terarah, duplicate callback, legacy pending | Progres tidak hilang, tidak ada reward ganda atau reset save. |
| B08 — dunia/event | Tahun 2028, satu fixture Tour/Finals/Worlds/Olympic/Thomas melalui entry sampai result/ledger | Nama event di kalender tidak disalahartikan sebagai kompetisi selesai. |
| B09 — gameplay parity | Semua aktor, kedua ends, early/ideal/late, replay, D049/D050 terjaga | Perbaikan visual tidak mengubah fairness/reach/stamina diam-diam. |

Setelah tes terarah memadai, jalankan gate integrasi yang relevan satu kali pada source beku. Ulang hanya untuk kegagalan konkret. Tidak menghabiskan sesi dengan berulang menjalankan seluruh ratusan tes untuk pergeseran layout atau warna. Data fixture menggunakan root terisolasi; tidak memindahkan save pemain.

Jika Android belum dijalankan, tulis BELUM DIUJI ANDROID; jangan memakai PC Editor/metadata video sebagai bukti 30 FPS/RAM 4 GB/ukuran terpasang ≤1 GB. Pengujian HP mengikuti izin yang sudah berlaku, bukan diasumsikan dari permintaan plan ini. Dilarang menandai gate selesai tanpa bukti.

### Format laporan akhir agent

Untuk setiap kartu, tulis: perubahan yang kini terlihat, file/fungsi utama, bukti runtime/timestamp, perilaku yang diuji, dan kekurangan yang masih terbuka. Tampilkan satu link APK/build yang identitasnya sama dengan video. Jam kerja, jumlah commit, jumlah assertion, atau kata implemented tidak menggantikan hasil tersebut.

## 16. Instruksi singkat untuk memulai sesi implementasi

> Baca `JustSmash_Correction_Plan_R3_2026-11-30.md` bersama master asli 29 November. Baseline audit adalah branch `feat/career-singles` commit`fb91488154aa47355715a2429b59cc0fe000a4cf`; baca delta bila checkout sudah berubah. Kerjakan koreksi yang telah diotorisasi tanpa mengulang riset/audit umum. Mulai dengan menyelaraskan target K00, lalu gunakan tiga worker dengan ownership pada §14. Prioritas hasil nyata: prefab atlet olahraga aktif, driver motion utuh, venue far-crowd/sidecourts, HUD/Home/Beranda mobile. Career harus memakai entry dan pending match berdasarkan ID edisi, bukan turnamen dua ronde kategori lama. Pertahankan perbaikan save/Stop/contact existing. Jangan klaim selesai dari file hadir atau tes PASS; serahkan B01–B09 yang relevan dan status yang jujur. Jangan push, reset save, menimpa kerja pengguna, atau mengaktifkan kandidat gameplay di luar scope.

## Lampiran — identitas bahan pembanding

Ini identitas file bahan audit, bukan build manifest APK:

| Bahan | SHA256 |
|---|---|
| Master asli chat 29 Nov | `1406357e0747da06c9c282812fa184f004da99622caf48e10a42a31f6fc84c7c` |
| Master versi repo pada commit audit | `ced3ece23394d8d5abd9e85e7e1a7fe26b0876171a4bd818c96aa4ae6cd9a89d` |
|01-Karier.mp4|`d2eecf5b593e885391d14fe64d8f68e3f54009a25b14dc4ec56a423d9ad42433`|
|02-Exhibition-Tunggal.mp4|`fd62d7c2a38bdb4ee7a78f3fb742179a73d5dab045e7b845bfb9152faa8f3a14`|
|03-Exhibition-Ganda.mp4|`f5ad60d3cd90105e670a3836c633d146b82a697739b3b4b5ab553693c51e7789`|
|Mockup gameplay yang diperiksa|`fbb4f3581b141f5b9c1a3b2917bc1df5b36ba7e69edc6768ee3d9039c23736ce`|
|Mockup Career yang diperiksa|`a0322c19da32c4bad560c98e36362c81625d71f4f1aa09daa8044faa2a6420ae`|

Master berbeda secara isi pada bagian yang dijelaskan K00, bukan sekadar newline atau metadata. Tidak mengubah master asli pada saat audit ini. R3 diserahkan sebagai dokumen koreksi terpisah agar perubahan keputusan tetap dapat ditelusuri.
