# PIXEL_TILE_EXPERIMENT.md — Eksperimen Pixel Art + Tilemap + Smooth Shader

Dokumen tugas untuk AI agent (Antigravity CLI). Letakkan di `Assets/Docs/`. Baca bersama `AGENTS.md`.
Status: **eksperimen sementara**. Hasilnya menentukan ukuran tile final (OQ baru). Dokumen PRD, ARCHITECTURE, dan ART_GUIDELINES **tidak diubah** di sesi ini.

---

## 1. Tujuan

Membandingkan **tile 16 px, 32 px, dan 64 px** dengan **pixel art yang dirender smooth** (tepi halus, tidak terlihat kotak, tidak buram) memakai Tilemap, untuk memutuskan arah art dan alur pembuatan level.

Yang diuji:
1. Ketajaman dan kehalusan tepi di berbagai resolusi dan rasio layar, dan di ukuran tile berapa efek smooth mulai terlihat.
2. Seam (celah/garis) antar tile.
3. Sprite yang berputar (roket) tetap rapi.
4. Performa di WebGL, terutama mobile.
5. Seberapa nyaman menggambar dan menyusun level.

## 2. Keputusan yang menjadi dasar (jangan diubah)

- Level Frame tetap **32 x 18 unit**, kamera orthographic size 9, pusat (0, 0).
- **1 tile = 1 unit.** Maka **PPU = ukuran tile dalam piksel** (32 atau 64).
  - Tile 16 px: area level 512 x 288 px. Tile 32 px: 1024 x 576 px. Tile 64 px: 2048 x 1152 px.
- **Hipotesis (alasan menambah 16 px):** efek smooth hanya terlihat jika satu texel lebih besar dari satu piksel layar. Piksel layar per texel = `(tinggi layar / 18) / PPU`:

  | Tile | 720p | 1080p | 1440p |
  |---|---|---|---|
  | 16 px | 2,5 | 3,75 | 5 |
  | 32 px | 1,25 | 1,88 | 2,5 |
  | 64 px | 0,63 | 0,94 | 1,25 |

  Di bawah 1, shader tidak terlihat (gambar hanya diperkecil). Diperkirakan efek mulai bagus sekitar 2 ke atas. **Ini perkiraan; eksperimen harus membuktikannya.**
- Mengubah resolusi Game view **tidak** mengubah ukuran relatif objek (kamera selalu menampilkan 18 unit). Ukuran relatif hanya berubah lewat Orthographic Size, ukuran Level Frame, atau ukuran objek dalam unit. Ukuran Level Frame **tidak diubah** di eksperimen ini (varian frame 16 x 9 unit hanya dibahas kalau 16 px terbukti pas).
- Skala tampil **non-integer itu wajar** (mis. 576 px ke 720 px layar = 1,25x). Itulah alasan memakai shader smooth.
- Gaya visual tetap **flat**; ini pixel art datar yang dihaluskan oleh shader.
- Nilai tuning fisika dan ukuran objek (Box 1 x 1 unit) tidak berubah.

## 3. Batasan untuk agent

- Ikuti `AGENTS.md` dan **Code Guidelines ARCHITECTURE Bagian 13** (nama jelas, satu class satu tugas, `/// <summary>` Bahasa Indonesia, `[SerializeField] private`, tanpa alokasi di `Update`).
- **Jangan** menyunting `.unity`, `.prefab`, `.asset` secara manual. Scene, tile, dan material dibuat lewat **Editor script** yang dijalankan developer.
- **Jangan** mengubah `Packages/manifest.json` atau `ProjectSettings/`. **Tilemap Extras / Rule Tile belum diizinkan**; eksperimen ini memakai Tilemap bawaan dan `Tile` biasa.
- Izin yang diberikan: **menulis script shader HLSL** (`.shader`). Shader sudah disiapkan (Bagian 4).
- Semua file eksperimen ada di satu folder yang bisa dihapus: `Assets/_Project/Experiments/TileExperiment/`.
- Jangan menyentuh kode produksi (Core, Gameplay, App, Presentation).
- Hal yang tidak tertulis: **tanyakan**, jangan menebak.

## 4. Shader (sudah disediakan)

File: `SmoothPixelSprite.shader` (dari developer). **Salin apa adanya** ke `Assets/_Project/Art/Shaders/SmoothPixelSprite.shader`. Nama shader: `ProjectRocket/SmoothPixelSprite`.

Ringkasan:
- Sampling bilinear dengan UV digeser, sehingga penghalusan hanya di pita ~1 piksel layar pada batas texel (teknik `ddx/ddy`).
- Properti: `_MainTex`, `_Color`, `_SmoothPixel` (toggle, keyword `_SMOOTH_PIXEL`), `_EdgeSoftness` (0,25 sampai 4, default 1).
- Memakai `multi_compile_local`, jadi keyword bisa diganti saat runtime di build WebGL.
- Dua pass: `Universal2D` dan `UniversalForward`. Target 3.0 (WebGL2).
- **Agent tidak boleh mengubah isi shader** tanpa bertanya. Jika developer melaporkan error kompilasi atau objek magenta, perbaiki berdasarkan pesan error yang diberikan.

