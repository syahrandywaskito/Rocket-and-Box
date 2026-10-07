# Project Rocket — PRD / GDD / System Design (v0.15)

> Dokumen ini adalah **sumber kebenaran tingkat tinggi** untuk Project Rocket.
> Ditujukan untuk developer dan AI agent yang bekerja di dalam repo ini.
> Dokumen ini **belum** mencakup arsitektur kode detail (akan ditulis terpisah di `ARCHITECTURE.md`).

---

## 0. Cara Membaca Dokumen Ini (untuk Agent)

- **[LOCKED]** / **[DECIDED]**: keputusan final. Jangan diubah tanpa persetujuan developer.
- **[ASSUMPTION]**: asumsi sementara. Boleh diikuti, tapi buat implementasi yang mudah diubah dan beri komentar di kode.
- **Open Questions** (Bagian 14): belum diputuskan. **Jangan menebak**; tanyakan ke developer.
- Jika ada konflik antara dokumen ini dan prompt, tanyakan dulu.
- Prioritaskan: **simple, readable, mudah di-tuning**. Game ini kecil; hindari over-engineering.
- Jangan menambahkan mekanik, syarat win/lose, atau sistem (fuel, timer, skor) yang tidak tertulis di sini.

---

## 1. Ringkasan Proyek

| Item | Nilai |
|---|---|
| Judul kerja | Project Rocket |
| Genre | Physics Puzzle (2D) |
| Engine | Unity **6000.6.0f1**, render pipeline **URP 2D** **[DECIDED]** |
| Orientasi | **Landscape** **[DECIDED]** |
| Dimensi | 2D side-view **[ASSUMPTION]** |
| Platform target | **Web (Unity WebGL)**, jalan di PC dan mobile browser secara seamless **[DECIDED]** |
| Input | **Tiga kontrol**: Thrust (naik), Belok Kiri, Belok Kanan, di semua platform **[DECIDED]** |
| Art style | Flat minimal ala Conservation of Bass, dibuat di **Krita** (kanvas 1280 x 720); lihat `ART_GUIDELINES.md` **[DECIDED]** |
| Developer | Solo developer (game designer + programmer) |
| Bahasa kode | C# |

**One-liner:** Pemain mengendalikan roket dengan tiga kontrol sederhana (thrust, belok kiri, belok kanan) untuk menavigasi level, mengangkut box ke switch untuk membuka pintu, lalu mendarat di titik tujuan, tanpa ujung roket menabrak apa pun.

---

## 2. Design Pillars [LOCKED]

1. **Kontrol sederhana dan mudah dikuasai.** Hanya tiga input (Thrust, Belok Kiri, Belok Kanan). Kontrol **tidak boleh menjadi sumber kesulitan**; tantangan datang dari penempatan rintangan, momentum, dan puzzle box.
2. **Fisika yang terasa adil dan bisa dipelajari.** Kegagalan harus terasa seperti "salahku", bukan "gamenya curang".
3. **Puzzle, bukan survival.** Tidak ada fuel, timer, atau tekanan waktu. Pemain boleh berpikir dan bereksperimen dengan tenang.
4. **Restart instan.** Gagal itu sering terjadi; restart harus cepat agar frustrasi rendah.

---

## 3. Core Gameplay

### 3.1 Loop Utama

```
Level dimulai: roket diam di Start Pad
   → Pemain menekan tombol pertama → roket mulai bergerak
   → (Level dengan puzzle) ambil Box → letakkan di Switch → Pintu terbuka
   → Roket berada di Area Pendaratan (sisi atas Landing Zone) selama 0,2 detik → WIN → level berikutnya
   → Tip menyentuh apa pun yang solid → LOSE → restart instan (kembali ke Start Pad)
```

### 3.2 Kontrol [LOCKED, direvisi v0.8]

> **Revisi:** pendekatan awal (setiap tombol = satu thruster, tanpa tombol naik terpisah) terbukti **terlalu sulit dikontrol** saat playtest. Kontrol diganti: **Thrust dipisah dari Belok**.

| Aksi | PC (default) | Mobile | Efek |
|---|---|---|---|
| **Thrust** (naik) | `W`, Panah Atas, atau Spasi | Tombol di pojok **kiri-bawah** | Mesin utama menyala dan mendorong roket ke arah **hadap roket** |
| **Belok Kiri** | `A` atau Panah Kiri | Tombol kiri di pojok **kanan-bawah** | Roket berputar ke kiri (berlawanan arah jarum jam) |
| **Belok Kanan** | `D` atau Panah Kanan | Tombol kanan di pojok **kanan-bawah** | Roket berputar ke kanan (searah jarum jam) |
| Tidak ada input | | | Tidak ada thrust; gravitasi dan momentum bekerja |

Aturan:
- Semua binding untuk satu aksi aktif **bersamaan** (misalnya `W` dan Spasi sama-sama berarti Thrust).
- Thrust dan Belok bisa ditekan **bersamaan** (roket berbelok sambil mendorong, lintasan melengkung).
- Belok Kiri + Belok Kanan bersamaan saling meniadakan (roket tidak berputar) **[ASSUMPTION]**.
- Tombol PC **dapat diubah pemain di Settings** (rebinding). Fitur UI-nya Post-MVP, tetapi arsitektur input harus mendukungnya sejak awal (ARCHITECTURE Bagian 2).
- Layout mobile dan Control Safe Zone: lihat Bagian 9.

Mengambil dan melepas Box **sepenuhnya otomatis**; tidak ada tombol tambahan untuk itu (lihat 3.5).

### 3.3 Win Condition [LOCKED, direvisi v0.15]

> **Revisi v0.15:** Landing Zone terdiri dari **platform solid** dan **Area Pendaratan** (trigger collider di sisi atasnya). Win butuh roket berada di Area Pendaratan **selama `holdDurationSeconds` (awal 0,2 detik)**. Landing Zone tetap Safe Zone: Tip menyentuhnya tidak menghancurkan roket.

Roket berhasil mencapai **Landing Zone** di posisi lain dari titik awal.

**Struktur Landing Zone:**
- **Platform solid** tempat roket bisa mendarat atau bersandar.
- **Area Pendaratan:** trigger collider yang menempel di **sisi atas** platform. Lebarnya mengikuti platform; tinggi awal sekitar 1 unit (40 px) di atas permukaan **[ASSUMPTION]**, dituning. Area ini **tidak digambar di art**; di editor ditampilkan sebagai gizmo.

**Kriteria:** bagian roket mana pun (termasuk Tip) berada **di dalam Area Pendaratan terus-menerus selama 0,2 detik**, lalu langsung **win**.

- Timer berjalan hanya saat roket berada di dalam area. Jika roket **keluar** dari area, timer **di-reset**. Toleransi singkat `exitGraceSeconds` (awal 0,05 detik) mencegah keluar-masuk sesaat mereset timer **[ASSUMPTION]**.
- Menyentuh platform Landing Zone dari samping atau bawah tanpa berada di dalam area **tidak** mengisi timer.
- **Selama hold, kontrol dan physics berjalan normal** (tidak ada freeze). Pemain boleh terus bergerak.
- Tip menyentuh platform Landing Zone aman. Tip menyentuh **benda lain** selama hold tetap **lose**.
- Sudut dan kecepatan **tidak dicek**; tidak ada syarat mendarat tegak. **Jangan menambah syarat selain hold.**
- `holdDurationSeconds`, `exitGraceSeconds`, dan ukuran area adalah serialized field di prefab `LandingZone`, dituning saat playtest.
- Umpan balik visual saat roket berada di area (misalnya Landing Zone berdenyut) **[ASSUMPTION]**.

