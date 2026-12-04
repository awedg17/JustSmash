# JustSmash: runbook implementasi revisi 2

> Arsip R2. Untuk eksekusi gunakan [runbook R3](2026-11-30_JustSmash_R3_Runbook_Eksekusi.md), [koreksi R3](JustSmash_Correction_Plan_R3_2026-11-30.md) dan [master asli](JustSmash_Master_Asli_2026-11-29.md). Instruksi lama tentang tema, tribun, tes input native serta rilis tidak berlaku.

**Tujuan:** kirim satu APK badminton offline landscape dengan pertandingan yang natural, kontrol nyaman pada HP kecil, dan Career tunggal yang dapat dimainkan dari event lokal sampai peringkat dunia #1 dan kompetisi tim nasional.

## Sumber kebenaran dan titik mulai

[Master revisi 2](JustSmash_Integrated_Game_and_Career_Plan_2026-11-29.md), seluruh §0–11, adalah spesifikasi normatif. Dokumen ini menentukan urutan kerja, pemilik dan pembuktian; bukan versi ketiga aturan. Referensi asli: `%APPDATA%/Hermes/composer-images/image_1b0a87.png` (Latihan) dan `image_699db7.png` di folder yang sama (susunan Career). Gambar kedua hanya acuan susunan Beranda Career: header atas, navigasi Beranda/Turnamen/Atlet/Peringkat di kiri, preview atlet di tengah, panel kegiatan atau simulasi beserta aksi utama di kanan. Pertahankan warna, tipografi, ikon dan gaya komponen Career yang sekarang; jangan menyalin tema gambar. Pada layar sempit, kecilkan preview sebelum mengorbankan tanggal atau tombol Hentikan.

Root: `D:/Portofolio/JustSmash`, **bukan** `Game/`. Unity 6000.3.18f1. Saat inspeksi: `feat/career-singles`, HEAD `20b4078`; master masih untracked. Snapshot `origin/main` yang dirujuk master adalah riwayat, bukan checkout tujuan. `Assets/Scripts/Career.cs:9–84` sudah memiliki slot, histori, turnamen dua ronde, poin/latihan dan kosmetik; `:93–136` membatasi dua slot numerik dan memulihkan backup. `CourtCareer.cs` sudah ada. Jangan mendeklarasikan `CareerStore` kedua, memulai ulang Career di project baru, atau menimpa branch dengan backup. `Packages/manifest.json` belum mendeklarasikan uGUI. `docs/SESSION_HANDOFF.md:1–25` mencatat perbaikan kontak, pose replay, kandidat smash yang ditahan dan dua kegagalan lunge historis, **bukan** hasil tes branch hari ini.

## Arsitektur dan kepemilikan

Pertahankan `CourtPrototype`/`SinglesMatch` sebagai otoritas gerak, lintasan, kontak dan skor. Career menghitung kandidat perubahan dari data slot, menyimpannya atomik, lalu menerbitkan tanggal/receipt; HUD, panel arena, Career dan hasil membaca model yang sama. Rig dan audio hanya menerima kontak yang sudah sah; skin, clip, grade, dan difficulty tidak boleh menentukan hasil poin.

| Pemilik eksklusif | File yang boleh diubah saat eksekusi |
|---|---|
| Integrator | `Assets/Scripts/CourtPrototype.cs`, `CourtCareer.cs`, `CourtFlow.cs`, `CourtReplay.cs`, `CourtMotion.cs`, `CourtDoubles.cs`, `CourtArena.cs`, `CourtAudio.cs`, `CourtOpponent.cs`, `OpponentProfile.cs`, `SinglesMatch.cs`, `LocalGameData.cs`, `HitEnvelope.cs`, `ContactResponseProfile.cs`, `ArenaBackdrop.cs` (semua basename di `Assets/Scripts/`); `Packages/manifest.json`, `Packages/packages-lock.json`, dokumentasi, integration tests dan build |
| Karakter | `Assets/Scripts/AthleteVisual.cs`, `Assets/Scripts/CharacterVisualAdapter.cs`, `Assets/Scripts/AthleteAnimationDriver.cs`, `Assets/Scripts/AvatarAppearance.cs`, `Assets/Art/Characters/Athlete.fbx`, `Assets/Animations/Badminton/Athlete.controller`, klip dalam folder itu, `Assets/Tests/PlayMode/AthleteVisualTests.cs`, `Assets/Tests/PlayMode/FootworkWaveTests.cs` |
| UI | `Assets/Scripts/CourtUi.cs`, presenter/input/layout/navigator/save status/model persis menurut master §8.3 di `Assets/Scripts/UI/`, prefab di `Assets/UI/`, font dan OFL di `Assets/Resources/Fonts/Inter/`, `Assets/Tests/PlayMode/MobileUiTests.cs`, `Assets/Tests/PlayMode/MobileInputTests.cs` |
| Career | `Assets/Scripts/Career.cs` (termasuk store lama), modul bernama di §8.3 dalam `Assets/Scripts/Career/`, tabel di `Assets/Content/Career/`, `Assets/Tests/EditMode/CareerRevisionTests.cs` (baru) |

