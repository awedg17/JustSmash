# Just Smash R3: runbook eksekusi lintas sesi

**Baca ini pertama.** Targetnya satu build badminton Android offline landscape: atlet olahraga dan gerak baru terlihat saat rally, kontrol terbaca di layar kecil, dan Career tunggal berjalan dari slot baru sampai kompetisi dunia serta peringkat dunia nomor satu lewat hasil yang sah. Exhibition tunggal/ganda dan Latihan tetap bisa dimainkan. Uji teknis milik agent. Pemilik menilai pengalaman modul yang sudah utuh.

Status penerbitan: **plan saja**. Checkout yang diperiksa: `D:/Portofolio/JustSmash`, branch `feat/career-singles`, HEAD `fb91488154aa47355715a2429b59cc0fe000a4cf`, Unity `6000.3.18f1`. Tidak ada implementasi, pengujian Unity, rekaman, APK, atau pengujian HP baru untuk runbook ini. Semua K dan B di bawah adalah pekerjaan/hasil yang harus dibuktikan. Nama file bertanda *baru* adalah usulan tujuan, bukan klaim sudah ada.

Untuk penugasan singkat: baca §1–3, ambil kartu sendiri di §5, jalankan bukti B yang ditunjuk di §6, lalu isi checkpoint §9. Satu file ini menentukan langkah kerja; rincian produk ada di dua sumber yang ditautkan di bawah.

## 1. Mulai atau sambung sesi

1. Buka **root Git yang memuat `Assets/Scenes/Boot.unity`, `Packages/` dan `ProjectSettings/`**. Jangan pakai `Game/`, snapshot dalam `evidence/`, atau `main` lama. Dari root: `git rev-parse --show-toplevel`, `git status --short --branch`, `git rev-parse HEAD`. Bandingkan `git diff --name-status fb91488154aa47355715a2429b59cc0fe000a4cf HEAD`, lalu `git diff --name-status HEAD` dan file untracked. Bila commit audit tidak ada di clone, jangan reset atau menganggapnya sama. Catat selisih yang menyentuh kartu.
2. Baca [R3 asli: target dan angka per kartu](JustSmash_Correction_Plan_R3_2026-11-30.md), lalu bagian [master asli 29 November](JustSmash_Master_Asli_2026-11-29.md) yang dirujuk kartu. R3 mengoreksi master pada bagian yang disebut; detail sistem lain tetap berlaku. Runbook ini mengatur **siapa, urutan dan bukti**, tidak menggantikan tabel desain. Untuk keputusan setelah R3, perlukan sumber keputusan pemilik yang nyata.
3. Baca entri terbaru yang relevan di [MOC](../../Brain/00-MOC.md), [Session Log](../../Brain/Session-Log.md), [handoff proyek](../../docs/SESSION_HANDOFF.md), [aturan agent](../../docs/AI_RULES.md) dan [register keputusan](../../docs/05_DECISION_REGISTER.md). Untuk kartu yang akan dikerjakan, cocokkan status di [roadmap](../../docs/02_ROADMAP.md), [tes](../../docs/TESTING.md) dan [bug](../../docs/ERROR_LOG.md) dengan file dan hasil run yang dirujuk. `PASS` R2 tetap riwayat R2. Jangan membuka audit umum dari awal.
4. Jika tugasnya masih *plan/review*, berhenti sebelum mengedit produk. Saat tugasnya *eksekusi R3*, mulai K00 bila belum ada handoff R3; jika sudah ada, ambil langkah pertama yang belum terbukti dan tidak sedang dimiliki sesi lain. Tidak perlu persetujuan ulang untuk setiap kartu dalam scope eksekusi. Berhenti hanya pada bagian yang memerlukan keputusan, izin, bahan, atau kemampuan yang belum ada.

| Sumber | Cara mengenali dan memakai |
|---|---|
| Lampiran R3 | Salinan di sebelah runbook, SHA-256 `73e3529c1ddd2efb64d7df5c7b03c72f849df64f459f21d9030d920ac27f90b0`. Simpan utuh sebagai rujukan. |
| [Master asli chat, 29 Nov](JustSmash_Master_Asli_2026-11-29.md) | Salinan referensi tersendiri, 122.935 byte; SHA-256 **cocok** dengan pin di lampiran R3: `1406357e0747da06c9c282812fa184f004da99622caf48e10a42a31f6fc84c7c`. Jangan edit salinan ini. Untuk Career buka §3.2–3.15 (populasi, angka, format), untuk save §7, kontrak §8.4 dan skenario uji §10.1. |
| [Master di repo pada baseline](JustSmash_Integrated_Game_and_Career_Plan_2026-11-29.md) | SHA-256 `ced3ece23394d8d5abd9e85e7e1a7fe26b0876171a4bd818c96aa4ae6cd9a89d`. Boleh dipakai untuk navigasi, bukan dilabeli asli. Konflik diketahui pada §0.2, §1.4, §6.2, §8.3, §10.3. Baca hadiah, kuota dan biaya skill di **master asli** di atas. Jika di checkout lain salinan asli hilang/hash salah, pulihkan dari paket handoff; hanya bagian yang sungguh kehilangan sumber tetap `BLOCKED_SOURCE`. Jangan menebak angka. |
| [Runbook R2](2026-11-30_004639-integrasi-justsmash-r2.md), D-065, tes lama, mockup dan video lama | Riwayat, bukan perintah rilis. Klausa tema lama, tribun samping, tes input native dan push akhir **tidak dijalankan**. Dua mockup generatif mengarahkan desain; bukan bukti render. Video audit tidak punya identitas APK terverifikasi. |

Yang harus tetap bekerja: slot v2 GUID, migrasi legacy, `.bak`, `.pending`, pemeriksaan revision dan retry; publish tanggal setelah save; Hentikan dan interval 0,25 detik serta stop saat background; ownership/release pointer dan pesan save gagal per laga; respons kontak human/AI tunggal; perbaikan pole siku torso-local, kontinuitas airborne dan crowd combined mesh. Ambil baseline pembanding yang relevan sebelum mengubah jalur ini.

## 2. Batas pemilik dan syarat mulai

| Bidang | Aturan yang dibawa ke setiap penugasan |
|---|---|
| Produk dan biaya | Rp0. Unity `6000.3.18f1`, renderer yang ada, single-player offline. Tanpa monetisasi, iklan, akun, analitik, cloud, multiplayer, sponsor Career, musik, komentator atau Career Ganda. Jangan mengaktifkan life/pensiun yang ditunda. Tidak membeli Pro/Source, mengunggah model atau memakai aset tanpa hak distribusi. Hanya aset/font gratis yang disebut dan uGUI/TMP resmi yang diperlukan R3; jangan upgrade engine atau menambah SDK. |
| Laga | Default Official15, best-of-three, 15, deuce 14, cap 21, pindah sisi pada 8 di game penentu. Bekukan ruleset per edisi; varian Classic21 master §3.13A hanya jika dipilih sebelum event sejak 2028, bukan pengganti default atau revisi save lama. Pertahankan servis hold-release, jump hold-swipe, analog enam sektor, review/challenge dan replay, tampilan/fisika kok, finite reach dan immediate contact. D-049: Timing/Contact 50:50, batas 85/65/40; Direction/Power hanya trace. D-050: drain gerak 0, kurva fatigue/recovery yang disetujui tetap. Jangan mengulur input menunggu clip, memanjangkan tulang, teleport, memberi bot reach/power ekstra, membuat kok auto-IN, atau mengaktifkan kandidat smash yang ditahan. |
| Disk, Git dan izin | Jangan overwrite kerja pemilik/worker, pakai reset/clean/stash destruktif, memindahkan save, uninstall/clear data, atau mengganti atomic replace dengan delete+write. Buat snapshot lokal sebelum edit berisiko. **Tidak push**, merge ke `main`, publikasi, unggah artefak atau kirim pesan ke pihak lain. D-039 membolehkan checkpoint lokal bersyarat oleh integrator setelah audit dirty/untracked, secret dan file besar; ikuti [CONTRIBUTING](../../CONTRIBUTING.md). APK/media/backup/vendor yang tak boleh didistribusikan tidak masuk Git. |
| QA dan perangkat | D-052: PC saja untuk agent. Tidak discovery ADB, akses/instal/launch HP, emulator, port baru atau menyiasati penolakan input native. Pakai Game View dan pointer sintetis yang diizinkan, labeli hasilnya. Jangan meminta pemilik menguji tombol per tombol. Tidak mengubah `docs/AI_RULES.md`, membuat `WORKFLOW.md`/worklog pengganti, atau mengubah status persetujuan atas nama pemilik. |
| Bila gagal | Simpan reproduksi dan bukti gagal. Maksimum **3 percobaan per masalah yang sama, kumulatif lintas sesi**. Jangan reset hitungan dengan mengganti worker. Pada batas itu, hentikan perbaikannya, laporkan file, error/defect, metode yang telah dicoba, alternatif dan keputusan yang diperlukan. Lanjutkan kartu independen. Tidak melemahkan assertion, mengulang suite sampai hijau, atau menyembunyikan fallback. |