**Perilaku setelah menang [DECIDED: tidak boleh freeze; ASSUMPTION: detailnya]:** roket **tidak boleh berhenti kaku atau membeku** saat menang. Kontrol dimatikan, **physics tetap berjalan**, dan roket **berhenti dengan lembut** lewat peredaman bertahap (drag naik halus selama `winSettleDurationSeconds`), bukan kecepatan yang langsung dipotong jadi nol. Nyala thruster **memudar**, efek win dimainkan, dan layar win muncul setelah jeda singkat (`winScreenDelaySeconds`). Setelah win diputuskan, tabrakan Tip berikutnya diabaikan dan tidak bisa berubah menjadi lose.

**Box tidak memicu win dan tidak mengisi timer.** Hanya bagian roket yang dihitung.

**Pintu:** jika level punya Pintu yang menghalangi jalan ke Landing Zone, pintu harus terbuka dulu. Ini terjadi alami karena pintu tertutup adalah rintangan solid; tidak perlu pengecekan win khusus untuk pintu.

### 3.4 Lose Condition [LOCKED]

**Prinsip:** pemain bebas menggerakkan roket sesukanya (miring, terbalik, berputar, menyeret badan di permukaan). Satu-satunya hal yang menghancurkan roket adalah **Tip (ujung atas roket) menyentuh apa pun yang solid**:

- Platform dan rintangan statis
- **Batas level (Level Boundary)** [DECIDED, OQ-4]
- Pintu yang tertutup
- Box **[ASSUMPTION]**, konsisten dengan "apa pun"

**Pengecualian:** **Landing Zone** adalah Safe Zone dan **bukan** benda bahaya bagi Tip (lihat 3.3).

Sebaliknya:
- Badan/bagian bawah roket menyentuh platform → tabrakan fisika biasa, tidak hancur.
- Roket miring parah atau terbalik selama Tip tidak menyentuh apa pun → tetap hidup.

Jatuh dan miring ke samping **bukan** kondisi lose terpisah. Keduanya hanya situasi yang bisa berujung pada Tip menyentuh sesuatu.

**Level harus tertutup (enclosed) [DECIDED].** Batas level berupa dinding solid di semua sisi (kiri, kanan, atas, bawah) yang bersifat berbahaya bagi Tip. Karena roket tidak bisa keluar dari level, **tidak ada Kill Plane atau pengecekan "jatuh keluar level"**.

### 3.5 Puzzle Box, Pad Warna, dan Pintu [DECIDED]

Di bagian bawah roket ada **Grab Point** yang mengambil **Box** secara otomatis. Box dan pad punya **warna**, dan warna menentukan kapan Box lepas.

**Alur dasar:**
1. Grab Point menyentuh Box → Box **otomatis menempel** dan **tergantung berayun** lewat joint (bukan menempel kaku).
2. Box **tetap tergantung** sampai ia menyentuh **Box Pad dengan warna yang sama**.
3. Saat menyentuh Box Pad yang warnanya sama → Box **lepas otomatis** dan diam di atas pad.
4. Menyentuh platform biasa atau pad **warna lain** → tidak lepas; hanya tabrakan fisika biasa.
5. Jika Box dibawa kembali ke **Home Pad**-nya (tempat Box pertama kali berada), Box lepas dan kembali bisa diambil.
6. **Pintu terbuka hanya selama** Box berada di **Switch Pad**.
7. Box yang sudah lepas di pad **bisa diambil lagi** **[DECIDED]**. Jika Box diangkat dari Switch Pad, Pintu menutup lagi.

**Elemen:**

| Elemen | Perilaku |
|---|---|
| **Box** | Benda fisika (Rigidbody2D dinamis) dengan **warna/ID**. Saat dibawa, menggantung dari Grab Point lewat joint dan menambah beban roket. |
| **Grab Point** | Titik di bagian bawah roket; menempelkan Box saat bersentuhan. Bukan bagian Tip. |
| **Box Pad** | Platform bertanda warna yang menerima Box berwarna sama. Dua jenis: **Home Pad** dan **Switch Pad**. |
| **Home Pad** | Pad tempat Box mulai. **Terpisah dari Switch Pad** **[DECIDED]**. Hanya menerima Box-nya sendiri; **tidak** membuka Pintu. |
| **Switch Pad** | Box Pad yang terhubung ke Pintu. Pintu terbuka selama Box berwarna sama berada di atasnya. |
| **Pintu** | Rintangan solid. Terbuka hanya saat Switch Pad terisi Box yang cocok. Saat tertutup, Tip yang menyentuhnya = hancur. |

**Aturan:**
- **Re-grab:** setelah Box lepas di pad, Box **tidak langsung diambil lagi** sampai Grab Point sempat **keluar dari kontak** dengan Box itu (mencegah Box terambil kembali di frame yang sama saat pelepasan). Alternatif sederhana: jeda singkat yang bisa di-tuning (`regrabCooldown`). **[ASSUMPTION]**
- Roket membawa **maksimal satu Box** pada satu waktu **[ASSUMPTION]**.
- Box yang sedang dibawa **tidak bertabrakan** dengan roket pembawanya (termasuk Tip); jika tidak, Box yang berayun bisa membunuh roket sendiri. **[ASSUMPTION]**
- Aturan Tip × Box (hancur) hanya berlaku untuk Box yang **tidak** sedang dibawa roket tersebut.
- Badan roket tidak mengaktifkan Switch Pad; hanya Box yang cocok. **[ASSUMPTION]**
- Pintu yang menutup saat roket berada di dalamnya diperlakukan sebagai tabrakan biasa (Tip menyentuh = lose). **[ASSUMPTION]**
- **Jangan bergantung pada warna saja.** Beri setiap warna **simbol/bentuk** tambahan di art (misalnya titik, garis, bintang) agar tetap terbaca oleh pemain buta warna. **[ASSUMPTION]**
- Jenis joint yang tepat (kandidat: `HingeJoint2D`, `DistanceJoint2D`, `SpringJoint2D`) ditentukan di `ARCHITECTURE.md`. Yang dikunci: Box **menggantung dan berayun**.
- Untuk MVP cukup satu rantai (1 Box → 1 Switch Pad → 1 Pintu). Desain data harus tetap memungkinkan banyak warna di kemudian hari.

---

## 4. Mekanik Fisika (High Level)

### 4.1 Pendekatan yang Direkomendasikan [ASSUMPTION]

**Rigidbody2D (Dynamic)** dengan dua tugas yang **terpisah**:

- **Thrust:** gaya dorong sepanjang sumbu atas lokal roket (arah hadap), diterapkan sebagai gaya murni di pusat massa sehingga **tidak menimbulkan torsi**. Besarnya `thrustForce`.
- **Belok:** memutar roket ke kiri/kanan, **terpisah dari Thrust**. Roket bisa berbelok kapan saja, termasuk tanpa Thrust (gaya lunar lander). Rotasi dikendalikan lewat **kecepatan sudut target** (`turnSpeedDegreesPerSecond`) yang dicapai dengan percepatan (`turnAcceleration`) dan melambat saat tombol dilepas. Pendekatan ini lebih mudah dikontrol daripada torsi murni. Alternatif jika terasa kurang "fisika": `AddTorque`.