Setiap pemilik juga memiliki `.meta` pasangannya. Tidak menyunting file milik orang lain. Maksimum tiga anak paralel; integrator satu-satunya pemilik Editor, index Git, staging dan runner. Anak menyerahkan diff terisolasi terhadap basis terkini, fixture dan nama test; integrator menguji source beku, bukan saat anak sedang menulisnya. Bekukan contract session/contact §8.4 dan receipt slot/match/revisi sebelum dispatch. Urutan gabung: domain dan store → adaptor session → presenter data nyata; rig → replay → arena/audio/kamera. Kerja pada satu jalur tidak perlu menunggu jalur lain untuk membuat aset atau fixture.

## Cara menjalankan setiap kartu

Jalankan blok berikut **saat eksekusi saja**, dari Git Bash di root. Simpan runner sebagai fungsi shell sesi, bukan dependency proyek. Jangan menjalankan dua Unity pada project ini. Semua fixture save memakai `LocalGameData.EditorTestRoot` unik sebelum boot; jangan memindahkan data pemain untuk keperluan tes. Audit fixture lama sebelum menjalankan seluruh suite; pisahkan pengujian native/interactive dari batch.

```bash
ROOT=$(pwd -W)
U='C:/Program Files/Unity/Hub/Editor/6000.3.18f1/Editor/Unity.exe'
test -f "$U" && test -f Assets/Scenes/Boot.unity && git status --short --branch
qa() {
  local platform="$1" method="$2" label="$3" dir
  dir="$ROOT/evidence/r2/$(date +%Y%m%d-%H%M%S)-$label"
  mkdir -p "$dir" || return 1
  "$U" -batchmode -projectPath "$ROOT" -runTests -testPlatform "$platform" -testFilter "$method" -testResults "$dir/results.xml" -logFile "$dir/unity.log"
  local status=$?
  python -c 'import sys,xml.etree.ElementTree as E; a=E.parse(sys.argv[1]).getroot(); t=a.findall(".//test-case"); print([(x.get("fullname"),x.get("result")) for x in t]); sys.exit(not t or any(x.get("result")!="Passed" for x in t))' "$dir/results.xml" || return 1
  return "$status"
}
```

Setiap **assertion terpisah** di bawah adalah satu perilaku, bukan mandat mengerjakan sebaris tabel dalam lima menit. Pecah siklus menjadi unit fokus: (1) tulis satu fixture/asersi pada jalur riil (2–5 menit); (2) run filter, baca satu penyebab RED (2 menit aktif); (3) ubah satu aturan, satu binding, satu pose atau satu aset sesuai master (ulang per potongan 2–5 menit); (4) run GREEN dan inspeksi hasil; (5) `git diff --check`, stage file + tes + `.meta` eksplisit, `git diff --cached --stat`, commit lokal sesuai `CONTRIBUTING.md`. Build, modeling dan simulasi multi-musim tidak dijanjikan selesai dalam lima menit. Jika sudah hijau di baseline, simpan sebagai coverage, jangan mengubah produk untuk membuatnya merah. XML kosong, compile error, skip, atau gagalnya setup bukan RED perilaku.

Konvensi perintah untuk tabel berikut: ID kartu menjadi **nama metode NUnit baru**, mis. `qa EditMode R2_C01 R2_C01-red` dan sesudah perubahan `qa EditMode R2_C01 R2_C01-green`. Gunakan `PlayMode` untuk kartu U/G/A/I, `EditMode` untuk C/T. Untuk lebih dari satu assertion pada kartu, gunakan `[TestCase]` atau suffix metode dan filter nama kartu. RED harus menunjukkan selisih pada kolom hasil; GREEN harus menjalankan ≥1 kasus dengan hasil Passed. File default C/T adalah `Assets/Tests/EditMode/CareerRevisionTests.cs`; U `MobileUiTests.cs`, A `AthleteVisualTests.cs`, G/I `Assets/Tests/PlayMode/IntegratedRevisionTests.cs` baru, kecuali nama lain disebut. Ini rencana tes baru, bukan nama tes yang sudah lulus.