**Siap dikerjakan (Definition of Ready):** kartu dan § sumber jelas; pemilik file tunggal; basis commit + manifest perubahan lokal tercatat; jalur runtime dan contoh perilaku salah/yang harus dijaga diketahui; kontrak dengan pemanggil disepakati; fixture terisolasi, kondisi lulus dan cara memulihkan *hanya* perubahan sendiri tersedia. Jika hanya satu dependensi hilang, catat subbagian itu dan kerjakan yang lain.

## 3. Siapa mengerjakan apa

Maksimum **3 worker + 1 integrator**. Kalau hanya satu agent tersedia, kerjakan peran yang sama secara berurutan. Setiap path hanya punya satu penulis. Awalan `S/` di tabel berarti `Assets/Scripts/`; tes di `Assets/Tests/EditMode/` atau `Assets/Tests/PlayMode/` sesuai kolom. `.meta` mengikuti pemilik file/folder. Bila checkout sudah punya nama setara, integrator catat path pengganti sebelum dispatch; jangan membuat implementasi kedua.

| Peran | Boleh ditulis | Yang harus diserahkan / jangan disentuh |
|---|---|---|
| **A: atlet dan motion** | `S/AthleteVisual.cs`, `S/AvatarAppearance.cs`, `S/CharacterVisualAdapter.cs`*, `S/AthleteAnimationDriver.cs`*, `Assets/Art/Characters/`* (model editable, FBX, material, tekstur, prefab visual), `Assets/Animations/Badminton/`*, `Assets/Editor/QuaterniusOutfit{,Checks}.cs` bila metodenya memang diperbaiki. Tes `AthleteVisualTests.cs`, `FootworkWaveTests.cs`. | K01, sisi visual K02, K03. Serahkan diff termasuk aset biner asli + `.meta`, lisensi, mapping avatar/socket, data snapshot dan pose/klip untuk diuji. Tidak menulis `HitEnvelope`, `CourtMotion`, `CourtReplay`, scene atau prefab root pertandingan. |
| **B: antarmuka pemain** | `S/CourtUi.cs`, `S/UI/`* untuk `MobileLayout`, `UiInputRouter`, `UiNavigator`, presenter dan prefab binding; `Assets/UI/`*, `Assets/Resources/Fonts/Inter/`*. Tes `MobileUiTests.cs`, `MobileInputTests.cs` (termasuk jika worker lain memerlukan perubahan di sana). | K05, K06. Serahkan prefab/layar lengkap, OFL, daftar action & binding, ukuran aktual dan skenario pointer. Fixture UI diperbolehkan saat layout; harus dilepas dari jalur produksi. Tidak menulis `CourtCareer`, domain, package/lock, kamera atau scene. |
| **C: data dan simulasi Career** | `S/Career.cs` (termasuk `CareerStore`), `S/CareerCalendar.cs`, `S/Career/`*, `Assets/Content/Career/`*, tes `LocalGameDataTests.cs` dan tes domain terfokus baru bila perlu. | K07, K08, K09. Serahkan migrasi, konfigurasi berversi, contoh slot/DTO terisolasi, seed, receipt dan hasil deterministik untuk presenter. Tidak membuat tombol, UI, scene, `CourtCareer` atau store tandingan. Nama folder `Career` tidak boleh membentur tipe `JustSmash.Career`. |
| **I: integrator dan QA akhir** | `S/CourtPrototype.cs`, `S/CourtCareer.cs`, `S/CourtArena.cs`, `S/CourtMotion.cs`, `S/CourtReplay.cs`, `S/CourtFlow.cs`, `S/CourtDoubles.cs`, `S/CourtOpponent.cs`, `S/CourtAudio.cs`, `S/ContactResponseProfile.cs`, `S/LocalGameData.cs`, `S/HitEnvelope.cs`*, `S/ArenaBackdrop.cs`* bila perlu, model bersama dan config referensi produksi. `Packages/{manifest,packages-lock}.json`, scene/prefab root, tes `ArenaAtmosphereTests.cs`, `ContactResponseTests.cs` dan tes integrasi bersama, build, docs dan bukti. | K00, sisi gameplay K02, K04, K10; memasang A/B/C pada Boot dan alur nyata. I sendiri memegang index Git, Editor/runner, resolver/import, build, dan status akhir. Tidak menulis file yang sedang dipegang worker; kirim change request atau pindahkan kepemilikan tertulis. |

\* File/folder usulan bila belum ada. Pemilik aset visual/UI membuat **child prefab**; referensinya pada scene/root/config produksi milik I. C memiliki transaksi domain; I memiliki pemanggilan lifecycle dan navigasi ke match. Patch worker yang memerlukan perubahan pada file orang lain harus menyebut kontraknya, bukan menyertakan salinan file tersebut.

### Kontrak minimum sebelum paralel

| Produsen dan pemakai | Yang dibekukan dan diperiksa bersama |
|---|---|
| Gameplay (I), visual/audio/replay (A/I) | `HitEnvelope` memutus legalitas pada root gameplay. Satu kontak sah membawa `sequenceId, actorId, stroke, contactWorld, incomingVelocity, outgoingVelocity, simulationTime`. Tentukan basis koordinat velocity; konversi sekali. Driver menerima hasil commit, rig/socket, local movement, clip/state/phase/plant dan rig version. Tidak ada callback clip yang meluncurkan kok. |
| Competition/store (C), session (I) | `RequestEntry(eventInstanceId)` tidak maju hari. `CareerEntry`: edisi, atlet, status, requestedDay, reasonCode. `PendingRequiredAction`: actionId, jenis, edisi, dueDay. `CareerPendingMatch`: matchId, edisi, stage/round, kedua athlete ID, scheduledDay, rulesetId, status. Result berdasarkan matchId; placement berdasarkan `(eventInstanceId, athleteId, rewardProfileId)`. DTO lengkap di R3 §10. |
| Time advance (C), host/presenter (I/B) | Perintah start/stop/retry membawa identitas job/slot/revision. Publikasikan committedDay saja; state tampil terpisah dari transaksi aktif. Lakukan save sebelum publish. Callback basi tidak boleh mengubah slot lain. |
| Presenter (B) dan host (I), sumber dari C/gameplay | Satu model untuk agenda/pending action/CTA/save status, satu `MatchPresentationModel` untuk identitas aktor, event/ronde, skor/game/server di HUD, arena, hasil. Navigator menyimpan route/filter/scroll/edisi. Satu pemilik per pointer; HUD memberi bounds kontrol aktual kepada kamera. |

