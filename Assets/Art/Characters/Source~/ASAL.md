# CourtSidePart — rambut, bukan model atlet lengkap

Sumber: Quaternius, *Universal Base Characters*, edisi Standard gratis, https://quaternius.itch.io/universal-base-characters. Lisensi paket: CC0 1.0 Universal; salinan asli `License_Standard.txt`. Bukan model Animated Men Casual atau paket berbayar.

| Berkas input | SHA-256 |
|---|---|
| `evidence/M2/quaternius/Standard.zip` | `fdbf1804c90dfc1ea03e992bff7da2dfd1a79318e13270a660180f9308455f40` |
| Anggota `Universal Base Characters[Standard]/Hairstyles/Rigged to Head Bone/FBX (Unity)/Hair_SimpleParted.fbx` | `5e98acd3561c814127326fdc78e74f20dfa1c3397760006d17ebaea4c8d7a24d` |
| Anggota `Universal Base Characters[Standard]/License_Standard.txt` | `0f4beaf0fe360a7732e58bbe3dbf60a2422367fbea60cb9ea4add968f383268e` |

Adaptasi A: proporsi dipaskan pada tengkorak rig NPC aktif; mahkota rambut diangkat secara lokal agar tidak menembus kulit pada sampel. `CourtSidePart.obj` adalah sumber editable rambut saja: meter, Z atas, +Y depan, titik asal di sendi kepala saat bind. Geometri wajah, tekstur, skeleton dan baju vendor NPC tidak disalin ke OBJ atau mesh baru. Lisensi CC0 di sini hanya untuk sumber Standard; bukan lisensi NPC.

Hasil Unity: `Assets/Art/Characters/Resources/CourtSidePart.asset`, Mesh fileID `4300000`, GUID `5a274474f8e9446daea23b5ca40dbed4`, 695 vertex, 1.301 segitiga, satu submesh. Vertex tersimpan dalam ruang lokal sendi `AthleteNPC/Root/Hips/Spine/Spine1/Neck/Head`. `AthleteVisual.Bind` membuat child identitas (posisi 0, rotasi identitas, skala 1), bukan skeleton/Animator kedua. Material pinjam milik rambut lama; warna/outline lewat property block per instans. Tanpa material, tekstur atau collider baru. Folder `Source~` bukan data runtime.

`AvatarAppearance.hairMeshId`: 0 = potongan awal, 1 = belah samping. `faceId` tetap warna kulit; `hairStyleId` tetap aksesori ikat kepala. Slot lama tanpa field baru tetap 0. Pada penampilan tim bawaan (`look == null`), lawan dan partner lawan memakai belah samping. Tidak ada pemilih UI atau kepala/wajah baru di paket ini.