## Langkah awal integrator

1. `git status --short --branch; git rev-parse --short HEAD; git diff --stat; git diff --cached --stat`. Harapkan branch kerja nyata; bila berbeda dari snapshot di atas, baca delta lebih dahulu. Jangan checkout `main`, reset, stash kerja pengguna, pull, atau clean. Masukkan master *apa adanya* dalam commit dokumentasi terpisah setelah audit. Jangan memasukkan cache, vendor pack, APK atau video.
2. Baca `docs/AI_RULES.md`, `README.md`, `CONTRIBUTING.md`, seluruh dokumen relevan dalam `docs/`, `Brain/Scope-D064.md`, lalu startup dari `Assets/Scenes/Boot.unity`. Tambah ID kosong berikut di `docs/05_DECISION_REGISTER.md`; tautkan satu master dari header `docs/PRD.md`, `docs/01_GDD.md`, `docs/DESIGN.md`, `docs/02_ROADMAP.md`, `README.md` dan scope vault. Jangan menghapus riwayat/menulis ulang kebijakan. Catat keputusan eksplisit: Career aktif, tubuh/gerak mengikuti referensi, arena Latihan dan pertandingan berbeda sesuai R2_G05, Olimpiade/Thomas aktif; ganda exhibition tetap. Jangan mengaktifkan patch smash tertahan sebagai jalan pintas.
3. Inventaris payload nyata: resolver prefab `Assets/Resources/AthleteNPC.prefab`, GUID mesh, bind pose, controller; periksa arsip Quaternius Standard dan lisensinya di `ASSET_REGISTER.csv`. Ambil satu baseline dengan kamera match dan satu Career screen pada dimensi sama dengan target; rekam commit, viewport, seed, waktu. Bukan syarat menjalankan suite penuh.
4. Bekukan contoh sesi pending dan dua legacy slot sintetis dari format riil, termasuk `.bak`, `.pending`, snapshot dan hasil lama. Simpan fixture nonsensitif di `Assets/Tests/EditMode/Fixtures/`. Verifikasi load tidak menulis, nama lawan/rules/skor/receipt bertahan. Uji kontrak §8.4 melalui Exhibition dulu; kirim tipe dan contoh data ke tiga pemilik. Tidak membuat scene produksi kedua.

## Career: dari slot lama hingga dunia #1

Path runtime di tabel relatif `Assets/Scripts/`; awalan `Career/` berarti modul baru/hasil ekstraksi, bukan namespace `JustSmash.Career` yang akan bentrok dengan tipe lama. Detail numerik merujuk **tepat** ke tabel master, tidak disalin sebagai tabel alternatif.