I kirim setiap worker: root atau salinan kerja terisolasi, fingerprint basis yang sama (termasuk dirty/untracked yang diizinkan), kartu/§, paths **boleh** dan **dilarang**, kontrak produsen/pemakai, tes/bukti, kriteria berhenti dan tujuan diff. Jangan kirim sekadar “baca chat sebelumnya”. Worker tidak menjalankan Unity sendiri. Serahkan potongan siap diuji; I menjadwalkan RED/GREEN di snapshot beku. Jangan impor saat worker menulis. Sebelum integrasi, I cek daftar file, pasangan `.meta`/GUID, perubahan biner dan konteks diff terhadap basis; bila basis berubah jangan aplikasi patch membabi buta. Jika hanya ada satu working tree untuk semua, serialkan giliran tulis dan hentikan semua penulisan selama run. Jika hasil worker perlu revisi kontrak, I catat versi dan pemakai terdampak, beri tahu mereka sebelum integrasi. Jangan buat stub atau fallback produksi untuk menunggu worker lain.

## 4. Urutan kerja dan titik pemeriksaan

| Tahap | Mulai bila | Boleh lanjut bila |
|---|---|---|
| 0. Selaraskan target | Scope eksekusi sudah diberikan; basis dan dirty work diketahui. | I menyelesaikan K00: keputusan konflik ditandai, hash acuan cocok, kontrak minimum dan pemilik file ditetapkan. |
| 1. Kerja paralel | Semua worker memegang basis dan kontrak yang sama. | A menyiapkan satu atlet yang bisa dimainkan dan gerak, B membawa satu HUD/Beranda dari fixture ke runtime, C menyerahkan entry Local dan transaksi hari pertama, I memasang envelope dan arena. Integrasikan potongan kecil. Tidak menunggu seluruh musim selesai untuk melihat atlet. |
| 2. Bukti visual pertama | Prefab, driver, arena dan HUD tersedia pada jalur Boot yang sama. | Satu rekaman rally **60–90 detik, 1×, suara game asli**, plus Beranda dengan prefab yang sama. I periksa kaki, siku, kok, crowd, warna, touch bounds dan ID aset aktif. Jika rekaman masih NPC/IMGUI, kembali ke wiring, jangan memoles preview. Ini checkpoint internal, belum selesai R3. |
| 3. Career terpadu | Entry, pending match dan presenter dapat membaca slot yang sama. | Satu slot baru mencapai QF Local lewat UI, hasil/reward tersimpan, save & resume cocok, Stop manual dan auto-stop terbukti dalam dua slot berbeda. Lanjutkan progres dunia, rollover dan tiap kompetisi besar. |
| 4. Paket review lokal | Semua kartu terintegrasi, masalah kritis terselesaikan dan hasil yang diperlukan tersedia. | I membekukan source, menjalankan gate lokal relevan sekali, memverifikasi satu APK dan menyerahkan bukti §6–8. Hasil HP dan persetujuan pemilik tetap kolom terpisah. |

Urutan gabung Career: domain dan store, adaptor session, kemudian presenter data nyata. Untuk laga: envelope dan rig, clip/replay, arena/audio, lalu komposisi kamera dengan bounds HUD final. Bila satu cabang terhalang, lanjutkan cabang lain; jangan melewati syarat integrasi atau membuat hasil tiruan di build.

## 5. Kartu kerja: tugas, pengujian dan Definition of Done

Nomor baris adalah petunjuk pada commit audit; cari simbol saat checkout berbeda. K00 hanya verifikasi dokumen. Pada kartu lain, kondisi lulus berikut harus dibuktikan **melalui pemanggil produksi** dan paket B yang ditautkan. Detail angka/rect/gerak tetap di § R3 terkait.

### K00 | Satu target yang tidak saling membatalkan (I; R3 §3)

- Di `docs/05_DECISION_REGISTER.md`, tandai bagian D-065 yang disusul koreksi R3; simpan sejarah, jangan mengarang tanggal/kutipan approval. Catat satu ringkasan aktif: Quaternius Standard olahraga; navy/Inter, Anton terbatas; crowd hanya ujung seberang dan side courts pada semua mode; penerimaan dari game yang dimainkan. Rapikan juga instruksi **push akhir** di runbook R2 sebagai historis.
- Selaraskan header/master kerja di repo, `docs/DESIGN.md`, `UI_REFERENSI.md`, `PRD.md`, `01_GDD.md`, roadmap dan runbook aktif melalui rujukan yang sama. Jangan mengubah lampiran R3 atau master asli yang diawetkan. Bedakan angka target awal dari hasil pengukuran. Tandai tes lama yang harus diganti di K04/K05; jangan menghijaukannya pada tahap dokumen.
- Selesai lokal jika pencarian aturan tema/crowd/push pada dokumen aktif menemukan satu instruksi berlaku per topik; catatan lama ditandai sejarah. Handoff mencatat sumber dan hash, tabel yang terdampak, kontrak dan pemilik. Tidak memerlukan Unity/APK.

### K01 | Atlet yang benar-benar dimainkan (A, I memasang; R3 §4; B01/B02/B03/B07)

- Mulai dari `AthleteVisual.Attach` (`AthleteVisual.cs:51` memuat `AthleteNPC`) dan `ApplyAppearance` (`:110`). Gunakan Standard yang lisensinya dapat dibuktikan; buat sumber editable, `Athlete.fbx`, rig/weights, jersey navy aksen kuning bahu, shorts di atas lutut, kaus kaki dan sepatu court putih, material/tekstur dan `AthleteVisual.prefab`. Tinggi dasar sekitar 1,80 m, ≤25.000 triangle/atlet, tekstur 1K, sasaran ≤4 material. Jangan skala root gameplay. Tunjukkan depan/samping/belakang serta deformasi overhead, backhand, deep lunge, squat, jump, landing. Tanpa lubang, seam besar atau toe/shorts rusak.
- Minimal dua identitas kepala/rambut nyata, empat skin tone dan dua palet jersey. `AvatarAppearance` memisahkan skin, head, hair, headband, outfit, jersey dan racket palette. Migrasikan `faceId` lama ke warna kulit, headband lama ke aksesori; default mesh stabil, stat/ID tetap. Buka dua slot berbeda, ganti penampilan satu atlet; lawan/partner dan slot lain tidak ikut berubah.
- I menghubungkan **satu referensi prefab produksi** ke Home, preview Career, pemain, lawan dan partner. Catat GUID prefab/mesh/material/avatar yang benar-benar resolve pada build review. Selesai bila turntable/pose lolos **dan** frame singles, empat atlet doubles serta Career memakai aset produksi, bukan `QuaterniusAudit/AthletePreview.prefab`, recolor NPC atau fallback. Jika outfit gagal, simpan sumber dan frame cacat; fitur ini tetap terbuka.

### K02 | Jangkauan dan timing bebas dari kosmetik (I gameplay, A binding; R3 §5; B09)

