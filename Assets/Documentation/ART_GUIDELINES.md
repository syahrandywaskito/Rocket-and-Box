# Project Rocket — Art Guidelines (v0.23)

> Panduan art untuk developer, artist, dan AI agent.
> Dokumen ini **menggantikan seluruh arah art sebelumnya**: pencil vector (PRD lama), gambar level penuh di Krita, dan pixel art + smoothing shader (eksperimen tile 16/32/64 px, **dibatalkan**).
> Referensi terkait: `PROJECT_ROCKET_PRD.md` (7.4 level authoring, 7.5 Level Frame, 10.4 placeholder), `ARCHITECTURE.md` (5.1 pola `Visual`, 5.3 placeholder, 7.4 membuat level).

---

## 0. Cara Membaca Dokumen Ini

- **[DECIDED]** = final. **[ASSUMPTION]** = asumsi sementara; belum dikonfirmasi developer. **[VERIFY]** = perlu dicek di versi aplikasi atau perangkat yang dipakai.
- Agent **tidak menggambar art**. Agent memakai dokumen ini untuk **ukuran, penamaan file, lokasi folder, dan pengaturan import** yang benar, serta tidak mengubah ukuran/pivot aset tanpa izin.
- Selama art final belum ada, visual memakai **placeholder shape sederhana** (PRD 10.4). Art final menggantikannya hanya di child `Visual` (ARCHITECTURE 5.1), kecuali tile yang berada di Tilemap (Bagian 6).
- **Sudah tidak berlaku (abaikan jika masih ada di repo):** pixel art, tile 16/32/64 px, `SmoothPixelSprite.shader`, `PIXEL_TILE_EXPERIMENT.md`, folder `Experiments/TileExperiment/`, kanvas level 1280 x 720, `LevelArt_NN.png`, Krita, PPU 40.

---

## 1. Arah Art

### 1.1 Referensi

Referensi gaya: **Conservation of Bass** (Emlise, happysquared, sunnydazey, Hokori). Menurut post-mortem developernya, art-nya **minimal dan flat**, terinspirasi **Baba Is You**, dengan **palet terinspirasi tema warna Monokai** (pink di atas latar gelap jenuh).

> Ambil **prinsipnya** (flat, minimal, palet gelap kontras), jangan menyalin sprite atau palet persis. Game referensi memakai pixel art dengan smoothing shader; **Project Rocket tidak memakai teknik itu**.

### 1.2 Arah Project Rocket [DECIDED]