| Kartu | File runtime | Fixture, perubahan minimum dan hasil wajib |
|---|---|---|
| R2_C01 | `Career.cs`, `Career/CareerState.cs` | Impor dua slot numerik dengan nama sama ke ID opaque berbeda; buat slot keempat, load ulang. Baca format lama tanpa menulis. Migrasi ke versi di atas versi tertinggi yang benar ditemukan; commit salinan tervalidasi, pertahankan byte lama. Jangan mengarang skor, tanggal absolut atau spend ledger yang hilang. Selesaikan pending lama dengan aturan lamanya. |
| R2_C02 | `Career.cs`, `LocalGameData.cs` (integrator) | Inject gagal sebelum replace, sesudah replace sebelum callback, primary korup, `.pending` korup, stale writer. Hanya satu writer per target; recovery mempertahankan backup baik, revisi monoton; reader tidak menimpa slot lain. File lock asli: satu trace 120 detik ke primary/tmp/bak, catat handle/share flag; tanpa bukti jangan delete-first atau blind retry. |
| R2_C03 | `Career/CareerWorld.cs` | Seed tetap: 48 NOC, 800 ID termasuk pemain, 96 junior, ≥8 junior lokal pada Pembinaan. Uji tiga jalur/umur/akses §3.2, stat awal 70 dan delapan rival persisten; pramusim 52 minggu memberi hasil NPC, pemain tanpa gelar. Reload menghasilkan urutan sama. |
| R2_C04 | `Career/CompetitionRuleset.cs` | Bangun tahun 2027/28/29/32 persis §3.15; validasi 35 Tour + Finals, leap day, Worlds 2027 bukan 2028, blok major/qualifier, empat venue feeder, pembuka 7 Jan dengan deadline 5 Jan. Simpan interval inklusif, versi dan seed edisi; Classic21 hanya sebelum event baru mulai sejak 2028. |
| R2_C05 | `Career/CareerCompetition.cs` | Jalankan request, konflik, penolakan, reserve, withdrawal sebelum/sesudah lock. Unranked bukan rank 0; tiket final lokal/nasional bertahan setelah expiry. Overflow Local membuat draw 8 terpisah. Antrean unranked benar-benar memperoleh slot. Tidak ada autoentry pemain. |
| R2_C06 | `Career/CareerCompetition.cs` | Bekukan snapshot deadline dan seeds 1–4; isi Q1…Q8 tanpa redraw/matchID baru. Bye tidak memberi SP, walkover tidak membuat skor. Tampilkan lawan sama sebelum/sesudah reload. Setelah gugur masih bisa mendaftar event berikut. |
| R2_C07 | `Career/CareerWorld.cs` | Bandingkan 11 hasil pada 363/364 hari, update Senin: tepat best 10 aktif. Pisahkan junior/domestik/dunia; tie-break §3.5; tampilkan alasan expiry. NPC memilih event tertinggi tanpa bentrok, setelah penolakan pilih alternatif. |
| R2_C08 | `Career/CareerProgression.cs` | Baseline overall 71, lima gaya total cap 480, maksimum 99. Uji tiap tujuh subskill dan empat fisik, biaya 70→71 = 8, 80→81 = 11. SP target sebelum umum; refund 90% per bank/epoch, respec kedua tanpa belanja = 0. |
| R2_C09 | `Career/CareerProgression.cs` | Ringan/normal/intensif/istirahat dan hari kosong menghasilkan hari/SP/fatigue persis §3.7–8. Jangan melewati match/deadline tanpa keputusan; durasi aktif tidak menghitung pause. Cedera 3 hari roll sekali per activityID; expiry, inactivity >35 dan ageingDelta tidak hilang lewat respec. |
| R2_C10 | `Career/CareerCompetition.cs`, `Career/CareerArchive.cs` | Played/simulated/forfeit/bye terpisah; SP 6+2 hanya match sah. Dua callback satu matchID menghasilkan receipt sama; uang/poin/title sekali per placement. Bedakan InternationalV2 dan domestik. Arsip filter tahun dan skor tak tersedia. Kosmetik 500/1500/3000 hanya untuk aset nyata, stat tetap. |
| R2_C11 | `Career/CareerWorld.cs`, `SinglesMatch.cs` (integrator) | Simulasikan sisa dari skor/server checkpoint, bukan 0–0; odds dan kondisi §3.11. RNG world/draw/match/injury/cosmetic terpisah. NPC belanja SP tiap Senin, latihan atau istirahat, penggantian tahunan tanpa daur ulang ID; histori lama tetap. |
| R2_C12 | `Career/CareerCompetition.cs` | Super100/300/500: 28+4, qualifying 16 dua ronde; 750: 32 langsung; 1000: 16 grup ×3 selama interval 11 hari, juara grup ke R16. Maks satu match per atlet/hari. Uji tie dua/head-to-head, tie tiga/game lalu poin dan pemisahan NOC berseed. |
| R2_C13 | `Career/CareerQualification.cs` | Race tahunan best 10 Tour saja; Finals 8, maks dua/NOC, decline dua hari dan pengganti; 2×4 grup, semifinal silang. Worlds 48, maks empat/NOC, deadline −28 hari, dua perunggu tanpa playoff. Label kategori resmi yang diminta, artwork JustSmash, jangan klaim lisensi. |
| R2_C14 | `Career/CareerQualification.cs` | Olympic ledger 3 Mei–30 April inklusif menurut tanggal final, tiga event unik, snapshot 2 Mei. Alokasi berurutan 35 ranking, host, 2 universality lalu realokasi; tes top16 pasangan satu NOC, minimum konfederasi dan host tanpa ranking, decline. Jumlah tepat 38 pada dunia seeded lengkap. |
| R2_C15 | `Career/CareerCompetition.cs` | Olimpiade 12 grup tiga + satu grup dua; 13 juara, tiga bye, lima R16, delapan QF, final dan playoff perunggu. Uji hadiah perunggu 50% vs urutan empat 40%; tidak ada SP untuk bye. |
| R2_C16 | `Career/CareerNationalTeams.cs` | Tanggal invite/lock qualifier dan main §3.13E/3.15; 24 negara unik via host, juara, kontinental, indeks. Skuad 4 tunggal + 2 NPC ganda dari populasi sama; pemain boleh menolak/cadangan. Tidak boleh memakai satu ID dua kali per tie. |
| R2_C17 | `Career/CareerNationalTeams.cs` | Jadwalkan 4×12 tie tanpa rematch dengan backtracking deterministik. Liga main S1–D1–S2 lengkap; 12 lolos, 4 bye. KO berhenti pada dua kemenangan; NotNeeded tanpa SP. Uji pemain kalah/negara menang dan kebalikannya; satu record individu per event, kredit/medali tim terpisah. |
| R2_C18 | `Career/CareerWorld.cs` | Jalankan kalender nyata 10 musim 800 atlet, ulang fixture stress 1024 tanpa pacing UI. Catat waktu/peak bytes, ukuran data per musim, total peserta, relasi receipt, expiry, konflik. Demonstrasikan #1 dari hasil kompetisi sah dan karier tetap lanjut; jangan set field rank=1. |