- Dari `AthleteVisual.CanReach/ReachFailure` (`:212–213`) dan `CourtPrototype.ReleaseShot` (`:715`), catat matriks titik legal/ilegal pada baseline: tinggi, jarak dan jenis stroke. Pindahkan keputusan ke `HitEnvelope`; sisakan adapter rig/socket tervalidasi untuk visual. Root, collider, identitas, skor, buffer dan physics tetap milik gameplay. Identifikasi dependensi `CourtMotion` sebelum mematikan pose proxy tersembunyi.
- Uji titik yang sama pada rig lama/baru, variasi outfit/kepala/rambut, kedua `EndSign`, dua aktor tunggal dan empat aktor ganda. Tap legal pada tick yang sama menghasilkan **1** sequence, flight, impact dan drain; miss tidak menghasilkan efek pukulan sukses. Replay/restore tidak menghasilkan hit, drain atau konsumsi RNG baru. Selesai bila matriks sama dalam kondisi stat identik dan pose yang terlihat menerima event itu.

### K03 | Gerak badan utuh dan replay (A, I wiring; R3 §6; B03/B09)

- Ganti jalur `AthleteVisual.Bind`, `MakeClips`, `Present`, `PlantFeet` (`:61,175,226,351`): satu Animator/clip sampling memegang base pose rig produksi, gameplay memegang root. Buat clip/controller yang memperlihatkan ready/split-step; shuffle kiri/kanan, maju, chasse/crossover mundur, brake/recovery; lunge kanan/kiri, net/lift; forehand clear/drop/smash dan backhand; short/flick serve; preparation, takeoff, airborne contact, landing dan ready. Clip badminton yang tidak disediakan paket harus dibuat/diadaptasi.
- Fase toe-off/swing/plant mengunci plant di world sampai langkah berikut. Arah lutut, pelvis, torso dan free arm mengikuti gerak; pertahankan pole torso-local. Jangan snap kaki ke rest atau membiarkannya meluncur saat diam. I merekam state/clip, phase, plant dan rig version untuk pause/replay/restore, tanpa clock global terpisah.
- Ulangi input lateral seperti klip baseline, lalu pindah dari gait bergerak ke lunge dan jump di kedua ends. Bandingkan rekonstruksi frame serta tonton rekaman 1× delapan arah, low stroke, overhead, backhand, jump/landing, disertai close-up siku/kaki. Jika kaki masih terseret/menembus atau tangan tak terbaca, angka panjang tulang yang lulus tidak menutup kartu.

### K04 | GOR: lapangan di sisi, crowd di seberang (I; R3 §7; B02)

- Ubah `CourtPrototype.BuildCourt` (`:549`) bersama `CourtArena.BuildAudience/BuildArena/UpdateArena` (`:205,293,352`). Seed layout: hall 34×38 m, sidewall X ±17, side courts pusat X ±10,5, Z 0; scoreboard dunia sekitar 3,2×1,2 m. Pindahkan beams/lining; singkirkan tribun sisi dan barrier panjang. Jangan ubah garis/net/collider legal utama. Dua lapangan dekoratif memakai marking dan net ringan; nol AI/physics pertandingan tambahan.
- Dua bay ujung statis; aktifkan hanya bay seberang kamera, pindah di balik transisi ganti sisi, tidak selama rally/pause. Crowd combined mesh, 40–60 kepala/bahu, 2–3 baris, sekitar ≤3.000 triangle total; tanpa Animator, collider, shadow/update per orang.
- Ganti `ArenaAtmosphereTests.TrainingShowsOnlyFarTribuneAndExhibitionRestoresSidelines` (assertion `:37–38` memang meminta sisi). Uji **ada** crowd seberang relatif kamera dan **tidak ada** crowd samping/dekat, dua side court terlihat, props mode benar. Cek Exhibition tunggal, ganda, Career, change-ends dan orientasi Latihan; parameterkan kedua `EndSign`, cek pause tidak mengganti venue. Simpan frame pembanding dan jumlah renderer/triangle/collider. Menghapus semua crowd juga harus gagal.

### K05 | UI landscape, satu jalur input (B, I resolver; R3 §8; B02/B04)

- Ganti UI pemain dari `CourtUi.OnGUI` (`:535`), `UiActionRect` dan `DrawGameHud` (`:708`) ke uGUI/TMP. I resolve package resmi dan lock memakai Unity versi proyek. Nonaktifkan gambar **dan input** IMGUI untuk layar yang sudah aktif; IMGUI hanya diagnostik. Pakai token `#142536`, `#203B50`, `#F3F4EE`, `#B8C5CC`, `#E8C85B`; Inter Regular/SemiBold lokal + OFL, Anton hanya logo/judul pendek. Angka skor di sel tetap. Ganti ekspektasi cobalt/Rect tetap milik `MobileUiTests.ApprovedBlueMenuUsesDisplayTypeAndPreviewActionHierarchy` **tanpa membuang cek navigasi ke match**.
- Terapkan tabel rect dan anchor R3 §8, bukan piksel screenshot. Pada 640×360 dp: Career header 48, rail tombol 64×56, CTA 344×56; HUD skor sekitar 188×84, pause 48×48, joystick 112×112 dan cluster 2 kolom, 3 baris, tombol 64×56. Urutan Smash/Lob, Drop/Net, Lift/Lompat. Ukur density/safe area, min menu 48×48 dp, tombol rally ≥56 dp tinggi. Body 16 sp, secondary 14 sp. Pada tinggi 320 dp/teks 130%, hilangkan strip/preview lebih dulu atau lebarkan kolom; CTA tetap terlihat. Jangan mengecilkan font seluruh layar.
- Jalankan matriks B04; ganti skor 9 ke 10, nama panjang, notch kedua sisi; uji dua jari (stick+shot dan stick+jump), modal, pointer keliru, cancel/background. Satu owner tiap pointer. Shot on-down, menu pada release valid, tidak ada touch bocor ke raw court. Lulus jika ada bounds terukur, capture runtime tanpa overlap dan aksi terjadi tepat sekali; screenshot desain tidak cukup.

### K06 | Home, empat tujuan Career dan kembali ke laga (B; I adaptor; R3 §9; B02/B04/B05/B07)

- `CourtUi.HandleBack` (`:336`), `CourtCareer.ActOnCareer/DrawCareer/LeaveCareerMatch` (`:283,475,224`). Home menampilkan Mulai/Lanjutkan karier, Tanding cepat, Latihan bebas; Pengaturan memuat Kredit. Resume menyebut asal laga dan tidak membuat laga baru. Creation: Identitas, Atlet, Mulai; Back menyimpan draft. Buka/buat slot langsung ke Beranda. Rename/delete hanya di overflow kartu slot, konfirmasi menyebut nama yang benar.
- Beranda: tanggal, kondisi, satu agenda dan satu CTA dari state. Match yang jatuh tempo/pending membuka ronde yang sama; keputusan membuka undangan/turnamen; tanpa entry pilih turnamen; entry accepted simulasikan ke agenda. Turnamen: filter jenis/status, agenda, deadline, detail dan bracket. Atlet: atribut/cap/SP, latihan, penampilan, riwayat. Peringkat: domestik/dunia, baris pemain dipin, sekitar pemain, Top 10 dan detail Race/Olympic. Simpan scroll/filter/selected edition pada Back.
- Di UI asli rekam Home, slot, creation, Beranda, filter, detail, Back; masuk laga, Pause, Simpan & keluar, buka kembali, resume. Cocokkan slotId/matchId, lawan, ronde, skor dan server. Save gagal harus menampilkan retry di konteks laga yang sama; hasil hanya menyebut data yang sudah committed dan satu CTA berikut. Fixture presenter sendiri belum lulus.

### K07 | Entry edisi menjadi pertandingan playable (C, I session; R3 §10; B05/B07)

