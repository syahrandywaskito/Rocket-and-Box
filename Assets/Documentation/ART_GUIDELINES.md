# Project Rocket — Art Guidelines (v0.7)

> Panduan art untuk developer, artist, dan AI agent.
> Dokumen ini **menggantikan arah art di PRD 10.1** (sebelumnya pencil vector ala Doodle Jump di Figma).
> Referensi terkait: `PROJECT_ROCKET_PRD.md` (10.4 placeholder, 7.5 Level Frame), `ARCHITECTURE.md` (5.1 pola `Visual`, 5.3 placeholder).

---

## 0. Cara Membaca Dokumen Ini

- **[DECIDED]** = final. **[ASSUMPTION]** = asumsi sementara; belum dikonfirmasi developer. **[VERIFY]** = perlu dicek di versi aplikasi yang dipakai.
- Agent **tidak menggambar art**. Agent memakai dokumen ini untuk **ukuran, penamaan file, lokasi folder, dan pengaturan import** yang benar, serta tidak mengubah ukuran/pivot aset tanpa izin.
- Selama art final belum ada, visual memakai **placeholder shape** (PRD 10.4). Art final menggantikannya hanya di child `Visual` (ARCHITECTURE 5.1).

---

## 1. Arah Art

### 1.1 Referensi

Referensi gaya: **Conservation of Bass** (Emlise, happysquared, sunnydazey, Hokori). Menurut post-mortem developernya, art-nya dibuat **minimal dan flat**, terinspirasi **Baba Is You**, dengan **palet terinspirasi tema warna Monokai** (pink di atas latar gelap jenuh), dan sprite pixel art-nya diberi **smoothing shader**.

> Ambil **prinsipnya**, jangan menyalin sprite atau palet persis dari game referensi.

### 1.2 Arah Project Rocket [DECIDED]

- **Flat minimal dengan tepi bersih**, digambar langsung di resolusi 1280 x 720 (tanpa pipeline pixel art + shader).
- Hasil akhirnya menyerupai pixel art yang sudah dihaluskan: bentuk sederhana, warna solid, sudut tegas.
- Jika kelak ingin pixel art sungguhan (kanvas kecil, diperbesar), ada konsekuensi: filter Point, dan idealnya smoothing shader. Itu keputusan terpisah.

### 1.3 Prinsip Visual [DECIDED]

1. **Bentuk sederhana dan geometris**; siluet harus langsung terbaca.
2. **Warna solid.** Tanpa gradient, shadow, glow, atau tekstur berat.
3. **Satu warna dominan per objek.**
4. **Kontras tinggi** terhadap latar gelap.
5. **Tip (ujung atas roket) harus selalu kontras tinggi** terhadap area sekitarnya dan terbaca jelas sebagai weakspot. Warnanya **tidak harus pink** dan boleh berbeda per area (tema area belum didefinisikan). Pink dipakai sebagai default sementara.
6. Konsisten: ketebalan, radius sudut, dan gaya tepi sama di semua aset.

---

## 2. Tools dan Kanvas

| Item | Nilai |
|---|---|
| Aplikasi | **Krita** [DECIDED] (menggantikan MediBang) |
| Kanvas utama | **1280 x 720 px**, RGB [DECIDED] |
| Dokumen baru | File → New: 1280 x 720 px, RGB 8-bit, latar transparan |
| Skala ke Unity | **40 px = 1 unit** (Level Frame 32 x 18 unit; PRD 7.5) |
| Latar aset (sprite) | **Transparan** |
| Grid | Docker **Grids and Guides**: Type Rectangle, X dan Y spacing **40 px**, aktifkan **Snap to Grid** (`Shift+S`). Detail di 4.3 |

---

## 3. Palet (Titik Awal) [ASSUMPTION]

Berangkat dari palet tema Monokai klasik; bukan palet persis game referensi. Simpan sebagai **color set/swatch** di Krita (docker Palette) dan jangan memakai warna di luar palet tanpa memperbarui tabel ini.