## 5. Tugas agent

### T1. Pasang shader
Salin file shader ke lokasi di Bagian 4.

### T2. Editor tool `TileExperimentBuilder`
Menu: **`Tools/Rocket/Tile Experiment/Build`**. Satu klik membuat semua aset dan scene. Tool bersifat **idempotent** (boleh dijalankan ulang; menimpa aset eksperimen saja). Tugasnya dipecah menjadi beberapa class kecil (SRP), misalnya: pembuat tekstur placeholder, pengatur importer, pembuat tile dan material, pembuat scene.

**a. Tekstur placeholder** (digambar lewat kode, `Texture2D.EncodeToPNG`, pixel art kasar bergaya flat). Untuk **setiap N dalam {16, 32, 64}**:

| File | Ukuran | Isi |
|---|---|---|
| `TileSet_N.png` | 4N x N (4 tile berderet) | 1 Ground (abu gelap, garis terang di sisi atas setebal N/8, minimal 1 px), 2 Fill (abu lebih gelap, pola titik), 3 Slope 45° (segitiga diagonal solid, sisi miring jelas), 4 Border (lebih gelap dari Fill) |
| `Box_N.png` | N x N | Kotak oranye `#FD971F` dengan tepi 1 piksel lebih gelap dan satu simbol sederhana |
| `Rocket_N.png` | N x 2N | Badan abu terang, **Tip di atas berwarna pink `#F92672`**, nyala di bawah. Ukuran 1 x 2 unit (placeholder, hanya untuk perbandingan) |
| `Pad_N.png` | 2N x N/2 | Pad hijau `#A6E22E` (Landing Zone placeholder) |

Warna adalah placeholder. Garis dan pola harus **kelipatan piksel penuh** (tanpa anti-aliasing) agar efek shader terlihat jelas.

**b. Import settings** (diatur lewat `TextureImporter` di script, semua tekstur):
- Texture Type: Sprite (2D and UI). `TileSet_N` = Multiple (potong grid N x N, nama `Tile_Ground`, `Tile_Fill`, `Tile_Slope`, `Tile_Border`); lainnya Single.
- **Pixels Per Unit = N** (sesuai ukuran tile aset itu).
- **Filter Mode = Bilinear**, **Generate Mip Maps = off**, **Compression = None**, **Wrap Mode = Clamp**, Read/Write off.
- Max Size cukup untuk ukuran asli (jangan mengecilkan).

**c. Tile dan material:**
- `Tile` asset per sprite (`UnityEngine.Tilemaps.Tile`).
- Material `M_SmoothPixel` (shader `ProjectRocket/SmoothPixelSprite`), dipakai semua renderer eksperimen.
- Material `M_Control` (shader URP 2D sprite bawaan, `Sprite-Unlit-Default`) untuk pembanding tanpa smooth shader.

**d. Scene `TileExperiment.unity`** (dibuat lewat `EditorSceneManager.NewScene`, disimpan di folder eksperimen):
- Satu **Camera** orthographic, size 9, posisi (0, 0, -10), background warna gelap. Tanpa post-processing dan tanpa 2D Light.
- Tiga ruangan aktif bergantian: **`Room_16`**, **`Room_32`**, dan **`Room_64`**, masing-masing `Grid` (cell size 1 x 1 x 0) berisi Tilemap dan `TilemapRenderer` memakai `M_SmoothPixel`. Isi tiap ruangan **identik dalam satuan tile** (32 x 18 tile, pusat di (0, 0)):
  - Bingkai `Border` mengelilingi frame penuh.
  - Lantai `Ground` setebal 3 tile di bawah, dengan lapisan `Fill` di bawahnya.
  - Satu platform melayang di tengah, dan **tangga diagonal** dari tile `Slope` (untuk menguji tepi miring).
  - Satu pilar vertikal.
- `Box` di atas lantai, `Pad` di atas platform tengah, dan `Rocket` di dekat tengah ruangan (`SpriteRenderer`, material `M_SmoothPixel`). Sprite objek diambil dari ukuran yang sesuai (N) dengan ruangan.
- Satu GameObject `TileExperimentController` (Bagian 5, T3).

### T3. Runtime `TileExperimentController`
Satu MonoBehaviour kecil yang hanya melayani eksperimen. Kontrol (via Input System, mengikuti pola proyek):

| Tombol | Fungsi |
|---|---|
| `1` / `2` / `3` | Tampilkan `Room_16` / `Room_32` / `Room_64` |
| `S` | Toggle smooth pixel (keyword `_SMOOTH_PIXEL` pada `M_SmoothPixel`) |
| `[` / `]` | Kurangi / tambah `_EdgeSoftness` sebesar 0,25 (batas 0,25 sampai 4) |
| `P` | Toggle Filter Mode tekstur: Point ⇄ Bilinear (membandingkan tanpa shader) |
| `C` | Toggle material `M_SmoothPixel` ⇄ `M_Control` |
| `R` | Mulai/stop roket berputar (30°/detik) |
| `Z` | Zoom kamera: Orthographic Size 9 ⇄ 4,5 (untuk memeriksa detail dari dekat) |