- Putuskan jalur baru dari `Career.Register(int)` (`Career.cs:70`), yang memanggil `AdvanceDays(1)`, dan sambungkan `CareerCalendar.BuildSeason` (`:42`). Gunakan `RequestEntry(eventInstanceId)`, validasi eligibility, deadline, overlap dan duplikat. Deadline menahan fase sampai keputusan edisi yang sama; Daftar/Lihat turnamen primer, Lewati sekunder. Simpan status/reason, peserta, seed, bye/walkover, fixtures dan matchId; membuka bracket atau load tidak mengundi lagi.
- Uji **4 Januari 2027** daftar Local tanpa maju hari; **5 Januari** keputusan tersimpan, menolak action untuk edisi lain; **7 Januari** Local 8 peserta, QF, SF lalu final menurut hasil/bye sah. Tidak boleh lompat ke semifinal generik. Jalankan setidaknya satu match dari Beranda melalui court produksi, uji jalur menang dan kalah, reload hasil. Event terlewat menunjuk edisi berikutnya. Pending lama tetap dapat diselesaikan menurut rules lama; baca legacy tidak memutasi aslinya atau mengarang tanggal.
- Result hanya committed setelah adjudikasi/challenge selesai; `matchId` idempotent dan kunci placement terpisah. Double callback, double tap, replay dan retry tidak membayar dua kali. Selesai bila satu slot menyimpan bracket dan hasil yang cocok setelah dimainkan dan dibuka ulang.

### K08 | Stop yang merespons saat disk sibuk (C, I lifecycle, B status; R3 §11; B06/B07)

- Mulai dari `CourtCareer.TickCareerCalendar` (`:21`) dan `CareerStore.AdvanceV2Day/SaveV2` (`Career.cs:339,365`). Pertahankan candidate-save-publish dan cadence 0,25 detik. Lepaskan kerja berat/I/O dari frame input; Unity object tetap di thread yang benar. Simpan `jobId/slotId/revision/committedDay/dayPhaseCursor/target/pendingAction`. Bedakan `Idle`, `Running`, `Stopping`, `Stopped`, `AwaitingDecision`, `SaveFailed`, `Completed`.
- Proses kalender/entry/round NPC/ranking/undangan pada fase sebenarnya, target agenda/keputusan berikut. Stop tidak memulai hari baru, boleh menyelesaikan **satu** transaksi aktif. `RequestStop` memberi feedback terlihat ≤100 ms; ukur dengan disk latency terinjeksi. Pada save gagal tahan candidate dan RNG untuk tombol Ulangi. Background/crash kembali berhenti; callback slot A tidak menulis ke B. Generate musim berikut tepat sekali sebelum entry dibuka.
- Dua fixture berbeda: (1) slot bebas keputusan menuju 12 Jan; tekan Hentikan saat tanggal 8. Terakhir 8 atau 9 tergantung transaksi aktif, lalu tidak maju lagi. Resume ke target; hash state dunia/RNG/ledger sama dengan kontrol tanpa Stop. (2) slot peserta Local auto-stop pada keputusan lalu sebelum laga 7 Jan. Simulasikan background dan gagal save di batas commit; jangan menonaktifkan auto-stop demi fixture manual.

### K09 | Dunia, progres atlet dan turnamen besar (C, I/B alur nyata; R3 §12; B05/B07/B08)

- Ganti `TierRank/CompleteMatch/Train/Upgrade` (`Career.cs:53,75,96,101`), bukan cuma nama tier. 800 atlet data murni, 48 NOC, ID persisten. Final Local **atau** domestik ≤16 membuka nasional permanen; final National **atau** domestik ≤8 membuka internasional. Domestik/Dunia: best 10 hasil berumur <364 hari; Race: best 10 World Tour dalam tahun kalender; Olympic: best 10 di jendela edisi (LA2028: 3 Mei 2027 s.d. 30 April 2028 inklusif). Uji batas 363/364 dan ledger yang tidak boleh tercampur.
- Match sah 6 SP + 2 jika menang, 0 untuk bye. Atur profil hadiah berversi per edisi. Power/Speed/Stamina/Technique/Balance; Technique rata-rata tujuh subskill, tidak dibeli dua kali. Latihan ringan/normal/intensif/istirahat dengan fatigue, cap, biaya dan spend ledger sesuai master. Tabel asli juga mengikat gaya/respec, usia, ranking, hadiah, arsip dan jadwal. Presenter hanya membaca nilai domain. Uji kalah final tetap unlock, data riil menjelaskan ranking, latihan tidak melewati aksi wajib, tampilan tetap kosmetik.
- Gunakan engine entry/draw/fixtures/result yang sama untuk World Tour 100/300/500/750/1000, Finals lewat Race, World Championships via undangan, Olimpiade 2028 **dan** 2032 (cutoff/kuota NOC, grup, knockout, perunggu), Thomas Cup (skuad, lineup, tie/rubber, tunggal pengguna, rekan disimulasikan). Uji juga negara menang saat pemain kalah dan sebaliknya, cadangan, serta rollover 2028 dari slot aktif. Buat fixture seeded valid untuk event jauh; **setiap jenis** melewati kualifikasi/entry, dimainkan, hasil dan ledger. Kalender berisi nama event atau rekaman fixture yang disebut “dua musim natural” berarti belum lulus.

### K10 | Fairness, kamera dan suara pertandingan (I, B bounds HUD, A plant; R3 §13; B02/B03/B04/B09)

- `CourtPrototype.ReleaseShot` (`:754–756`) dan AI tunggal sudah memakai `ContactResponseProfile`; wiring yang tertinggal ada di `CourtDoubles.cs:286–302`. Satukan evaluator untuk human, AI singles, partner dan dua lawan ganda sebelum satu commit flight. Relative contact serta incoming velocity harus sebasis, offset kembali ke world tepat sekali. Uji early/ideal/late × forehand/backhand × kedua ends × semua aktor dengan input/stat sepadan. Jaga D-049/D-050, servis, miss dan replay.
- `CourtPrototype.ApplyGameplayCamera` (`:55`) pakai safe bounds HUD aktual. Seed awal boleh `(0,5.4,-12.2)`, look-at `(0,0.8,0)`, FOV 44; tentukan hasil dari render, bukan angka ini. Default elevated rear stabil, mirror EndSign di balik transisi; tanpa bob jump yang menutup kok. Proyeksikan garis legal, net, kaki, lawan, shuttle tinggi terhadap rect kontrol opak. Jangan mengecilkan atlet atau merentangkan lapangan demi framing.
- Nama/event/ronde/game/skor/server sama di HUD, scoreboard dan hasil. Impact mengikuti contact, langkah/squeak mengikuti plant, crowd sesaat setelah hasil poin. I dengarkan suara game asli pada rekaman 1×, periksa rally tunggal/ganda di kedua ends. Simpan timestamp cacat atau hasil inspeksi; `AudioSource.isPlaying`, audio track yang ada, atau playback mute tidak membuktikan mix terdengar benar.

## 6. Protokol pengujian dan bukti B01–B09

**Sebelum menjalankan Unity:** I pastikan root/versi benar, scene Boot tersedia dan tidak ada Editor/runner lain pada project. Jangan tutup Editor pemilik atau hapus lock. Bekukan source **dan tes** selama satu run. Semua fixture yang bisa menulis memakai `LocalGameData.EditorTestRoot` unik di `.utmp/` **sebelum Boot**; `PreferenceFixture` sudah menerapkan pola ini untuk PlayMode. Fixture bersarang mengembalikan root sebelumnya. Hapus hanya direktori fixture yang dibuat sendiri. Stop jika isolasi tidak terbukti. Simpan fingerprint source/asset/config/tes dan hash data terlindung sesuai izin, tanpa mengambil isi save pemain sebagai data uji.