Hasilnya: arah gerak mengikuti arah hadap roket; roket yang miring lalu Thrust bergerak miring; momentum dan gravitasi tetap berlaku. Pemain mengontrol arah dengan tombol Belok. Mendarat tidak perlu tegak karena Landing Zone adalah Safe Zone (3.3).

### 4.2 Parameter yang Wajib Bisa Di-tuning

Semua parameter diekspos di Inspector (ScriptableObject atau serialized field), **tidak boleh hardcoded**.

| Parameter | Fungsi |
|---|---|
| `thrustForce` | Besar gaya dorong utama |
| `turnSpeedDegreesPerSecond` | Kecepatan putar maksimum saat Belok (derajat/detik) |
| `gravityScale` | Skala gravitasi roket |
| `linearDrag` | Redaman gerak lurus |
| `winSettleDurationSeconds`, `winSettleLinearDrag`, `winSettleAngularDrag` | Peredaman bertahap setelah menang agar roket berhenti lembut, bukan membeku |
| `turnAcceleration` | Seberapa cepat kecepatan putar mencapai target saat Belok ditekan atau dilepas |
| `boxMass` | Massa Box (mempengaruhi seberapa berat roket saat membawa Box) |
| `grabJoint*` | Parameter joint penggantung Box (panjang/jarak, redaman ayunan) |

**Tidak ada** parameter fuel, timer, atau batas tilt/kecepatan.

### 4.3 Prinsip Tuning

- Roket terasa **berat tapi responsif**: ada momentum, tidak licin tak terkendali.
- **Kontrol harus mudah dikuasai.** Belok merespons cepat dan dapat diprediksi; kesulitan datang dari level, bukan dari kontrol.
- Rotasi dapat dikoreksi kapan saja: pemain bisa meluruskan roket dengan tombol Belok.
- **Roket harus tetap bisa naik saat membawa Box.** Thrust harus cukup mengangkat roket + Box dengan margin. Level tidak boleh mustahil karena massa Box.
- Simpan preset (misal `RocketConfig.asset`) dan tuning lewat playtest.

---

## 5. System Design (High Level)

Hanya gambaran sistem. Pembagian class dan pola kode ada di dokumen arsitektur terpisah.

### 5.1 Daftar Sistem

| Sistem | Tanggung Jawab |
|---|---|
| **Input System** | Membaca tiga aksi (Thrust, Belok Kiri, Belok Kanan) dari keyboard dan on-screen touch buttons, lalu mengubahnya jadi state abstrak (`isThrusting`, `isTurningLeft`, `isTurningRight`). Semua binding sebuah aksi aktif bersamaan; mendukung rebinding. Wajib mendukung **multi-touch** (Thrust dan Belok sekaligus). |
| **Rocket Controller** | Menerapkan Thrust dan Belok ke Rigidbody2D (dua tugas terpisah), mengatur VFX/SFX thruster |
| **Tip Detector** | Collider terpisah di ujung atas roket; satu-satunya pemicu lose (saat menyentuh benda solid) |
| **Grabber** | Mengelola Grab Point: menempelkan Box otomatis saat bersentuhan, membuat joint penggantung, dan melepas Box saat bertemu Box Pad yang cocok |
| **Box** | Benda fisika berwarna/ber-ID yang bisa dibawa |
| **Box Pad** | Menerima Box dengan warna sama (Home Pad dan Switch Pad) |
| **Switch Pad** | Box Pad yang mengirim event aktif/nonaktif ke Pintu |
| **Door** | Terbuka hanya selama Switch Pad aktif |
| **Landing Zone** | Platform solid + Area Pendaratan (trigger di sisi atas); memicu win setelah roket berada di area selama 0,2 detik |
| **Level Boundary** | Dinding pembatas level; berbahaya bagi Tip |
| **Level Manager** | Memuat level, menempatkan roket di Start Pad, restart dan transisi |
| **Game State Manager** | Mengelola state game (lihat 5.2) |
| **UI** | Menu, HUD, tombol touch, layar win/pause |
| **Level Data** | Definisi level (lihat 7) |
| **Audio / VFX** | Thruster, ledakan, grab, pintu, win |

### 5.2 Game State

```
Ready → Playing → Won
                ↘ Lost → (restart cepat) → Ready
```

- **Ready [DECIDED, OQ-6]:** roket **selalu diam di Start Pad** (physics dibekukan/kinematik). State ini berlangsung sampai pemain menekan **salah satu kontrol** (Thrust, Belok Kiri, atau Belok Kanan) **[ASSUMPTION: menekan Belok saja juga memulai]**.
- Pada input pertama: state → `Playing`, physics roket aktif, dan input itu langsung diterapkan (tidak ada input yang "hilang").
- **Won [DECIDED: tidak freeze]:** roket **tidak dibekukan**; kontrol dimatikan, physics tetap berjalan, roket berhenti lembut lewat peredaman bertahap, layar win muncul setelah jeda `winScreenDelaySeconds` (3.3).
- Restart/retry mengembalikan **seluruh level** ke kondisi awal: roket di Start Pad, Box di posisi awal, Switch nonaktif, Pintu tertutup.
- Transisi state hanya oleh **Game State Manager**; sistem lain hanya mengirim event.

### 5.3 Komunikasi Antar Sistem