Tampilkan status aktif (ruangan, smooth on/off, softness, filter, material, resolusi layar, FPS) sebagai teks sederhana di layar. Teks dibuat tanpa alokasi per frame (cache string, perbarui hanya saat nilai berubah; FPS dihaluskan dan diperbarui tiap 0,5 detik).

### T4. Assembly Definition
`Rocket.Experiments` (runtime) dan `Rocket.Experiments.Editor` (Editor, hanya platform Editor). Tanpa dependensi ke layer produksi. Ini pengecualian sementara dari tabel dependensi ARCHITECTURE 3; hapus saat eksperimen selesai.

### T5. Laporan agent
Sesuai AGENTS Bagian 6: daftar file, **langkah manual di Editor**, asumsi, hal yang belum dikerjakan.

## 6. Langkah manual developer (setelah agent selesai)

1. Buka Unity, tunggu kompilasi. **Jika shader error atau objek magenta**, salin pesan Console ke agent.
2. Jalankan **`Tools/Rocket/Tile Experiment/Build`**, lalu buka `TileExperiment.unity`.
3. Pastikan **Game view**: *Low Resolution Aspect Ratios* **mati**, *Scale* = 1x, dan project memakai renderer **URP 2D**.
4. Play, uji tiap baris di Bagian 7 pada **Game view** dengan resolusi tetap (jangan memakai slider Scale untuk menilai ketajaman): 1280x720, 1920x1080, 2560x1440, dan rasio lebar (mis. 2340x1080 ≈ 19,5:9) serta rasio kotak (mis. 4:3).
5. Build WebGL **hanya scene ini** (Build Settings: tambahkan manual, jangan mengubah daftar scene produksi), uji di browser PC dan **HP nyata**; cek FPS dan ketajaman.
6. Isi tabel Bagian 7 dan kirim hasilnya ke chat desain (Claude) untuk memutuskan ukuran tile dan menulis ulang dokumen.

## 7. Template hasil evaluasi (diisi developer)

Skala: ✔ baik, ~ cukup, ✘ buruk. Tulis catatan singkat bila ada masalah.

| # | Tes | Tile 16 | Tile 32 | Tile 64 | Catatan |
|---|---|---|---|---|---|
| 1 | Tepi blok tajam dan halus, 1280x720 | | | | |
| 2 | Idem, 1920x1080 | | | | |
| 3 | Idem, 2560x1440 (skala non-integer) | | | | |
| 4 | Idem, rasio lebar (≈19,5:9) dan 4:3 | | | | |
| 5 | Seam / garis celah antar tile | | | | |
| 6 | Tepi diagonal (tangga Slope) | | | | |
| 7 | Roket berputar: tepi rapi, tidak berkedip | | | | |
| 8 | Box 1x1 dan Tip terbaca jelas | | | | |
| 9 | Softness terbaik (0,5 / 1 / 2) | | | | |
| 10 | Shader OFF + Point (pembanding) | | | | |
| 11 | Shader OFF + Bilinear (pembanding) | | | | |
| 12 | FPS desktop (WebGL) | | | | |
| 13 | FPS HP nyata (WebGL) | | | | |
| 14 | Ukuran build / memori | | | | |
| 15 | Kenyamanan menggambar dan menyusun level | | | | |
| 16 | Piksel layar per texel yang diamati paling bagus (smooth terlihat tanpa blur) | | | | |

**Keputusan:** ukuran tile final = ____ ; `_EdgeSoftness` default = ____ ; masalah yang masih perlu diselesaikan = ____

## 8. Risiko yang sudah diketahui

- **Seam/bleed antar tile:** penghalusan bisa meminjam texel di luar tile pada sheet tanpa padding. Jika terlihat garis, coba: padding/ekstrusi 1 piksel pada sheet, atau Sprite Atlas dengan padding. Catat hasilnya.
- **Mobile GPU:** `ddx/ddy` dan `textureGrad` menambah biaya per piksel. Ukur FPS di HP nyata sebelum memutuskan.
- **Sprite Atlas / texel size:** shader memakai `_MainTex_TexelSize`; bila sprite berada di atlas, pastikan tepi sprite jatuh di batas texel bulat.
- **Tilemap Extras / Rule Tile** belum dipakai. Jika Tilemap terbukti keputusan akhir, pemasangannya perlu izin terpisah.
- Smooth shader adalah **material**, bukan post-processing, sehingga tidak melanggar keputusan "tanpa 2D Light dan post-processing". Tetap diukur performanya.

## 9. Di luar lingkup

Collision Tilemap, integrasi dengan `LevelData`/`LevelLoader`, pembaruan PRD/ARCHITECTURE/ART_GUIDELINES, Rule Tile, dan art final. Semua itu menunggu hasil eksperimen.