- **EditMode** untuk domain/aturan, eligibility, ledger, migrasi, envelope, determinisme dan store. **PlayMode** dari Boot untuk wiring, input, save/resume, replay dan aksi pemain. **Game View 1×** untuk visual/audio. Capture terkontrol menutup gerak yang tidak muncul di rally natural; labeli masing-masing. Profil tanpa recorder, dokumentasikan kondisi. Semua ini PC, bukan Android.
- Untuk bug/perubahan kontrak, pilih satu skenario yang bisa membedakan lama dan baru. Simpan RED karena perilaku salah, lakukan perubahan minimum, jalankan filter yang sama untuk GREEN. Jika lulus sejak awal, catat sebagai regresi baseline. Kesalahan compile, nol kasus, `Skipped`, `Inconclusive`, fixture rusak dan exit nonzero tidak membuktikan perilaku. Jangan melonggarkan batas atau menghapus bukti RED. Untuk art, padanannya adalah capture baseline vs kandidat dari pose/kamera/state yang sama.
- Pakai bukti yang masih cocok dengan source dan dependensinya. Jangan menjalankan ratusan tes untuk menggeser satu tombol. Sebelum build, bekukan satu revisi dan jalankan sekali seluruh gate EditMode/PlayMode **yang relevan dan diizinkan**. Pisahkan capture yang perlu Game View; jangan mengeksekusi semua `Category("Capture")` membabi buta karena di dalamnya ada tes input native yang dilarang. Daftar pengecualian, alasannya dan risiko tersisa. Jika source berubah, hasil terdampak berstatus `STALE`; perbaiki lalu ulangi gate yang terdampak saja. Jika perubahan mengubah runtime APK, build dan fingerprint perlu diperbarui.

**Contoh runner terarah** (Git Bash dari root Windows, hanya saat eksekusi). Metode contoh sudah ada pada baseline; keduanya mengamankan perilaku lama, bukan sertifikat kelulusan K02/K08. Untuk acceptance baru, tulis kasus konkret lebih dahulu dan berikan nama metode yang ada di checkout saat itu. Gunakan `qa` untuk satu metode per panggilan. Keluaran run baru ada di `evidence/r3/`; tak ada data pemain yang dipindah.

```bash
ROOT="$(pwd -W)"
U='C:/Program Files/Unity/Hub/Editor/6000.3.18f1/Editor/Unity.exe'
qa() (
  test -f "$U" && test -f "$ROOT/Assets/Scenes/Boot.unity" || exit 1
  local platform="$1" method="$2" d rc=0
  d="$ROOT/evidence/r3/$(python -c 'import uuid; print(uuid.uuid4().hex)')"
  mkdir -p "$ROOT/evidence/r3" && mkdir "$d" || exit 1
  printf '%s\n' "$platform $method | $d"
  JUSTSMASH_QA_RUN="$d" "$U" -batchmode -projectPath "$ROOT" -runTests \
    -testPlatform "$platform" -testFilter "$method" \
    -testResults "$d/results.xml" -logFile "$d/unity.log" || rc=$?
  python -c 'import sys,xml.etree.ElementTree as E; r=E.parse(sys.argv[1]).getroot(); rows=[(t.get("fullname",""),t.get("result")) for t in r.findall(".//test-case")]; print(rows); sys.exit(not(rows and r.get("result")=="Passed" and all(n.split("(")[0]==sys.argv[2] and s=="Passed" for n,s in rows)))' "$d/results.xml" "$method" || exit 1
  exit "$rc"
)
# Pilih hanya contoh yang relevan dengan perubahan, bukan keduanya setiap sesi.
qa EditMode LocalGameDataTests.CareerAdvancePersistsFirstDeadlineBeforeContinuing
qa PlayMode MobileInputTests.BufferedPointerHitsOnceAtReachAndCancelNeverFires
```

Periksa juga jumlah varian yang **diharapkan**, tidak sekadar ada satu `Passed`. Titik regresi lain yang ada: `ContactResponseTests.R2_G02_ContactOffsetMirrorsEndsWithoutRandomError`, `AthleteVisualTests.BothAthletesUseSkinnedVisualWithoutReplacingGameplayRig`, `FootworkWaveTests.MovingLowContactPreservesExistingFootPlantWithoutTeleport`, `MobileUiTests.CareerFinalSurvivesReopenAndBackupLockWithoutDoubleRewards`. Mereka tidak menggantikan matriks di bawah. Setelah migrasi IMGUI, pastikan tes memakai view/input produksi, bukan Rect atau adaptor palsu yang hanya dibuat agar tes lama lolos.

| Paket | Setup dan bukti minimum yang harus disimpan | Cek yang membuatnya lulus |
|---|---|---|
| **B01** Identitas | Manifest: commit/branch dan delta dirty/untracked, hash inputs (termasuk prefab, FBX, rig, clip, package lock, config, tes), Unity/platform, buildID, resolusi, density/safe area asli atau fixture; GUID aset yang ter-resolve di jalur Boot. Saat packaging tambahkan BuildReport, package, signature, byte dan SHA-256 APK. | Auditor dapat mencocokkan scene yang direkam dan berkas yang dikirim. Capture Editor dan APK punya platform/ID masing-masing; ikat lewat fingerprint source yang sama. Jangan mengaku video direkam di APK kalau asalnya Editor. |
| **B02** Tampilan | Pasangan frame baseline/kandidat: Home, preview dan Beranda, rally tunggal, ganda dan Career, change-ends, orientasi Latihan; tulis end, kamera, pose, waktu dan viewport. | Kostum/prefab produksi, scoreboard dan tema terlihat; side courts terbaca, ada crowd hanya di seberang. Lampirkan turntable dan satu frame registry/mapping agar prefab preview tidak lolos sebagai build. |
| **B03** Gerak dan suara | Rekaman 1× normal speed termasuk delapan arah, lunge rendah, net/lift, overhead, backhand, jump/contact/landing, kedua ends; close-up siku/kaki; simpan sumber audio game serta timestamp kejadian. | Tonton dan dengarkan rekaman. Plant tidak sliding, lutut menyerap landing, free arm tidak tembus, hit/step/reaksi sesuai kejadian. Bila suatu stroke tak muncul, tambah contoh terkontrol yang dilabeli. Jangan retime atau ganti musik. |
| **B04** Mobile | Safe content 640×360 dp dan tinggi 320 dp, masing-masing text scale 100%/130%, notch kiri/kanan. Catat dimensi aktual hitbox dp, tinggi font, safe rect, input dua jari, nama panjang dan skor 9 menjadi 10. | Tombol menu ≥48×48 dp, rally ≥56 dp tinggi, CTA tidak tertutup, skor tidak bergeser, input tak ganda. Bedakan pointer sintetis Editor dengan jari pada perangkat fisik. |
| **B05** Career playable | Slot baru: 4 Jan daftar, 5 Jan deadline, 7 Jan QF Local 8. Rekam aksi UI, edisi/entry/matchId, bracket dan result setelah reopen. Jalankan menang dan kalah, termasuk jalan ke agenda berikut. | Daftar/tanggapi tidak memutar hari dua kali; bracket/reward sesuai hasil, tidak terbentuk SF dadakan. Setidaknya satu laga dari UI pengguna hingga hasil. |
| **B06** Stop | Catat waktu pointer down, release valid dan frame pertama “Menghentikan…” dari harness, termasuk ketika I/O masih berjalan; simpan jobId, committedDay, fase dan transaksi aktif. Ukur latensi respons tombol sejak aktivasi valid, tanpa memasukkan lamanya pengguna menahan tombol. Sim ke 12 Jan, stop pada 8 Jan (slot manual), ulang dengan I/O lambat, save gagal dan background. Bandingkan dengan kontrol tanpa Stop, serta jalankan slot auto-stop Local terpisah. | Feedback ≤100 ms, maksimal tick aktif selesai; tidak maju diam-diam dan tidak auto-resume sesudah reopen. Candidate/RNG sama saat retry; state dunia & ledger identik pada target akhir. Simpan trace kedua slot. |
| **B07** Save dan hasil | Career Pause/Simpan & keluar/resume; Exhibition autosave terpisah. Injeksi gagal sebelum/dalam/setelah commit di root uji; uji `.bak` terkunci, primary salah GUID/korup, `.pending` valid/korup, revision basi, migrasi dan pending legacy. Ulangi callback hasil setelah load; pembalikan final point via challenge. | Save valid sebelumnya selamat; last committed state saja terlihat. Retry asli pada laga/tanggal yang benar; tidak ada duplikasi SP, poin, saldo, gelar atau bracket, dan backup baik tidak tertimpa. Cocokkan matchId/skor/server/slot sebelumnya, isolasi antar-slot dan sumber legacy. Injeksi lock tidak membuktikan siapa pemegang lock intermiten asli. |
| **B08** Dunia/event | Simpan seed + versi aturan; 800 atlet/48 NOC, akses Local/National, ranking dengan ledger yang dapat dihitung ulang. Bukti rollover dan fixture tersendiri sampai result untuk Tour, Finals, Worlds, Olympic 2028 & 2032, Thomas (termasuk hasil tim ≠ hasil pemain). | Batas kalender dan poin tepat, tidak ada ID ganda. Race/Olympic tidak memakai ranking dunia sebagai pengganti. Kualifikasi, entry/undangan, match dan reward dapat dilacak kembali ke edisi. Fixture bukan permainan natural multi-musim. |
| **B09** Gameplay | Simpan input/seed/tick dan matriks titik hit/miss, kedua ends, seluruh aktor singles/doubles, early/ideal/late, forehand/backhand, kosmetik dan replay. Regresi Official15 (14–14, 20–20, ganti sisi game penentu di 8), servis, challenge, stamina dan skor. | Satu hasil sah per input; actor-local/world dan pantul end konsisten; miss/replay tidak meluncurkan flight/drain/RNG kedua. Grade 50:50, batas 85/65/40 dan drain gerak 0 tetap. |