| Peran | Hex |
|---|---|
| Background | `#272822` |
| Platform / terrain | `#3E3D32` |
| Rocket body | `#F8F8F2` |
| **Tip (bahaya)** | `#F92672` (default sementara; boleh berbeda per area, wajib kontras) |
| Landing Zone | `#A6E22E` |
| Box / Pad (warna 1) | `#FD971F` |
| Box / Pad (warna 2) | `#66D9EF` |
| Box / Pad (warna 3) | `#AE81FF` |
| Box / Pad (warna 4) | `#E6DB74` |

Warna Box/Pad di sini hanya **panduan menggambar** sprite per warna. Engine tidak menyimpan kode warna, hanya **ID warna** (Blue, Red, Yellow, ...).

---

## 4. Brush dan Pengaturan di Krita

Karena gayanya flat dan tepi bersih, **bentuk yang diisi warna lebih penting daripada sapuan kuas.** Tampilan khas game referensi datang dari bentuk sederhana dan palet, bukan dari tekstur brush. **Hindari** brush bertekstur, mixing, dan brush gaya cat atau sketsa.

### 4.1 Pengaturan Tool

| Kebutuhan | Cara di Krita |
|---|---|
| Bentuk flat (sebagian besar aset) | Buat seleksi (Rectangular Selection `Ctrl+R`, Polygon, atau Lasso) lalu isi dengan warna foreground. Atau tool bentuk dengan **Fill** terisi dan **tanpa outline**: tepinya otomatis anti-aliased (halus), sesuai gaya kita |
| Merapikan tepi | Brush pixel bertepi keras, flow dan opacity 100%, **pressure sensitivity mati**, ukuran tetap, stabilizer sedang |
| Tepi halus | Opsi **Smooth lines** di Brush Tip (anti-aliasing sangat halus) |
| Tepi bergerigi (aliased) | Opsi **Sharpness** di Brush Editor (`F5`) |
| Pixel art keras (hanya jika dipilih) | Anti-aliasing di Brush Tip **off**, flow 100%, pressure mati. Untuk tool fill/seleksi: Threshold 1, Anti-aliasing off, Feather 0 |

### 4.2 Preset Brush Khusus Project [ASSUMPTION]

Buat dan simpan dua preset dari brush pixel bawaan Krita (Brush Editor: `F5`):

| Preset | Pengaturan |
|---|---|
| `Rocket_Flat_Edge` | Bertepi keras, Smooth lines ON, flow dan opacity 100%, pressure sensitivity mati (ukuran, opacity, flow). Untuk merapikan tepi bentuk |
| `Rocket_Hard_Dot` | Sharpness aktif (aliased), anti-aliasing off, flow 100%, pressure mati. **Hanya** untuk pixel art keras |

[VERIFY] Nama preset bawaan dan letak pengaturan bisa berbeda antar versi Krita.

### 4.3 Grid dan Snap (Agar Ukuran Presisi)

- Docker **Grids and Guides**: Show Grid, Type Rectangle, X dan Y spacing **40 px**, Grid Offset 0. Aktifkan **Snap to Grid** (`Shift+S`).
- Grid tersimpan **per dokumen**, jadi simpan dokumen level pertama sebagai **template** agar semua level memakai pengaturan yang sama.
- Snapping bekerja untuk seleksi, bentuk, move, dan transform, tetapi hanya jika kursor cukup dekat dengan garis grid. Jika tidak mau snap, coba matikan **Snap to Pixel** dan biarkan Snap to Grid aktif **[VERIFY]**.
- **Guide tidak bisa ditempatkan di posisi numerik presisi**; pakai grid dan snap atau zoom.

### 4.4 Dokumen Level 1280 x 720

1. File → New: **1280 x 720 px**, RGB, 8-bit, latar transparan.
2. Atur grid 40 px (4.3).
3. Layer: `Terrain`, `Detail`, `Background`, ditambah layer panduan yang tidak diekspor.
4. **Boundary 40 px yang presisi:** Select All → **Shrink Selection** 40 px → **Invert Selection** → isi warna boundary di layer `Terrain`. Hasilnya dinding setebal tepat 40 px di keempat sisi **[VERIFY nama menu]**.
5. Simpan sebagai template (File → Create Template From Image) **[VERIFY]**.