## Simulasi tanggal: prioritas integrasi awal, bukan efek UI

Sesudah C01–C04, mulai T01 menggunakan satu deadline nyata. `Assets/Scripts/Career/CareerTimeAdvance.cs` memiliki satu job per slot dan status §3.14; `CourtCareer.cs` menyambung lifecycle. Jangan menunggu seluruh format turnamen selesai untuk menguji satu hari.

| Kartu | Kondisi yang dibuat dahulu | Perubahan dan hasil yang membedakan benar/salah |
|---|---|---|
| R2_T01 | Tick Senin bersamaan deadline dan ronde NPC | Stage satu tanggal/fase: recovery → ranking → entry/draw → ronde/hadiah. Commit PRNG, cursor, token dan pending action sebelum publish; tanggal layar masih tanggal lama selama save. |
| R2_T02 | Stop di antara tick, saat hitung, saat save; clock UI unscaled | Akui stop ≤100 ms, maksimal satu hari in-flight selesai, jangan mulai hari berikut; minimal 250 ms per tick terlihat. Pakai barrier store dan clock terinjeksi; ukur input ke frame status juga pada PlayMode. |
| R2_T03 | Advance 10 hari vs stop hari 4/resume; ubah agenda sebelum resume | Tanpa perubahan agenda, digest domain/seed/hasil sama. Jika agenda diubah, hitung ulang target; keputusan/undangan/match siap menghentikan job, tidak autoaccept. |
| R2_T04 | Tulisan gagal, back, background/kill sebelum dan sesudah replace | Retry candidate yang sama; callback lama ditolak berdasarkan jobId/slotId/revision; buka kembali tetap berhenti. Tolak mutasi lain selama pending match/challenge/receipt/save; halaman baca tetap hidup. |

## Pertandingan, karakter, arena

Setiap item berurutan dalam kolom tindakan adalah slice sendiri. Untuk art, RED adalah cacat nyata pada capture baseline dengan kamera/pose terikat, GREEN adalah capture pembanding; jangan membuat unit test warna untuk menggantikannya.

