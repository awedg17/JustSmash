# JustSmash

Game bulu tangkis Android, Unity 6000.3.18f1, PC-first development.
Repo ini sumber kebenaran kondisi terkini proyek untuk dibaca agent maupun
manusia. Artefak besar tetap lokal, tidak di-commit.

## Status

| Area | Kondisi |
|---|---|
| Build | APK terakhir 21 Nov 2026 (`builds/JustSmash-Mobile.apk`, 30.2 MB). Build tidak masuk git. |
| Gameplay | Singles + ganda Normal/Easy/Hard playable di PC. AI, aturan skor, stamina, replay, HUD, save lokal. |
| Test | 31 file test EditMode/PlayMode. Sebagian suite masih punya kegagalan lunge yang diketahui. |
| Aset karakter | Terbuka. Set pihak ketiga yang diuji tidak lolos kualitas, tidak diintegrasikan. |
| Save | Terbuka. `File.Replace` gagal intermiten, pemilik lock belum terbukti. |
| Android | APK lama, belum diuji di perangkat pada source sekarang. |

Rincian keputusan dan riwayat panjang ada di `docs/05_DECISION_REGISTER.md`
dan `docs/SESSION_HANDOFF.md`. Scope yang berlaku sekarang: `Brain/Scope-D064.md`.

## Struktur

```
Assets/
  Scripts/        16 script runtime: CourtPrototype, CourtDoubles, CourtOpponent,
                  AthleteVisual, CourtReplay, CourtUi, CourtAudio, LocalGameData
  Tests/          31 file test EditMode + PlayMode
  Resources/      prefab, shader, font, audio, prototype-config.json
  Scenes/         Boot.unity
  Editor/         build APK, setup boot, audit aset
  QuaterniusAudit/ hasil audit set karakter pihak ketiga
docs/             PRD, GDD, roadmap, arsitektur, testing, error log, keputusan
Brain/            MOC Obsidian, session log, scope aktif
.hermes/plans/    plan historis dan plan overhaul yang sedang dijalankan
ProjectSettings/  konfigurasi Unity
Packages/         manifest paket
```

## Yang sengaja tidak ada di repo

| Item | Ukuran | Alasan |
|---|---|---|
| `evidence/` | 16 GB | capture video, PNG, JSON verifikasi lokal |
| `Assets/npc_casual_set_00/` | 527 MB | dependensi runtime `AthleteNPC.prefab`, tidak boleh disalin ke Git |
| `builds/` | 215 MB | APK |
| `*.mp4`, `*.zip`, `.backups/` | ~3.2 GB | capture dan backup lokal |

### Memulihkan aset runtime setelah clone

1. Buka root proyek dengan Unity `6000.3.18f1`. Package Manager memakai `com.unity.ugui` `2.0.0` (termasuk TMP) dari manifest dan lock. Prefab UI, font/SDF, mesh rambut belah samping berlisensi CC0, dan data animasi recovery sudah ada di Git.
2. Lewat akun Unity yang berhak atas [NPC Casual Set 00 oleh Chepatack](https://assetstore.unity.com/packages/3d/characters/humanoids/humans/npc-casual-set-00-326131), buka **Window > Package Manager > My Assets**, cari aset itu, lalu **Download > Import**. Versi lokal yang tercatat: `1.0.3`. Import paket lengkap ke `Assets/npc_casual_set_00/`, dengan `.meta` aslinya. Jangan pindahkan prefab proyek `Assets/Resources/AthleteNPC.prefab` atau membuat ulang GUID vendor.
3. Sebelum uji dari `Assets/Scenes/Boot.unity`, cocokkan tiga mesh utama di bawah dan periksa prefab atlet: mesh, rig, serta material badan, rambut, baju, celana dan sepatu harus terpasang, tanpa `Missing` pada referensi tersebut. Jalankan tes atlet dari Boot sebelum menyamakan render dengan checkpoint lokal.

| Path relatif terhadap `Assets/npc_casual_set_00/` | GUID dari `.meta` lokal | SHA-256 file lokal |
|---|---|---|
| `Mesh/npc_csl_00_character_01m.fbx` | `46c5ec54e9c218c4abd9fbeb01ef1d1b` | `2d67e5d4f29888147c80321c97bc62e7756ad38ee57872be948a54427b41ade2` |
| `Mesh/npc_hmn_01m.fbx` | `4350b309aa35d8241b5a918441629bdc` | `2de8dba94a60b1cb9f946f588600df5f6f2e33bd51f5134f557dad199de34710` |
| `Mesh/npc_haircut_a_01.fbx` | `1d35e4ca5cce84c489209a330c303156` | `2cc4104085a5ef027e058420334c8a25da22e381ba19e626102f5f6fd276a88a` |

Paket vendor produksi hanya tersedia di instalasi lokal yang diaudit, bukan di GitHub. Unduhan versi yang sama dan import ulang dari clone bersih belum diuji; bila My Assets tidak menyediakan versi atau GUID yang cocok, reproduksi atlet produksi belum bisa dijamin. Jangan unggah paket mentah. `evidence/`, `builds/`, dan backup bukan syarat impor runtime.

## Konvensi kerja

Branch dan commit: lihat [CONTRIBUTING.md](CONTRIBUTING.md).

## Build dan test

Build APK dari CLI Unity (lihat `Assets/Editor/AndroidBuild.cs`):

```bash
"/c/Program Files/Unity/Hub/Editor/6000.3.18f1/Editor/Unity.exe" \
  -batchmode -quit -projectPath . \
  -executeMethod JustSmash.EditorTools.AndroidBuild.BuildMobile -logFile build.log
```

Test PlayMode butuh Editor terbuka atau `-runTests -testPlatform PlayMode`.
Jangan menjalankan dua Unity pada project yang sama.