Boundary di Krita hanya **visual**. Collision tetap dibuat manual di Unity (Bagian 6.4).

---

## 5. Ukuran Pasti (Kanvas 1280 x 720, 40 px = 1 unit)

**Konversi koordinat** dari piksel Krita ke Unity (titik tengah kanvas = (0, 0), sumbu Y ke atas):

```
unityX = (px - 640) / 40
unityY = (360 - py) / 40
```

**Ukuran awal elemen** (dituning saat playtest; semua **kelipatan 20 px** agar menempel ke grid) [ASSUMPTION]:

| Elemen | Ukuran (px) | Unit |
|---|---|---|
| Boundary (tebal dinding, di tepi frame) | 40 | 1 |
| Area main di dalam boundary | 1200 x 640 | 30 x 16 |
| Platform (tebal minimum) | 40, kelipatan 20 | >= 1 |
| Roket | 40 x 60 | 1 x 1,5 |
| Box | 40 x 40 | 1 x 1 |
| Pad (Home / Switch) | 80 x 20 | 2 x 0,5 |
| Pintu | 40 x 160 | 1 x 4 |

Catatan:
- **Collision dibuat manual di Unity** (`PolygonCollider2D`/`EdgeCollider2D`) mengikuti gambar level, hanya untuk boundary dan platform. Jika ukuran art roket diubah, beri tahu developer agar collider dan konfigurasi disesuaikan.
- Boundary berada **tepat di tepi** Level Frame (PRD 7.5).

---

## 6. Art Level [DECIDED]

### 6.1 Pendekatan

- **Setiap level digambar manual sebagai satu gambar penuh** di Krita (1280 x 720), lalu dimasukkan ke Unity.
- Di Unity, gambar level diberi **collision manual** (`PolygonCollider2D` atau `EdgeCollider2D`) **hanya untuk boundary dan platform**. Dekorasi tidak punya collision.
- **Objek** (Start Pad, Landing Zone, Box, Home Pad, Switch Pad, Pintu) **tidak digambar di gambar level**. Masing-masing memakai **satu gambar yang sama untuk semua level** dan ditaruh sebagai prefab (6.3).
- **SpriteShape tidak dipakai.**

### 6.2 Gambar Level

| Item | Aturan |
|---|---|
| Kanvas | 1280 x 720 px, berpusat di (0, 0) saat masuk Unity (PPU 40) |
| Boundary | Dinding setebal 40 px di tepi kanvas, tepat di tepi Level Frame |
| Isi | Platform, dekorasi, background level. **Tanpa** Box, Pad, Pintu, Landing Zone, Start Pad |
| Penanda posisi objek | Boleh digambar di **layer panduan** yang **tidak diekspor** |
| Layer terrain | Pisahkan di Krita. Opsional: ekspor terpisah dengan latar transparan untuk membantu membuat collision (lihat 6.4) |
| Warna | Hanya palet (Bagian 3) |
| Ekspor | PNG, nama `LevelArt_NN.png` |

### 6.3 Objek yang Dipakai Ulang (Satu Gambar)

| Objek | Gambar | Catatan |
|---|---|---|
| Box | `Box_<Warna>.png` (mis. `Box_Red.png`) | **Satu sprite per warna**, simbol pembeda sudah digambar di dalamnya **[DECIDED v0.4]** |
| Home Pad | `Pad_Home_<Warna>.png` | Satu sprite per warna, simbol di dalamnya |
| Switch Pad | `Pad_Switch_<Warna>.png` | Satu sprite per warna; bentuknya berbeda dari Home Pad |
| Pintu | `Door.png` | Satu gambar |
| Landing Zone | `LandingZone.png` | Platform hijau. **Area Pendaratan (trigger) tidak digambar** di art |
| Start Pad | `StartPad.png` | Netral |