| Kartu | File | Tindakan dan bukti penerimaan |
|---|---|---|
| R2_G01 | `Assets/Scripts/HitEnvelope.cs`, `AthleteVisual.cs`, `CourtPrototype.cs` | Sampel kontak legal/batas tinggi/di luar jangkauan pada dua end sebelum mengganti mesh. Ekstrak keputusan dari ReachFailure, ulang titik yang sama untuk kedua rig/semua outfit: hasil dan tick identik. Tanpa stretch, controller teleport atau clipping target ke dalam. |
| R2_G02 | `Assets/Scripts/ContactResponseProfile.cs`, `CourtPrototype.cs` | Terapkan §4.2a sesudah validasi dan sebelum LaunchVelocity. Ideal error nol; early/late berubah tanda, forehand/backhand tercermin di kedua end untuk pemain dan AI. Tambahkan kurva stat §3.6 satu per satu, servis terpisah; grade 50:50, batas 85/65/40, stamina jalan nol, rally lob 30 detik sekitar −30. |
| R2_G03 | `Assets/Scripts/CourtOpponent.cs`, `OpponentProfile.cs` | Uji observe/intercept/choose/contact/recover dari flight yang terlihat. Adaptive hanya riwayat; difficulty tidak menaikkan reach/speed. Pada posisi legal sama net pendek dan lift dalam memberi reaksi ruang berbeda; lihat rally utuh 1×. |
| R2_A01 | `Assets/Art/Characters/Athlete.fbx`, `ASSET_REGISTER.csv` (integrator mencatat) | Cocokkan file Standard CC0 yang nyata; adaptasi lebar bahu/bentuk tungkai, bukan uniform scale. Model jersey tersambung, shorts tertutup, kaus kaki dan sepatu; transfer weight lalu koreksi bahu, selangkangan, toe. Uji satu seam/pose per iterasi, dari depan/samping/belakang. ≤25k tris, sasaran ≤4 material/atlet, tekstur awal 1K. |
| R2_A02 | `Assets/Scripts/CharacterVisualAdapter.cs`, `AvatarAppearance.cs` | Humanoid Avatar bone binding, soket raket dan panjang segmen tetap. Dua identitas rambut/wajah, empat skin, dua jersey; preset utama rambut hitam pendek, mata/alis/hidung terbaca, navy bahu kuning, sepatu dan kaus kaki putih. Satu ID tampil identik di preview, court, replay, result. |
| R2_A03 | `Assets/Animations/Badminton/Athlete.controller`, `Assets/Scripts/AthleteAnimationDriver.cs`, `CourtMotion.cs` | Author satu family tiap siklus: ready/split-step, shuffle, chasse belakang, lunge/push-off, overhead, backhand, net/lift, serve, jump/landing. Plant tidak meluncur; pole siku lokal torso, tangan bebas mengimbangi, lutut menekuk saat menapak. Hanya satu pemilik pose dan satu pemilik root. Film lunge dari gerak lateral, bukan idle saja. |
| R2_G04 | `Assets/Scripts/CourtReplay.cs`, `CourtFlow.cs`, `CourtDoubles.cs` | Simpan clip/phase/plant/rigVersion; restore setelah pose berbeda, tanpa impact/audio/score kedua. Highlight per game ≤8 detik, skip dan tiga angle; challenge tetap jalan jika replay off. Uji Official15 di 14–14, cap 21, change-end di 8, empat atlet dan rotasi servis ganda. |
| R2_G05 | `Assets/Scripts/ArenaBackdrop.cs`, `CourtArena.cs` | Latihan memakai GOR pada gambar pertama: tribun sederhana di ujung jauh. Pada pertandingan Exhibition dan Career, penonton lebih dekat ke lapangan daripada di Latihan dan menempati minimal dua tribun berbeda. Tempatkan wasit yang terlihat di kursi dekat net, papan sponsor fiktif di samping lapangan, serta kursi atau meja atlet dengan tas olahraga di atasnya. Tas hanya dekorasi statis: tanpa animasi, angin, getaran, fisika atau interaksi. Semua properti di luar area permainan. Pertahankan ukuran, net dan skor arena; periksa garis, kok, ruang lunge dan HUD dari kedua ujung sesudah change-ends. |
| R2_G06 | `Assets/Scripts/CourtAudio.cs`, `CourtMotion.cs` | Satu impact per accepted hit, langkah saat plant, squeak saat pengereman, ambience dan reaksi poin penting; miss/pause/restore tak menggandakan. Dengarkan servis tenang, lob, smash, game point dan akhir game pada video 1×; tidak musik/komentator. |

## UI: bangun menurut urutan yang benar-benar dimainkan

Integrator pin uGUI resmi kompatibel editor di `Packages/manifest.json` + `Packages/packages-lock.json`; pastikan TMP bisa diimport, font Inter statis beserta OFL tersedia offline. Dalam tabel berikut nama presenter merujuk file `.cs` di `Assets/Scripts/UI/`. Pakai Anton hanya untuk judul pendek, Inter untuk skor tabular/isi. Warna dan ukuran wajib §1.1–1.3; jangan menambah glow, ticker atau dashboard metrik. Satu event system dan satu handler per area. IMGUI diagnostics saja setelah parity.