R3 menambah koreksi, **tidak membatalkan tes master yang tidak bertentangan**. Di `docs/TESTING.md` petakan `UX01–07`, `CR01–14`, `TIME01–05`, `GP01–04`, `SV01–02` (master §10.1) ke K/B dan kasus aktual. Termasuk bracket/qualifying, upgrade/respec, junior/domestik/dunia dan pergantian slot. Untuk CR08, simulasikan ≥10 musim dengan 800 atlet dan stress 1024; cek ID, jadwal, ranking, ukuran data dan reserve/roster. Buktikan jalur ke peringkat dunia #1 dari ledger hasil sah (jangan set field rank=1); labeli simulasi dan permainan natural secara terpisah. Bukti boleh dipakai beberapa kali bila benar-benar menguji perilaku dan fingerprint sama. Jangan tambah gelombang capture untuk mengulang hal yang sudah terbukti.

## 7. Yang diserahkan selain kode

| Hasil | Pemilik dan tempatnya | Isi minimum |
|---|---|---|
| Sumber art, motion dan UI | A/B ke I; aset produksi di folder §3 dan `.meta` pasangannya | Sumber model yang bisa diedit (mis. `.blend` buatan sendiri), FBX, UV/tekstur/material, bone map/avatar dan socket, clip/controller dan prefab; file font dan lisensi. Catat GUID serta sumber yang dipakai di Home, Career dan match. Sertakan varian yang benar-benar dapat dipilih. Jangan membagikan raw vendor bila lisensi hanya mengizinkan distribusi tertanam. |
| Asal dan hak pakai | A/B memberi bukti; I memperbarui [ASSET_REGISTER.csv](../../ASSET_REGISTER.csv) dan [legal/aset](../../docs/04_LEGAL_AND_ASSETS.md) | Nama/versi/pembuat, URL sumber resmi, tanggal perolehan, berkas lisensi lokal, hak modifikasi/distribusi, atribusi yang tampil di Kredit bila diwajibkan, status kandidat/terintegrasi. Tautan Quaternius Standard dan Inter ada di R3 §4/6/8. Harga nol sendiri tidak cukup. |
| Spesifikasi yang berubah | I di register keputusan dan dokumen yang sudah ada | Keputusan hanya di `docs/05_DECISION_REGISTER.md`; desain/UX di `DESIGN.md`/`UI_REFERENSI.md`, requirement di `PRD.md`/`01_GDD.md`, wiring, migrasi dan transaksi di [ARCHITECTURE](../../docs/ARCHITECTURE.md). Tautkan sumber, jangan membuat salinan kebijakan aktif yang berbeda. Cantumkan pengecualian untuk save/hasil lama dan cara rollback tanpa mengubah data pemain. |
| Bukti QA yang dapat dipakai ulang | I, `evidence/r3/<run-id>/` lokal; ringkasan K/B dan tes di `docs/TESTING.md` | Simpan XML/log baru, fixture/seed dan langkah, expected/actual, hash dan buildID, screenshot/video dengan timestamp, platform/input asli atau sintetis. Pisahkan natural dari seeded, gameplay dari capture overhead, serta listening sungguhan dari playback mute. Satu run baik boleh dirujuk banyak kartu. Saat pindah mesin, sertakan artefak yang dirujuk melalui cara lokal yang diizinkan; path saja tidak memindahkan bukti. Simpan RED/artefak ditolak sebagai riwayat, jangan timpa. |
| Cacat dan serah terima | I; `docs/ERROR_LOG.md`, `docs/02_ROADMAP.md`, `docs/SESSION_HANDOFF.md`, `Brain/Session-Log.md` | Cacat: scope, seed, langkah/expected/actual, file/timestamp, akar masalah teruji atau “belum diketahui”, upaya keberapa, owner dan tes untuk menutupnya. Roadmap untuk status; satu checkpoint R3 terbaru di atas handoff; `Brain/Session-Log.md` menunjuk ke sana. Tidak membuat tracker kedua atau mengandalkan riwayat chat worker. |
| Paket review | I, `builds/` dan lampiran lokal untuk pemilik | Tautkan satu APK terverifikasi dan klip pengalaman yang cocok dengan fingerprint-nya. Sertakan cara mencoba alur utuh (mulai Career, main ronde, simpan, lanjut), perubahan yang harus terlihat dan keterbatasan nyata. Pemilik tidak ditugasi menjalankan suite atau menebak tombol mana yang masih rusak. |

### Menyiapkan APK tanpa mengakses HP

Hanya pada tahap 4. Setelah gate lokal lulus, I mencatat fingerprint final. Backup APK **dan BuildReport** sebelumnya jika ada; entry point `Assets/Editor/AndroidBuild.cs:11,44` adalah `AndroidBuild.RunMobile` dan menulis `builds/JustSmash-Mobile.apk` serta `evidence/mobile/build/build-result.txt` pada lokasi tetap. Periksa scene Boot/config sebelum dan sesudah. Contoh dari root, dengan `ROOT` dan `U` seperti §6:

```bash
(
  set -e
  test -f "$U" && test -f "$ROOT/Assets/Scenes/Boot.unity"
  cd "$ROOT"
  D="$ROOT/evidence/r3/final-$(python -c 'import uuid; print(uuid.uuid4().hex)')"
  mkdir -p evidence/r3; mkdir "$D"
  A=builds/JustSmash-Mobile.apk; R=evidence/mobile/build/build-result.txt
  if test -f "$A"; then cp -p "$A" "$D/previous.apk"; fi
  if test -f "$R"; then cp -p "$R" "$D/previous-build-result.txt"; fi
  python -c 'import time; print(time.time_ns())' > "$D/started-ns.txt"
  "$U" -batchmode -quit -projectPath "$ROOT" -buildTarget Android \
    -executeMethod AndroidBuild.RunMobile -logFile "$D/build.log"
  python -c 'import sys,pathlib as L; a,r,t=map(L.Path,sys.argv[1:]); start=int(t.read_text()); v=dict(x.split("=",1) for x in r.read_text().splitlines() if "=" in x); assert a.stat().st_size>0 and min(a.stat().st_mtime_ns,r.stat().st_mtime_ns)>=start and v.get("result")=="Succeeded" and v.get("errors")=="0",v' "$A" "$R" "$D/started-ns.txt"
  cp -p "$R" "$D/build-result.txt"; sha256sum "$A" > "$D/apk.sha256"
)
```

Verifikasi juga manifest/izin dan package `com.justsmash.prototype`, signature/certificate, ABI dan ukuran byte **dari APK tersebut** (misalnya dengan `aapt dump badging`, `aapt dump permissions`, `apksigner verify --verbose --print-certs` dari Android Build Tools lokal). Jangan membuka akses jaringan atau membagikan keystore. Artefak lama di path yang sama bukan hasil build baru. Profil PC tanpa encoder: catat scene dua/empat atlet dan Career advance, waktu frame p50/p95/p99, peak memory, tris/batches; tulis `tidak tersedia` untuk metrik yang tidak terukur. Angka tersebut dan ukuran APK **tidak** membuktikan 30 FPS pada HP RAM 4 GB atau ukuran **terpasang + aset/data skenario ≤1 GB**. Selama D-052 berlaku, tulis **BELUM DIUJI ANDROID**. Pemilik memasang/menguji sendiri bila menghendaki.

## 8. Kapan boleh bilang selesai?

| Tingkat | Keputusan yang boleh diambil |
|---|---|
| **Worker siap handoff** | Ada diff/aset nyata, daftar file & `.meta`, basis dan fingerprint hasil, kontrak yang dipakai, tes yang dijalankan/belum, contoh hasil serta kekurangan. Worker menyerahkan; **I** yang memeriksa dan mengubah status kartu. |
| **Kartu terverifikasi lokal** | DoD §5 kartu terpenuhi, jalur produksi terpasang, perilaku/negatif diuji, bukti B relevan baru (atau masih identik), cacat kritis terselesaikan dan dokumen/asset register relevan terbarui. Untuk K00, cek konsistensi dokumen saja; runtime/Android `N/A` disertai alasan. Kartu parsial tetap `PARTIAL` walaupun compile atau banyak tes lain PASS. |
| **R3 siap review lokal** | K00 sampai K10 termasuk Career penuh, semua B01 sampai B09 dan acceptance master yang berlaku ada pada revisi yang dapat dicocokkan; integrator telah menonton/mendengarkan modul, menyelesaikan regresi lokal yang diwajibkan, dan menyerahkan APK terverifikasi + klip cocok. Tidak ada blocker sumber, aset, transaksi, alur atau keterbacaan yang masih menahan syarat ini. Ini batas tugas implementasi lokal; tidak menunggu pemilik menguji tiap tahap. |
| **Diterima pemilik / target Android terbukti** | Dua keputusan berbeda. `DITERIMA PEMILIK` hanya setelah umpan balik eksplisit atas modul/build tertentu; tulis referensinya. `ANDROID TERUJI` hanya untuk perangkat, skenario dan angka yang benar-benar diuji. Jika perangkat/angka target belum diuji, statusnya tetap **BELUM DIUJI ANDROID** atau **TARGET PERANGKAT BELUM TERBUKTI**, meski APK siap. Jangan menulis “selesai semua” jika syarat akhir masih terbuka. |

Untuk setiap kartu gunakan kolom terpisah: `kode/aset terpasang`, `terlihat saat runtime`, `perilaku teruji`, `Android`, `review pemilik`. Tambahkan `status kerja` (ANTRE / AKTIF / HANDOFF / PARTIAL / BLOCKED / TERVERIFIKASI LOKAL) dan `K/B + path bukti`. Saat run, catat daftar dan SHA-256 file input serta artefak. Saat serah terima, I bandingkan lagi daftar input (termasuk penambahan/penghapusan); dari root validasi checksum dengan `sha256sum -c` terhadap kedua manifest. Jika syarat tidak berlaku, beri alasan `N/A`; jika tak pernah dijalankan, `NOT_RUN`. Hash sumber/artefak tidak cocok atau file bukti hilang berarti `STALE`/`BUKTI TIDAK TERSEDIA`, bukan PASS. Keputusan itu berlaku per kartu, bukan persentase jam kerja.

## 9. Format pindah sesi dan tindakan pertama

Sebelum pindah sesi atau melepas worker, I simpan **satu checkpoint R3 yang berjalan** di puncak `docs/SESSION_HANDOFF.md`. Seed awal runbook: **K00 antre; K01–K10 belum diverifikasi terhadap R3; B01–B09 belum dikumpulkan untuk build R3; Android BELUM DIUJI; review pemilik BELUM**. Itu tidak membatalkan fitur R2 yang sudah ada. Pada sesi berikutnya, checkpoint berbukti di disk menggantikan seed ini.

```text
Checkpoint R3 | waktu WIB | root/branch/HEAD | manifest source+tes | run-id
Kartu/subbagian | penulis sekarang | antre/aktif/handoff/partial/blocked/terverifikasi lokal
Perubahan yang pemain lihat (atau kontrak yang kini terjamin) | file:simbol utama
Kode/aset terpasang: … | runtime: … | perilaku: … | Android: … | review pemilik: …
Uji: platform, filter/langkah, seed/slot/edisi/matchId, expected vs actual, XML/log
Bukti Bxx: path, timestamp video/frame, hash, buildID; bukti mana yang menjadi stale
Belum: defect/izin/sumber, upaya x/3 dan hasil terakhir | jalur independen yang bisa lanjut
Lanjutan pertama: siapa, path/simbol, satu tindakan, hasil yang harus terlihat
Pemegang Editor/runner: aktif atau dilepas | diff lokal belum masuk | basis diff | file yang jangan ditimpa
```

Laporan akhir ke pemilik cukup per pengalaman pemain: apa yang berubah, file/fungsi utama, bukti dari build mana (link + timestamp), apa yang benar-benar diuji dan apa yang masih terbuka. Sertakan tautan APK yang sesuai. Jumlah commit, assertion atau jam kerja bukan ukuran selesai.

**Pindah mesin atau chat:** tiga file Markdown yang dibutuhkan ada dalam `JustSmash_R3_Paket_Handoff.zip`. Di checkout yang benar, letakkan ketiganya di `.hermes/plans/`; jangan menimpa file yang sudah diedit. Paket tidak berisi source game, aset vendor, save, APK atau hasil QA. Untuk sesi yang **sudah mulai mengerjakan** R3, sertakan juga checkpoint terbaru dan diff/bukti yang dirujuk; paket plan awal bukan snapshot progres.

**Instruksi awal sesi eksekusi:** Buka `Brain/00-MOC.md` di root JustSmash dan ikuti runbook R3. Cocokkan checkout dan checkpoint, mulai K00 bila belum ada, lalu pilih kartu terbuka sesuai pembagian §3. Selesaikan sampai DoD atau laporkan blocker dengan bukti. Jangan push, akses HP, reset save, atau meminta review tiap langkah.