Menambah warna baru berarti menggambar tiga sprite baru (Box, Home Pad, Switch Pad) lalu membuat satu `BoxColorDefinition` (ID) dan satu `BoxColorVisualSet` di Unity.

### 6.4 Collision

- **`PolygonCollider2D`** untuk area solid, **`EdgeCollider2D`** untuk garis atau dinding tipis. Diedit manual di Scene view mengikuti gambar.
- Layer: `Platform` untuk platform, `Boundary` untuk dinding pembatas.
- `Rigidbody2D` roket memakai **Collision Detection: Continuous**, terutama jika memakai `EdgeCollider2D` tipis, agar roket tidak menembus.
- Opsional **[VERIFY]**: Unity Sprite Editor punya *Custom Physics Shape* yang bisa menghasilkan outline dari alpha. Itu hanya berguna untuk layer terrain yang diekspor dengan latar transparan, bukan untuk gambar level penuh yang opaque.

### 6.5 Konsekuensi yang Diterima

- Gambar level dan collision dibuat **terpisah**. Jika gambar diubah, collision harus dicek ulang manual. `LevelValidator` tidak bisa memeriksa kesesuaian keduanya.
- **Memori:** 1280 x 720 RGBA kira-kira **3,5 MB per level** di memori. Hanya satu level dimuat pada satu waktu, tetapi **ukuran build WebGL bertambah seiring jumlah level**; pantau dan uji kompresi.

---

## 7. Animasi: Transformasi di Engine [DECIDED]

**Tidak ada animasi sprite per frame.** Animasi dibuat di engine lewat **transformasi** (posisi, rotasi, skala, warna/alpha) pada satu sprite per elemen, atau lewat partikel. Mekanisme teknisnya ada di ARCHITECTURE 5.4.

### 7.1 Implikasi untuk Art

- Bagian yang bergerak digambar sebagai **sprite terpisah**: `Rocket_Body.png` dan `Rocket_Flame.png` (nyala thruster); Pintu satu gambar.
- **Pivot** diatur di titik yang relevan (contoh: `Rocket_Flame` di ujung yang menempel ke roket; Pintu di tepi/engsel) **[ASSUMPTION]**.
- Partikel (ledakan, percikan) memakai sprite sederhana (persegi/lingkaran) dari palet.
- **Tip tetap pink** dan terlihat jelas.
- **Collider tidak ikut beranimasi**, jadi animasi tidak boleh mengubah ukuran atau posisi collider.

### 7.2 Daftar Animasi (MVP) [DECIDED]

| Elemen | Animasi transformasi |
|---|---|
| Nyala thruster | Skala (misalnya sumbu Y) berdenyut atau alpha berkedip saat Thrust ditekan |
| Roket hancur | Partikel + skala/fade pada badan roket |
| Pintu | Bergeser atau berskala saat buka/tutup |
| Box / Pad | "Pop" skala kecil saat Box menempel atau lepas |
| Tali Box | Digambar lewat kode (`LineRenderer`), bukan sprite; saat lepas ditarik ke roket lalu hilang (±0,15 detik) |
| Menang | "Pop" skala pada Landing Zone atau roket |
| Roket spawn | Pop skala kecil ke besar pada child `Visual` dengan **easing in-out** (collider tidak diskala), lalu jatuh ke Start Pad |
| Transisi level | Layar menutup lalu membuka (mis. wipe/fade/skala), tanpa layar win |

Semua nilai (durasi, kurva, kekuatan) dituning di engine.

---

### 7.3 Animasi Tutorial (Pop-up) [DECIDED: pendekatan; ASSUMPTION: ukuran]

- **Mode utama:** urutan sprite per frame yang diputar berulang (animasi sederhana). Unity tidak memutar GIF langsung. **Mode cadangan:** animasi transformasi di engine. Sistem mendukung keduanya.
- Penamaan: `Tutorial_<Mekanik>_01.png`, `_02.png`, dst. (mis. `Tutorial_Thrust_01.png`). Disarankan 4 sampai 8 frame, 8 sampai 12 fps, loop.
- Ukuran frame awal **16:9, 480 x 270 px** (kelipatan 40 agar rapi) **[ASSUMPTION]**; dituning sesuai ukuran pop-up.
- Varian Touch memakai ikon tombol (`Icon_*`); varian Keyboard memakai teks huruf tombol. Teks tidak digambar di sprite.
- Lokasi: `Assets/_Project/Art/UI/Tutorial/`.