| Kartu | File | Rute pengguna dan syarat lulus |
|---|---|---|
| R2_U01 | `MobileLayout`, `UiNavigator` | 640×360 dp, tinggi 320 dp, 16:9/18:9/20:9, notch kiri/kanan, font 130%. Android density/fontScale terpisah, injected di tes. Target menu ≥48 dp + jarak sekitar 8 dp, teks 16/14, satu arah scroll. Kembali dari detail memulihkan filter/scroll. Tidak mengecilkan teks untuk memaksa muat. |
| R2_U02 | `UiInputRouter`, `SettingsPresenter` | Down jari 1, drag jari 2, release jari 1: aksi milik pointer pertama saja. Scroll batal klik; stroke on-down, jump hold-swipe dan service hold-release; focus-lost melepas owner. Manual/bantuan, fixed/floating, sensitivitas .5–1.5 default .8, deadzone .05–.25 default .12, histeresis §2.6; arah mentah enam sektor terpisah, prefs save saat drag berakhir. |
| R2_U03 | `HomePresenter`, `SettingsPresenter`, `SaveStatusModel` | Tiga tujuan Home dan resume tepat asalnya. Coba kontrol saat match pause memakai dummy terisolasi, bukan EnterTraining terhadap sesi aktif; Back kembali, hash RNG/match/replay/slot sama. Error autosave bertahan setelah membuka Pause, retry menghilangkan hanya setelah sukses. |
| R2_U04 | `CareerPresenter` | Slot scroll, tambah/ubah nama/hapus terkonfirmasi; creation 3 langkah mempertahankan input saat Back; pilih negara sekali. Empat rail berlabel 72 dp: Beranda, Turnamen, Atlet, Peringkat. Satu CTA mengikuti setiap state §2.4 termasuk gagal/retry/gugur; tanpa tab tertunda. |
| R2_U05 | `CareerPresenter` | Agenda vertikal, tiga filter status + filter jenis; syarat yang kurang dan jalan berikut jelas. Bracket per ronde ≤4 fixture, ranking pin pemain dan 10 kontributor, latihan/upgrade/riwayat melalui detail. Road to Olympics, Race dan lineup Thomas lewat event, bukan rail baru. |
| R2_U06 | `CareerPresenter`, `MobileLayout` | Dari Beranda tekan lanjut, tampilkan tujuan, tanggal committed, strip ≤5, satu kabar dan Hentikan 56 dp tanpa scroll. Pada layar sempit sembunyikan preview lebih dulu. Tekan saat write tertahan: muncul Menuntaskan, kemudian Lanjutkan simulasi pada tanggal durable; tampilkan CTA keputusan bila action pending. |
| R2_U07 | `MatchPresentationModel`, `MatchHudPresenter`, `Assets/Scripts/CourtUi.cs` | Dua nama+skor, servis, games, stamina tipis, Pause, joystick 104–120 dp, lima teknik + Jump 56–64 dp. Cek angka 9→10 tidak menggeser panel. Tidak menutup garis legal. Setup cukup satu klik, hasil Career tanpa rematch; hasil Exhibition bisa ulang; jeda antargame menghormati challenge. |

## Integrasi, bukti dan rilis lokal