- Gunakan **event** (C# event / UnityEvent / SO channel) untuk kejadian seperti `OnRocketDestroyed`, `OnLevelCompleted`, `OnSwitchActivated`.
- Sistem deteksi **tidak** langsung memanggil UI atau memuat scene. Mereka hanya melaporkan kejadian.

### 5.4 Matriks Tabrakan (Aturan Inti)

Gunakan **layer/tag**, bukan pengecekan berdasarkan nama.

**Struktur roket (konseptual):**

```
Rocket (Rigidbody2D + body collider)
 ├── Thruster        (posisi nyala api; hanya untuk VFX)
 ├── Tip             (Collider2D di ujung atas = detektor crash)
 └── GrabPoint       (titik di bagian bawah untuk Box)
```

| Yang bersentuhan | Hasil |
|---|---|
| **Tip** × Platform / Level Boundary / Pintu tertutup / Box (selain Box yang dibawa roket itu) | **LOSE** |
| **Badan roket (non-Tip)** × Platform / Level Boundary / Pintu | Tabrakan fisika biasa |
| **Bagian roket mana pun (termasuk Tip)** × Area Pendaratan | Timer hold berjalan selama roket berada di area; **WIN** setelah `holdDurationSeconds` tanpa terputus. **Tip × platform Landing Zone: aman** |
| **Box** × Landing Zone | Tidak ada efek |
| **Box** × Box Pad **warna sama** | Box lepas otomatis; jika Switch Pad, Pintu terbuka |
| **Box** × Platform / Box Pad **warna lain** | Tabrakan biasa; Box tetap tergantung |
| **Badan roket** × Box Pad | Tidak ada efek **[ASSUMPTION]** |
| **GrabPoint** × Box | Box menempel otomatis dan tergantung |

Aturan penting:
- Lose dan win hanya boleh terpicu **sekali** per percobaan; kejadian pertama yang berlaku.
- Win baru diputuskan **setelah hold selesai**. Jika Tip crash (ke platform dll.) terjadi **sebelum** hold selesai → **LOSE**. Jika crash dan hold selesai terjadi pada frame yang sama → **WIN menang** **[ASSUMPTION]**. Setelah hasil diputuskan, laporan berikutnya diabaikan.
- Saat lose: hentikan kontrol, mainkan efek hancur, tunggu singkat, restart (lihat Pillar 4).

---

## 6. Elemen Level

| Elemen | MVP? | Cara dibuat | Deskripsi |
|---|---|---|---|
| Platform / terrain | Ya | Gambar level (Krita) + collider manual | Benda solid; berbahaya bagi Tip |
| Level Boundary | Ya | Collider manual di gambar level | Dinding tertutup di sekeliling level; berbahaya bagi Tip |
| Start Pad | Ya | Prefab (manual) | Titik awal; roket diam di sini sampai input pertama |
| Landing Zone | Ya | Prefab (manual) | Platform solid + Area Pendaratan (trigger di sisi atas); titik tujuan |
| Box | Ya | Prefab (manual) | Benda yang dibawa roket; punya warna |
| Home Pad | Ya | Prefab (manual) | Tempat Box mulai; menerima Box-nya sendiri |
| Switch Pad | Ya | Prefab (manual) | Box Pad yang terhubung ke Pintu |
| Pintu | Ya | Prefab (manual) | Menghalangi jalan; terbuka saat Switch Pad terisi |
| Moving Obstacle | Tidak | | Rintangan bergerak |
| Wind / Gravity Zone | Tidak | | Area yang mengubah gaya/gravitasi |
| Banyak Box/Switch/Pintu per level | Tidak | | Puzzle berantai dengan banyak warna |

---

## 7. Level Design

### 7.1 Prinsip

- Setiap level mengajarkan atau menguji **satu ide** utama.
- Kurva bertahap: kontrol dasar → momentum → ruang sempit → puzzle box.
- Setiap level harus bisa diselesaikan, dengan massa Box diperhitungkan.
- **Level selalu tertutup** (lihat 3.4).
- Tanpa timer, tanpa fuel: kesulitan murni dari ruang dan fisika.
- **Kamera [DECIDED, OQ-15]:** untuk MVP **statis** (orthographic) dan **satu level muat dalam satu layar** landscape. Pemain harus bisa melihat seluruh puzzle untuk merencanakan jalur.
- **Control Safe Zone:** jangan taruh elemen penting (Box, pad, Pintu, Landing Zone, Start Pad) di zona tombol touch (lihat 9.1). Terrain dan Level Boundary boleh berada di bawah zona itu.
- Hindari rute yang tidak sengaja memaksa Grab Point menyentuh Box di Switch Pad, kecuali itu memang bagian dari puzzle (Box bisa diambil lagi).

### 7.2 Kurva Level Awal (Draft)

| Level | Tujuan Pembelajaran |
|---|---|
| 1 | **Thrust dasar:** naik dan mengatur ketinggian, Landing Zone di atas |
| 2 | **Belok:** arahkan roket ke satu sisi |
| 3 | Belok ke sisi lain dan menghindari rintangan |
| 4 | Kontrol belok presisi, ruang sempit, Tip harus dijaga |
| 5 | **Pengenalan Box**: ambil Box, letakkan di Switch, Pintu terbuka, mendarat |
| 6+ | Box di tempat sulit, rute lebih rumit, Tip-safe path |

### 7.3 Format Data Level [ASSUMPTION]

Level dibuat sebagai Scene atau Prefab di Unity, dengan metadata (nama, nomor, urutan) di **ScriptableObject** (`LevelData`). Sediakan ruang di `LevelData` untuk mode kamera (default **Static**) agar mode **Follow** bisa ditambah kemudian tanpa mengubah struktur. Detail ditentukan di dokumen arsitektur.

### 7.4 Alur Pembuatan Level (Level Authoring) [DECIDED]

Setiap level **digambar manual sebagai satu gambar** di Krita (1280 x 720), lalu dimasukkan ke Unity dengan collision manual.

1. **Gambar level** di Krita pada kanvas 1280 x 720 (konvensi lengkap di `ART_GUIDELINES.md`), ekspor PNG.
2. **Import ke Unity** (PPU 40) dan taruh sebagai `SpriteRenderer` di prefab level pada posisi (0, 0), sehingga pas memenuhi Level Frame.
3. **Buat collision hanya untuk boundary dan platform:** `PolygonCollider2D` (area solid) dan/atau `EdgeCollider2D` (garis), diedit manual di Scene view mengikuti gambar, dengan layer `Platform`/`Boundary`. Dekorasi tidak punya collision.
4. **Taruh objek** (Start Pad, Landing Zone, Box, Home Pad, Switch Pad, Pintu) sebagai prefab. Setiap objek memakai **satu gambar yang sama untuk semua level**; warna Box/Pad diberikan lewat tint dari `BoxColorDefinition` **[ASSUMPTION]**.
5. Buat `LevelData` dan masukkan ke `LevelCatalog` (ARCHITECTURE 7.4).

Catatan dan konsekuensi:
- `Rigidbody2D` roket memakai **Collision Detection: Continuous**, terutama jika boundary memakai `EdgeCollider2D` tipis, agar roket tidak menembus.
- Gambar level dan collision dibuat **terpisah**; jika gambar diubah, collision dicek ulang manual. `LevelValidator` tidak bisa memeriksa kesesuaian keduanya.
- Memori: sekitar 3,5 MB per level di memori (1280 x 720 RGBA). Hanya satu level dimuat sekaligus, tetapi ukuran build WebGL bertambah seiring jumlah level.
- **SpriteShape tidak dipakai.**

### 7.5 Level Frame dan Kamera [DECIDED: ukuran; ASSUMPTION: perilaku fit]

Masalah yang diselesaikan: level digambar di Prefab Mode tanpa acuan kamera, sehingga sulit menentukan posisi tengah. Solusinya satu **Level Frame** yang menjadi acuan tunggal untuk kamera dan semua level.

| Item | Nilai |
|---|---|
| Rasio | 16:9 |
| Resolusi referensi | **1280 x 720 px** [DECIDED] |
| Ukuran di dunia game | **32 x 18 unit** (40 piksel per unit) |
| Titik pusat | (0, 0) = pusat frame = pusat kamera |
| Kamera | Orthographic, `Orthographic Size` **9**, posisi (0, 0, -10) |
| `LevelRoot` di scene Gameplay | Selalu di (0, 0, 0) |

Aturan:
- **Semua isi level berada di dalam frame**, dan Level Boundary tepat di tepi frame.
- **Kamera menyesuaikan layar, bukan sebaliknya:** seluruh frame selalu terlihat penuh di rasio layar apa pun. Layar lebih lebar menambah ruang di kiri-kanan, layar lebih sempit menambah ruang di atas-bawah. Area tambahan itu hanya background, jadi **background harus cukup besar**.
- **Art dari Krita:** gambar level berukuran 1280 x 720 dengan **Pixels Per Unit = 40** agar 1:1 dengan Level Frame (lihat `ART_GUIDELINES.md`).
- **Bantuan saat menggambar level:** gizmo frame di Scene view (juga di Prefab Mode), Game view diatur ke 1280 x 720, dan Grid and Snap 0.5 atau 1 unit.
- **Control Safe Zone** dalam unit pada frame ini: sekitar 6,4 x 6,3 unit (kiri-bawah, Thrust) dan 9,6 x 6,3 unit (kanan-bawah, Belok).
- Ukuran frame **dikunci sebelum banyak level dibuat**. Mengubahnya berarti menggambar ulang semua level.
- Level yang tidak muat satu frame: perbesar frame untuk semua level, atau tambah mode kamera Follow (Post-MVP).

---

## 8. Progression

- Level linear; level berikutnya terbuka setelah level sebelumnya selesai.
- Status level: **Terkunci**, **Terbuka**, **Selesai**; ditampilkan di Level Select (9.4).
- Progress disimpan lokal sederhana (level tertinggi yang terbuka). Di WebGL, simpan lewat mekanisme yang didukung browser (misalnya PlayerPrefs, yang di WebGL disimpan di penyimpanan browser); jangan bergantung pada akses file sistem.
- Post-MVP: bintang/skor berdasarkan jumlah percobaan (bukan waktu).

---

## 9. UI / UX dan Kontrol Lintas Platform

**Prinsip:** satu skema kontrol yang sama di PC dan mobile: tiga aksi (Thrust, Belok Kiri, Belok Kanan).

| Platform | Input |
|---|---|
| PC | Thrust: `W` / Panah Atas / Spasi. Belok Kiri: `A` / Panah Kiri. Belok Kanan: `D` / Panah Kanan. Semua binding aktif bersamaan. Dapat diubah di Settings (Post-MVP) **[DECIDED]** |
| Mobile (landscape) | **Thrust** di pojok **kiri-bawah**; **Belok Kiri** dan **Belok Kanan** di pojok **kanan-bawah**, dijangkau ibu jari **[DECIDED]** |

Catatan wajib:
- **Multi-touch harus berfungsi**: Thrust (satu jempol) dan Belok (jempol lain) harus bisa ditekan bersamaan.
- Tombol touch cukup besar, tidak tertutup jari, dan tidak memicu zoom/scroll browser.
- Input pertama (tombol mana pun) memulai level dari state `Ready`.
- Satu input abstrak (`isThrusting`, `isTurningLeft`, `isTurningRight`) untuk semua platform, agar kontrol roket tidak peduli sumber input.
- **Rebinding (Post-MVP):** pemain bisa mengubah tombol PC di Settings; pengaturan disimpan di penyimpanan browser. Default dapat dikembalikan.

### 9.1 Control Safe Zone (Tombol Touch di Mobile) [DECIDED: pendekatan]

Masalah: di mobile, ibu jari dan tombol on-screen bisa menutupi bagian level. Penyelesaiannya ada di **desain level dan UI**, bukan di kamera (kamera yang mengikuti tidak mencegah jari menutupi layar).

Aturan:
- Tombol virtual hanya tampil saat **Control Scheme = Touch** (deteksi otomatis, lihat 9.6). Di desktop tidak tampil.
- Tombol di pojok **kiri-bawah** (Thrust) dan **kanan-bawah** (Belok Kiri + Belok Kanan), dihitung dari **safe area** layar (`Screen.safeArea`) agar tidak tertutup notch/gesture bar.
- Tombol **semi-transparan** (nilai awal sekitar 30–50% opacity) dengan indikator jelas saat ditekan, sehingga gameplay di belakangnya tetap terlihat.
- **Control Safe Zone** = area di sekitar ketiga tombol. Level designer **tidak boleh** menaruh elemen interaktif penting di sana: Box, Home Pad, Switch Pad, Pintu, Landing Zone, Start Pad. Terrain dan Level Boundary boleh.
- Nilai awal zona (untuk dituning lewat playtest di perangkat nyata): sekitar **20% lebar x 35% tinggi** untuk pojok kiri-bawah (satu tombol) dan sekitar **30% lebar x 35% tinggi** untuk pojok kanan-bawah (dua tombol). Ukuran dan opacity tombol harus berupa parameter, bukan hardcode.
- Di editor, sediakan **gizmo/overlay zona aman** di Scene view agar level designer bisa melihatnya saat membuat level.

### 9.2 UI di Luar Game (Menu)

Alur: `Bootstrap / MainMenu → Start (klik/tap untuk mulai) → Main Menu → Level Select → Gameplay (Scene Game)`.

- **Pemisahan Scene [DECIDED]:** UI menu utama berada di scene `MainMenu`, sedangkan gameplay berada di scene `Game` (atau `Gameplay`).
- **Transisi Scene [DECIDED]:**
  - Menekan **Play/Continue** di `MainMenuScreen` atau memilih salah satu ubin di `LevelSelectScreen` menaikkan event `OnLevelSelected`.
  - Komponen `SceneLoader` mendengarkan `OnLevelSelected`, menyimpan referensi level ke `GameSession`, lalu memuat scene gameplay (`Game`).
  - Dari layar jeda (`PauseMenuScreen`) atau layar menang (`WinScreen`), memilih tombol menu utama menaikkan event `OnMainMenuRequested`, di mana `SceneLoader` akan memuat kembali scene `MainMenu`.

| Layar | Isi | MVP? |
|---|---|---|
| **Start** | Layar klik/tap pertama. Membuka audio browser (audio baru bisa bunyi setelah interaksi) | Ya |
| **Main Menu** | Judul game, **Play/Continue** (lanjut ke level terbuka terakhir), Level Select, Settings | Ya |
| **Level Select** | Grid level (lihat 9.4) | Ya |
| **Settings** | Musik on/off dan SFX on/off. Post-MVP: slider volume, rebinding tombol PC, reset progress, toggle fullscreen | Ya (minimal) |
| **Peringatan rotasi** | Overlay "putar perangkat ke landscape" saat orientasi portrait di perangkat touch | Ya (web mobile) |
| **Credits** | Daftar kredit | Opsional |

### 9.3 UI Dalam Game

| Layar | Isi | MVP? |
|---|---|---|
| **HUD** | Nomor level, tombol **Pause**, tombol **Restart**; tombol touch di mobile (9.1). Opsional: indikator warna Box yang sedang dibawa **[ASSUMPTION]** | Ya |
| **Pause Menu** | Resume, Restart, Settings, Level Select / Main Menu | Ya |
| **Layar Win** | Next Level, Retry, Level Select. Muncul setelah jeda `winScreenDelaySeconds` (3.3) | Ya |
| **Lose** | **Tanpa layar penuh.** Restart otomatis cepat (≤ ~1 detik) dengan umpan balik singkat (efek hancur) | Ya |
| **Layar Tamat** | Ucapan selamat setelah level terakhir, tombol Main Menu | Opsional |

- Shortcut PC **[ASSUMPTION]**: `R` restart, `Esc` atau `P` pause. Dapat di-rebind di Post-MVP.
- Tombol HUD (Pause, Restart) diletakkan di **sudut atas**, jauh dari Control Safe Zone (9.1) yang berada di pojok bawah.

### 9.4 Level Select [DECIDED]

**Bentuk: grid ubin bernomor**, bukan daftar vertikal.

- **5 kolom x 3 baris = 15 level per halaman** pada layar referensi 1280 x 720. Ukuran awal ubin sekitar **140 x 140 px**, jarak sekitar **28 px**, margin sekitar **80 px**.
- **Status ubin:** terkunci (ikon gembok), terbuka, selesai (tanda centang). Status **tidak hanya dibedakan lewat warna**.
- **Halaman:** jika level > 15, gunakan **tombol panah halaman**, bukan scroll vertikal (scroll di web mobile atau iframe portal bisa bentrok dengan gestur halaman).
- **Navigasi:** klik/tap; panah + `Enter` di PC; `Esc` untuk kembali. Level terkunci tidak bisa dipilih (beri umpan balik kecil).
- Area sentuh setiap ubin sekitar **44 sampai 48 px atau lebih** pada ukuran layar HP.
- Tombol **Back** ke Main Menu; Main Menu punya **Continue** agar pemain tidak wajib membuka grid.
- **Mengapa grid:** layar landscape lebar, banyak level muat tanpa scroll, akses cepat ke level tertentu. Daftar vertikal lebih cocok untuk sedikit level dengan nama panjang, tetapi boros ruang di landscape dan butuh scroll.

### 9.5 Prinsip UX dan Teknis UI

- Restart ≤ ~1 detik; tidak ada teks panjang; level mengajar lewat desain.
- **UI memakai uGUI** (Canvas Screen Space Overlay) dengan **Canvas Scaler**: Scale With Screen Size, reference **1280 x 720**, mode **Expand** **[ASSUMPTION]**.
- **Multi-touch tombol kontrol wajib diuji di perangkat nyata** (Thrust dan Belok sekaligus).
- Hanya UI dengan **status yang dipakai**: tidak ada layar tambahan tanpa persetujuan (lihat AGENTS).
- Tampilan UI mengikuti gaya flat dan palet (`ART_GUIDELINES.md`); placeholder dulu.

### 9.6 Deteksi Platform dan Control Scheme [DECIDED: kebutuhan; ASSUMPTION: cara deteksi]

**Kebutuhan:** game mendeteksi otomatis apakah dimainkan di desktop atau browser mobile.

| Control Scheme | Kondisi | Perilaku |
|---|---|---|
| **Keyboard** (desktop) | Tidak ada tombol virtual | Petunjuk kontrol berupa nama tombol keyboard |
| **Touch** (mobile) | Tombol virtual **langsung muncul** | Petunjuk kontrol berupa sentuhan; peringatan rotasi aktif |

Dampak per Control Scheme:

| Elemen | Keyboard | Touch |
|---|---|---|
| Tombol virtual (9.1) | Sembunyi | Tampil |
| Peringatan rotasi (9.2) | Tidak ada | Tampil jika portrait |
| Rebinding tombol di Settings (Post-MVP) | Tampil | Sembunyi |
| Tutorial | Varian keyboard | Varian touch |

**Cara deteksi [ASSUMPTION]:** gabungan beberapa sinyal, bukan satu sinyal saja:
1. `Application.isMobilePlatform`. Dokumentasi Unity menyebut pada build web nilainya bisa `true` atau `false` menurut browser, dan **tidak selalu akurat** karena alasan privasi.
2. **Sinyal browser lewat plugin JavaScript** (`PlatformSignals.jslib`): pointer utama kasar (`pointer: coarse`), jumlah titik sentuh, dan user agent. Perhatikan **iPad** yang sering melapor sebagai desktop (Mac) sehingga perlu dideteksi lewat dukungan sentuh.
3. **Input aktual:** jika input sentuh pertama datang saat skema Keyboard → pindah ke Touch; jika tombol keyboard ditekan saat skema Touch → pindah ke Keyboard. Ini menangani laptop touchscreen dan tablet dengan keyboard.

Aturan awal: **Touch** jika (flag mobile Unity) atau (user agent mobile) atau (pointer kasar **dan** ada titik sentuh); selain itu **Keyboard**. Ditentukan sekali di awal (sebelum UI tampil) dan bisa berubah lewat sinyal input aktual.

**Pengujian:** Editor tidak punya browser mobile, jadi sediakan pengaturan paksa (`forcedControlScheme`) untuk uji di Editor. **Wajib diuji di perangkat mobile dan desktop nyata**, termasuk iPad dan laptop touchscreen.

**Tutorial [BELUM DIDEFINISIKAN]:** isi tutorial belum ditentukan. Satu-satunya syarat saat ini: konten tutorial **dipilih berdasarkan Control Scheme**. Detail menyusul; agent tidak boleh mengarang isinya.

---

## 10. Art, Audio, dan Feel

### 10.1 Art Style [DECIDED, OQ-8; direvisi v0.9.1]

Arah art, palet, tools (Krita, kanvas 1280 x 720), ukuran, dan alur aset dijelaskan di **`ART_GUIDELINES.md`**, yang **menggantikan** arah sebelumnya (pencil vector ala Doodle Jump di Figma). Ringkasnya: **flat minimal dengan tepi bersih** ala Conservation of Bass **[ASSUMPTION]**, Tip selalu pink menonjol.

### 10.2 Feel / Juice

- Partikel/api thruster saat tombol Thrust ditekan
- Nyala thruster **memudar** saat menang (tidak terputus mendadak)
- Landing Zone memberi umpan balik visual (mis. berdenyut) saat roket sedang bertumpu **[ASSUMPTION]**
- Efek hancur (coretan/ledakan doodle) dan screen shake ringan saat crash
- Efek kecil saat Box menempel, Switch aktif, Pintu terbuka
- Efek win

### 10.3 Audio

- Loop suara thruster, SFX crash, grab, switch, pintu, win, musik santai.
- **Web:** browser memblokir audio sebelum ada interaksi pengguna, jadi audio hanya mulai setelah tap/klik pertama (misalnya tombol Play).

### 10.4 Placeholder Art (Fase Saat Ini) [DECIDED]

Untuk sementara, **semua visual memakai placeholder berupa shape sederhana** bergaya flat color, tanpa aset final. Art final (10.1) baru dipasang di fase polish.

| Entitas | Placeholder |
|---|---|
| Roket | Badan persegi panjang + hidung segitiga di atas (hidung = **Tip**, diberi warna menonjol, misalnya merah) + satu persegi/segitiga kecil di bawah sebagai nyala thruster (muncul saat Thrust ditekan) |
| Platform / terrain | Gambar level placeholder: blok abu gelap dengan collider manual |
| Level Boundary | Warna lebih gelap dari platform |
| Start Pad | Persegi panjang pipih berwarna netral |
| Landing Zone | Persegi panjang hijau |
| Box | Persegi dengan warna sesuai `BoxColorDefinition` |
| Home Pad / Switch Pad | Persegi pipih berwarna sama dengan Box-nya; Switch Pad diberi penanda berbeda (misalnya lingkaran kecil di tengah) |
| Pintu | Persegi panjang tegak berwarna coklat; saat terbuka disembunyikan atau dibuat transparan |

Aturan:
- Pakai sprite bawaan Unity (2D > Sprites: Square, Triangle, Circle, dll) dan warna datar.
- **Tip harus selalu mudah dibedakan** dari bagian roket lain (warna menonjol), karena Tip adalah bahaya utama.
- Placeholder hanya hidup di child `Visual` (ARCHITECTURE 5.1), sehingga menggantinya dengan art final tidak mengubah logika.
- Simbol pembeda warna untuk aksesibilitas (3.5) belum wajib di placeholder; cukup warna.

---

## 11. Platform Web (Pertimbangan Teknis)

| Hal | Catatan |
|---|---|
| Target build | Unity **WebGL** |
| Ukuran build | Jaga kecil agar loading cepat di mobile: kompres tekstur, hindari aset berlebihan |
| Performa mobile | Unity WebGL di mobile browser didukung dengan batasan (memori, ukuran build). **Wajib dites di perangkat mobile nyata**, bukan hanya di PC. |
| Layout layar | **Landscape** **[DECIDED]**; Level Frame 16:9 (32 x 18 unit, referensi 1280 x 720 px); kamera orthographic statis yang menyesuaikan rasio layar lewat `LevelCameraFitter` (lihat 7.5); Control Safe Zone di 9.1 |
| Ukuran canvas web | Canvas mengisi container portal dan resolusi render mengikuti ukuran canvas (perilaku default Unity WebGL). Rasio non-16:9 ditangani kamera (7.5), bukan letterbox HTML **[ASSUMPTION]**. Cek persyaratan ukuran embed tiap portal tujuan. |
| Resolusi render | HP beresolusi tinggi merender sangat banyak piksel; pertimbangkan `devicePixelRatio` lebih rendah untuk performa mobile. Diputuskan lewat uji perangkat nyata **[ASSUMPTION]** |
| URP 2D | Hindari fitur berat (2D Lights, post-processing) kecuali sudah dites di mobile browser **[ASSUMPTION]** |
| Audio | Perlu interaksi pertama (lihat 10.3) |
| Input | Satu abstraksi untuk keyboard dan touch (lihat 9) |
| Penyimpanan | Hanya penyimpanan browser, bukan file sistem |
| Fisika | Gunakan fixed timestep dan hindari bergantung pada framerate agar perilaku konsisten di PC vs mobile |

---

## 12. Scope

### 12.1 MVP

- [ ] Kontrol roket tiga input (Thrust, Belok Kiri, Belok Kanan) sesuai 3.2 (keyboard + touch)
- [ ] Fisika roket dengan parameter yang bisa di-tuning
- [ ] State `Ready`: roket diam di Start Pad sampai input pertama
- [ ] Lose: Tip menyentuh benda solid (platform, batas level, pintu, Box), **kecuali Landing Zone**
- [ ] Win: roket berada di Area Pendaratan selama 0,2 detik (timer reset jika keluar); roket tidak dibekukan setelah menang
- [ ] Level tertutup dengan Level Boundary
- [ ] Puzzle dasar: Grab Point (otomatis) + Box tergantung berayun + pencocokan warna Box Pad + Switch Pad + Pintu
- [ ] Level authoring: gambar level penuh + collider manual (boundary dan platform), objek prefab berbagi satu sprite
- [ ] Tombol touch semi-transparan dengan Control Safe Zone (gizmo di editor)
- [ ] Restart cepat yang me-reset seluruh level
- [ ] Minimal 5-8 level dengan kurva kesulitan dasar (termasuk beberapa level puzzle box)
- [ ] Game state manager dan UI dasar (menu, win, pause)
- [ ] Build WebGL yang jalan di PC dan mobile browser
- [ ] Placeholder art berupa **shape sederhana** (lihat 10.4) dan SFX dasar

### 12.2 Post-MVP

- Moving obstacle, wind zone, gravity zone
- Beberapa Box/Switch/Pintu per level
- Bintang/skor berdasarkan jumlah percobaan
- Polish art (pencil style penuh) dan audio
- Level lebih banyak
- Rebinding tombol PC lewat Settings

### 12.3 Out of Scope

- Fuel, timer, atau mekanik survival
- Multiplayer
- Monetisasi / iklan
- Cerita/narasi panjang
- Kontrol selain tiga input utama (Thrust, Belok Kiri, Belok Kanan)

---

## 13. Rekomendasi Struktur Folder Unity [ASSUMPTION]

```
Assets/
├── _Project/
│   ├── Art/             (gambar level, sprite objek; lihat ART_GUIDELINES.md)
│   ├── Audio/
│   ├── Prefabs/
│   │   ├── Rocket/
│   │   └── LevelElements/   (Box, Switch, Door, Platform, LandingZone, Boundary)
│   ├── Scenes/
│   │   ├── Menu/
│   │   └── Levels/
│   ├── ScriptableObjects/
│   │   ├── RocketConfig/
│   │   └── LevelData/
│   ├── Scripts/
│   │   ├── Core/        (game state, level manager)
│   │   ├── Rocket/      (controller, tip detector, grabber)
│   │   ├── Level/       (landing zone, box, switch, door, boundary)
│   │   ├── Input/
│   │   └── UI/
│   └── UI/
└── Docs/
    ├── PROJECT_ROCKET_PRD.md   (dokumen ini)
    └── ARCHITECTURE.md         (akan dibuat)
```

---

## 14. Open Questions dan Keputusan

### Sudah diputuskan

| ID | Keputusan |
|---|---|
| OQ-1 | Win = roket berada di **Area Pendaratan** (trigger di sisi atas Landing Zone) **selama 0,2 detik** (direvisi v0.15). Sudut dan kecepatan tidak dicek; tidak ada syarat mendarat tegak. |
| OQ-2 | Lose = hanya Tip menyentuh benda solid **selain Landing Zone** (direvisi v0.11). Pemain bebas menggerakkan roket. |
| OQ-3 | *Digantikan v0.8:* mapping thruster per tombol tidak dipakai lagi (lihat OQ-16 dan 3.2). |
| OQ-4 | Batas level berbahaya bagi Tip. Level tertutup; tidak ada Kill Plane. |
| OQ-5 | Tidak ada fuel atau batas thrust. |
| OQ-6 | Roket diam di Start Pad sampai input pertama. |
| OQ-7 | Web (WebGL), PC dan mobile seamless, kontrol sederhana. |
| OQ-8 | Art style: lihat `ART_GUIDELINES.md` (flat minimal, Krita, 1280 x 720). Menggantikan arah pencil vector di Figma. |
| OQ-9 | Box diambil otomatis; lepas otomatis hanya saat menyentuh Box Pad **berwarna sama**; jika tidak, tetap tergantung sampai dikembalikan ke Home Pad. |
| OQ-10 | Pintu terbuka hanya selama Box berada di Switch Pad. |
| OQ-11 | Box menggantung dan berayun lewat joint. |
| OQ-12 | Orientasi **landscape**. |
| OQ-13 | Unity **6000.6.0f1**, **URP 2D**. |
| OQ-14 | Box yang lepas di pad **bisa diambil lagi**; Home Pad **terpisah** dari Switch Pad. |
| OQ-15 | Kamera **statis**, satu level per layar, untuk MVP. Masalah tombol touch diselesaikan lewat Control Safe Zone (9.1), bukan kamera follow. |
| OQ-16 | Kontrol diganti menjadi **tiga input**: Thrust (`W`/Panah Atas/Spasi), Belok Kiri (`A`/Panah Kiri), Belok Kanan (`D`/Panah Kanan); tombol PC dapat di-rebind di Settings (Post-MVP). Mobile: Thrust kiri-bawah, Belok kiri/kanan di kanan-bawah. Alasan: pendekatan dua tombol terlalu sulit dikontrol. |
| OQ-17 | Landing Zone = **Safe Zone**: Tip menyentuhnya tidak crash. **Roket tidak boleh membeku** setelah menang; berhenti lembut lewat peredaman bertahap. Alasan: roket yang berhenti kaku saat menyentuh Landing Zone terasa kurang enak. |
| OQ-18 | Win butuh **hold 0,2 detik** di Area Pendaratan (trigger collider di sisi atas platform Landing Zone); timer reset jika keluar, dengan toleransi singkat. Alasan: menyentuh sekilas terlalu mudah. |
| OQ-19 | **Deteksi platform otomatis:** desktop tanpa tombol virtual, mobile langsung menampilkan tombol virtual; tutorial menyesuaikan (isi tutorial belum didefinisikan). Lihat 9.6. |

### Masih terbuka

Tidak ada Open Question kritis yang tersisa untuk MVP. Hal yang mungkin dibahas nanti:

| Topik | Catatan |
|---|---|
| Kamera Follow | Hanya jika level kelak lebih besar dari satu layar; struktur `LevelData` sudah menyisakan ruang (7.3) |
| Jumlah Box/Switch/Pintu per level | Post-MVP; desain data harus mendukung banyak warna |
| Nilai tuning (thrust, joint, safe zone, opacity) | Ditentukan lewat playtest, termasuk di perangkat mobile nyata |
| Perilaku detail kontrol (4.1) | Asumsi: thrust searah hadap roket; belok bisa tanpa thrust; rotasi lewat kecepatan sudut target; menekan Belok saja memulai level. Dikonfirmasi lewat playtest; semua nilai di `RocketConfig` |

---

## 15. Glosarium

| Istilah | Arti |
|---|---|
| Thruster | Mesin dorong utama roket; menyala saat Thrust ditekan |
| Thrust | Aksi mendorong roket ke arah hadapnya |
| Belok (Turn) | Aksi memutar roket ke kiri atau kanan, terpisah dari Thrust |
| Tip | Ujung atas roket; collider detektor crash |
| Grab Point | Titik di bagian bawah roket untuk membawa Box |
| Box | Benda berwarna yang dibawa roket untuk mengaktifkan Switch Pad |
| Box Pad | Platform bertanda warna yang menerima Box berwarna sama |
| Home Pad | Pad tempat Box mulai (terpisah dari Switch Pad) |
| Control Safe Zone | Area di sekitar tombol touch yang tidak boleh berisi elemen interaktif penting |
| Level Art | Gambar level 1280 x 720 (dibuat di Krita) yang menjadi visual satu level; collision dibuat terpisah |
| Switch Pad (Switch) | Box Pad yang terhubung ke Pintu |
| Pintu | Rintangan yang terbuka hanya saat Switch Pad terisi Box yang cocok |
| Landing Zone (Safe Zone) | Platform solid + Area Pendaratan; roket harus berada di area 0,2 detik untuk menang; Tip menyentuh platformnya tidak crash |
| Area Pendaratan | Trigger collider di sisi atas platform Landing Zone yang mendeteksi hold |
| Control Scheme | Skema kontrol aktif: Keyboard atau Touch (terdeteksi otomatis, 9.6) |
| Level Boundary | Dinding pembatas level; berbahaya bagi Tip |
| Start Pad | Titik awal roket |
| MVP | Versi minimum yang bisa dimainkan end-to-end |

---

## 16. Changelog

| Versi | Tanggal | Perubahan |
|---|---|---|
| 0.1 | 2026-10-03 | Draft awal: gameplay inti, win/lose, sistem tingkat tinggi, scope MVP |
| 0.2 | 2026-10-03 | OQ-1 s/d OQ-3 diputuskan; Tilt/Fall Monitor dihapus |
| 0.3 | 2026-10-03 | Pemain bebas bergerak; Tip menyentuh apa pun (termasuk Landing Zone) = hancur; win = bagian selain Tip |
| 0.3.1 | 2026-10-03 | Kasus tepi: badan menyentuh Landing Zone dari samping tetap win |
| 0.4 | 2026-10-03 | OQ-4 s/d OQ-8 diputuskan (batas level berbahaya, tanpa fuel, mulai saat input pertama, target Web, art pencil vector). Ditambah mekanik Box + Switch + Pintu. Kill Plane dihapus (level tertutup). Ditambah bagian Platform Web. OQ baru: OQ-9 s/d OQ-13. |
| 0.5 | 2026-10-03 | OQ-9 s/d OQ-13 diputuskan (grab otomatis + pencocokan warna, pintu hanya saat Box di pad, Box berayun, landscape, Unity 6000.6.0f1 + URP 2D). Ditambah Box Pad/Home Pad/Switch Pad, alur level authoring SpriteShape (7.4). OQ baru: OQ-14, OQ-15. |
| 0.6 | 2026-10-03 | OQ-14 dan OQ-15 diputuskan: Box bisa diambil lagi (dengan aturan anti re-grab instan), Home Pad terpisah, kamera statis untuk MVP. Ditambah Control Safe Zone untuk tombol touch (9.1). Tidak ada Open Question kritis tersisa. |
| 0.7 | 2026-10-03 | Input PC: Panah dan A/D aktif bersamaan. Ditambah 10.4: placeholder art berupa shape sederhana. |
| 0.8 | 2026-10-03 | **Kontrol direvisi:** dari dua tombol (tiap tombol = satu thruster) menjadi tiga input terpisah: Thrust, Belok Kiri, Belok Kanan, karena skema lama terlalu sulit dikontrol. Rebinding PC di Settings (Post-MVP). Layout mobile: Thrust kiri-bawah, Belok kanan-bawah. Fisika (4.1), parameter (4.2), Safe Zone (9.1), level 1-4, placeholder roket disesuaikan. |
| 0.9 | 2026-10-03 | Ditambah 7.5 Level Frame dan Kamera (32 x 18 unit, referensi 1280 x 720 px, pusat di (0, 0)); catatan ukuran canvas web dan resolusi render di Bagian 11. |
| 0.9.1 | 2026-10-03 | Arah art dipindah ke `ART_GUIDELINES.md` (flat minimal, MediBang) menggantikan pencil vector/Figma. |
| 0.10 | 2026-10-03 | Alur level diganti: satu gambar penuh per level + collision manual (boundary dan platform saja); SpriteShape tidak dipakai. Objek berbagi satu sprite (tint untuk warna). |
| 0.11 | 2026-10-03 | **Landing Zone menjadi Safe Zone:** Tip menyentuhnya tidak lagi hancur; kontak apa pun langsung win; syarat mendarat tegak dihapus. Roket tidak dibekukan setelah menang. Prioritas simultan: win menang. |
| 0.12 | 2026-10-03 | Dikonfirmasi: masalahnya roket membeku kaku saat menyentuh Landing Zone. Perilaku setelah menang: physics tetap berjalan, peredaman bertahap (`winSettle*`), thruster memudar, layar win setelah jeda. |
| 0.13 | 2026-10-03 | Tool art diganti ke Krita. Bagian 1 dan 10.4 dibersihkan dari sisa arah lama (pencil vector/Figma). |
| 0.14 | 2026-10-03 | **Win butuh hold 0,2 detik** bertumpu di atas Landing Zone (reset jika lepas, toleransi singkat); Tip tetap aman di Landing Zone. **UI dilengkapi:** UI di luar game, UI dalam game, Level Select grid 5 x 3, Settings, peringatan rotasi, prinsip teknis UI (Bagian 9.2 sampai 9.5). Status level di Progression. |
| 0.15 | 2026-10-03 | **Hold di Landing Zone** didefinisikan ulang: roket harus berada di **Area Pendaratan** (trigger collider di sisi atas platform) selama 0,2 detik; `exitGraceSeconds` menggantikan parameter kontak. Level Select ditetapkan (DECIDED). **Ditambah 9.6:** deteksi platform dan Control Scheme (desktop tanpa tombol virtual, mobile menampilkan tombol virtual), tutorial menyesuaikan (isi belum didefinisikan). |