### 7.4 Tali Box [DECIDED]

- Tali **tidak digambar di Krita**; dirender lewat `LineRenderer` flat (satu warna, tanpa tekstur), ujung membulat.
- Lebar awal sekitar **0,08 unit (±3 px di 720p)**; **warna diatur developer** lewat `RopeConfig` (tidak perlu aset gambar).
- Urutan render: di belakang roket, di depan latar level.
- Tali tidak boleh meniru Tip (hindari pink); tetap terbaca sebagai tali, bukan benda bahaya.

## 8. Ekspor dan Import ke Unity

| Item | Nilai |
|---|---|
| Format | **PNG transparan** |
| Skala ekspor | **1x** dari kanvas 1280 x 720, jadi **Pixels Per Unit = 40** |
| Jika diekspor 2x | **PPU = 80** (ukuran di dunia game tetap sama) |
| Filter Mode | **Bilinear** (flat dengan tepi halus). **Point** hanya untuk pixel art keras |
| Mipmaps | Mati (2D) |
| Kompresi | Rendah atau None untuk sprite utama (warna flat tampak bergaris jika dikompres keras); cek ukuran build WebGL |
| Wrap Mode | Clamp |
| Gambar level (`LevelArt`) | Sprite Single, PPU 40, Mesh Type Full Rect, mipmap mati, Read/Write mati; uji kompresi terhadap ukuran build WebGL |
| Sprite Mode | Single (satu aset), Multiple hanya untuk spritesheet |

---

## 9. Penamaan File dan Lokasi

Aset memakai pola **`Kategori_Nama_Keadaan_Frame`** (PascalCase dipisah underscore).

| Contoh | Arti |
|---|---|
| `Rocket_Body.png` | Badan roket (termasuk Tip pink) |
| `Rocket_Flame.png` | Nyala thruster (satu gambar, dianimasikan lewat transformasi) |
| `Box_<Warna>.png` | Box per warna, dengan simbol pembeda |
| `Pad_Switch_<Warna>.png`, `Pad_Home_<Warna>.png` | Pad per warna, dengan simbol pembeda |
| `Icon_Thrust.png`, `Icon_TurnLeft.png`, `Icon_TurnRight.png` | Ikon tombol untuk tutorial varian Touch |
| `Door.png` | Pintu (satu gambar) |
| `LevelArt_05.png` | Gambar level 5 (1280 x 720) |

Lokasi:

```
Assets/_Project/Art/
 ├─ Characters/Rocket/    (Rocket_Body, Rocket_Flame)
 ├─ LevelElements/        (Box_*, Pad_Home_*, Pad_Switch_*, Door, LandingZone, StartPad)
 ├─ Levels/               (LevelArt_01.png, LevelArt_02.png, ...)
 ├─ Backgrounds/          (background di luar gambar level; warna mengikuti area)
 └─ UI/

ArtSource/                (di root repo, di luar Assets: file proyek Krita, .kra)
```

File proyek Krita (`.kra`, sumber) disimpan di `ArtSource/` **di luar `Assets/`** agar tidak diimpor Unity **[ASSUMPTION]**. Pertimbangkan Git LFS jika file besar.

---

## 10. Keterbacaan dan Aksesibilitas

- **Tip** pink menonjol, **Landing Zone** hijau, platform netral gelap.
- Box dan Pad perlu **simbol atau bentuk pembeda selain warna** (titik, garis, bintang) di art final, agar terbaca pemain buta warna (PRD 3.5). Placeholder cukup warna.
- **Switch Pad** harus berbeda bentuk dari **Home Pad** meski warnanya sama.
- Tombol touch semi-transparan (nilai awal 30 sampai 50% opacity; PRD 9.1).
- Background harus **cukup besar** untuk menutupi area tambahan di rasio layar ekstrem (PRD 7.5).