1. **R2_I01** (`Assets/Scripts/CourtCareer.cs`, `CourtFlow.cs`, `CourtPrototype.cs`): siapkan match dari bracket terkunci, simpan pending sebelum masuk court; uji background/restore, final point dibalik challenge, double tap hasil dan simulasikan sisa. Receipt yang sama menutup ronde tepat sekali; Home resume membuka atlet/lawan yang benar. Jangan beri hadiah training bebas. Jalankan `qa PlayMode R2_I01 R2_I01-green` setelah RED dan perbaikan.
2. **R2_I02** (`Assets/Tests/PlayMode/IntegratedRevisionTests.cs`): buat Career, daftar, main satu laga sampai hasil, kembali ke Beranda dan upgrade; lalu kalah di event lain dan daftar lagi. Lakukan jalur invite/decline, masuk skuad/cadangan, dan perebutan medali dari fixture domain valid lewat UI asli. Lanjutkan Exhibition tunggal/ganda dan Latihan. Catat apa yang natural, apa yang seeded/controlled. `qa PlayMode R2_I02 R2_I02-green`: tidak ada scene demo, data palsu atau jalur hasil khusus tes di produk.
3. **Inspeksi**: rekam layar Home, Setup, Hub, Entry, BracketRound, Athlete, Ranking, HUD, Pause, Result dan Career running pada resolusi/seed terikat. Bandingkan dua frame target berdampingan: proporsi dan jahitan kostum, raket/tangan bebas, kaki/lutut, kontras kok, tribun jauh di Latihan vs tribun dekat, wasit, papan dan tas di pertandingan, ruang samping, hierarki skor vs kontrol, susunan Career vs gambar kedua serta warna/font vs baseline Career sebelum perubahan. Tonton/dengarkan perjalanan Hub–match–hasil–Hub dan klip lateral/lunge/jump pada 1×. Catat cacat dengan timestamp, hipotesis, file pemilik, satu perubahan dan capture ulang skenario terdampak. Maks tiga percobaan pendekatan sama; ganti metode atau laporkan cacat spesifik, lanjut jalur lain. Jangan meloloskan siluet statis sebagai gerak natural.
4. **Ledger bukti**: untuk setiap ID §10.1 (`UX01–07`, `CR01–14`, `TIME01–05`, `GP01–04`, `SV01–02`) catat di `docs/TESTING.md` sumber/commit, fixture, status, hasil aktual, path XML/capture/profiler. Tidak boleh ada baris selesai dengan bukti source lama. Satu hasil bisa membuktikan beberapa baris; jangan mengulang tanpa alasan. Update akar masalah nyata di `docs/ERROR_LOG.md`, status akhir di `docs/SESSION_HANDOFF.md`.
5. **Profil**: tanpa encoder, ukur CPU/GPU frame time, pacing p50/p95/p99, memory peak, tris dan batches dua/empat atlet dan saat advance. Ukur responsive stop dengan timestamp pointer down dan frame pengakuan. Sasaran Android RAM 4 GB/30 FPS (33,3 ms), terpasang + aset + data skenario ≤1 GB. Angka editor hanya baseline, bukan klaim HP. Tidak akses HP tanpa izin; jangan uninstall/clear save.
6. **Gate APK**: bekukan source dan tests. Jalankan suite EditMode dan PlayMode relevan lengkap sekali sebelum build, tes native interaktif melalui Game View, bukan batch headless. Untuk suite noninteraktif gunakan perintah di bawah setelah fixture disk terlindungi; lihat kategori tes yang memerlukan capture/OS di source dan jalankan jalur yang sesuai, catat setiap pengecualian dan bukti penggantinya. Build hanya setelah triase hasil; tidak menimpa APK lama tanpa menyimpan salinan file tersebut. Dari root:

```bash
D="$ROOT/evidence/r2/final-$(date +%Y%m%d-%H%M%S)"; mkdir -p "$D"
"$U" -batchmode -projectPath "$ROOT" -runTests -testPlatform EditMode -testResults "$D/edit.xml" -logFile "$D/edit.log"
# PlayMode: Editor Test Runner untuk suite dengan native input/capture; ekspor hasil ke play.xml dalam D.
python -c 'import sys,xml.etree.ElementTree as E; r=[E.parse(p).getroot() for p in sys.argv[1:]]; print([x.attrib for x in r]); assert all(int(x.get("passed","0"))>0 and x.get("result")=="Passed" and all(t.get("result")=="Passed" for t in x.findall(".//test-case")) for x in r)' "$D/edit.xml" "$D/play.xml"
```

Harapkan XML dua suite berisi kasus yang benar-benar tereksekusi, gagal/skip dijelaskan dan bukan PASS. Setelah seluruh pekerjaan revisi 2 selesai dan gate lokal lulus, build APK final. Serahkan file APK di chat agar pemilik bisa menyalinnya lewat USB dan memasangnya sendiri. HP tidak perlu terhubung saat build:

```bash
test ! -f builds/JustSmash-Mobile.apk || cp -p builds/JustSmash-Mobile.apk "$D/previous.apk" || exit 1
"$U" -batchmode -quit -projectPath "$ROOT" -buildTarget Android -executeMethod AndroidBuild.RunMobile -logFile "$D/build.log" && test -s builds/JustSmash-Mobile.apk && sha256sum builds/JustSmash-Mobile.apk
```

Verifikasi BuildReport baru sukses dan waktunya sesuai build (file lama yang masih ada tidak cukup); periksa manifest APK/izin, size, checksum, dan komit sumber. Serahkan APK lokal, bukti di atas dan status device terpisah. R3 menggantikan instruksi rilis ini: tidak ada push oleh agent, termasuk setelah build lulus. APK diserahkan melalui chat, tidak masuk Git. Jangan push parsial, merge ke main, publish, beli aset, instal SDK jaringan, atau menambah sistem kontrak sponsor/kehidupan/pensiun/Career ganda. Jika data migrasi warisan, lisensi tertentu, GPU timing atau perangkat tidak tersedia, sebutkan persis gate yang belum terbukti; jangan menghentikan pekerjaan independen atau meminta review kecil. Hanya satu review pengalaman terintegrasi di akhir.