- **Vektor flat minimal, dibuat di Figma**, diekspor sebagai **PNG** (bukan pixel art).
- Bentuk sederhana, warna solid, sudut dan tepi bersih. Tepi halus datang dari bentuk vektor yang di-rasterisasi saat ekspor, **bukan dari shader**.
- **Tidak ada shader smoothing custom untuk sprite dunia.** Sprite dunia memakai material sprite bawaan URP 2D dan filter Bilinear/Trilinear (Bagian 8). **Pengecualian shader UI:** [`UIRocketCutout.shader`](file:///E:/Unity%20Project/Project-Rocket/Assets/_Project/Art/Shaders/UIRocketCutout.shader) (mask lubang siluet roket pada `LevelTransitionScreen`) dan [`UISpriteHighlight.shader`](file:///E:/Unity%20Project/Project-Rocket/Assets/_Project/Art/Shaders/UISpriteHighlight.shader) (efek sapuan highlight diagonal berkilau pada bintang selesai level `LevelCompletedStar.png`).
- Level dibangun dari **tile 360 x 360 px = 1 unit** dengan Unity 2D Tilemap (Bagian 6).
- **[ASSUMPTION]** Gaya tetap flat minimal (Bagian 1.3). Belum ada keputusan kembali ke gaya pencil/sketsa.

### 1.3 Prinsip Visual [DECIDED]

1. **Bentuk sederhana dan geometris**; siluet harus langsung terbaca.
2. **Warna solid.** Tanpa gradient, shadow, glow, blur, atau tekstur berat (di Figma: tanpa Effects).
3. **Satu warna dominan per objek.**
4. **Kontras tinggi** terhadap latar gelap.
5. **Tip (ujung atas roket) harus selalu kontras tinggi** terhadap area sekitarnya dan terbaca jelas sebagai weakspot. Warnanya **tidak harus pink** dan boleh berbeda per area (tema area belum didefinisikan). Pink dipakai sebagai default sementara.
6. Konsisten: ketebalan, radius sudut, dan gaya tepi sama di semua aset.

---

## 2. Tools dan Skala

| Item | Nilai |
|---|---|
| Aplikasi | **Figma** [DECIDED] (menggantikan Krita) |
| Format ekspor | **PNG transparan, 1x** [DECIDED]. SVG tidak diimpor ke Unity (paket Vector Graphics tidak dipakai tanpa persetujuan) |
| **Tile** | **360 x 360 px = 1 unit** [DECIDED]; Grid Tilemap 1 x 1 unit |
| **Skala aset dunia** | **360 px = 1 unit, jadi Pixels Per Unit (PPU) = 360** [DECIDED] |
| Level Frame | 32 x 18 unit. **Tidak dibuat sebagai kanvas di Figma**: level disusun dengan Tile Palette di Unity |
| Resolusi referensi layar | 1280 x 720 hanya untuk **UI** (Canvas Scaler) dan ukuran Game view. **Bukan ukuran aset** |
| Latar aset | **Transparan** |

**Seberapa kecil art tampil di layar** (frame 18 unit selalu muat tinggi layar): 720p = 40 px layar per unit (art 9x lebih kecil dari asli), 1080p = 60 px (6x), 1440p = 80 px (4,5x). Karena art diperkecil jauh, import wajib memakai **mipmap** (Bagian 8).

---

## 3. Palet (Titik Awal) [ASSUMPTION]

Berangkat dari palet tema Monokai klasik; bukan palet persis game referensi. Simpan sebagai **Color Styles** di Figma dan jangan memakai warna di luar palet tanpa memperbarui tabel ini.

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

## 4. Pengaturan Figma

Karena gayanya flat dan tepi bersih, **bentuk vektor yang rapi lebih penting daripada detail.** Tanpa brush; semua dibuat dari bentuk (Rectangle, Polygon, Ellipse, Pen).

### 4.1 Struktur File [ASSUMPTION]

- Satu file Figma untuk art Project Rocket. Page: `Tiles`, `Rocket`, `LevelElements`, `UI`, `Backgrounds`.
- **Satu Frame per aset ekspor.** Nama frame = nama file PNG (Bagian 9). Ukuran frame = ukuran aset di Bagian 5 (mis. frame `Tile_Platform_Fill` = 360 x 360).
- Aktifkan **Clip content** pada frame agar tidak ada bagian yang keluar batas.

### 4.2 Grid dan Snap

- Layout grid kotak **360 px** (dan 180 px sebagai pembagi) pada page `Tiles` dan `LevelElements`.
- Aktifkan **snap to pixel grid**. Semua posisi dan ukuran berupa **bilangan bulat** (hindari nilai pecahan agar tepi tidak buram).
- Ukuran objek mengikuti kelipatan **0,5 unit = 180 px** (Bagian 5).

### 4.3 Bentuk

- Pakai **Fill**. Hindari stroke yang melewati batas frame; jika memakai stroke, ubah dengan **Outline Stroke** agar menjadi bentuk.
- Tanpa Effects (shadow, blur). Tanpa gradient (prinsip 1.3).
- Palet hanya dari **Color Styles** (Bagian 3).

### 4.4 Tile: Sambungan Tanpa Celah

- Sisi tile yang **menyambung** ke tile lain harus **terisi penuh sampai tepi frame 360 px** (tanpa margin transparan, tanpa tepi setengah transparan). Margin atau tepi anti-alias di sisi sambung menimbulkan garis celah (seam) antar tile.
- Bentuk di sisi sambung harus **cocok** dengan sisi tile pasangannya (posisi dan ketebalan sama).
- Hanya sisi yang menghadap ruang kosong boleh berujung tidak penuh (mis. sudut membulat di tepi luar).

### 4.5 Ekspor

- Export setting per frame: **PNG, 1x**, tanpa suffix. Ukuran hasil harus persis ukuran frame.
- **Tile:** tanpa margin transparan.
- **Objek non-tile** (roket, Box, Pad, Pintu, ...): margin transparan kecil **[ASSUMPTION: sekitar 8 px]** agar tepi tidak terpotong.

---

## 5. Ukuran Pasti (360 px = 1 unit)

Rumus: **piksel = unit x 360**. Ukuran dalam **unit tidak berubah** dari desain sebelumnya; hanya skala piksel yang baru. Koordinat dunia dibaca langsung di Scene view Unity (level tidak digambar di Figma, jadi tidak ada konversi koordinat kanvas).

**Ukuran awal elemen** (dituning saat playtest; semua **kelipatan 0,5 unit = 180 px**) [ASSUMPTION]:

| Elemen | Ukuran (px) | Unit |
|---|---|---|
| **Tile** (platform, boundary) | 360 x 360 | 1 x 1 |
| Boundary (tebal dinding, di tepi frame) | 360 | 1 |
| Area main di dalam boundary | (tidak ada kanvas) | 30 x 16 |
| Platform (tebal minimum) | kelipatan 360 | >= 1 |
| Roket | 360 x 540 | 1 x 1,5 |
| Box | 360 x 360 | 1 x 1 |
| Pad (Home / Switch) | 720 x 180 | 2 x 0,5 |
| Pintu | 360 x 1440 | 1 x 4 |

Catatan:
- **Collision platform dan boundary dibuat otomatis oleh Tilemap** (Bagian 6.4). Collider objek (roket, Box, Pad, Pintu) dibuat di prefab masing-masing. Jika ukuran art objek diubah, beri tahu developer agar collider dan konfigurasi disesuaikan.
- Boundary berada **tepat di tepi** Level Frame (PRD 7.5).

---

## 6. Art Level: Tilemap [DECIDED]

### 6.1 Pendekatan

- **Level dibangun dari tile 360 x 360 px** memakai **Unity 2D Tilemap** (Tile Palette) di dalam prefab level (PRD 7.4, ARCHITECTURE 7.4). Figma hanya membuat **tile** dan **sprite objek**.
- **Tidak ada gambar level penuh.** SpriteShape, pixel art, dan shader smoothing tidak dipakai.
- Dua Tilemap per level: `PlatformTilemap` (layer `Platform`) dan `BoundaryTilemap` (layer `Boundary`), masing-masing dengan `TilemapCollider2D` + `CompositeCollider2D`.
- **Objek** (Start Pad, Landing Zone, Box, Box Spawn Pad, Switch Pad, Pintu) **bukan tile**. Masing-masing satu sprite yang sama untuk semua level, ditaruh sebagai prefab (6.3).

### 6.2 Tile

| Item | Aturan |
|---|---|
| Ukuran | 360 x 360 px, PPU 360, tepat 1 unit |
| Daftar tile | **Belum ditetapkan.** Minimal dibutuhkan: tile **platform** (solid) dan tile **boundary** (lebih gelap dari platform). Tile tepi, sudut, atau miring (slope) ditambahkan bila level membutuhkannya. Agent **tidak boleh mengarang** daftar tile; tanyakan ke developer |
| Sambungan | Aturan 4.4 (sisi sambung terisi penuh) |
| Warna | Hanya palet (Bagian 3) |
| Sprite per tile | Satu PNG per tile (Sprite Single) **[ASSUMPTION]** |
| Pivot | Center |
| Rule Tile / Tilemap Extras | **Belum dipakai.** Perlu izin developer karena mengubah `Packages/manifest.json` |

### 6.3 Objek yang Dipakai Ulang (Satu Gambar)

| Objek | Gambar | Catatan |
|---|---|---|
| Box | `Box_<Warna>.png` (mis. `Box_Red.png`) | **Satu sprite per warna**, simbol pembeda sudah digambar di dalamnya **[DECIDED v0.4]** |
| Box Spawn Pad | `SpawnPad.png / Pad_Home_<Warna>.png` | Satu sprite per warna, simbol di dalamnya |
| Switch Pad | `Pad_Switch_<Warna>.png` | Satu sprite per warna; bentuknya berbeda dari Box Spawn Pad |
| Pintu | `Door.png` | Satu gambar |
| Landing Zone | `LandingZone.png` | Platform hijau. **Area Pendaratan (trigger) tidak digambar** di art |
| Start Pad | `StartPad.png` | Netral |

Menambah warna baru berarti menggambar tiga sprite baru (Box, Box Spawn Pad, Switch Pad) lalu membuat satu `BoxColorDefinition` (ID) dan satu `BoxColorVisualSet` di Unity.

### 6.4 Collision

- Collider platform dan boundary **dihasilkan dari tile**: `TilemapCollider2D` (Used By Composite) digabung `CompositeCollider2D` (Geometry Type Polygons/Outlines) dengan `Rigidbody2D` Static. Tidak ada tracing manual.
- `Tile.colliderType` untuk tile kotak = **Grid** (collider penuh satu sel) **[ASSUMPTION]**. Tile miring (jika ada) = Sprite/Grid sesuai bentuk; diputuskan saat tile itu dibuat.
- `CompositeCollider2D` wajib agar roket tidak tersangkut di sambungan antar tile.
- Layer: `Platform` untuk platform, `Boundary` untuk dinding pembatas.
- `Rigidbody2D` roket memakai **Collision Detection: Continuous**.

### 6.5 Konsekuensi yang Diterima

- **Memori dan ukuran build:** tile dipakai ulang oleh semua level, jadi **tidak bertambah per level** (berbeda dari gambar penuh). Satu tile 360 x 360 RGBA tanpa kompresi sekitar 0,5 MB, dan mipmap menambah sekitar 33%. Hitung total tile + sprite objek dan **cek ukuran build WebGL** (M10).
- **Ukuran tile mempengaruhi semua level.** Jangan diubah setelah banyak level dibuat.
- **Seam antar tile:** bila garis celah tetap muncul setelah aturan 4.4, coba Sprite Atlas dengan padding **[VERIFY]**; catat hasilnya.
- **Mipmap wajib dicek di perangkat nyata** (Bagian 8): tepi harus halus, tidak berkilau atau terlalu buram.

### 6.6 Belum Didefinisikan

Dekorasi tanpa collision (tile atau sprite hias), background di luar frame, dan tema per area belum ditetapkan di PRD/ARCHITECTURE. **Jangan mengarang**; tanyakan ke developer. Sementara itu, latar di luar frame memakai satu warna latar default (PRD 7.5).

---

## 7. Animasi: Transformasi di Engine & 2-Frame Line-Boil Roket [DECIDED]

Animasi di engine menggunakan **transformasi** (posisi, rotasi, skala, warna/alpha) atau **partikel**, ditambah **animasi sprite 2-frame *line-boil* (`4 FPS`) khusus pada Roket** dan urutan sprite untuk tutorial pop-up. Mekanisme teknisnya ada di ARCHITECTURE 5.4.

### 7.1 Implikasi untuk Art

- **Roket (2-Frame *Line-Boil*, Skala Dasar `0.35`):**
  - Badan roket memakai 2 frame: `Rocker_body_F1.png` dan `Rocker_body_F2.png` (`Body_animation.anim`, `4 FPS`, `0.50s` loop).
  - Thruster memakai 2 frame: `Thruster_F1.png` dan `Thruster_F2.png` (`thruster_animation.anim`, `4 FPS`, `0.50s` loop) pada `ThrusterLeft` & `ThrusterRight`.
  - Siluet cutout transisi level memakai `Rocker_cutout.png`.
- **Partikel Thruster, Debu Pendaratan & Spark Flat Cel-Shaded + Cohesive Silhouette Outline:**
  - **Partikel Api Thruster (`FlameLeft` / `FlameRight`):** memakai tekstur lingkaran putih bertepi tajam (`FlameParticleCircle.png`, `128x128 px`, alpha hard-edge) dan material `M_RocketFlameParticle.mat` dengan `GradientMode.Fixed` (*stepped color bands* `#FFE066` → `#F48C2A` → `#FF2E8A` → `#8E729A`, alpha `100%` solid opaque, hilang lewat *Size over Lifetime* mengecil ke `0`). Di belakangnya (`sortingOrder = -2`), `FlameLeftOutline` dan `FlameRightOutline` merender siluet partikel berwarna `#140A34` (`particleOutlineThickness = 0.30`) sehingga membentuk garis tepi luar yang menyatu tanpa garis tumpang-tindih di bagian dalam api.
  - **Partikel Debu Pendaratan (`DustLeft` / `DustRight`):** memakai tekstur dan material yang sama (`FlameParticleCircle.png` + `M_RocketFlameParticle.mat`) dengan `GradientMode.Fixed` abu-abu debu bertingkat (`#D8D6DF` abu-abu terang → `#9E9AA8` abu-abu sedang → `#686473` abu-abu gelap, alpha `100%`, mengecil ke `0`) serta siluet outline `#140A34` pada `DustLeftOutline` / `DustRightOutline` (`sortingOrder = -2`, `dustOutlineThickness = 0.11`). Kecepatan semburan menyamping, jumlah butiran, dan ukurannya diskalakan secara dinamis dari ketinggian jatuh roket (`LandingDustEffect`).
  - **Partikel Debu Pendaratan Box (`Box.prefab` / `LandingDust`):** memakai tekstur dan material yang sama (`FlameParticleCircle.png` + `M_RocketFlameParticle.mat`) dengan `GradientMode.Fixed` abu-abu debu bertingkat (`#D8D6DF` abu-abu terang → `#9E9AA8` abu-abu sedang → `#686473` abu-abu gelap, alpha `100%`, mengecil ke `0`) serta siluet outline `#140A34` pada `LandingDustOutline` (`sortingOrder = -2`, `outlineThickness = 0.09`). Semburan debu ganda menyusur tanah ke arah kiri dan kanan saat Box jatuh menabrak permukaan keras (`BoxLandingDustEffect`).
  - **Partikel Spark Ledakan & Spawn Pop (`SpawnSpark`, `ExplosionSparks`):** memakai tekstur spark bintang 4-sudut tajam (`SparkParticleSharp.png`, `128x128 px`) dan material `M_RocketSparkParticle.mat` dengan gradasi warna api kuning-oranye tajam serta siluet outline `#140A34` pada `*Outline` masing-masing (`sortingOrder = -2`).
- **Collider tidak ikut beranimasi**, dan saat mendarat `RocketVisual` menerapkan kompensasi tumpuan bawah (`footAnchorCompensationY`) agar `BoxCollider2D` thruster tidak terangkat dari tanah.

### 7.2 Daftar Animasi (MVP) [DECIDED]

| Elemen | Animasi |
|---|---|
| Badan & Thruster roket (idle/terbang) | 2-frame *line-boil* (`4 FPS`, `0.50s` loop) + deformasi prosedural squish & stretch saat Thrust ditekan (`RocketVisual`) |
| Roket mendarat (Landing Squish & Dust) | *Single-cycle damped squash & stretch* (`0.38s`) + kepulan debu pendaratan menyamping ber-outline dengan kecepatan dinamis sesuai ketinggian jatuh saat bertumpu pada thruster (`RocketVisual`, `LandingDustEffect`) |
| Nyala thruster (`FlameLeft` / `FlameRight` + `*Outline`) | `ParticleSystem` flat cel-shaded (*World Space*, *stepped color*, mengecil ke `0`) di `sortingOrder = -1` + siluet outline `#140A34` menyatu di `sortingOrder = -2` (`ThrusterEffects`) |
| Roket hancur | Partikel asap abu-abu & spark api dengan siluet outline `#140A34` + lontaran serpihan komponen sprite thruster asli berbobot fisika (`ExplosionEffect`) + guncangan kamera (`LevelCameraFitter`) |
| Pintu | Bergeser atau berskala saat buka/tutup (`DoorVisual`) |
| Box / Pad | "Pop" skala kecil saat Box menempel atau lepas (`BoxVisual`, `SwitchPadVisual`) |
| Box mendarat (Landing Dust) | Semburan ganda debu pendaratan cel-shaded menyusur tanah ber-outline `#140A34` ke arah kiri dan kanan saat menabrak tanah/permukaan keras (`BoxLandingDustEffect`) |
| Tali Box | Digambar lewat kode (`LineRenderer`), bukan sprite; saat lepas ditarik ke roket lalu hilang (±0,15 detik) (`RopeVisual`) |
| Roket spawn | 3-fase pop-out elastis (stretch-squash-settle) dengan micro tilt-snap rotasi dan staggered thruster flare/splay (`RocketSpawnTimer`) + semburan spark runcing ber-outline |
| Transisi antar scene (`MainMenu` ⇄ `Game`) | Sapuan (wipe) satu tirai solid dari **kiri ke kanan** (mendukung slot `transitionSprite` `1280 x 720` opsional) menutupi lalu membuka viewport (`SceneTransitionScreen`) |
| Transisi antar level (di dalam `Game`) | **Cutout siluet roket (`Rocker_cutout.png` + `UIRocketCutout.shader`)** yang berpusat pada posisi roket saat berada di `LandingZone` (mengecil menutup posisi roket, area luar hitam), tanpa layar win (`LevelTransitionScreen`) |

Semua nilai (durasi, kurva, kekuatan) dituning di engine.

---

### 7.3 Animasi Tutorial (Pop-up) [DECIDED: pendekatan; ASSUMPTION: ukuran]

- **Mode utama:** urutan sprite per frame yang diputar berulang (animasi sederhana). Unity tidak memutar GIF langsung. **Mode cadangan:** animasi transformasi di engine. Sistem mendukung keduanya.
- Penamaan: `Tutorial_<Mekanik>_01.png`, `_02.png`, dst. (mis. `Tutorial_Thrust_01.png`). Disarankan 4 sampai 8 frame, 8 sampai 12 fps, loop.
- Ukuran frame awal **16:9, 480 x 270 px** **[ASSUMPTION]**; dituning sesuai ukuran pop-up. Ini sprite **UI** (mengikuti Canvas Scaler 1280 x 720), **bukan** aset dunia, jadi tidak memakai PPU 360.
- Varian Touch memakai ikon tombol (`Icon_*`); varian Keyboard memakai teks huruf tombol. Teks tidak digambar di sprite.
- Lokasi: `Assets/_Project/Art/UI/Tutorial/`.

### 7.4 Tali Box [DECIDED]

- Tali **tidak digambar di Figma**; dirender lewat `LineRenderer` flat (satu warna, tanpa tekstur), ujung membulat.
- Lebar awal sekitar **0,08 unit (±3 px di 720p)**; **warna diatur developer** lewat `RopeConfig` (tidak perlu aset gambar).
- Urutan render: di belakang roket, di depan latar level.
- Tali tidak boleh meniru Tip (hindari pink); tetap terbaca sebagai tali, bukan benda bahaya.

---

## 8. Ekspor dan Import ke Unity

Berlaku untuk **sprite dunia** (tile, roket, Box, Pad, Pintu, Landing Zone, Start Pad). Sprite UI mengikuti Canvas Scaler dan tidak memakai PPU 360.

| Item | Nilai |
|---|---|
| Format | **PNG transparan** dari Figma, ekspor **1x** |
| Pixels Per Unit | **360** [DECIDED] (tile 360 px = 1 unit) |
| Jika diekspor 2x | **PPU = 720** (ukuran di dunia game tetap sama) |
| Filter Mode | **Trilinear** (Bilinear + mipmap). **Bukan Point** [ASSUMPTION] |
| Generate Mip Maps | **Aktif** [ASSUMPTION, VERIFY]. Art tampil 4,5x sampai 9x lebih kecil dari ukuran asli (Bagian 2); tanpa mipmap tepi bergerigi atau berkilau |
| Kompresi | Kualitas tinggi atau None (warna flat tampak bergaris jika dikompres keras); cek ukuran build WebGL |
| Max Size | Tidak lebih kecil dari sisi terpanjang aset (jangan mengecilkan tanpa sengaja) |
| Wrap Mode | Clamp |
| Mesh Type | Full Rect untuk tile |
| Sprite Mode | Single (satu aset); Multiple hanya jika memakai spritesheet |
| Read/Write | Mati |
| Shader | **Tidak ada shader custom untuk sprite dunia** (pakai material bawaan URP 2D). Pengecualian UI: `UIRocketCutout.shader` untuk mask transisi level |

Nilai bertanda [ASSUMPTION] dikonfirmasi lewat uji di PC dan HP nyata pada **M10**.

---

## 9. Penamaan File dan Lokasi

Aset memakai pola **`Kategori_Nama_Keadaan_Frame`** (PascalCase dipisah underscore).

| Contoh / Aset Aktual | Arti |
|---|---|
| `Tile_Platform_Fill.png`, `Tile_Boundary.png` | Tile 360 x 360 (nama tile final menyusul, 6.2) |
| `Rocker_body_F1.png`, `Rocker_body_F2.png` | Badan roket (termasuk Tip), 2 frame animasi *line-boil* (`4 FPS`) |
| `Thruster_F1.png`, `Thruster_F2.png` | Pendorong kiri & kanan roket, 2 frame animasi *line-boil* (`4 FPS`) |
| `Rocker_cutout.png` | Siluet roket untuk mask lubang transparan pada `LevelTransitionScreen` |
| `FlameParticleCircle.png` | Tekstur lingkaran putih tajam (`128x128 px`) untuk partikel api thruster dan debu flat cel-shaded |
| `SparkParticleSharp.png` | Tekstur partikel spark bintang 4-sudut tajam (`128x128 px`) untuk semburan spark spawn dan ledakan |
| `Box_<Warna>.png` | Box per warna, dengan simbol pembeda |
| `Pad_Switch_<Warna>.png`, `SpawnPad.png / Pad_Home_<Warna>.png` | Pad per warna, dengan simbol pembeda |
| `Icon_Thrust.png`, `Icon_TurnLeft.png`, `Icon_TurnRight.png` | Ikon tombol untuk tutorial varian Touch |
| `AreaButtonUnpressed_Open.png`, `AreaButtonPressed_Open.png` | Tombol navigasi Area level select berstatus terbuka (unpressed & pressed) dengan panah terintegrasi |
| `AreaButton_Locked.png`, `LeveLockIcon_Light.png` | Tombol navigasi Area level select berstatus terkunci dan ikon gembok pelengkap |
| `Door.png` | Pintu (satu gambar) |
| `IconButton_<Key>.png` | Ikon sprite tombol PC (`A`, `D`, `W`, `ArrowUp`, `ArrowLeft`, `ArrowRight`) di `Art/Icon/` |
| `PCButtonIcons_Atlas.asset` | TextMesh Pro Sprite Asset atlas yang memetakan ikon tombol PC untuk inline rendering via tag `<sprite name="...">` pada teks tutorial |
| `MainMenuButtonFrame_Solid.png` | Frame panel solid dialog popup tutorial 9-sliced (860 x 520 px) |
| `PlayButton_Solid.png` | Sprite solid tombol Continue pada popup tutorial (280 x 78 px, font 30px) |

Lokasi di repo:

```
Assets/_Project/Art/
 ├─ Animation/            (subfolder: Rocket/, BoxSpawnPad/, StartPad/, LandingPad/)
 ├─ Icon/                 (IconButton_*.png, PCButtonIcons_Atlas.asset)
 ├─ LevelComponent/       (SpawnPad*.png, Tiang_F*.png, Flag_F*.png, BodyBox*.png, SteelCorner*.png, Box Symbol/)
 ├─ Materials/            (M_RocketFlameParticle.mat, M_RocketSparkParticle.mat, M_LevelCutout.mat, M_Flag_Waving.mat)
 ├─ Rocket/               (Rocker_body_F1/F2.png, Thruster_F1/F2.png, Rocker_cutout.png,
 │                         FlameParticleCircle.png, SparkParticleSharp.png)
 ├─ Shaders/              (UIRocketCutout.shader, FlagWaveLit.shader)
 ├─ Tiles/                (Tile_*.png, asset Tile, LevelPalette.prefab)
 ├─ Backgrounds/          (direncanakan untuk background di luar frame)
 └─ UI/                   (direncanakan untuk ikon UI & tutorial)

ArtSource/                (opsional, di root repo, di luar Assets: cadangan ekspor .fig)
```

Sumber utama art ada di **Figma (cloud)**. Cadangan `.fig` di `ArtSource/` **di luar `Assets/`** agar tidak diimpor Unity **[ASSUMPTION]**. Folder `Art/Levels/` dan file `LevelArt_NN.png` sudah **tidak dipakai**.

---

## 10. Keterbacaan dan Aksesibilitas

- **Tip** pink menonjol, **Landing Zone** hijau, platform netral gelap.
- Box dan Pad perlu **simbol atau bentuk pembeda selain warna** (titik, garis, bintang) di art final, agar terbaca pemain buta warna (PRD 3.5). Placeholder cukup warna.
- **Switch Pad** harus berbeda bentuk dari **Box Spawn Pad** meski warnanya sama.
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

- [ ] Ukuran sesuai tabel Bagian 5 (px = unit x 360; kelipatan 180 px)
- [ ] Warna hanya dari palet (Bagian 3); tanpa gradient dan effects
- [ ] Posisi dan ukuran bilangan bulat di Figma; frame ber-Clip content
- [ ] Tile: sisi sambung terisi penuh sampai tepi 360 px, tanpa margin transparan
- [ ] Objek non-tile: latar transparan, margin kecil (Bagian 4.5)
- [ ] Nama sesuai pola Bagian 9
- [ ] Sprite per warna lengkap (Box, Box Spawn Pad, Switch Pad) dengan simbol pembeda; pivot sesuai Bagian 7
- [ ] Tip kontras dan terlihat jelas
- [ ] Import: PPU 360, Trilinear, mipmap aktif, kompresi, Clamp sesuai Bagian 8
- [ ] Disimpan di folder yang benar (Bagian 9)

---

## 13. Keputusan, Asumsi, dan Hal yang Perlu Diverifikasi

| Hal | Status |
|---|---|
| Aplikasi **Figma**, vektor, ekspor PNG 1x | **[DECIDED]** (menggantikan Krita) |
| **Tile 360 x 360 px = 1 unit, PPU 360**, Grid Tilemap 1 x 1 | **[DECIDED]** |
| Tanpa pixel art dan tanpa shader smoothing; eksperimen tile pixel dibatalkan (pengecualian shader UI: `UIRocketCutout.shader` untuk mask transisi level) | **[DECIDED]** |
| Arah flat minimal ala Conservation of Bass | [DECIDED] sebelumnya; tetap berlaku (lihat 1.2) |
| Level = Tilemap + CompositeCollider2D (Platform dan Boundary) | **[DECIDED]** (PRD 7.4) |
| Objek memakai satu gambar yang sama dan dipakai terus; sprite per warna tanpa tint | [DECIDED] |
| Animasi lewat transformasi di engine + 2-frame *line-boil* (`4 FPS`) pada Roket, StartPad, Pole, Flag + partikel thruster flat cel-shaded | **[DECIDED]** |
| Puzzle Box 4 Warna (Merah `#FF2E8A`, Hijau `#3CFFAE`, Biru `#759CEA`, Orange `#FFB49E`) dengan modulasi warna dan simbol aksesibilitas | **[DECIDED v0.11]** |
| Palet dan ukuran awal elemen (Bagian 3 dan 5) | Nilai awal; **dituning saat playtest** |
| Import: Trilinear + mipmap aktif, kompresi | [ASSUMPTION], uji di M10 |
| Satu PNG per tile; margin objek 8 px; `colliderType` Grid untuk tile kotak | [ASSUMPTION] |
| Struktur file Figma dan cadangan `ArtSource/` | [ASSUMPTION] |
| Seam antar tile: Sprite Atlas dengan padding bila perlu | [VERIFY] |
| Daftar tile final, dekorasi, background, tema area | **Belum diputuskan** (6.2, 6.6) |
| Daftar animasi dan pivot (Bagian 7) | [ASSUMPTION] |

---

## 14. Changelog

| Versi | Tanggal | Perubahan |
|---|---|---|
| 0.1 | 2026-10-03 | Draft awal: arah art (referensi Conservation of Bass), palet, brush MediBang, ukuran pasti 1280 x 720, alur art level hibrida, panduan animasi, ekspor dan import Unity, penamaan |
| 0.2 | 2026-10-03 | **Level:** satu gambar penuh per level + collision manual (boundary dan platform), SpriteShape tidak dipakai. Objek satu gambar yang dipakai ulang (tint untuk warna). **Animasi:** transformasi di engine, bukan per frame. Arah flat minimal dikonfirmasi. |
| 0.3 | 2026-10-03 | Tool art diganti dari MediBang ke **Krita**: brush dan pengaturan (Bagian 4), grid 40 px dan snap, cara membuat dokumen level 1280 x 720 dan boundary 40 px. |
| 0.4 | 2026-10-08 | **Sinkron PRD v0.17:** sprite per warna (tanpa tint, tanpa `Symbol_*` terpisah); Tip harus kontras, tidak harus pink; animasi spawn dan transisi level; Bagian 7.3 animasi tutorial (urutan sprite, ikon tombol Touch). |
| 0.5 | 2026-10-09 | Bagian 7.4 Tali Box (visual lewat `LineRenderer`, tanpa sprite) dan satu baris di daftar animasi. |
| 0.6 | 2026-10-09 | Tali Box dikonfirmasi: warna diatur developer lewat `RopeConfig`. |
| 0.7 | 2026-10-09 | Animasi spawn roket memakai easing in-out. |
| 0.8 | 2026-10-14 | **Pipeline art diganti:** vektor di Figma (menggantikan Krita), ekspor PNG 1x. **Tile 360 x 360 px = 1 unit, PPU 360.** Bagian 4 (Krita) diganti pengaturan Figma; Bagian 5 ukuran dikonversi (px = unit x 360); Bagian 6 diganti art level Tilemap; Bagian 8 import (Trilinear + mipmap, tanpa shader custom); pixel art, smoothing shader, gambar level penuh, `LevelArt_NN.png`, dan PPU 40 dihapus. Eksperimen tile pixel dibatalkan. |
| 0.9 | 2026-10-17 | **Sinkronisasi Aset Roket, Partikel Flat Cel-Shaded, Animasi 2-Frame & Struktur Folder (1.2, 7.1, 7.2, 8, 9, 13):** Dokumentasi aset roket aktual di `Assets/_Project/Art/Rocket/` (`Rocker_body_F1/F2.png`, `Thruster_F1/F2.png`, `Rocker_cutout.png`, `FlameParticleCircle.png`), animasi 2-frame *line-boil* (`4 FPS`) di `Assets/_Project/Art/Animation/Rocket/`, partikel thruster flat cel-shaded (`M_RocketFlameParticle.mat`), *single-cycle landing squish* pada `RocketVisual`, serta pengecualian shader UI `UIRocketCutout.shader` untuk mask transisi level. |
| 0.10 | 2026-10-17 | **Sinkronisasi Partikel Spark, Material Cutout & Efek Juicy (7.1, 7.2, 9):** Dokumentasi tekstur spark bintang tajam `SparkParticleSharp.png` dan material `M_RocketSparkParticle.mat` untuk semburan spark spawn pop-out dan ledakan; perbaikan nama material transisi level `M_LevelCutout.mat`; dokumentasi 3-fase spawn pop-out elastis serta ledakan komponen debris fisik. |
| 0.11 | 2026-10-22 | **Sistem 4 Warna Puzzle, Simbol Aksesibilitas & Animasi StartPad/Flag (7, 9):** Dokumentasi 4 warna modulasi Box & Pad (Merah `#FF2E8A`, Hijau `#3CFFAE`, Biru `#759CEA`, Orange `#FFB49E`), simbol aksesibilitas di child `BoxSymbol` (`BoxSymbol_Rectangle 1`, `Triangle 1`, `Circle 1`, `Star 1`), shader bendera berkibar `FlagWaveLit.shader`, serta animasi line-boil 4 FPS pada child Pole dan Flag di StartPad. |
| 0.12 | 2026-10-28 | **LandingZone 2-Frame Animations, Signal Glow, Circle Particle & Background Resolution Sync (7, 8, 9):** Dokumentasi folder `Art/LevelComponent/Landing Pad/` (F1/F2 untuk Root, Tower, Power, Signal) dengan animasi 2-frame line-boil 4 FPS di `Art/Animation/LandingPad/`; lampu sinyal hijau `#43FF62` via sprite glow `FlameParticleCircle` + `SignalLightPulse`; partikel lingkaran halus anti-aliased `CircleParticle.png` dan material `M_BackgroundDustParticle.mat`; serta panduan PPU background level (`1280x720` px membutuhkan PPU 40 untuk mencakup kamera 32x18 unit, atau PPU 100 dengan scale Transform 2.5). |
| 0.16 | 2026-11-01 | **Level Select UI Assets, Shader Highlight Bintang & Modular Visual (1.2, 8, 9):** Dokumentasi aset baru UI Level Select (`DisabledButton_Solid.png`, `LeveLockIcon.png`, `LevelCompletedStar.png`, `Planet One Background.png`, `PlanetOne.png`, `SelectLevelFrame.png`, `SelectLevelRocket.png`), shader highlight GPU `UISpriteHighlight.shader` dan material `M_LevelCompletedStarHighlight.mat` (sapuan diagonal glint pada bintang), serta modulasi skema 3 warna partikel latar belakang per area. |
| 0.17 | 2026-11-03 | **Sprite Navigasi Area Level Select & UI Asset Update (9):** Penambahan aset tombol navigasi area terpadu AreaButtonUnpressed_Open.png, AreaButtonPressed_Open.png, AreaButton_Locked.png, dan LeveLockIcon_Light.png (menggantikan teks TMP dengan panah grafis terintegrasi). |
| 0.18 | 2026-11-04 | **Asset DropZone SwitchPad, Ketajaman UI Button & MipMap Anti-Aliasing (8, 9):** Dokumentasi folder Assets/_Project/Art/LevelComponent/Switch Pad/ memuat variasi overlay DropZone (DropZone_Red, Green, Blue, Orange, Any 1) dan skema warna Any (#FDF1FF). Panduan optimasi rendering tombol UI pada WebGL: pengaktifan Generate Mip Maps + Filter Mode: Trilinear dan pemberian padding tepi 2-4px untuk mengeliminasi distorsi bergerigi/pixelated saat tombol mengalami animasi rotasi tilt atau scaling pada uGUI. |
| 0.19 | 2026-11-05 | **Aset Tutorial Popup, TMPro Sprite Atlas & Pembersihan Foliage (1.2, 9, 14):** Dokumentasi folder `Assets/_Project/Art/Icon/` memuat sprite ikon tombol PC (`IconButton_*.png`) dan TMPro Sprite Asset `PCButtonIcons_Atlas.asset`. Spesifikasi visual Tutorial Popup: frame panel solid 860x520 (`MainMenuButtonFrame_Solid.png`), tombol Continue 280x78 (`PlayButton_Solid.png`, font 30px), padding 20px antara ilustrasi dan teks, highlight TMPro `#FF2E8A`. Pembersihan total aset foliage `AreaOneVine_2.prefab`, `M_AreaOneVine_Foliage.mat`, dan `VineHangingLit.shader`. |
| 0.20 | 2026-11-07 | **Aset Door 9-Slice 2-Frame (`WallClose`/`WallOpen`), Ketajaman Atlas Ikon PC & Kecepatan Animasi Tutorial (7, 8, 9):** Dokumentasi folder `Assets/_Project/Art/LevelComponent/Wall/` memuat sprite pintu 9-slice PPU 360 untuk kondisi tertutup (`WallClose_F1.png`, `WallClose_F2.png`) dan terbuka (`WallOpen_F1.png`, `WallOpen_F2.png`) yang dianimasikan 4 FPS pada `Door.prefab` dengan `SpriteDrawMode.Sliced` & `BoxCollider2D.autoTiling`. Peningkatan ketajaman inline icon `PCButtonIcons_Atlas` (MipMap + Aniso 4 + Bilinear + glyph scale 1.4, font deskripsi 24px) serta penyesuaian frame rate animasi Tutorial 1 ke 3 FPS. |
| 0.21 | 2026-11-08 | **Aset Tombol Virtual Sentuh (`VirtualButtonUp/Left/Right`) & Opasitas Penekanan 100% (9):** Penambahan aset sprite tombol kontrol sentuh di `Assets/_Project/Art/UI/` (`VirtualButtonUp.png`, `VirtualButtonLeft.png`, `VirtualButtonRight.png`) dan penyesuaian opasitas tombol saat ditekan (`pressedAlpha = 1.0`, diam `0.35`). |
| 0.22 | 2026-11-09 | **Kabel SwitchPad-ke-Door (`OutlinedLine2D`), Ketajaman Sprite Gameplay & Eliminasi Kompresi Blok (1.2, 8, 9):** Dokumentasi material kabel `M_SwitchPadWire.mat` dan shader `OutlinedLine2D.shader` (outline `#140A34`, warna modulasi inti mengikuti warna SwitchPad, sorting order 0 di belakang pad & door, lebar 0.22 unit). Ketetapan kualitas grafis: seluruh tekstur gameplay 2D di `LevelComponent` dan `Rocket` wajib disetel ke `Uncompressed` (RGBA32), `FilterMode.Bilinear`, dan tanpa Mipmaps (`enableMipMap = false`) demi mengeliminasi blur downscaling kamera orthographic dan artefak kompresi blok 4x4 DXT5/ASTC saat animasi dan pergerakan objek berlangsung. |
| 0.23 | 2026-11-09 | **Aset Cue Grid SwitchPad & Partikel Spark Terang Tanpa Outline Gelap (7, 8, 9):** Dokumentasi aset sprite grid indikator status kargo di `Assets/_Project/Art/LevelComponent/Switch Pad/` (`CueRed_Empty/Fill`, `CueGreen_Empty/Fill`, `CueBlue_Empty/Fill`, `CueOrange_Empty/Fill`, skala visual 1.45, jarak 1.8). Spesifikasi partikel penyerapan box dan transmisi kabel: penggunaan partikel spark cerah (`M_RocketSparkParticle.mat`) dengan inti putih panas tanpa siluet outline gelap `#140A34`, trail laser unlit, dan letupan terminal Door berkecepatan 3.6 unit/s. |
| 0.24 | 2026-11-10 | **Partikel Debu Pendaratan Box (`LandingDust`) (7.1, 7.2):** Dokumentasi partikel cel-shaded landing dust pada `Box.prefab` (`FlameParticleCircle.png` + `M_RocketFlameParticle.mat`, gradasi abu-abu bertingkat `#D8D6DF` → `#9E9AA8` → `#686473`, outline `#140A34` pada `LandingDustOutline` di `sortingOrder = -2`, `outlineThickness = 0.09`, dikendalikan `BoxLandingDustEffect` saat Box menabrak tanah/permukaan keras). |