---

## 11. Mengganti Placeholder dengan Art Final

1. Ganti sprite hanya di child **`Visual`** setiap prefab.
2. **Pertahankan ukuran dan pivot** sesuai Bagian 5, agar collider tetap selaras.
3. Jangan mengubah script Gameplay atau Core untuk keperluan art.
4. Cek Tip tetap mudah dibedakan di semua keadaan (termasuk saat animasi).
5. Cek ukuran build WebGL setelah aset baru masuk.

---

## 12. Checklist Per Aset

- [ ] Ukuran sesuai tabel Bagian 5 (kelipatan 20 px)
- [ ] Warna hanya dari palet (Bagian 3)
- [ ] Latar transparan, margin 2 sampai 4 px
- [ ] Nama sesuai pola Bagian 9
- [ ] Gambar level 1280 x 720, boundary 40 px di tepi, pas memenuhi Level Frame
- [ ] Sprite per warna lengkap (Box, Home Pad, Switch Pad) dengan simbol pembeda; pivot sesuai Bagian 7
- [ ] Tip pink dan terlihat jelas
- [ ] Import: PPU 40, filter, mipmap, kompresi sesuai Bagian 8
- [ ] Disimpan di folder yang benar; file sumber di `ArtSource/`

---

## 13. Keputusan, Asumsi, dan Hal yang Perlu Diverifikasi

| Hal | Status |
|---|---|
| Aplikasi **Krita**, kanvas 1280 x 720 | **[DECIDED]** (menggantikan MediBang) |
| Arah flat minimal ala Conservation of Bass | **[DECIDED]** |
| Level = satu gambar penuh per level + collision manual hanya untuk boundary dan platform | **[DECIDED]** |
| Objek memakai satu gambar yang sama dan dipakai terus | **[DECIDED]** |
| Animasi lewat transformasi di engine (bukan per frame) | **[DECIDED]** |
| Palet dan ukuran awal elemen (Bagian 3 dan 5) | Nilai awal; **dituning saat playtest** |
| Sprite Box/Pad per warna (tanpa tint) | [DECIDED] |
| Daftar animasi dan pivot (Bagian 7) | [ASSUMPTION] |
| Custom Physics Shape untuk membantu collision | [VERIFY] |
| Nama preset brush dan letak menu di versi Krita yang dipakai | [VERIFY] |

---

## 14. Changelog

| Versi | Tanggal | Perubahan |
|---|---|---|
| 0.1 | 2026-10-03 | Draft awal: arah art (referensi Conservation of Bass), palet, brush MediBang, ukuran pasti 1280 x 720, alur art level hibrida, panduan animasi, ekspor dan import Unity, penamaan |
| 0.2 | 2026-10-03 | **Level:** satu gambar penuh per level + collision manual (boundary dan platform saja), SpriteShape tidak dipakai. Objek satu gambar yang dipakai ulang (tint untuk warna). **Animasi:** transformasi di engine, bukan per frame. Arah flat minimal dikonfirmasi. |
| 0.3 | 2026-10-03 | Tool art diganti dari MediBang ke **Krita**: brush dan pengaturan (Bagian 4), grid 40 px dan snap, cara membuat dokumen level 1280 x 720 dan boundary 40 px. |
| 0.4 | 2026-10-08 | **Sinkron PRD v0.17:** sprite per warna (tanpa tint, tanpa `Symbol_*` terpisah); Tip harus kontras, tidak harus pink; animasi spawn dan transisi level; Bagian 7.3 animasi tutorial (urutan sprite, ikon tombol Touch). |
| 0.5 | 2026-10-09 | Bagian 7.4 Tali Box (visual lewat `LineRenderer`, tanpa sprite) dan satu baris di daftar animasi. |
| 0.6 | 2026-10-09 | Tali Box dikonfirmasi: warna diatur developer lewat `RopeConfig`. |
| 0.7 | 2026-10-09 | Animasi spawn roket memakai easing in-out. |