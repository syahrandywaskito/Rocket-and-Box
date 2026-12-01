# Project Rocket — PRD / GDD / System Design (v0.50)

> Dokumen ini adalah **sumber kebenaran tingkat tinggi** untuk Project Rocket.
> Ditujukan untuk developer dan AI agent yang bekerja di dalam repo ini.
> Arsitektur kode detail ada di `ARCHITECTURE.md`; arah visual dan ukuran aset ada di `ART_GUIDELINES.md`. Dokumen ini hanya mengatur **apa** yang dibuat.

---

## 0. Cara Membaca Dokumen Ini (untuk Agent)

- **[LOCKED]** / **[DECIDED]**: keputusan final. Jangan diubah tanpa persetujuan developer.
- **[ASSUMPTION]**: asumsi sementara. Boleh diikuti, tapi buat implementasi yang mudah diubah dan beri komentar di kode.
- **Open Questions** (Bagian 14): belum diputuskan. **Jangan menebak**; tanyakan ke developer.
- **Register Asumsi** (Bagian 14.2): daftar semua [ASSUMPTION] yang menunggu konfirmasi developer, lengkap dengan ID (A-01 dst.). Rujuk ID itu di komentar kode jika implementasi bergantung padanya.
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
| Dimensi | 2D side-view; di PC statis satu layar (`Overview` 32 x 18 unit), di Mobile memakai **Mobile Hybrid Camera** (Overview awal lalu zoom-in `6.8` & soft-follow) **[DECIDED]** |
| Platform target | **Web (Unity WebGL)**, jalan di PC dan mobile browser secara seamless **[DECIDED]** |
| Input | **Tiga kontrol**: Thrust (naik), Belok Kiri, Belok Kanan, di semua platform **[DECIDED]** |
| Art style | Flat minimal ala Conservation of Bass, **vektor di Figma** diekspor PNG; tile **360 x 360 px = 1 unit** (PPU 360); tanpa pixel art dan tanpa shader smoothing pixel-art (memakai shader URP 2D non-smoothing untuk efek visual & UI); lihat `ART_GUIDELINES.md` **[DECIDED]** |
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
Level dimulai (jika ada mekanik baru: pop-up tutorial, game dijeda sampai ditutup)
   → Roket muncul dengan efek pop (kecil ke besar) dan jatuh ke Start Pad; kontrol mati selama pop
   → Kontrol aktif; level berjalan (tidak ada state diam menunggu input)
   → (Level dengan puzzle) ambil Box → letakkan di Switch Pad → Pintu terbuka
   → Roket berada di Area Pendaratan (sisi atas Landing Zone) selama 0,2 detik → WIN
   → Roket mengendap lembut → transisi langsung ke level berikutnya (tanpa layar win)
   → Tip menyentuh benda solid → LOSE → restart instan (roket muncul lagi di Start Pad)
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
- Belok Kiri + Belok Kanan bersamaan saling meniadakan (roket tidak berputar) **[DECIDED]**.
- Tombol PC **dapat diubah pemain di Settings** (rebinding). Fitur UI-nya Post-MVP, tetapi arsitektur input harus mendukungnya sejak awal (ARCHITECTURE Bagian 2).
- Layout mobile dan Control Safe Zone: lihat Bagian 9.

Mengambil dan melepas Box **sepenuhnya otomatis**; tidak ada tombol tambahan untuk itu (lihat 3.5).

### 3.3 Win Condition [LOCKED, direvisi v0.17; disinkronkan v0.49]

> **Revisi v0.15 & Status Implementasi Aktual (`HEAD ba73e93c`):** Landing Zone terdiri dari **platform solid** (`LandingZone`) dan **Area Pendaratan** (`LandingArea`, trigger collider di sisi atasnya).
> - **Target desain:** bagian roket mana pun berada di Area Pendaratan selama `holdDurationSeconds` (0,2 detik) tanpa syarat sudut/kecepatan, dan Landing Zone adalah Safe Zone bagi Tip.
> - **Implementasi kode aktual (`LandingArea.CheckAllPartsInside()`):** mensyaratkan **seluruh 4 bagian roket** (`Rocket` body, `Tip`, `ThrusterLeft`, `ThrusterRight`) berada di dalam batas horizontal `LandingArea` **secara bersamaan**, **DAN** `ThrusterLeft` serta `ThrusterRight` wajib menapak (`IsTouching`) pada `platformCollider` (`LandingZone`), **DAN** mengembalikan `false` jika `Tip` menyentuh `platformCollider`.

Roket berhasil mencapai **Landing Zone** di posisi lain dari titik awal.

**Struktur Landing Zone:**
- **Platform solid** tempat roket mendarat.
- **Area Pendaratan:** trigger collider yang menempel di **sisi atas** platform. Lebarnya mengikuti platform; tinggi awal sekitar 1 unit di atas permukaan **[DECIDED: nilai awal]**, dituning. Area ini **tidak digambar di art**; di editor ditampilkan sebagai gizmo.

**Kriteria (Implementasi Aktual `LandingArea.cs`):** keempat bagian roket (`Rocket`, `Tip`, `ThrusterLeft`, `ThrusterRight`) berada **di dalam batas horizontal Area Pendaratan terus-menerus selama 0,2 detik**, dengan kedua thruster menapak `platformCollider` dan `Tip` tidak menyentuh `platformCollider`, lalu langsung **win**.

- Timer berjalan hanya saat syarat `CheckAllPartsInside()` terpenuhi. Jika roket **keluar** dari area atau thruster terangkat, timer **di-reset**. Toleransi singkat `exitGraceSeconds` (awal 0,05 detik) mencegah keluar-masuk sesaat mereset timer **[DECIDED: nilai awal]**.
- Menyentuh platform Landing Zone dari samping atau bawah tanpa memenuhi posisi di dalam `LandingArea` **tidak** mengisi timer.
- **Selama hold, kontrol dan physics berjalan normal** (tidak ada freeze). Pemain boleh terus bergerak.
- **Status Safe Zone Tip vs Implementasi Aktual:** Target desain menyatakan Tip menyentuh platform Landing Zone aman; namun pada implementasi aktual saat ini (`TipDetector.cs` & `Rocket.prefab` `hazardLayers = 32513`, serta `LandingArea.cs:191-194`), **Tip yang menyentuh `LandingZone` masih memicu crash/menggagalkan hold** (gap kode/config yang menunggu perbaikan Safe Zone). Tip menyentuh benda lain selama hold tetap **lose**.
- Tidak ada pengecekan angka sudut/kecepatan eksplisit, tetapi syarat kedua thruster menapak `platformCollider` secara alami menuntut pendaratan tegak pada kedua kaki thruster.
- `holdDurationSeconds`, `exitGraceSeconds`, dan `rocketBodyLayers` adalah serialized field di prefab `LandingZone`/`LandingArea`, dituning saat playtest.
- Umpan balik visual saat roket berada di area (misalnya Landing Zone berdenyut) sebagai penanda roket sudah berada di Landing Zone **[DECIDED]**.

**Perilaku setelah menang [DECIDED: tidak boleh freeze; tanpa layar win, v0.17]:** roket **tidak boleh berhenti kaku atau membeku**. Kontrol dimatikan, **physics tetap berjalan**, roket **berhenti dengan lembut** lewat peredaman bertahap (`RocketWinSettler`: drag naik halus selama `winSettleDurationSeconds`), nyala thruster **memudar**, dan efek scan holografik (`RocketScanEffect`) dimainkan. Setelah jeda `winTransitionDelaySeconds` (`1.35s`) terjadi **transisi langsung ke level berikutnya** (gaya Conservation of Bass), **tanpa layar win dan tanpa tombol**. Jika tidak ada level berikutnya, pemain kembali ke Level Select (OQ-26). Setelah win diputuskan, tabrakan Tip berikutnya diabaikan dan tidak bisa berubah menjadi lose (`OutcomeResolver`).

**Box tidak memicu win dan tidak mengisi timer.** Hanya bagian roket yang dihitung.

**Pintu:** jika level punya Pintu yang menghalangi jalan ke Landing Zone, pintu harus terbuka dulu. Ini terjadi alami karena pintu tertutup adalah rintangan solid; tidak perlu pengecekan win khusus untuk pintu.

### 3.4 Lose Condition [LOCKED]

**Prinsip:** pemain bebas menggerakkan roket sesukanya (miring, terbalik, berputar, menyeret badan di permukaan). Satu-satunya hal yang menghancurkan roket adalah **Tip (ujung atas roket) menyentuh benda solid berbahaya**:

- Platform dan rintangan statis (`Platform`)
- **Batas level (Level Boundary)** [DECIDED, OQ-4]
- Pintu yang tertutup (`Door`)
- **Box yang tidak dibawa roket** **[DECIDED]** (Box yang sedang dibawa tidak bertabrakan dengan roket, lihat 3.5)

**Status Pengecualian Safe Zone (`LandingZone` & `StartPad`):**
- **Target desain (`[DECIDED]`):** **Landing Zone** dan **Start Pad** dimaksudkan sebagai Safe Zone dan **bukan** benda bahaya bagi Tip (lihat 3.3).
- **Implementasi aktual (`HEAD 2d9e763`):** Pada `TipDetector.cs` (`hazardLayers = 32513`) dan `Rocket.prefab` (`m_Bits: 32513`), **Tip saat ini masih hancur jika menyentuh `LandingZone` (layer 10), `StartPad` (layer 14), `BoxSpawnPad`, maupun `SwitchPad`**. Hanya trigger `LandingArea` yang dikecualikan. Gap ini dicatat jujur agar tim mengetahui kondisi aktual kode.

Sebaliknya:
- Badan/bagian bawah roket menyentuh platform → tabrakan fisika biasa, tidak hancur.
- Roket miring parah atau terbalik selama Tip tidak menyentuh apa pun → tetap hidup.

Jatuh dan miring ke samping **bukan** kondisi lose terpisah. Keduanya hanya situasi yang bisa berujung pada Tip menyentuh sesuatu.

**Level harus tertutup (enclosed) [DECIDED].** Batas level berupa dinding solid di semua sisi (kiri, kanan, atas, bawah) yang bersifat berbahaya bagi Tip. Karena roket tidak bisa keluar dari level, **tidak ada Kill Plane atau pengecekan "jatuh keluar level"**.

### 3.5 Puzzle Box, Pad Warna, dan Pintu [DECIDED, diperbarui v0.32]

Di bagian bawah roket ada **Grab Point** yang mengambil **Box** secara otomatis. Box dan pad punya **warna**, dan warna menentukan kapan Box lepas.

**Sistem 4 Warna & Modulasi Hex + Tipe Universal `Any` [DECIDED v0.32/v0.40]:**
Game mendukung 4 jenis warna puzzle plus tipe universal `Any` lewat enum `BoxColorType`, `BoxColorDefinition`, dan `BoxColorPalette` (`Resources/BoxColorPalette.asset`):
- **Merah (`Red`):** `#FF2E8A` — Simbol: **Rectangle** (`BoxSymbol_Rectangle 1.png`)
- **Hijau (`Green`):** `#3CFFAE` — Simbol: **Triangle** (`BoxSymbol_Triangle 1.png`)
- **Biru (`Blue`):** `#759CEA` — Simbol: **Circle** (`BoxSymbol_Circle 1.png`)
- **Orange (`Orange`):** `#FFB49E` — Simbol: **Star** (`BoxSymbol_Star 1.png`)
- **Universal (`Any`):** `#FDF1FF` — Khusus pada `SwitchPad` agar menerima Box warna apa saja (tanpa simbol spesifik)

Warna diterapkan via modulasi `SpriteRenderer.color` pada base sprite netral Box (`BodyBox(1).png`) dan Pad (`SpawnPad.png`, `SwitchPad_F1 1.png`), sedangkan simbol aksesibilitas (`BoxSymbol` / `PadSymbol`) berganti sprite otomatis dari `BoxColorDefinition.SymbolSprite`. *(Catatan: `BoxColorVisualSet_Red.asset` masih berupa placeholder kosong yang tidak digunakan saat runtime.)*

**Alur dasar:**
1. Grab Point menyentuh Box → Box **otomatis menempel** dan **tergantung berayun** lewat joint (bukan menempel kaku).
2. Box **tetap tergantung** sampai ia menyentuh **Box Pad dengan warna yang sama** (atau `SwitchPad` bertipe `Any`).
3. Saat menyentuh Box Pad yang warnanya sama → Box **lepas otomatis** dan diam di atas pad.
4. Menyentuh platform biasa atau pad **warna lain** → tidak lepas; hanya tabrakan fisika biasa.
5. Jika Box dibawa kembali ke **Box Spawn Pad**-nya (tempat Box pertama kali berada), Box lepas dan kembali bisa diambil. Warna Box di atas Box Spawn Pad otomatis disinkronkan dengan warna Box Spawn Pad yang diatur via Inspector.
6. **Penyerapan Box Alami di Switch Pad [DECIDED v0.47]:** Saat Box berwarna cocok masuk area SwitchPad, roket otomatis melepas kargo dan box jatuh bebas secara fisik hingga menabrak platform solid pad (`OnCollisionEnter2D`/`OnCollisionStay2D`). Box memipih (*squash*) vertikal di posisi jatuhnya (skala X $1.48\times$, Y $0.10\times$) tanpa diseret ke tengah, lalu lenyap (*absorbed*) permanen disertai semburan spark terang cerah (tanpa siluet gelap).
7. **Sistem Indikator Cue Grid pada Switch Pad [DECIDED v0.47]:** Status jumlah kargo yang dibutuhkan dan telah diserap ditampilkan via deretan grid sprite Cue di atas pad (`Cue<Color>_Empty` dan `Cue<Color>_Fill`, skala 1.45, jarak 1.8). Setiap box berwarna cocok yang diserap mengubah sprite Cue dari Empty ke Fill secara berurutan.
8. **Transmisi Sinyal Kabel & Penundaan Terbukanya Pintu [DECIDED v0.47, disinkronkan v0.49]:** Saat kuota box terpenuhi (`depositedBoxCount >= requiredBoxCount`), Pintu tidak langsung terbuka seketika. Sinyal data dialirkan meluncur di sepanjang kabel `SwitchPadWire` (kecepatan default `6.8 unit/s`, durasi di-clamp `0.45s - 0.95s` di `SwitchPadWire.cs` & `SwitchPad.prefab`) memakai runner 3-layer cel-shaded (`TrailOutline` `#140A34`, `TrailCore` warna pad, `CelOutline`, `CelCore`, `CelHighlight`) dan percikan spark elektrik. Saat sinyal tiba di terminal Pintu disertai `WireArrivalBurst` dan jeda mikro `0.06s`, barulah Pintu terbuka permanen.

**Elemen:**

| Elemen | Perilaku |
|---|---|
| **Box** | Benda fisika (Rigidbody2D dinamis) dengan modulasi warna `BoxColorType` dan simbol aksesibilitas di child `BoxSymbol`. Saat dibawa, menggantung dari Grab Point lewat joint dan menambah beban roket. |
| **Grab Point** | Titik di bagian bawah roket; menempelkan Box saat bersentuhan. Bukan bagian Tip. |
| **Box Pad** | Platform bertanda warna (`BoxPadVisual`) yang menerima Box berwarna sama. Dua jenis: **Box Spawn Pad** dan **Switch Pad**. |
| **Box Spawn Pad** | Pad tempat Box mulai. **Terpisah dari Switch Pad** **[DECIDED]**. Hanya menerima Box-nya sendiri; **tidak** membuka Pintu. Warna `InitialBox` otomatis selaras dengan warna Box Spawn Pad. |
| **Switch Pad** | Box Pad yang terhubung ke Pintu dengan counter dinamis (`SwitchPadVisual`). Pintu terbuka saat jumlah Box berwarna cocok di atas pad mencapai `requiredBoxCount`. |
| **Pintu** | Rintangan solid. Terbuka hanya saat Switch Pad aktif. Saat tertutup, Tip yang menyentuhnya = hancur. |

**Aturan:**
- **Re-grab [DECIDED]:** setelah Box lepas di pad, Box **tidak bisa diambil lagi** selama jeda singkat `regrabCooldownSeconds` (nilai awal 0,5 detik, dituning). Tidak ada aturan "keluar dari kontak".
- Roket membawa **maksimal satu Box** pada satu waktu **[DECIDED]**.
- Box yang sedang dibawa **tidak bertabrakan sama sekali** dengan roket pembawanya (termasuk Tip dan badan), agar Box tidak mendorong atau menggoyang roket **[DECIDED v0.17]**.
- Aturan Tip × Box (hancur) hanya berlaku untuk Box yang **tidak** sedang dibawa roket tersebut.
- Badan roket tidak mengaktifkan Switch Pad; hanya Box yang cocok **[DECIDED]**.
- Pintu yang menutup saat roket berada di dalamnya diperlakukan sebagai tabrakan biasa; Tip menyentuh = lose **[DECIDED]**.
- **Jangan bergantung pada warna saja [DECIDED]:** setiap warna punya **simbol/bentuk** tambahan yang ikut digambar di sprite Box, Box Spawn Pad, dan Switch Pad (buta warna).
- **Joint Box [DECIDED arah: `SpringJoint2D`; parameter dituning]:** Box menggantung dengan **jarak dari Grab Point** dan terasa **memantul (bouncy)**. Parameter di `RocketConfig`: jarak diam, frequency, damping ratio.
- **Tali visual [DECIDED v0.19]:** saat Box dibawa, tampak **tali** dari Grab Point roket ke Box agar jelas bahwa Box tergantung. Tali bergerak seperti tali biasa (melengkung saat kendur, lurus saat tegang, mengayun mengikuti Box). Posisi ujung tali di roket **dapat dituning developer** (offset terhadap Grab Point). Panjang tali **mengikuti jarak** antara roket dan Box. Tali harus **ringan** untuk WebGL. Warna tali diatur developer. Tali **hanya visual**: tidak punya Rigidbody atau collider, tidak memengaruhi gerak roket atau Box, dan **tidak pernah memicu lose**. Physics Box tetap `SpringJoint2D`. Tali bisa tampak menembus platform jika Box tersangkut di baliknya (diterima untuk MVP).
- **Vertical slice:** satu rantai (1 Box → 1 Switch Pad → 1 Pintu), dengan Switch Pad memakai `requiredBoxCount` (awal 1). **Setelah slice:** Switch Pad butuh lebih dari satu Box; Switch Pad **menghitung** jumlah Box di atasnya dan Pintu terbuka saat jumlah ≥ `requiredBoxCount`. Desain data menyiapkan ini sejak sekarang; banyak warna juga didukung.

---

## 4. Mekanik Fisika (High Level)

### 4.1 Pendekatan Fisika Kontrol [DECIDED arah; nilai dituning lewat playtest]

**Rigidbody2D (Dynamic)** dengan dua tugas yang **terpisah**:

- **Thrust:** gaya dorong sepanjang sumbu atas lokal roket (arah hadap), diterapkan sebagai gaya murni di pusat massa sehingga **tidak menimbulkan torsi**. Besarnya `thrustForce`.
- **Belok:** memutar roket ke kiri/kanan, **terpisah dari Thrust**. Roket bisa berbelok kapan saja, termasuk tanpa Thrust (gaya lunar lander). Pada implementasi aktual (`RocketTurnMotor.cs`), rotasi digerakkan oleh **torsi murni `AddTorque(currentTurnDirection * config.TurnTorque)`** dengan peredaman sudut `angularDrag` dan pembatasan kecepatan sudut maksimum (`ClampAngularVelocity` memakai `maxAngularVelocityDegreesPerSecond`).

Hasilnya: arah gerak mengikuti arah hadap roket; roket yang miring lalu Thrust bergerak miring; momentum dan gravitasi tetap berlaku. Pemain mengontrol arah dengan tombol Belok.

### 4.2 Parameter yang Wajib Bisa Di-tuning

Semua parameter diekspos di `RocketConfig.asset` (atau langsung pada komponen `Rigidbody2D` terkait), **tidak boleh hardcoded**:

| Parameter (`RocketConfig.asset`) | Nilai Aktual & Fungsi |
|---|---|
| `thrustForce` | `22` — Besar gaya dorong utama |
| `turnTorque` | `4.5` — Kekuatan torsi putar roket saat Belok |
| `linearDrag` | `0.8` — Redaman gerak lurus |
| `angularDrag` | `5.5` — Redaman sudut rotasi roket |
| `maxAngularVelocityDegreesPerSecond` | `130` — Batas kecepatan sudut putar maksimum (derajat/detik) |
| `winSettleDurationSeconds`, `winSettleLinearDrag`, `winSettleAngularDrag` | `1.0s`, `3.5`, `9.0` — Peredaman bertahap setelah menang agar roket berhenti lembut, bukan membeku |
| `grabJointDistance`, `grabJointFrequency`, `grabJointDampingRatio` | `0.8`, `4.0`, `0.5` — Parameter `SpringJoint2D` Box: jarak diam, kekakuan, redaman ayunan |
| `spawnDurationSeconds` | `0.35s` — Durasi efek spawn roket; kontrol mati selama ini |
| `regrabCooldownSeconds` | `0.5s` — Jeda sebelum Box bisa diambil lagi setelah lepas di pad |
| `winTransitionDelaySeconds` | `1.35s` — Jeda dari win diputuskan sampai transisi level mulai |

*(Catatan: skala gravitasi roket dan massa Box diatur langsung pada properti `Rigidbody2D` di `Rocket.prefab` dan `Box.prefab`, bukan field di `RocketConfig`.)*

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
| **Box Pad** | Menerima Box dengan warna sama (Box Spawn Pad dan Switch Pad) |
| **Switch Pad** | Box Pad yang mengirim event aktif/nonaktif ke Pintu |
| **Door** | Terbuka hanya selama Switch Pad aktif |
| **Landing Zone** | Platform solid + Area Pendaratan (trigger di sisi atas); memicu win setelah roket berada di area selama 0,2 detik |
| **Level Boundary** | Dinding pembatas level; berbahaya bagi Tip |
| **Level Manager** | Memuat level, menempatkan roket di Start Pad, restart dan transisi |
| **Game State Manager** | Mengelola state game (lihat 5.2) |
| **UI** | Menu, HUD, tombol touch, pause, tutorial pop-up, transisi level |
| **Level Data** | Definisi level (lihat 7) |
| **Audio / VFX** | Thruster, ledakan, grab, pintu, win |

### 5.2 Game State

```
Loading → (ShowingTutorial) → Spawning → Playing → Won → transisi → level berikutnya
                                           ↘ Lost → (restart instan) → Spawning
                              Paused (dari Spawning atau Playing; kembali ke state asal)
```

- **ShowingTutorial [DECIDED konsep, A-33]:** hanya jika level memperkenalkan mekanik baru yang belum pernah dilihat. Game dijeda sampai pop-up ditutup (9.7).
- **Spawning [DECIDED, menggantikan `Ready`/OQ-6]:** roket muncul dengan efek pop (skala kecil ke besar) dan jatuh ke Start Pad. **Kontrol mati** selama `spawnDurationSeconds`; **physics tidak dibekukan** (tidak ada freeze). Setelah itu state → `Playing`. Level dianggap sudah dimulai sejak roket muncul.
- **Playing:** kontrol aktif.
- **Won [DECIDED: tidak freeze]:** roket **tidak dibekukan**; kontrol dimatikan, physics tetap berjalan, peredaman bertahap, lalu transisi langsung ke level berikutnya setelah `winTransitionDelaySeconds` (3.3). Tanpa layar win.
- **Lost:** efek hancur, jeda singkat, restart instan; roket muncul lagi lewat `Spawning`.
- **Paused [DECIDED, 9.8]:** hanya dari `Spawning` atau `Playing`. Semua berhenti (physics, animasi, partikel, tali, audio). Tidak bisa dari `Won`, `Lost`, `ShowingTutorial`, atau saat transisi level.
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

| Yang bersentuhan | Hasil (Desain vs Implementasi Aktual `HEAD ba73e93c`) |
|---|---|
| **Tip** × Platform / Level Boundary / Pintu tertutup / **Box yang tidak dibawa roket itu** | **LOSE** |
| **Tip** × Start Pad / Landing Zone / Box Pad | **Target desain [DECIDED v0.17]:** Aman bagi Tip. **Implementasi aktual:** `TipDetector.hazardLayers = 32513` masih memicu **LOSE** saat menyentuh `StartPad`, `LandingZone`, `BoxSpawnPad`, maupun `SwitchPad` (gap menunggu perbaikan). |
| **Box yang dibawa** × Roket (badan dan Tip) | Tidak bertabrakan sama sekali **[DECIDED v0.17]** |
| **Badan roket (non-Tip)** × Platform / Level Boundary / Pintu | Tabrakan fisika biasa |
| **Roket** × Area Pendaratan (`LandingArea`) | **Implementasi aktual (`LandingArea.CheckAllPartsInside()`):** keempat bagian (`Rocket`, `Tip`, `ThrusterLeft`, `ThrusterRight`) harus berada di dalam batas horizontal `LandingArea` + kedua thruster menapak `LandingZone` + `Tip` tidak menyentuh `LandingZone` selama `holdDurationSeconds` (`0.2s`) → **WIN** |
| **Box** × Landing Zone | Tidak ada efek |
| **Box** × Box Pad **warna sama** (atau `SwitchPad` `Any`) | Box lepas otomatis; jika Switch Pad, Box diserap → kirim sinyal via `SwitchPadWire` → Pintu terbuka |
| **Box** × Platform / Box Pad **warna lain** | Tabrakan biasa; Box tetap tergantung |
| **Badan roket** × Box Pad | Tidak ada efek **[DECIDED]** |
| **GrabPoint** × Box | Box menempel otomatis dan tergantung |

Aturan penting:
- Lose dan win hanya boleh terpicu **sekali** per percobaan; kejadian pertama yang berlaku.
- Win baru diputuskan **setelah hold selesai**. Jika Tip crash (ke platform dll.) terjadi **sebelum** hold selesai → **LOSE**. Jika crash dan hold selesai terjadi pada frame yang sama → **WIN menang** **[DECIDED]**. Setelah hasil diputuskan, laporan berikutnya diabaikan.
- Saat lose: hentikan kontrol, mainkan efek hancur, tunggu singkat, restart (lihat Pillar 4).

---

## 6. Elemen Level

| Elemen | MVP? | Cara dibuat | Deskripsi |
|---|---|---|---|
| Platform / terrain | Ya | Tilemap (`PlatformTilemap`) + collider otomatis | Benda solid; berbahaya bagi Tip |
| Level Boundary | Ya | Tilemap (`BoundaryTilemap`) + collider otomatis | Dinding tertutup di sekeliling level; berbahaya bagi Tip |
| Start Pad | Ya | Prefab (manual) | Titik muncul roket (efek pop lalu jatuh ke pad). *(Desain aman bagi Tip; implementasi aktual `TipDetector` masih memasukkannya ke `hazardLayers = 32513`)* |
| Landing Zone | Ya | Prefab (manual) | Platform solid + Area Pendaratan (trigger di sisi atas); titik tujuan |
| Box | Ya | Prefab (manual) | Benda yang dibawa roket; punya warna |
| Box Spawn Pad | Ya | Prefab (manual) | Tempat Box mulai; menerima Box-nya sendiri |
| Switch Pad | Ya | Prefab (manual) | Box Pad yang terhubung ke Pintu. Menghitung Box di atasnya (`requiredBoxCount`, awal 1) |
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
- **Kamera [DECIDED, diperbarui v0.49]:** pada **PC / Keyboard**, kamera **statis** (`Overview`, `Orthographic Size 9`, satu layar penuh 32 x 18 unit). Pada **Mobile / Touch**, **Mobile Hybrid Camera** sudah aktif di `LevelCameraFitter` (`enableMobileHybridCamera = true` di `Game.unity`): diawali `Overview`, lalu otomatis zoom-in (`mobileZoomOrthoSize = 6.8`) ke `FollowRocket` (soft-follow dengan dead zone `0.8 x 0.8` unit & clamping batas Level Frame) saat input pertama (`zoomOnFirstInput = true`).
- **Control Safe Zone:** jangan taruh elemen penting (Box, pad, Pintu, Landing Zone, Start Pad) di zona tombol touch (lihat 9.1). Terrain dan Level Boundary boleh berada di bawah zona itu.
- Hindari rute yang tidak sengaja memaksa Grab Point menyentuh Box di Switch Pad, kecuali itu memang bagian dari puzzle (Box bisa diambil lagi).

### 7.2 Kurva Level Awal (Draft)

| Level | Tujuan Pembelajaran |
|---|---|
| 1 | **Thrust dasar:** naik dan mengatur ketinggian, Landing Zone di atas |
| 2 | **Belok:** arahkan roket ke satu sisi |
| 3 | Belok ke sisi lain dan menghindari rintangan |
| 4 | Kontrol belok presisi, ruang sempit, Tip harus dijaga |
| 5–20 | Box di tempat sulit, rute lebih rumit, Tip-safe path *(catatan: di repo aktual `LevelData_05..20.asset` dan `Level_05..20.prefab` sudah terdaftar di Area 1 & Area 2, namun prefab-nya masih stub kosong hasil `Level_Template`)* |

### 7.3 Format Data Level [DECIDED]

Level dibuat sebagai Scene atau Prefab di Unity, dengan metadata (nama, nomor, urutan) di **ScriptableObject** (`LevelData`). Sediakan ruang di `LevelData` untuk mode kamera (default **Static**) agar mode **Follow** bisa ditambah kemudian tanpa mengubah struktur. Detail ditentukan di dokumen arsitektur.

Tambahan v0.17: `LevelData` juga memuat daftar `TutorialData` untuk mekanik baru yang diperkenalkan level itu (9.7). Area/tema environment belum ada di data; ditambahkan setelah area didefinisikan.

### 7.4 Alur Pembuatan Level (Level Authoring) [DECIDED; direvisi v0.23]

> **Revisi v0.23:** alur gambar manual satu kanvas penuh per level diganti memakai **Unity 2D Tilemap** di dalam prefab level. Alasan: authoring dan iterasi puzzle jauh lebih cepat langsung di Scene view, collision terbentuk otomatis tanpa trace manual, dan ukuran aset jauh lebih efisien untuk WebGL.

Setiap level dibangun menggunakan **Unity 2D Tilemap** (Grid **1 x 1 unit**; satu tile = 1 unit = **360 x 360 px** art vektor dari Figma, PPU 360; lihat `ART_GUIDELINES.md` Bagian 6) di dalam prefab level, dengan collision otomatis via **TilemapCollider2D** yang digabung menggunakan **CompositeCollider2D** (Geometry Type: Polygons / Outlines, Rigidbody2D: Static).

1. **Buat prefab level:** duplikat dari `Level_Template.prefab` atau buat via wizard `Tools > Project Rocket > Create Level from Template...`.
2. **Gambar platform & terrain:** gunakan Tile Palette pada GameObject `PlatformTilemap` (Layer `Platform`, dilengkapi `TilemapCollider2D` + `CompositeCollider2D`).
3. **Gambar batas level (Boundary):** gunakan Tile Palette pada GameObject `BoundaryTilemap` di sekeliling Level Frame 32 x 18 unit (Layer `Boundary`, dilengkapi `TilemapCollider2D` + `CompositeCollider2D`).
4. **Taruh objek interaktif:** letakkan prefab Start Pad, Landing Zone, Box, Box Spawn Pad, Switch Pad, dan Pintu sesuai rancangan puzzle. Box dan Pad menggunakan warna dari asset `BoxColorDefinition`. Tautkan `Door` ke `SwitchPad`.
5. **Buat data level:** buat asset `LevelData` baru (atau dibuatkan otomatis oleh wizard) dan masukkan ke `LevelCatalog`.

Catatan dan konsekuensi:
- `CompositeCollider2D` wajib dipakai pada Tilemap collider untuk mencegah roket tersangkut di sambungan antar tile (*ghost vertices* / *snagging*).
- `Rigidbody2D` pada roket tetap memakai **Collision Detection: Continuous**.
- Semua tile dan objek level harus berada di dalam batas Level Frame 32 x 18 unit dan tidak menutupi Control Safe Zone (9.1).
- Tile dipakai ulang di semua level, jadi **tidak ada gambar level penuh per level**. SpriteShape, pixel art, dan shader smoothing tidak dipakai.
- Sisi tile yang menyambung harus terisi penuh sampai tepi tile agar tidak ada garis celah (`ART_GUIDELINES.md` 4.4).

### 7.5 Level Frame dan Kamera [DECIDED: ukuran dan perilaku fit (opsi B)]

Masalah yang diselesaikan: level digambar di Prefab Mode tanpa acuan kamera, sehingga sulit menentukan posisi tengah. Solusinya satu **Level Frame** yang menjadi acuan tunggal untuk kamera dan semua level.

| Item | Nilai |
|---|---|
| Rasio | 16:9 |
| Resolusi referensi layar | **1280 x 720 px** [DECIDED]; hanya acuan layar dan UI (Canvas Scaler, ukuran Game view), **bukan ukuran aset** |
| Ukuran di dunia game | **32 x 18 unit** (pada layar referensi 720p, 1 unit tampil sekitar 40 piksel layar) |
| Ukuran art | 1 tile = 1 unit = **360 x 360 px** (PPU 360) |
| Titik pusat | (0, 0) = pusat frame = pusat kamera |
| Kamera | Orthographic, `Orthographic Size` **9**, posisi (0, 0, -10) |
| `LevelRoot` di scene Gameplay | Selalu di (0, 0, 0) |

Aturan:
- **Semua isi level berada di dalam frame**, dan Level Boundary tepat di tepi frame.
- **Kamera menyesuaikan layar, bukan sebaliknya:** seluruh frame selalu terlihat penuh di rasio layar apa pun. Layar lebih lebar menambah ruang di kiri-kanan, layar lebih sempit menambah ruang di atas-bawah. Area tambahan itu hanya background, jadi **background harus cukup besar**. Warna latar area tambahan itu **mengikuti warna area (tema) level tersebut** [DECIDED v0.17]; sebelum area didefinisikan, pakai satu warna latar default. Di HP lebar, tombol touch boleh duduk di area tambahan.
- **Art dari Figma:** tile 360 x 360 px dengan **Pixels Per Unit = 360** agar tepat 1 unit (lihat `ART_GUIDELINES.md`). Level tidak digambar sebagai satu kanvas.
- **Bantuan saat menggambar level:** gizmo frame di Scene view (juga di Prefab Mode), Game view diatur ke 1280 x 720, dan Grid and Snap 0.5 atau 1 unit.
- **Control Safe Zone** dalam unit pada frame ini: sekitar 6,4 x 6,3 unit (kiri-bawah, Thrust) dan 9,6 x 6,3 unit (kanan-bawah, Belok).
- Ukuran frame **dikunci sebelum banyak level dibuat**. Mengubahnya berarti menyusun ulang semua level (ukuran tile art tidak ikut berubah).
- Pada **Mobile / Touch**, mode **Mobile Hybrid Camera** (Overview → Zoom-In `6.8` → Soft-Follow clamped dalam Level Frame) sudah terpasang di `LevelCameraFitter.cs` & `LevelCameraMath.cs` (PC tetap `Overview` statis `Orthographic Size 9`).

---

## 8. Progression

- Level linear; level berikutnya terbuka setelah level sebelumnya selesai.
- Status level: **Terkunci**, **Terbuka**, **Selesai**; ditampilkan di Level Select (9.4).
- Progress disimpan lokal sederhana (level tertinggi yang terbuka). Di WebGL, simpan lewat mekanisme yang didukung browser (misalnya PlayerPrefs, yang di WebGL disimpan di penyimpanan browser); jangan bergantung pada akses file sistem.
- Post-MVP: bintang/skor berdasarkan jumlah percobaan (bukan waktu).

### 8.1 Save System [DECIDED: konsep; detail: A-51 s/d A-54]

- **Yang disimpan:** progress level (level tertinggi yang selesai), tutorial yang sudah dilihat, dan volume Musik/SFX. Tidak ada data lain.
- **Kapan disimpan:** segera saat level selesai (sebelum transisi ke level berikutnya), saat tutorial ditutup, dan untuk volume: **aktual saat ini** langsung disimpan pada setiap event `onValueChanged` (`SettingsScreen` + `SaveService` memanggil `PlayerPrefs.Save()`), dengan *debounce-on-release* (simpan saat slider volume dilepas) sebagai optimasi target (`A-52`).
- **Tombol utama di Main Menu:** berlabel **Play** jika belum ada level yang selesai, dan berubah menjadi **Continue** setelah minimal satu level selesai dan tersimpan. **Continue** memuat level berikutnya yang terbuka; jika semua level sudah selesai, membuka Level Select.
- **Data rusak atau tidak dikenal:** game memakai data awal (progress nol) tanpa error.
- Reset progress ada di Post-MVP (Settings, 9.2).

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
- Kontrol aktif setelah efek spawn roket selesai (state `Playing`). Tidak ada state menunggu input pertama.
- Satu input abstrak (`isThrusting`, `isTurningLeft`, `isTurningRight`) untuk semua platform, agar kontrol roket tidak peduli sumber input.
- **Rebinding (Post-MVP):** pemain bisa mengubah tombol PC di Settings; pengaturan disimpan di penyimpanan browser. Default dapat dikembalikan.

### 9.1 Control Safe Zone (Tombol Touch di Mobile) [DECIDED: pendekatan]

Masalah: di mobile, ibu jari dan tombol on-screen bisa menutupi bagian level. Penyelesaiannya ada di **desain level dan UI**, bukan di kamera (kamera yang mengikuti tidak mencegah jari menutupi layar).

Aturan:
- Tombol virtual hanya tampil saat **Control Scheme = Touch** (deteksi otomatis, lihat 9.6). Di desktop tidak tampil.
- Tombol di pojok **kiri-bawah** (Thrust) dan **kanan-bawah** (Belok Kiri + Belok Kanan), dihitung dari **safe area** layar (`Screen.safeArea`) agar tidak tertutup notch/gesture bar.
- Tombol **semi-transparan** (nilai awal sekitar 30–50% opacity) dengan indikator jelas saat ditekan, sehingga gameplay di belakangnya tetap terlihat.
- **Control Safe Zone** = area di sekitar ketiga tombol. Level designer **tidak boleh** menaruh elemen interaktif penting di sana: Box, Box Spawn Pad, Switch Pad, Pintu, Landing Zone, Start Pad. Terrain dan Level Boundary boleh.
- Nilai awal zona (untuk dituning lewat playtest di perangkat nyata): sekitar **20% lebar x 35% tinggi** untuk pojok kiri-bawah (satu tombol) dan sekitar **30% lebar x 35% tinggi** untuk pojok kanan-bawah (dua tombol). Ukuran dan opacity tombol harus berupa parameter, bukan hardcode.
- Di editor, sediakan **gizmo/overlay zona aman** di Scene view agar level designer bisa melihatnya saat membuat level.

### 9.2 UI di Luar Game (Menu)

Alur: `Bootstrap / MainMenu → Main Menu → Level Select → Gameplay (Scene Game)`. (Layar `Start` dihapus agar pemain langsung masuk ke `Main Menu` tanpa aksi klik berlapis di awal).

- **Pemisahan Scene [DECIDED]:** UI menu utama berada di scene `MainMenu`, sedangkan gameplay berada di scene `Game` (atau `Gameplay`).
- **Transisi Scene (`MainMenu` ⇄ `Game`) [DECIDED v0.28]:**
  - Menekan **Play/Continue** di `MainMenuScreen` atau memilih salah satu ubin di `LevelSelectScreen` menaikkan event `OnLevelSelected`.
  - Dari layar jeda (`PauseMenuScreen`), tombol **Level Select** (atau tamatnya level terakhir) menaikkan event `OnLevelSelectRequested`.
  - Perpindahan antar scene (`MainMenu` → `Game` maupun `Game` → `MainMenu`) menggunakan **Transisi Antar Scene khusus** yang terpisah dari transisi antar level:
    - **Arah sapuan:** **Kiri ke Kanan** (tirai masuk dari tepi kiri menutup seluruh viewport → `SceneLoader` memuat scene tujuan saat layar tertutup penuh → tirai melanjutkan gerak keluar ke tepi kanan membuka scene baru) **[DECIDED]**.
    - **Visual:** Menggunakan satu panel tirai solid dengan slot `Transition Sprite` (`1280x720`) agar siap diganti asset khusus kapan saja **[DECIDED]**.
    - **Juice (12 Prinsip Animasi) [DECIDED OQ-35]:** Menggabungkan *Slow In & Slow Out* (*Ease-In-Out Cubic* saat menutup, *Ease-Out Cubic* saat membuka) dan *Anticipation* singkat di tepi kiri.

| Layar | Isi | MVP? |
|---|---|---|
| **Main Menu** | Judul game, tombol utama **Play** (belum ada level selesai) atau **Continue** (sudah ada, lanjut ke level terbuka berikutnya; lihat 8.1), Level Select, Settings | Ya |
| **Level Select** | Grid level (lihat 9.4) | Ya |
| **Settings** | **Slider Musik** dan **slider SFX** (volume), tampilan sederhana tanpa pengaturan visual. Post-MVP: rebinding tombol PC, reset progress, toggle fullscreen | Ya (minimal) |
| **Peringatan rotasi** | Overlay "putar perangkat ke landscape" saat orientasi portrait di perangkat touch | Ya (web mobile) |
| **Transisi Antar Scene** | Sapuan (wipe) tirai dari **kiri ke kanan** khusus saat berpindah `MainMenu` ⇄ `Game` (mendukung slot sprite `1280x720`) | Ya |
| **Transisi Antar Menu** | Sapuan tirai `#140A34` dari **bawah ke atas** (`MenuWipeTransition`) saat berpindah `MainMenu` ⇄ `LevelSelect` | Ya |
| **Credits** | Daftar kredit | Opsional |

### 9.3 UI Dalam Game

| Layar | Isi | MVP? |
|---|---|---|
| **HUD** | Nomor level, tombol **Pause**, tombol **Restart**; tombol touch di mobile (9.1). **Tanpa indikator tambahan** (HUD sengaja minimal) **[DECIDED]** | Ya |
| **Pause Menu** | Resume, Restart, Settings, Level Select (tanpa tombol Main Menu). Lihat 9.8 | Ya |
| **Transisi Antar Level** | Efek **Cutout (lubang transparan mengikuti siluet roket)** yang berpusat pada posisi roket di `LandingZone` (mengecil membingkai roket ~0,65 dtk, tahan *hold framing* ~0,30 dtk, lalu menutup `#140A34` penuh ~0,35 dtk), dan membuka kembali ~0,75 dtk dari posisi roket baru di `StartPad` **[DECIDED OQ-36 s/d OQ-38]** | Ya |
| **Tutorial Pop-up** | Muncul hanya saat ada mekanik baru; lihat 9.7 | Ya (struktur) |
| **Lose** | **Tanpa layar penuh.** Restart otomatis cepat (≤ ~1 detik) dengan umpan balik singkat (efek hancur) | Ya |
| **Setelah level terakhir** | Kembali ke Level Select memakai **Transisi Antar Scene** (wipe kiri-ke-kanan) sebagai penanda seluruh level telah tamat **[DECIDED OQ-26, OQ-39]** | Ya |

- Shortcut PC **[DECIDED]**: `R` restart, `P` toggle pause/resume, `Esc` menutup lapisan UI teratas (9.8). Dapat di-rebind di Post-MVP.
- Tombol HUD (Pause, Restart) diletakkan di **sudut atas**, jauh dari Control Safe Zone (9.1) yang berada di pojok bawah.

### 9.4 Level Select & Area Select Terpadu [DECIDED v0.38]

**Bentuk: Layar tunggal terpadu (`LevelSelectScreen`) berisi grid ubin bernomor per Area dengan tema visual modular.**

- **Struktur Berbasis Area:** Setiap Area memiliki **10 level**. Ditampilkan dalam grid **5 kolom x 2 baris** (10 ubin per Area).
- **Penomoran Ubin Level [DECIDED v0.38]:** Menggunakan nomor urut polos **`1, 2, 3, 4, 5... 10`** di setiap area (bukan format `1-1`).
- **Tiga State Visual Ubin Level (`LevelTileView`) [DECIDED v0.38]:**
  - **Completed (Level Selesai):** Sprite tombol `PlayButton_Solid.png` + ikon bintang `LevelCompletedStar.png` di sudut kanan bawah dengan shader highlight sapuan diagonal GPU (`UISpriteHighlight.shader`).
  - **Unlocked (Level Terbuka):** Sprite tombol `OtherButton_Solid.png` + teks nomor berwarna gelap `#140A34`.
  - **Locked (Level Terkunci):** Sprite tombol abu-abu `DisabledButton_Solid.png` + ikon gembok `LeveLockIcon.png` di tengah; teks angka disembunyikan.
- **Bingkai Frame:** Menggunakan bingkai 9-slice `SelectLevelFrame.png`.
- **Tema Visual Modular per Area (`AreaData`) [DECIDED v0.38]:**
  - Setiap Area dapat mengonfigurasi sprite background (`areaBackgroundSprite`), sprite planet (`planetSprite`), dan skema warna partikel latar (`backgroundParticleColors`: minimal 1, maksimal 3 warna).
  - Saat ini terdapat 2 Area di `LevelCatalog.asset`: **Area 1 (`PURPLEOUS`, `LevelData_01..10`)** memakai `Planet One Background.png`, `PlanetOne.png`, warna partikel `#F386FF`, `#A251D5`, `#4D339C`; **Area 2 (`AREA 2`, `LevelData_11..20`)** memakai sprite placeholder yang sama dengan gradasi partikel biru (`#56CCF2`, `#2F80ED`, `#1B2A4A`).
- **Dekorasi dan Animasi UI [DECIDED v0.38]:**
  - **Partikel Bintang (`StarParticles`):** Melayang acak di latar belakang dengan gradien 3 warna modular area aktif (`sortingOrder = 0`).
  - **Planet:** Berotasi konstan terus-menerus (`UIRotator`, kecepatan `-15 deg/s`, unscaled time).
  - **Roket (`SelectLevelRocket`):** Melayang naik-turun (`UIFloatingBobber`, amplitudo 10 px, frekuensi 1,8 Hz) dengan semburan api partikel thruster flat cel-shaded di belakang bodi roket (`sortingOrder = 3` di depan partikel `sortingOrder = 2`).
- **Syarat Buka Area Berikutnya:** Menyelesaikan **minimal 8 level** di area saat ini. Dua level sisanya (level 9 dan 10) bersifat **opsional/bonus**.
- **Navigasi Area (Pager — `LevelSelectPager.cs`):**
  - Menampilkan nama area aktif (contoh: `PURPLEOUS`, `AREA 2`).
  - Tombol **Prev Area (<)**: Muncul saat berada di Area > 1 untuk kembali ke area sebelumnya.
  - Tombol **Next Area (>)**: **Selalu ditampilkan** selama masih ada area berikutnya (`nextButton.gameObject.SetActive(hasNextArea)`); berstatus **terkunci** (ikon gembok & `interactable = false`) bila level selesai di area saat ini `< 8`, dan berubah **terbuka/aktif** setelah `>= 8` level selesai.
- **Status Ubin:** Terkunci (ikon gembok), Terbuka, Selesai (ikon bintang `LevelCompletedStar`). Level 1 area terbuka otomatis jika area terbuka; level berikutnya terbuka jika level sebelumnya selesai.
- **Alur Selesai Level Terakhir:** Menamatkan level terakhir di suatu area membawa pemain kembali ke layar Area/Level Select dengan area berikutnya terbuka.
- **Navigasi:** Klik/tap; panah + Enter di PC; tombol **Back** ke Main Menu.

### 9.5 Prinsip UX dan Teknis UI

- Restart ≤ ~1 detik; tidak ada teks panjang; level mengajar lewat desain.
- **UI memakai uGUI** dengan **Canvas Scaler**: Scale With Screen Size, reference **1280 x 720**, mode **Expand** **[DECIDED]**: `Game.unity` (`UICanvas`) memakai `ScreenSpaceOverlay`, `MainMenu.unity` (`UICanvas`) memakai **`ScreenSpaceCamera`** (agar elemen UI terintegrasi dengan partikel/roket menu), sedangkan `SceneTransitionSystem` persisten di kedua scene memakai `ScreenSpaceOverlay` (`1920 x 1080`, `MatchWidthOrHeight = 0.5`).
- **Tipografi Seragam [DECIDED v0.37]:** Seluruh font teks UI dan scene menggunakan font vektor konsisten FredokaOne-Regular SDF.
- **Juice Tombol Menu (MenuButtonJuice) [DECIDED v0.37]:** Tombol Main Menu (Play, Levels, Settings) merespon interaksi dengan efek ditekan turun (offset Y) + scale down, serta hover scale up + tilt rotasi acak halus.
- **Popup Settings Terpadu (SettingsScreen) [DECIDED v0.37]:** Settings berupa modal popup di tengah layar dengan background dimmer gelap dan animasi popout (buka/tutup), slider volume berkendali tactile (SliderKnobJuice, knop pink lingkaran #FF2E8A, bar pill rounded #140A34).
- **Multi-touch tombol kontrol wajib diuji di perangkat nyata** (Thrust dan Belok sekaligus).
- Hanya UI dengan **status yang dipakai**: tidak ada layar tambahan tanpa persetujuan (lihat AGENTS).
- Tampilan UI mengikuti gaya flat dan palet (`ART_GUIDELINES.md`); placeholder dulu.

### 9.6 Deteksi Platform dan Control Scheme [DECIDED]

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

**Cara deteksi [DECIDED]:** gabungan beberapa sinyal, bukan satu sinyal saja:
1. `Application.isMobilePlatform`. Dokumentasi Unity menyebut pada build web nilainya bisa `true` atau `false` menurut browser, dan **tidak selalu akurat** karena alasan privasi.
2. **Sinyal browser lewat plugin JavaScript** (`PlatformSignals.jslib`): pointer utama kasar (`pointer: coarse`), jumlah titik sentuh, dan user agent. Perhatikan **iPad** yang sering melapor sebagai desktop (Mac) sehingga perlu dideteksi lewat dukungan sentuh.
3. **Input aktual:** jika input sentuh pertama datang saat skema Keyboard → pindah ke Touch; jika **tombol keyboard** ditekan saat skema Touch → pindah ke Keyboard (hanya penekanan tombol keyboard, **bukan** gerakan mouse) **[DECIDED]**. Ini menangani laptop touchscreen dan tablet dengan keyboard.

Aturan awal: **Touch** jika (flag mobile Unity) atau (user agent mobile) atau (pointer kasar **dan** ada titik sentuh); selain itu **Keyboard**. Ditentukan sekali di awal (sebelum UI tampil) dan bisa berubah lewat sinyal input aktual.

**Pengujian:** Editor tidak punya browser mobile, jadi sediakan pengaturan paksa (`forcedControlScheme`) untuk uji di Editor. **Wajib diuji di perangkat mobile dan desktop nyata**, termasuk iPad dan laptop touchscreen.

**Tutorial:** konten dipilih berdasarkan Control Scheme. Konsep dan struktur ada di 9.7.

### 9.7 Tutorial Pop-up [DECIDED; detail: A-33 s/d A-35]

- **Bentuk:** jendela pop-up di tengah layar dengan frame dialog panel 9-sliced `MainMenuButtonFrame_Solid.png` berukuran diperlebar **860 x 520 px**.
- **Struktur Konten:**
  - **Animasi/Ilustrasi:** di area atas panel, memutar urutan sprite sequence per frame (`animationFrames`): **Tutorial 1** (`Tutorial_BasicControls.asset` di Level 1) memuat 9 frame `Tutorial_1_F1.png` s/d `Tutorial_1_F9.png` pada **`3 FPS`**, sedangkan **Tutorial 2** (`Tutorial_CargoBox.asset` di Level 4) memuat 14 frame `Tutorial_2_F1.png` s/d `Tutorial_2_F14.png` pada **`6 FPS`** (atau animasi transform engine berulang). Komponen tampilan (`animationDisplay`) otomatis diaktifkan dan langsung menampilkan frame pertama saat animasi diputar, serta dinonaktifkan dan dikosongkan (`null`) jika tidak ada frame animasi atau saat popup ditutup.
  - **Jarak Antar Elemen:** padding vertikal sebesar **20 px** antara ilustrasi dan teks deskripsi di bawahnya.
  - **Deskripsi & Lokalisasi:** Seluruh isi teks tutorial dilokalisasi ke **Bahasa Inggris (English)**. Frasa tindakan, kontrol, atau objek krusial (seperti *Landing Zone*, *Tip*, *Thrust*, *Steer*, *Box*, *Switch Pad*, *Door*) ditonjolkan lewat highlight TextMeshPro warna merah/magenta roket (`#FF2E8A`) via tag `<color=#FF2E8A>`.
  - **Integrasi Ikon Tombol PC:** Simbol kontrol tombol keyboard (`W`, `A`, `D`, tombol Panah Atas/Kiri/Kanan) ditampilkan dalam bentuk grafis ikon tombol presisi melalui TMPro Sprite Asset (`PCButtonIcons_Atlas.asset` via tag `<sprite name="IconButton_W">`, dsb.).
  - **Varian Touch:** Menampilkan panduan kontrol sentuh roket (`[Left Button]`, `[Right Buttons]`) dengan konsistensi penekanan highlight warna.
  - **Tombol Konfirmasi (Continue):** Menggunakan sprite `PlayButton_Solid.png` berukuran **280 x 78 px** dengan font TextMeshPro ukuran **30 px** (label "Continue"), dilengkapi komponen `MenuButtonJuice` (efek hover scale up 1.05x dan random tilt miring 2.5 derajat seperti tombol UI lainnya, serta scale down 0.95x saat ditekan).
- **Animasi Transisi Jendela [DECIDED v0.41]:**
  - **Pop-In:** Animasi pembukaan jendela dengan overshoot (`popInOvershoot = 1.12x`, `popInDuration = 0.32s`).
  - **Pop-Out:** Animasi penutupan jendela dengan *anticipation* singkat (`1.06x`) sebelum mengecil (`popOutDuration = 0.22s`).
  - Transisi dijalankan berbasis *unscaled time* (`Time.unscaledDeltaTime`) di `TutorialPopupScreen.cs` agar tetap berjalan responsif dan mulus saat game dijeda (`timeScale = 0`).
- **Kapan muncul:** hanya saat level memperkenalkan **mekanik baru**. Level tanpa mekanik baru tidak menampilkan pop-up. Status "sudah dilihat" disimpan per mekanik.
- **Game dijeda** selama pop-up tampil.
- **Animasi:** utamanya **urutan sprite per frame** yang diputar berulang (`Tutorial 1`: 9 frame `Tutorial_1_F1..F9.png` di `Assets/_Project/Art/Tutorial/Tutorial 1` pada **`3 FPS`**; `Tutorial 2`: 14 frame `Tutorial_2_F1..F14.png` di `Assets/_Project/Art/Tutorial/Tutorial 2` pada **`6 FPS`**). Jika tidak memungkinkan, pakai **animasi transformasi di engine**. Sistem mendukung **kedua mode** sejak awal. Unity tidak memutar file GIF langsung.
- **Menyesuaikan perangkat (`ControlScheme`):** Keyboard menampilkan **huruf tombol**; Touch menampilkan **ikon** tombol Thrust, Belok Kiri, dan Belok Kanan.
- **Navigasi & Menutup:** Keyboard memakai tombol `Enter` (termasuk Numpad Enter) atau `Esc` (didukung `InputIgnoreGraceSeconds = 0.25s`, sesuai `A-34` dan `TutorialPopupScreen.CheckKeyboardDismiss()`, tanpa tombol `Space`). Touch memakai tombol **Continue** di bawah teks. Pada Web PC, terintegrasi penuh dengan `WebPCNavigationFocusDetector` dan `ScreenRouter`: saat pop-up tutorial aktif terbuka, `IsGameplayHudActive` bernilai `false` sehingga input navigasi keyboard langsung memberikan fokus seleksi pada tombol Continue (`FocusDefaultSelectable`), sedangkan pergerakan kursor mouse (>= 1px) langsung membersihkan fokus agar kontrol navigasi dialihkan secara intuitif ke kursor mouse.
- **Status Mekanik:** Status "sudah dilihat" disimpan di `SaveService` (`TutorialData`). Konten tutorial dasar (kontrol roket `Tutorial_BasicControls` dan mekanisme cargo box `Tutorial_CargoBox`) telah ditulis dan terintegrasi penuh.

### 9.8 Pause [DECIDED; detail: A-44 s/d A-50]

- **Semua berhenti saat pause:** physics, animasi, partikel, tali, dan **audio**. UI Pause Menu tetap bergerak (waktu tidak diskala).
- **Dari state mana:** hanya `Spawning` dan `Playing`. Setelah resume kembali ke state asal (timer spawn dilanjutkan). Pause diabaikan saat `Won`, `Lost`, `ShowingTutorial`, dan transisi level.
- **Tombol:** tombol Pause di HUD dan `P` mem-pause/resume. `Esc` menutup **lapisan UI teratas**: saat tutorial tampil menutup tutorial, saat Pause Menu terbuka melakukan resume, saat bermain melakukan pause. Tutorial memakai `Enter` sebagai tombol utama (A-34).
- **Resume langsung**, tanpa hitung mundur.
- **Input tertahan:** input dibaca langsung dari kondisi tombol (polling), bukan dibuffer. Jika Thrust masih ditekan saat resume, roket langsung thrust lagi; jika sudah dilepas, tidak.
- **Pause Menu:** Resume, Restart, Settings, Level Select. Kembali ke Level Select langsung membuka grid level.
- **Auto-pause (web):** saat tab/aplikasi tersembunyi (browser `visibilitychange`), game pause otomatis jika state `Spawning` atau `Playing`. **Tidak ada resume otomatis**; pemain menekan Resume. Berpindah jendela di desktop tanpa menyembunyikan tab **tidak** memicu pause.

---

## 10. Art, Audio, dan Feel

### 10.1 Art Style [DECIDED, OQ-8; direvisi v0.9.1]

Arah art, palet, tools (Figma), ukuran (tile 360 x 360 px = 1 unit, PPU 360), dan alur aset dijelaskan di **`ART_GUIDELINES.md`**. Ringkasnya: **vektor flat minimal dengan tepi bersih** ala Conservation of Bass, dibuat di Figma dan diekspor PNG; **bukan pixel art dan tanpa shader smoothing** **[DECIDED]**. **Tip harus selalu kontras** dan terbaca jelas sebagai weakspot; warnanya **tidak harus pink** dan boleh berbeda per area. Area/tema belum didefinisikan; ditentukan setelah sistem inti berjalan dan game enak dimainkan bahkan tanpa aset final.

### 10.2 Feel / Juice

- Partikel/api thruster saat tombol Thrust ditekan
- **Animasi 2-Frame Line-Boil Roket [DECIDED v0.30]:** Badan roket (`Rocker_body_F1.png` & `Rocker_body_F2.png` via `body_anim_controller`) dan kedua thruster (`Thruster_F1.png` & `Thruster_F2.png` via `thruster_anim_controller`) memutar animasi 2-frame bergaya *hand-drawn boil* secara berulang pada kecepatan **4 FPS** (`0,25 detik` per frame), hanya mengubah `SpriteRenderer.m_Sprite` sehingga ukuran selalu mengikuti skala GameObject (`0.35`).
- **Efek Squish & Stretch Roket saat Terbang [DECIDED v0.25]:** Deformasi visual prosedural terpisah antara Body dan Thruster saat tombol Thrust aktif:
  - **Body Roket:** Squish proporsional yang tidak terlalu panjang (peregangan sumbu Y ~5%, penyusutan sumbu X ~3.5%, denyut mesin ~18 Hz).
  - **Thruster (Pendorong):** Squish berfrekuensi tinggi & berdenyut cepat sebagai motor pendorong utama (peregangan sumbu Y ~10%, penyusutan sumbu X ~6%, getaran rapat ~34 Hz, dorongan ke atas ~0.06 unit) dengan respon transisi punchy (`squishSpeed = 28`). Kembali halus ke posisi normal saat tombol dilepas.
- **Efek Landing Squish & Jiggle saat Mendarat [DECIDED v0.30]:** Saat roket mendarat dari udara bertumpu pada collider kaki thruster (`ThrusterLeft` / `ThrusterRight`), `RocketVisual` memicu **satu siklus squish pendaratan halus** (tanpa berulang selama masih menapak):
  - **Body Roket:** Memendek vertikal (~`10%`), melebar horizontal (~`7.5%`), dan turun sedikit di antara kedua thruster (`0.03` unit) lalu kembali ke bentuk semula (`landingJiggleFrequency = 14`, `landingJiggleDamping = 9`, durasi `0.38s`).
  - **Kaki Thruster:** Memendek (~`8%`), melebar (~`6%`), dan sedikit membuka ke samping (`0.025` unit) dengan kompensasi posisi alas bawah kaki agar collider tetap menempel stabil di permukaan tanah.
- **Penyembunyian Visual saat Roket Hancur [DECIDED v0.25]:** Seluruh SpriteRenderer pada roket (Body, ThrusterLeft, ThrusterRight) otomatis disembunyikan dan semburan partikel thruster dihentikan seketika (`StopEmittingAndClear`) saat crash/meledak via `ExplosionEffect` dan `ThrusterEffects`.
- **Flame Thruster Dinamis (`ParticleSystem` Flat Cel-Shaded) [DECIDED v0.29]:** Efek nyala api pada `FlameLeft` dan `FlameRight` di `Rocket.prefab` menggunakan `ParticleSystem` bergaya **Flat 2D Cartoon / Cel-Shaded** yang selaras dengan palet warna [`Rocker_body_F1.png`](file:///E:/Unity%20Project/Project-Rocket/Assets/_Project/Art/Rocket/Rocker_body_F1.png):
  - **Tanpa Gradasi Halus (`GradientMode.Fixed`):** *Color over Lifetime* memakai mode **Fixed (Stepped Color Bands)** sehingga warna berpindah tegas tanpa *blending* realistis: Kuning Emas (`#FFE066`, 0–22%) → Oranye Tangerine (`#F48C2A`, 22–52%) → Merah-Magenta Roket (`#FF2E8A`, 52–80%) → Ungu-Abu Muted Roket (`#8E729A`, 80–100%).
  - **100% Solid Opaque (Shrink-to-Zero):** Alpha dikunci `100%` (tanpa efek transparan kabur); partikel menghilang murni karena ukurannya mengecil ke `0` lewat kurva *Size over Lifetime* (`0.85` → `1.18` → `0.0`).
  - **Modulasi Emisi:** Laju emisi (`rateOverTimeMultiplier` hingga `maxParticleEmissionRate = 75`) dimodulasi mengikuti intensitas tombol Thrust dan memudar saat tombol dilepas atau saat menang.
- Landing Zone memberi umpan balik visual (mis. berdenyut) saat roket sedang bertumpu **[DECIDED]**
- **Efek hancur & screen shake [DECIDED v0.31]:** saat roket hancur/crash, seluruh renderer roket disembunyikan, muncul partikel asap abu-abu dan spark runcing ber-outline (`#140A34`), serpihan fisik thruster terlontar dengan gravitasi/torsi (`ExplosionEffect`), kamera mengalami trauma screen shake ringan dengan roll Z mikro (`LevelCameraFitter`), dan getaran haptic singkat di perangkat WebGL mobile yang mendukung (`PlatformSignals.jslib`).
- Efek kecil saat Box menempel, Switch aktif, Pintu terbuka
- Efek win
- **Efek pop roket saat spawn [DECIDED v0.31]:** roket muncul dengan 3 fase pop-out elastis (stretch-squash-settle) disertai micro tilt-snap rotasi, staggered thruster flare/splay, dan semburan spark runcing ber-outline (`RocketSpawnTimer`).
- **Kepulan debu pendaratan dinamis [DECIDED v0.31]:** saat roket mendarat bertumpu pada thruster, muncul semburan debu abu-abu menyusur tanah dengan siluet outline `#140A34` yang kecepatannya diskalakan dinamis berdasarkan ketinggian jatuh (`LandingDustEffect`).
- **Kepulan debu pendaratan Box [DECIDED v0.48]:** saat Box jatuh menyentuh tanah atau permukaan keras (`OnCollisionEnter2D`), memicu semburan ganda debu cel-shaded menyusur permukaan tanah ke arah kiri dan kanan (`BoxLandingDustEffect`), menggunakan material `M_RocketFlameParticle.mat` dengan palet abu-abu selaras roket (`#D8D6DF` → `#9E9AA8` → `#686473`) dan outline gelap `#140A34` tersinkronisasi per-frame tanpa alokasi GC.
- **Tali Box** (simulasi Verlet visual) dan animasi tali ditarik ke roket saat Box dilepas
- **Transisi Antar Scene (`MainMenu` ⇄ `Game`) [DECIDED v0.28]:** Sapuan (wipe) tirai solid dari **kiri ke kanan** (mendukung slot `Transition Sprite` ukuran `1280x720`) dengan *Slow In & Slow Out* serta *Anticipation* singkat. Hanya dipakai untuk pindah scene (termasuk saat level terakhir selesai).
- **Transisi Antar Level (Cutout Siluet Roket) [DECIDED v0.28]:** Saat roket menang di `LandingZone` (dan masih ada level berikutnya), muncul lubang transparan (**cutout mengikuti siluet roket** `Rocker_cutout.png`) yang berpusat pada posisi roket di layar, mengecil membingkai roket dan berhenti sejenak (*hold framing* ~0,30 detik), lalu menutup rapat (area luar berwarna `#140A34`), dan membuka kembali dari posisi roket baru di `StartPad`.

### 10.3 Audio

- Loop suara thruster, SFX crash, grab, switch, pintu, win, musik santai.
- **Web:** browser memblokir audio sebelum ada interaksi pengguna, jadi audio hanya mulai setelah tap/klik pertama (misalnya tombol Play).

### 10.4 Status Visual Elemen & Art Final [DECIDED v0.36]

Sebagian besar elemen permainan kini telah memiliki aset seni vektor final dengan animasi 2-frame (*line-boil* 4 FPS), sistem warna, dan efek visual juice:

| Entitas | Status Visual Saat Ini |
|---|---|
| Roket | Sprite vektor 2-frame (`Rocker_body_F1/F2.png` untuk badan + Tip magenta kontras, `Thruster_F1/F2.png` untuk thruster kiri/kanan) + `RocketScanEffect` (`RocketScanLit.shader` / `M_Rocket.mat` saat `Won`) + `ParticleSystem` flat cel-shaded untuk nyala api thruster, partikel ledakan & debu pendaratan dinamis |
| Platform / Terrain | Tilemap memakai campuran `Tilemap Area 1.png` (`28/69` tile, `2.686` sel) dan `Tilemap Project Rocket(1).png` (`14/74` tile, `12` ber-`rc>0` = `122` sel) pada `Level_01..04.prefab` (kedua GameObject Tilemap di `Level_01..04` masih bernama `Tilemap` pada Layer `Default` & `Platform`, sedangkan `Level_Template`/`Level_05..20` memakai `PlatformTilemap` & `BoundaryTilemap`), serta garis tepi luar solid menyatu via `TilemapCompositeOutline` |
| Start Pad | Sprite vektor final dengan animasi 2-frame line-boil pada alas (`Startpad_F1.png`/`StartPad_F2.png`), tiang (`Tiang_F1 1.png`/`Tiang_F2 1.png`), dan bendera (`Flag_F1/F2.png` + shader berkibar `FlagWaveLit.shader`) |
| Landing Zone | Sprite vektor final dengan animasi 2-frame line-boil pada alas (`LandingPad_F1/F2.png`), menara (`LandingPadTower_F1 1/F2 1.png`), mesin daya (`LandingPadPower_F1 1/F2 1.png`), dan antena sinyal (`LandingPadSignal_F1/F2.png`). Dilengkapi efek lampu sinyal berkedip pelan (`SignalLightPulse` pada `SignalLight` dengan glow sprite `#43FF62` tanpa `Light2D`) |
| Box | Base sprite `BodyBox(1).png` + `SteelCorner(1).png` dimodulasi 4 warna (`BoxColorType`: Merah, Hijau, Biru, Orange) dengan simbol aksesibilitas di child `BoxSymbol`, tali visual Verlet (`RopeVisual`), animasi spawn elastis 3-fase, semburan spark tajam ber-outline `#140A34`, serta partikel debu pendaratan cel-shaded (`BoxLandingDustEffect`) saat menyentuh tanah |
| Box Spawn Pad | Sprite vektor final 2-frame line-boil (`SpawnPadBody(1).png`/`_F2.png`, `ThrusterBoxSpawnPad(3).png`/`_F2.png`, `SpawnPad.png`/`_F2.png`), partikel thruster flame flat cel-shaded dengan siluet outline `#140A34`, simbol buta warna putih murni, serta efek floating hover |
| Switch Pad | Base sprite 2-frame (`SwitchPad_F1 1.png`/`_F2 1.png`) dengan modulasi warna + tipe `Any` (`#FDF1FF`), overlay `DropZone_<Color/Any>`, grid indikator `Cue<Color>_Empty/Fill`, efek hover bobbing & thruster flame, penampil counter angka TextMeshPro, serta kabel `SwitchPadWire` (`OutlinedLine2D.shader`, `6.8 unit/s`, runner 3-layer cel-shaded + `WireArrivalBurst`) |
| Pintu | Sprite 9-slice 2-frame (`WallClose_F1/F2.png` & `WallOpen_F1/F2.png`, 4 FPS via `Door.cs`) + `DoorVisual` (pop mekanik squash/stretch, flash energi, percikan spark terminal + steam puff `#FDF1FF`, dan camera shake impulse via `SimpleCameraShake`); terbuka setelah sinyal kabel `SwitchPadWire` tiba |
| Background Level & Ambient | Background sprite (`Background Area 1.1.png`) + partikel ambient debu melayang berkedip pelan (`BackgroundParticles` pada `Level_01..04.prefab` dengan `CircleParticle.png`, warna `#FAC5F4` alpha 75%, `sortingOrder = -9`) |
| Foliage & Lingkungan | Prefab & shader foliage tersedia (`AreaOneTree`, `AreaOneBush_1/2`, `AreaOneVine_1`, `FoliageLit.shader`, `VineLineLit.shader`, `VineRopeVisual`), namun **belum dipasang di `Level_01..20.prefab`** (`AreaOneVine_1.prefab` saat ini juga memiliki missing material reference) |
| Tutorial Pop-up | Panel solid 860x520 (`MainMenuButtonFrame_Solid.png`), tombol Continue 280x78 (`PlayButton_Solid.png`, font 30px) dengan `MenuButtonJuice` (hover scale 1.05x, tilt 2.5°), padding 20px antara ilustrasi dan teks, animasi sprite sequence **Tutorial 1** (9 frame `Tutorial_1_F1..F9`, **3 FPS** di Level 1) dan **Tutorial 2** (14 frame `Tutorial_2_F1..F14`, **6 FPS** di Level 4), konten bahasa Inggris dengan highlight TMPro `#FF2E8A`, integrasi ikon tombol PC via TMPro Sprite Asset (`PCButtonIcons_Atlas.asset`), integrasi `WebPCNavigationFocusDetector` & `ScreenRouter`, serta transisi jendela pop-in Back-Ease-Out dan pop-out unscaled time (`TutorialPopupScreen.cs`) |

Aturan:
- **Tip harus selalu mudah dibedakan** dari bagian roket lain (warna menonjol), karena Tip adalah bahaya utama.
- Efek visual dan animasi hanya hidup di child Visual (ARCHITECTURE 5.1), sehingga tidak mengganggu logika gameplay.
- **Pencahayaan URP 2D:** Jangan menambahkan komponen Light2D pada prefab elemen tanpa sistem pencahayaan global yang terkonfigurasi, karena ketiadaan Global Light 2D akan memicu pipeline lit yang mematikan fallback unlit dan menggelapkan seluruh level. Gunakan pendekatan SpriteRenderer glow overlay untuk efek cahaya lokal.

---

## 11. Platform Web (Pertimbangan Teknis)

| Hal | Catatan |
|---|---|
| Target build | Unity **WebGL** |
| Pengemasan `.zip` (itch.io) | **Wajib menggunakan forward slash (`/`)** pada path internal `.zip` (`index.html`, `Build/WebGL.loader.js`, `Build/WebGL.data`, `Build/WebGL.framework.js`, `Build/WebGL.wasm`). Dilarang menggunakan `Compress-Archive` PowerShell 5.1 yang menghasilkan backslash (`Build\...`), karena server Linux itch.io tidak mengenalinya sebagai folder `Build/` sehingga memicu 404 Not Found dan game stuck di layar `Loading...` **[DECIDED v0.45]** |
| Ukuran build | Target Release: **Brotli + Decompression Fallback** (`WebGLCompressionFormat.Brotli`, `decompressionFallback = true`) agar unduhan kecil (~11.3 MB di `Builds/WebGL/`). *(Catatan `HEAD ba73e93c`: `ProjectSettings.asset` saat ini menyetel `webGLCompressionFormat: 2` [Disabled] untuk build uji cepat, menghasilkan `Build/WebGL/` sebesar ~58.25 MB — wajib dikembalikan ke Brotli/Gzip untuk rilis.)* |
| Performa mobile | Unity WebGL di mobile browser didukung dengan batasan (memori, ukuran build). **Wajib dites di perangkat mobile nyata**, bukan hanya di PC. |
| Layout layar | **Landscape** **[DECIDED]**; Level Frame 16:9 (32 x 18 unit, referensi 1280 x 720 px); di PC memakai kamera statis `Overview`, di Mobile memakai **Mobile Hybrid Camera** lewat `LevelCameraFitter` (lihat 7.5); Control Safe Zone di 9.1 |
| Ukuran canvas web | Custom WebGL Template `Assets/WebGLTemplates/Responsive/` (`width: 100%; height: 100%`, `touch-action: none`) agar canvas selalu mengisi penuh ukuran iframe portal (mis. 640x360 di itch.io) maupun layar penuh tanpa terpotong. Rasio non-16:9 ditangani kamera (`LevelCameraFitter`, 7.5) dan UI (`CanvasScaler` Expand, 9.5), bukan letterbox HTML **[DECIDED]**. |
| Resolusi render | HP beresolusi tinggi merender sangat banyak piksel; di template `Responsive/index.html`, `config.devicePixelRatio` dibatasi maksimal **`1.5`** pada perangkat mobile/tablet (`Math.min(window.devicePixelRatio, 1.5)`) untuk menjaga 60 FPS tanpa mengorbankan ketajaman. **Tidak ada pengaturan grafis untuk pemain** (A-36 ditolak) **[DECIDED]** |
| URP 2D | Hindari fitur berat (2D Lights, post-processing) kecuali sudah dites di mobile browser **[DECIDED]**; game harus tetap ringan untuk web |
| Audio | Perlu interaksi pertama (lihat 10.3) |
| Input | Satu abstraksi untuk keyboard dan touch (lihat 9) |
| Penyimpanan | Hanya penyimpanan browser, bukan file sistem |
| Fisika | Gunakan fixed timestep dan hindari bergantung pada framerate agar perilaku konsisten di PC vs mobile |

---

## 12. Scope

### 12.0 Fokus Saat Ini: Vertical Slice [DECIDED]

Prioritas: (1) mengendalikan roket, (2) win condition, (3) puzzle Box → Switch Pad. Level belum didesain. Rencana setelah slice: Switch Pad butuh banyak Box (menghitung jumlah), dan **area** environment (tema berbeda per area agar tidak membosankan).

### 12.1 MVP

- [x] Kontrol roket tiga input (Thrust, Belok Kiri, Belok Kanan) sesuai 3.2 (keyboard + touch)
- [x] Fisika roket dengan parameter yang bisa di-tuning
- [x] Spawn roket dengan efek pop di Start Pad; kontrol mati selama pop, lalu aktif (tanpa freeze)
- [x] Lose: Tip menyentuh benda solid (platform, batas level, pintu, Box), **kecuali Landing Zone** *(catatan `[GAP ba73e93c]`: `TipDetector.hazardLayers = 32513` saat ini masih memperlakukan `LandingZone` dan `StartPad` sebagai hazard hingga pengecualian Safe Zone diperbaiki — lihat 3.3, 3.4, OQ-17, OQ-25)*
- [x] Win: roket berada di Area Pendaratan selama 0,2 detik (timer reset jika keluar); roket tidak dibekukan setelah menang; transisi langsung ke level berikutnya tanpa layar win
- [x] Level tertutup dengan Level Boundary
- [x] Puzzle dasar: Grab Point (otomatis) + Box tergantung berayun + pencocokan warna Box Pad + Switch Pad + Pintu
- [x] Level authoring: Unity 2D Tilemap + CompositeCollider2D (Platform & Boundary), objek prefab berbagi satu sprite
- [x] Tombol touch semi-transparan dengan Control Safe Zone (gizmo di editor)
- [x] Restart cepat yang me-reset seluruh level
- [ ] Minimal 5-8 level playable dengan kurva kesulitan dasar (saat ini `LevelCatalog` sudah memuat **20 slot level di 2 Area** — `AreaData_01` "PURPLEOUS" & `AreaData_02` "AREA 2": **Level 1–4 sudah playable**, sedangkan **Level 5–20 masih stub kosong dari `Level_Template`**)
- [x] Game state manager dan UI dasar (menu, level select, tutorial pop-up, pause, transisi level, peringatan rotasi portrait)
- [x] Build WebGL yang jalan di PC dan mobile browser (template `Responsive`, cap DPI 1.5x; target rilis Brotli + Decompression Fallback, saat ini `webGLCompressionFormat: 2` / Disabled di `ProjectSettings` — lihat bagian 11)
- [x] Art roket 2-frame + partikel thruster cel-shaded, placeholder art shape sederhana untuk elemen level (lihat 10.4), dan sistem audio EchoForge (klip SFX/musik menunggu diisi di asset `AudioEventDefinition`)

### 12.2 Post-MVP

- Moving obstacle, wind zone, gravity zone
- Beberapa Box/Switch/Pintu per level
- Bintang/skor berdasarkan jumlah percobaan
- Polish art final (menggantikan placeholder shape) dan audio
- Level lebih banyak
- Rebinding tombol PC lewat Settings

### 12.3 Out of Scope

- Fuel, timer, atau mekanik survival
- Multiplayer
- Monetisasi / iklan
- Cerita/narasi panjang
- Kontrol selain tiga input utama (Thrust, Belok Kiri, Belok Kanan)

---

## 13. Struktur Folder

Struktur folder proyek **[DECIDED]** didefinisikan di **`ARCHITECTURE.md` Bagian 4** (satu sumber kebenaran, agar tidak ada dua versi yang berbeda). Dokumen ini tidak menduplikasinya.

---

## 14. Open Questions, Keputusan, dan Register Asumsi

### 14.1 Open Questions dan Keputusan

#### Sudah diputuskan

| ID | Keputusan |
|---|---|
| OQ-1 | Win = roket berada di **Area Pendaratan** (trigger di sisi atas Landing Zone) **selama 0,2 detik** (direvisi v0.15). Sudut dan kecepatan tidak dicek; tidak ada syarat mendarat tegak. |
| OQ-2 | Lose = hanya Tip menyentuh benda solid **selain Landing Zone** (direvisi v0.11; target desain). Pemain bebas menggerakkan roket. *(Catatan `[GAP ba73e93c]`: `TipDetector.hazardLayers = 32513` saat ini masih memasukkan `LandingZone` dan `StartPad` sebagai hazard hingga pengecualian Safe Zone diperbaiki — lihat 3.3, 3.4, OQ-17, OQ-25.)* |
| OQ-3 | *Digantikan v0.8:* mapping thruster per tombol tidak dipakai lagi (lihat OQ-16 dan 3.2). |
| OQ-4 | Batas level berbahaya bagi Tip. Level tertutup; tidak ada Kill Plane. |
| OQ-5 | Tidak ada fuel atau batas thrust. |
| OQ-6 | *Digantikan v0.17 oleh OQ-24:* tidak ada state diam menunggu input pertama. |
| OQ-7 | Web (WebGL), PC dan mobile seamless, kontrol sederhana. |
| OQ-8 | Art style: lihat `ART_GUIDELINES.md` (vektor flat minimal di Figma, ekspor PNG, tile 360 x 360 px = 1 unit, PPU 360; tanpa pixel art dan tanpa shader smoothing). Menggantikan arah Krita 1280 x 720 dan eksperimen pixel art (dibatalkan). |
| OQ-9 | Box diambil otomatis; lepas otomatis hanya saat menyentuh Box Pad **berwarna sama**; jika tidak, tetap tergantung sampai dikembalikan ke Box Spawn Pad. |
| OQ-10 | **Diperbarui v0.47+ (`SwitchPad.cs`):** `SwitchPad` menyerap Box secara permanen (`AbsorbBoxRoutine`, menghitung `depositedBoxCount` menuju `requiredBoxCount`), lalu mengirim sinyal `SwitchPadWire` agar `Door` terbuka dan **tetap terbuka** setelah aktif (lihat 3.5). |
| OQ-11 | Box menggantung dan berayun lewat joint. |
| OQ-12 | Orientasi **landscape**. |
| OQ-13 | Unity **6000.6.0f1**, **URP 2D**. |
| OQ-14 | Box yang lepas di pad **bisa diambil lagi**; Box Spawn Pad **terpisah** dari Switch Pad. |
| OQ-15 | **Diperbarui v0.49:** PC tetap kamera **statis** (`Overview` 32 x 18 unit), sedangkan Mobile/Touch mengaktifkan **Mobile Hybrid Camera** (`LevelCameraFitter` + `LevelCameraMath`: `Overview` → zoom `6.8` → soft-follow clamped). |
| OQ-16 | Kontrol diganti menjadi **tiga input**: Thrust (`W`/Panah Atas/Spasi), Belok Kiri (`A`/Panah Kiri), Belok Kanan (`D`/Panah Kanan); tombol PC dapat di-rebind di Settings (Post-MVP). Mobile: Thrust kiri-bawah, Belok kiri/kanan di kanan-bawah. Alasan: pendekatan dua tombol terlalu sulit dikontrol. |
| OQ-17 | Landing Zone = **Safe Zone** (target desain; *catatan gap `ba73e93c`: `TipDetector.hazardLayers = 32513` & `LandingArea.cs` saat ini masih menganggap kontak Tip ke `LandingZone` gagal/crash*). **Roket tidak boleh membeku** setelah menang; berhenti lembut lewat peredaman bertahap. |
| OQ-18 | Win butuh **hold 0,2 detik** di Area Pendaratan (trigger collider di sisi atas platform Landing Zone); timer reset jika keluar, dengan toleransi singkat. Alasan: menyentuh sekilas terlalu mudah. |
| OQ-19 | **Deteksi platform otomatis:** desktop tanpa tombol virtual, mobile langsung menampilkan tombol virtual; tutorial menyesuaikan (isi tutorial belum didefinisikan). Lihat 9.6. |
| OQ-20 | Joint Box = **`SpringJoint2D`** (ada jarak dari roket, terasa memantul); parameter dituning lewat playtest. |
| OQ-21 | **Tutorial pop-up** (9.7): animasi di tengah + penjelasan singkat, hanya saat mekanik baru, menyesuaikan Control Scheme; animasi urutan sprite (utama) atau transformasi (cadangan). |
| OQ-22 | **Sistem Area & Konten Setelah Vertical Slice [DECIDED v0.37]:** Game distrukturkan berbasis Area. Setiap Area berisi **10 level**. Syarat membuka area berikutnya adalah menyelesaikan **minimal 8 level** di area aktif (level 9 dan 10 bersifat opsional/bonus). |
| OQ-23 | **Tanpa layar win**: setelah win, roket mengendap lalu transisi langsung ke level berikutnya (gaya Conservation of Bass). |
| OQ-24 | **Spawn dengan efek pop**; kontrol mati selama pop; tidak ada freeze menunggu input. Menggantikan OQ-6. |
| OQ-25 | **Start Pad aman bagi Tip** (target desain; *catatan gap `ba73e93c`: `TipDetector.hazardLayers = 32513` saat ini masih memasukkan `StartPad`*). |
| OQ-26 | **Area & Level Select Menyatu [DECIDED v0.37, disinkronkan v0.49]:** Layar Level Select dan Area Select disatukan menjadi satu layar (`LevelSelectScreen`). Menampilkan nama Area aktif dan grid 10 level (bernomor polos `1, 2, 3... 10` di ubin `LevelTileView`). Tombol Next Area selalu tampil bila ada area berikutnya, berstatus terkunci hingga `>= 8` level di area aktif selesai; tombol Prev Area kembali ke area sebelumnya. Menamatkan level terakhir di suatu area membawa pemain kembali ke layar Area/Level Select. |
| OQ-27 | Box yang dibawa **tidak bertabrakan sama sekali** dengan roket; Box yang tidak dibawa = Tip menyentuh adalah lose. |
| OQ-28 | **Diperbarui (aktual `ba73e93c`):** Box, Box Spawn Pad, dan Switch Pad menggunakan **base sprite netral dengan modulasi `SpriteRenderer.color`** + sprite simbol terpisah (`BoxSymbol` / `PadSymbol`). `BoxColorDefinition` menyimpan `colorType`, `colorName`, `modulateColor`, dan `symbolSprite` (dipetakan via `BoxColorPalette`). |
| OQ-29 | Tip harus **kontras**, tidak harus pink; warnanya per area. |
| OQ-30 | ~~Kualitas grafis dapat diatur pemain~~ **dibatalkan v0.20**: tidak ada pengaturan grafis (game web, tampilan dijaga sederhana). |
| OQ-33 | **Settings sederhana:** hanya slider Musik dan slider SFX. |
| OQ-34 | **Pause:** semua berhenti termasuk audio; hanya dari Spawning/Playing; resume langsung; Pause Menu tanpa Main Menu (Level Select langsung terbuka); auto-pause saat tab tersembunyi (9.8). |
| OQ-31 | **Tali visual** (Verlet) dari Grab Point ke Box; physics tetap `SpringJoint2D` (bukan rantai Rigidbody). |
| OQ-35 | **Prinsip animasi Transisi Scene (Kiri → Kanan):** memakai satu panel tirai solid murni (tanpa multi-layer dan tanpa stretch horizontal, dengan slot `Transition Sprite` `1280x720`) yang menerapkan *Slow In & Slow Out* easing serta *Anticipation* singkat di tepi kiri. |
| OQ-36 | **Bentuk Cutout Transisi Level:** langsung mengikuti **siluet sprite roket** (`Rocker_cutout.png`). |
| OQ-37 | **Perilaku Cutout saat Membuka Level Baru (`Reveal`):** cutout membuka kembali (membesar) dari titik **posisi roket baru di `StartPad`**. |
| OQ-38 | **Efek *Hold Framing* pada Cutout Level:** memakai opsi B — cutout mengecil membingkai roket di `LandingZone`, **berhenti sejenak (~0,30 detik, gaya kartun/fun)**, lalu menutup rapat dengan warna `#140A34`. |
| OQ-39 | **Transisi setelah Level Terakhir Tamat:** saat level terakhir selesai, langsung menggunakan **Transisi Antar Scene** (wipe kiri-ke-kanan) menuju `MainMenu` (Level Select) sebagai penanda jelas bahwa seluruh level telah tamat. |

#### Masih terbuka

Tidak ada Open Question yang memblokir MVP. Yang masih terbuka:

| Topik | Catatan |
|---|---|
| OQ-21 Isi tutorial | Tutorial dasar (`Tutorial_BasicControls` di Level 1 & `Tutorial_CargoBox` di Level 4) sudah ditulis dan terpasang; tutorial mekanik tambahan (bila ada) dibuat menyusul |
| OQ-22 Desain level 5–20 | Sudah disiapkan 20 slot (`AreaData_01` PURPLEOUS & `AreaData_02` AREA 2); Level 1–4 sudah playable, sedangkan `Level_05..20.prefab` masih stub kosong dari `Level_Template` menunggu desain level |
| Area / tema | Area 1 (`PURPLEOUS`) sudah punya sprite & palet; Area 2 (`AREA 2`) baru memiliki warna partikel berbeda dan masih menduplikasi background/planet Area 1 |
| OQ-32 Evaluasi joint | Setelah playtest tali: pertimbangkan `DistanceJoint2D` mode jarak maksimal (boleh kendur) bila feel kurang "tali". Mengubah gameplay, jadi diputuskan lewat playtest |
| Switch Pad multi-Box | Sudah didukung di kode (`requiredBoxCount` + grid `Cue`) dan siap dipakai di desain level lanjutan |
| Kamera Follow | **Sudah diimplementasikan untuk Mobile/Touch** (`LevelCameraFitter` + `LevelCameraMath`, zoom `6.8` + soft-follow clamped); PC tetap statis `Overview` |
| Jumlah Box/Switch/Pintu per level | Post-MVP; desain data sudah mendukung banyak warna |
| Nilai tuning (thrust, joint, safe zone, opacity) | Ditentukan lewat playtest berkelanjutan, termasuk di perangkat mobile nyata |

---

### 14.2 Register Asumsi

Status: `[x]` sudah dikonfirmasi/diterapkan developer; `[ ]` menunggu konfirmasi developer. Kolom "Keputusan" mencatat hasil konfirmasi. Catatan **DIUBAH/DIGANTI** berarti jawaban developer mengubah isi asumsi.

| ID | Topik | Keputusan | Status |
|---|---|---|---|
| A-01 | Dimensi | 2D side-view, satu layar, bukan top-down | [x] |
| A-02 | Belok Kiri + Kanan bersamaan | Saling meniadakan | [x] |
| A-03 | Tinggi Area Pendaratan | Sekitar 1 unit, dituning | [x] |
| A-04 | `exitGraceSeconds` | 0,05 detik | [x] |
| A-05 | Umpan balik Landing Zone | Berdenyut saat roket di area | [x] |
| A-06 | Setelah menang | **DIUBAH:** tanpa layar win; transisi langsung ke level berikutnya | [x] |
| A-07 | Tip × Box yang tidak dibawa | Lose | [x] |
| A-08 | Re-grab | **DIUBAH:** hanya `regrabCooldownSeconds` | [x] |
| A-09 | Box dibawa | Maksimal satu | [x] |
| A-10 | Box dibawa × roket | **DIUBAH:** tidak bertabrakan sama sekali | [x] |
| A-11 | Badan roket × Switch/Box Pad | Tidak ada efek | [x] |
| A-12 | Pintu menutup di atas roket | Tabrakan biasa, Tip menyentuh = lose | [x] |
| A-13 | Simbol per warna | Ya, ikut digambar di sprite | [x] |
| A-14 | Fisika kontrol | **DIUBAH (aktual):** Thrust searah hadap tanpa torsi; belok menggunakan **`AddTorque` + `ClampAngularVelocity` + `angularDrag`** (`RocketTurnMotor.cs`) | [x] |
| A-15 | Start state | **DIGANTI:** tanpa `Ready`; spawn pop lalu jatuh ke Start Pad, kontrol mati selama pop | [x] |
| A-16 | Crash dan hold selesai bersamaan | Win menang | [x] |
| A-17 | Format `LevelData` | Disetujui | [x] |
| A-18 | Sprite Box/Pad | **DIUBAH (aktual v0.32+):** base sprite netral dimodulasi `SpriteRenderer.color` (`BoxColorDefinition.ModulateColor` + `BoxColorPalette`) + sprite simbol terpisah (`BoxSymbol`) | [x] |
| A-19 | Fit kamera non-16:9 | Opsi B; perubahan dilaporkan developer | [x] |
| A-20 | Indikator warna Box di HUD | **DIUBAH:** tidak ada | [x] |
| A-21 | Shortcut PC | `R` restart, `Esc`/`P` pause | [x] |
| A-22 | uGUI + Canvas Scaler | Disetujui | [x] |
| A-23 | Deteksi Touch/Keyboard | Disetujui; pindah ke Keyboard hanya oleh tombol keyboard | [x] |
| A-24 | Deteksi sekali di Bootstrap | Disetujui | [x] |
| A-25 | Objek Bootstrap + DontDestroyOnLoad | Dipahami dan disetujui (`PersistAcrossScenes` pada `AudioSystem`) | [x] |
| A-26 | Warna Tip | **DIUBAH v0.37:** Tetap sama di semua area (tidak berubah/tidak dimodulasi warna) karena Tip adalah bagian sprite asset. | [x] |
| A-27 | Rasio non-16:9 | Opsi B; background mengikuti warna area | [x] |
| A-28 | `devicePixelRatio` | Disetujui; dibatasi maksimal `1.5` di perangkat mobile lewat template `Responsive/index.html` (uji M10) | [x] |
| A-29 | Hindari 2D Lights/post-processing | Disetujui | [x] |
| A-30 | Animasi transformasi | Disetujui; ditambah pop spawn dan transisi level | [x] |
| A-31 | Testing EditMode Core | Disetujui | [x] |
| A-32 | Spawn detail | Pop elastis 3-fase (`RocketSpawnTimer`); physics aktif, roket jatuh pendek ke Start Pad; kontrol aktif setelah `spawnDurationSeconds` (aktual **`0,35 detik`** di `RocketConfig.asset`) | [x] |
| A-33 | Alur tutorial | Tampil setelah level dimuat dan sebelum spawn; game dijeda; sekali per mekanik; status disimpan; `LevelData` memuat daftar `TutorialData` | [x] |
| A-34 | Navigasi PC pop-up | `Enter` atau `Esc` menutup; OK terfokus otomatis; tombol gameplay tidak menutup; input diabaikan sesaat setelah muncul | [x] |
| A-35 | Pemetaan ID → sprite | **[DIGANTI / DIUBAH — lihat A-18 & OQ-28]:** Runtime memakai base sprite netral + modulasi `SpriteRenderer.color` (`BoxColorDefinition.ModulateColor`) + `SymbolSprite` yang dipetakan oleh `BoxColorPalette`; `BoxColorVisualSet_Red.asset` saat ini kosong/tidak terpakai | [x] |
| A-36 | Kualitas grafis | **DITOLAK:** tidak ada pengaturan grafis untuk pemain. Settings hanya slider Musik dan SFX | [x] |
| A-37 | Alur transisi level | `OnLevelTransitionStarted` → layar menutup → `OnLevelTransitionCovered` → level dimuat → `OnLevelLoaded` → layar membuka; level terakhir → `OnLevelSelectRequested` | [x] |
| A-38 | `winTransitionDelaySeconds` | Aktual **`1,35 detik`** di `RocketConfig.asset` | [x] |
| A-39 | Tali visual | Murni visual (Presentation, Verlet, tanpa Rigidbody/collider, tidak memengaruhi physics atau aturan Tip) | [x] |
| A-40 | Sumber posisi tali | Event `OnBoxGrabbed` (payload `RopeAnchors`) dan `OnBoxReleased`. **Tambahan:** posisi ujung tali di roket dapat dituning (offset lokal terhadap Grab Point di `RopeConfig`) | [x] |
| A-41 | Parameter tali | `RopeConfig`, **ringan untuk game**: awal 8 titik dan 3 iterasi (dapat dinaikkan). **Panjang tali mengikuti jarak roket-Box** (jarak diam tiap segmen dihitung dari jarak aktual, ditambah faktor kendur kecil yang dapat dituning, awal 1,05) | [x] |
| A-42 | Tampilan tali | `LineRenderer` flat, lebar aktual **`0,28` unit** di `RopeConfig.asset`. **Warna diatur developer** (field di `RopeConfig`) | [x] |
| A-43 | Saat lepas | Tali ditarik ke roket sekitar 0,15 detik lalu hilang | [x] |
| A-44 | Mekanisme pause | `Time.timeScale = 0` dan `AudioListener.pause = true`; UI Pause memakai waktu tanpa skala. Semua berhenti, termasuk audio | [x] |
| A-45 | Pause dari state | Hanya `Spawning` dan `Playing`; kembali ke state asal; diabaikan di `Won`, `Lost`, `ShowingTutorial`, transisi | [x] |
| A-46 | Tombol Pause dan Esc | `P` toggle pause; `Esc` menutup lapisan UI teratas (tutorial / Pause Menu / mulai pause); tutorial memakai `Enter` sebagai tombol utama | [x] |
| A-47 | Resume | Langsung, tanpa hitung mundur | [x] |
| A-48 | Isi Pause Menu | Resume, Restart, Settings, Level Select (tanpa Main Menu); kembali dari game membuka Level Select langsung | [x] |
| A-49 | Auto-pause | Hanya saat tab/aplikasi tersembunyi (`visibilitychange` lewat jslib); tidak ada resume otomatis; blur jendela desktop tidak memicu pause | [x] |
| A-50 | Input tertahan | Polling, tanpa buffer; Thrust yang masih ditekan langsung berlaku setelah resume | [x] |
| A-51 | Format save | Satu entri `PlayerPrefs` (`ProjectRocket_SaveData`) berisi JSON (`SaveData`): `saveVersion = 2`, `highestCompletedLevelNumber`, `completedLevelNumbers`, `completedLevelKeys`, `seenTutorialIds`, `musicVolume`, `sfxVolume`, ditambah legacy `PlayerPrefs` keys (`Settings_MusicVolume`, `Settings_SfxVolume`, `TutorialSeen_<mechanicId>`). `PlayerPrefs.Save()` dipanggil setiap penulisan (penting di WebGL) | [x] |
| A-52 | Waktu menyimpan | Segera saat `OnLevelCompleted` dan `OnTutorialClosed`; **aktual saat ini** volume langsung disimpan pada setiap event drag slider `onValueChanged` (`SettingsScreen` + `SaveService` memanggil `PlayerPrefs.Save()`), dengan *debounce-on-release* (simpan saat slider dilepas) sebagai optimasi target | [x] |
| A-53 | Label Play/Continue | Play jika `highestCompletedLevelNumber` = 0, selain itu Continue; Continue memuat level `highestCompletedLevelNumber + 1`; semua level selesai → membuka Level Select | [x] |
| A-54 | Data rusak | Fallback ke data awal tanpa crash; `saveVersion` disiapkan untuk migrasi | [x] |
| A-55 | Akses progress dari UI | Presentation membaca progress lewat antarmuka read-only `IProgressReader` (Core) yang diimplementasi `SaveService` (App) | [x] |
| A-56 | Pipeline art | Vektor di Figma, ekspor PNG 1x. Tile **360 x 360 px = 1 unit** (Grid 1 x 1), **PPU 360** untuk sprite dunia. Tanpa pixel art dan tanpa shader smoothing (eksperimen tile pixel dibatalkan) | [x] |
| A-57 | Import tekstur dunia | **DIUBAH (`FixVisualSharpnessTool.cs`):** Sprite gameplay (`Rocket/`, `LevelComponent/`) memakai **`Uncompressed` RGBA32, `Bilinear`, tanpa Mipmap**; sprite tombol/UI non-background memakai `Trilinear` + Mipmap `KaiserFilter` + `Uncompressed` + 2px padding | [x] |
| A-58 | Sambungan tile | Sisi sambung terisi penuh sampai tepi tile; bila garis celah muncul, pertimbangkan Sprite Atlas dengan padding | [ ] |
| A-59 | Audio EchoForge & Prioritas Pool | `AudioEventPlayer` memotong suara berprioritas lebih rendah saat voice pool penuh; `AudioPlayer` bertindak sebagai penerjemah event game ke `OnAudioPlayRequested` | [x] |
| A-60 | Lifespan Canvas Transisi Scene | Canvas `SceneTransitionScreen` hidup di objek persisten (`DontDestroyOnLoad` bersama `PersistAcrossScenes`, sorting order tertinggi) agar sapuan kiri → tengah (di scene asal) dan tengah → kanan (di scene tujuan) berjalan mulus tanpa terputus saat `SceneManager.LoadScene` | [x] |
| A-61 | Waktu Transisi Scene (`unscaledDeltaTime`) | Animasi `SceneTransitionScreen` memakai `Time.unscaledDeltaTime` agar tetap berjalan normal meskipun dipicu dari `PauseMenuScreen` saat `Time.timeScale = 0` | [x] |
| A-62 | Durasi & Kurva Transisi Scene | Durasi masuk (kiri → tutup) sekitar `0.55s` (*Ease-In-Out Cubic* + *Anticipation* halus), tahan singkat `0.08s` saat memuat scene, lalu keluar (tutup → kanan) sekitar `0.55s` (*Ease-Out Cubic*) menggunakan satu panel tirai solid murni tanpa tumpukan multi-layer overlapping (menghindari artefak pixelated pada sambungan layer); seluruh parameter dapat dituning di Inspector | [x] |
| A-63 | Restart Level Tidak Memicu Transisi | Restart karena kalah (`Lost`) maupun tombol Restart di HUD/Pause tetap instan tanpa efek cutout atau wipe scene (karena roket sudah punya efek pop-out saat spawn) | [x] |
| A-64 | Sumber Posisi Roket untuk Cutout Level | Agar layer `Presentation` tidak memanggil `Gameplay`, referensi/posisi dunia roket disimpan di `GameSession` saat roket spawn, lalu dikonversi ke posisi layar/canvas oleh `LevelTransitionScreen` | [x] |
| A-65 | Teknik Render Cutout Siluet Roket | Menggunakan shader UI ringan (`ProjectRocket/UIRocketCutout`) pada `Image` penutup layar yang memotong alpha mengikuti siluet sprite roket (`Rocker_cutout.png`) secara halus (izin fallback shader disetujui developer karena bentuk cutout mengikuti siluet roket) | [x] |
| A-66 | Perilaku & Tuning Cutout Level | Default aktual `LevelTransitionScreen.cs`: menutup ke bingkai roket (`0.65s`), tahan membingkai roket (`0.30s`), menutup rapat ke `0` (`0.35s`), lalu setelah `OnLevelLoaded` membuka kembali dari posisi roket baru di `StartPad` (`0.75s`); seluruh durasi dan skala dapat dituning di Inspector | [x] |
| A-67 | Warna Area Luar Cutout Level | Area di luar lubang cutout berwarna **`#140A34`** (`Color32(20, 10, 52, 255)`) secara default di `LevelTransitionScreen.cs`, `M_LevelCutout.mat`, dan `UIRocketCutout.shader` | [x] |

**Asumsi di `ART_GUIDELINES.md`** (dicatat agar lengkap): palet awal, ukuran awal elemen (kelipatan 180 px), margin objek non-tile, `colliderType` Grid untuk tile kotak (sementara `143` tile `.asset` aktual memakai `m_ColliderType: 1` / `Sprite`), struktur file Figma dan cadangan di `ArtSource/`, pivot sprite, daftar animasi MVP, dan ukuran frame animasi tutorial (sedangkan tile pada `Level_01..04.prefab` saat ini memakai campuran spritesheet multiple `Tilemap Area 1.png` [`28/69` tile aktif] dan `Tilemap Project Rocket(1).png` [`14/74` tile direferensikan, `12` dengan `rc>0`] `[DECIDED aktual]`).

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
| Box Spawn Pad | Pad tempat Box mulai (terpisah dari Switch Pad) |
| Control Safe Zone | Area di sekitar tombol touch yang tidak boleh berisi elemen interaktif penting |
| Tilemap / Tile | Unity 2D Tilemap pada prefab level. Satu tile = 1 unit = 360 x 360 px art vektor dari Figma (PPU 360). Collider otomatis lewat `TilemapCollider2D` + `CompositeCollider2D` |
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
| 0.5 | 2026-10-03 | OQ-9 s/d OQ-13 diputuskan (grab otomatis + pencocokan warna, pintu hanya saat Box di pad, Box berayun, landscape, Unity 6000.6.0f1 + URP 2D). Ditambah Box Pad/Box Spawn Pad/Switch Pad, alur level authoring SpriteShape (7.4). OQ baru: OQ-14, OQ-15. |
| 0.6 | 2026-10-03 | OQ-14 dan OQ-15 diputuskan: Box bisa diambil lagi (dengan aturan anti re-grab instan), Box Spawn Pad terpisah, kamera statis untuk MVP. Ditambah Control Safe Zone untuk tombol touch (9.1). Tidak ada Open Question kritis tersisa. |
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
| 0.16 | 2026-10-08 | **Perapian dokumen:** Bagian 13 diganti penunjuk ke ARCHITECTURE 4 (hapus duplikasi). Bagian 14 dipecah (14.1 keputusan, 14.2 **Register Asumsi** A-01 s/d A-31). Ditambah OQ-20 (jenis joint Box), OQ-21 (tutorial), OQ-22 (level 5-15). Sisa istilah "pencil style" dan penunjuk "ARCHITECTURE akan dibuat" dibersihkan. |
| 0.17 | 2026-10-08 | **Konfirmasi asumsi:** semua A-01 s/d A-31 dijawab. **Perubahan keputusan:** tanpa layar win (transisi langsung); spawn pop menggantikan state `Ready`; Start Pad aman bagi Tip; Box dibawa tanpa tabrakan dengan roket; sprite per warna (tanpa tint, `BoxColorDefinition` hanya ID); joint `SpringJoint2D`; Tip tidak harus pink; tanpa indikator HUD; `regrabCooldown` saja; kualitas grafis diatur pemain. **Ditambah:** 9.7 Tutorial Pop-up, 12.0 Vertical Slice, OQ-20 s/d OQ-30, asumsi baru A-32 s/d A-38. |
| 0.18 | 2026-10-09 | **Tali Box:** tali visual Verlet dari Grab Point ke Box (3.5, 10.2), physics tetap `SpringJoint2D`. Ditambah OQ-31, OQ-32, asumsi A-39 s/d A-43. |
| 0.19 | 2026-10-09 | **Konfirmasi A-39 s/d A-43:** posisi ujung tali di roket dapat dituning, panjang tali mengikuti jarak roket-Box, ringan (awal 8 titik, 3 iterasi), warna diatur developer. A-32 s/d A-38 masih menunggu konfirmasi. |
| 0.20 | 2026-10-09 | **Konfirmasi A-32 s/d A-38:** spawn pop memakai easing in-out. **Pengaturan kualitas grafis ditolak** (A-36, OQ-30 dibatalkan): tidak ada opsi grafis untuk pemain; `devicePixelRatio` ditentukan developer. Settings = slider Musik dan slider SFX (OQ-33). Semua asumsi A-01 s/d A-43 kini terkonfirmasi. |
| 0.21 | 2026-10-09 | **Pause (9.8):** semua berhenti termasuk audio; hanya dari Spawning/Playing; resume langsung; Pause Menu tanpa Main Menu; auto-pause saat tab tersembunyi; `Esc` menutup lapisan UI teratas. OQ-34, A-44 s/d A-50. |
| 0.22 | 2026-10-09 | **Save system (8.1):** progress, tutorial yang dilihat, volume; label Play/Continue di Main Menu. A-51 s/d A-55. |
| 0.23 | 2026-10-12 | **Level Authoring diganti Tilemap (7.4):** menggantikan gambar penuh 1280x720 + collision manual. Menggunakan Unity 2D Tilemap (Grid) dengan TilemapCollider2D + CompositeCollider2D untuk Platform dan Boundary. |
| 0.24 | 2026-10-13 | **Efek Squish & Stretch Roket (10.2):** Menambahkan efek visual prosedural squish & stretch serta dorongan vertikal ke atas pada SpriteRenderer Body dan kedua Thruster saat tombol Thrust aktif via `RocketVisual`. |
| 0.25 | 2026-10-13 | **Penyempurnaan Squish & Crash Visual (10.2):** Pemisahan frekuensi/amplitudo squish antara Body (~5%, 18 Hz) dan Thruster (~10%, 34 Hz, punchy), serta memastikan seluruh SpriteRenderer Thruster & Flame disembunyikan saat roket meledak via `ExplosionEffect`. |
| 0.25.1 | 2026-10-14 | **Sinkron arah art:** vektor di Figma (bukan Krita), tile 360 x 360 px = 1 unit, PPU 360; tanpa pixel art dan shader smoothing (eksperimen tile pixel dibatalkan). Grid Tilemap 1 x 1 unit. Sisa teks gambar level 1280 x 720, PPU 40, dan collider manual dibersihkan (1, 3.3, 6, 7.4, 7.5, 10.1, 10.4, OQ-8, glosarium). A-56 s/d A-58. |
| 0.26 | 2026-10-16 | **Optimasi & Responsivitas WebGL Mobile (M10):** Custom WebGL Template `Responsive` (100% fluid viewport untuk iframe itch.io & fullscreen, `touch-action: none`, batas `devicePixelRatio` maksimal 1.5 di mobile/tablet). Pemasangan `RotateDevicePrompt` & `ControlSchemeDetector` di scene `MainMenu` dan `Game`. Perbaikan presisi multi-touch `VirtualTouchButton` (melacak `activePointerId`, menghapus pembatalan `OnPointerExit` saat jari bergeser). |
| 0.27 | 2026-10-16 | **Audit & Sinkronisasi Dokumentasi:** Checklist MVP (12.1) dicentang sesuai penyelesaian M1–M10; pembersihan OQ-20/OQ-21 yang kontradiktif/duplikat di tabel 14.1; penambahan `A-59` serta pembaruan status asumsi terverifikasi di Register Asumsi (14.2); perbaikan penomoran versi Changelog. |
| 0.28 | 2026-10-16 | **Desain Transisi Antar Scene & Transisi Antar Level (9.2, 9.3, 10.2):** Pemisahan tegas antara **Transisi Antar Scene** (`MainMenu` ⇄ `Game`, sapuan tirai kiri ke kanan dengan slot `Transition Sprite` `1280x720`) dan **Transisi Antar Level** (cutout/lubang transparan mengikuti siluet roket `Rocker_cutout.png` saat menang di `LandingZone`, luar hitam). Ditambah OQ-35 s/d OQ-39 dan asumsi A-60 s/d A-67. |
| 0.29 | 2026-10-17 | **Penghapusan `StartScreen` & Partikel Thruster Flat Cel-Shaded (9.2, 10.2):** Menghapus layar `StartScreen` yang redundan sehingga game langsung masuk ke `MainMenuScreen`. Mengganti `SpriteRenderer` statis pada `FlameLeft`/`FlameRight` di `Rocket.prefab` dengan `ParticleSystem` bergaya flat cel-shaded (`GradientMode.Fixed` selaras palet `Rocker_body_F1.png`, alpha 100% solid opaque shrink-to-zero). |
| 0.30 | 2026-10-17 | **Animasi 2-Frame Line-Boil Roket & Landing Squish (10.2, 10.4, 16):** Menambahkan animasi 2-frame (4 FPS) pada badan roket (`Rocker_body_F1/F2.png`) dan thruster (`Thruster_F1/F2.png`), serta efek satu siklus *Landing Squish & Jiggle* saat mendarat bertumpu pada thruster di `RocketVisual`. Audit dan sinkronisasi penuh seluruh dokumentasi. |
| 0.31 | 2026-10-17 | **Juicy Spawn Pop, Dynamic Landing Dust, Screen Shake & Explosion Outlines (10.2):** Menambahkan semburan debu dinamis ber-outline saat mendarat (`LandingDustEffect`), 3-fase spawn pop elastis dan letupan spark (`RocketSpawnTimer`), screen shake prosedural trauma decay (`LevelCameraFitter`), outline ledakan asap/spark tanpa alokasi GC & serpihan fisik thruster (`ExplosionEffect`), serta haptic feedback di WebGL mobile (`PlatformSignals.jslib`). |
| 0.32 | 2026-10-22 | **Sistem 4 Warna Puzzle, Modulasi Hex & Pad Counter (3.5, 10.4):** Implementasi 4 tipe warna puzzle (`BoxColorType`: Merah `#FF2E8A` + Rectangle, Hijau `#3CFFAE` + Triangle, Biru `#759CEA` + Circle, Orange `#FFB49E` + Star) dengan modulasi `SpriteRenderer.color`, sinkronisasi visual Box & Pad realtime via Inspector, sinkronisasi otomatis Box di atas BoxSpawnPad, serta penampil counter teks angka multi-box pada SwitchPad. |
| 0.33 | 2026-10-22 | **Refactor BoxSpawnPad, Animasi 2-frame Line-Boil, Hover Bobbing & Thruster Flame (3.5, 10.4):** Pengubahan nama dari HomePad menjadi BoxSpawnPad, penambahan animasi 4 FPS line-boil (Body, Thrusters, Pad), efek floating hover & thruster push, serta ParticleSystem thruster dengan modulasi warna hex 4 tipe puzzle (#FF2E8A, #3CFFAE, #759CEA, #FFB49E). |
| 0.34 | 2026-10-22 | **Polish Visual BoxSpawnPad Thruster & Simbol Buta Warna (3.5, 10.4):** Penyesuaian ukuran partikel thruster flame agar pas dengan corong thruster pad (startSize 0.45..0.70), penambahan siluet outline #140A34 (FlameLeftOutline/FlameRightOutline), penerapan 4-step cel-shaded color gradient (#FFE066 -> #F48C2A -> ModulateColor pad -> DarkShade), dan perlindungan sprite simbol aksesibilitas (PadSymbol) agar tetap berwarna putih murni (tanpa modulasi) demi aksesibilitas buta warna. |
| 0.35 | 2026-10-22 | **Juicy Pop-out Efek Spawn Box dengan Variasi Acak (3.5, 10.2):** Menambahkan animasi 3-fase elastis (Stretch -> Impact Squash -> Settle) pada Box saat spawn dengan variasi tilt acak (±14°), offset gerak acak, dan semburan partikel spark bintang tajam ber-outline #140A34 (SpawnSpark/SpawnSparkOutline). |
| 0.36 | 2026-10-28 | **LandingZone 2-Frame Animations, Pulse Signal Glow, Foliage Shaders & Background Ambient Particles (10.4):** Animasi 2-frame line-boil 4 FPS pada LandingZone (Root, Tower, Power, Signal), efek lampu sinyal redup-terang pelan (SignalLightPulse, #43FF62) via sprite glow tanpa komponen Light2D (mencegah blackout unlit fallback URP 2D), partikel debu ambient background berkedip melayang (BackgroundParticles, lingkaran halus CircleParticle.png, #FAC5F4 alpha 75%, sorting order -9), serta integrasi shader foliage (FoliageLit, sulur tanaman interaktif) dan garis siluet Tilemap (TilemapCompositeOutline). |
| 0.37 | 2026-10-31 | **Sistem Area-Based Level, Popup Settings, Polish Slider & Tipografi FredokaOne (8.1, 9.2, 9.4, 9.5, 14):** Penyatuan Level & Area Select dalam satu layar terpadu (10 level per Area format 1-1 s/d 1-10, syarat buka area baru minimal 8 level selesai, 2 level opsional, tombol Next Area muncul dinamis). Settings dikonversi menjadi popup window dengan background dimmer gelap dan animasi popout show/hide. Visual polish slider: knop lingkaran pink #FF2E8A + animasi scale elastis (SliderKnobJuice), bar kapsul rounded #140A34 (SliderBarRounded.png). Efek juice tombol Main Menu (MenuButtonJuice) dan standarisasi font FredokaOne-Regular SDF di seluruh scene dan prefab. |
| 0.38 | 2026-11-01 | **Tema Visual Level Select, Shader Highlight Bintang, Transisi Menu & Toggle Pause (9.2, 9.3, 9.4, 9.8):** Penomoran ubin level polos (1, 2, 3...), 3 state visual ubin (Completed + bintang shader highlight GPU, Unlocked, Locked), bingkai 9-slice SelectLevelFrame, tema modular AreaData (background, planet, 1-3 warna partikel), latar belakang StarParticles modular, rotasi konstan planet via UIRotator, efek melayang naik-turun SelectLevelRocket via UIFloatingBobber dengan partikel thruster di belakang bodi, transisi sapuan bawah-ke-atas MenuWipeTransition antara MainMenu dan LevelSelect, serta toggle pause/unpause tombol keyboard 'P'. |
| 0.39 | 2026-11-03 | **Easter Egg Level Select, Navigasi Area Sprite-Based, Detector Fokus Web PC & Kompatibilitas Safari (9.2, 9.6, 11):** Penambahan interaksi easter egg pada roket Level Select (`LevelSelectRocketInteraction`, klik 7x meluncur ke pojok kiri atas + ledakan screen shake & audio + respawn elastis) dan Planet (`LevelSelectPlanetInteraction`, pengecilan 10% per klik dengan squash & stretch, klik ke-5 lenyap dan respawn elastis, rotasi konstan via `UIRotator`). Tombol Next/Prev navigasi area menggunakan sprite terpadu (`AreaButtonUnpressed_Open.png`, `AreaButtonPressed_Open.png`, `AreaButton_Locked.png`, `LeveLockIcon_Light.png`) tanpa teks TMP, dan tombol Prev dicerminkan horizontal. Pembersihan navigasi keyboard pada mobile (`MobileNavigationUtility`, nonaktifkan keyboard shortcut cue `[P]` dan `[R]` di HUD mobile). Singleton `WebPCNavigationFocusDetector` (`DontDestroyOnLoad`) untuk otomatis melepas fokus UI saat ada aktivitas mouse (gerakan >=1px / klik) dan mengembalikan fokus saat navigasi keyboard. Optimasi memori WebGL Safari iPad (alokasi awal 256 MB) dan penambahan `#orientation-overlay` responsif di template HTML WebGL untuk meminta pemain memutar perangkat ke landscape saat di mode portrait. |
| 0.40 | 2026-11-04 | **SwitchPad Universal 'Any', Hover Bobbing, Sharpness UI & Isolasi Navigasi Ingame (3.2, 3.5, 9.1, 9.6, 10.4):** Penambahan tipe warna puzzle BoxColorType.Any (#FDF1FF) pada SwitchPad yang menerima semua jenis Box (Merah, Hijau, Biru, Orange). Sinkronisasi visual DropZone dinamis (DropZone_Red, DropZone_Green, DropZone_Blue, DropZone_Orange, DropZone_Any 1) dan simbol aksesibilitas (hidden untuk Any). Eliminasi deformasi squash/scale pada SwitchPad saat Box mendarat dengan ukuran skala paten 0.3. Penambahan efek melayang (hover bobbing 2.5 Hz, amplitudo 0.04) dan thruster push serasi dengan BoxSpawnPad. Isolasi tombol Pause & Restart di HUD ingame (Navigation.mode = None) agar tidak bentrok dengan tombol gerak WASD / Panah roket pada Web PC. Pengaktifan MipMap & Trilinear filtering serta padding 2-4px pada seluruh sprite button UI untuk mencegah artefak pixelated saat hover/tilt. Perbaikan partikel thruster SelectLevelRocket agar terus menyala mulus saat respawn pop setelah easter egg meledak. |
| 0.41 | 2026-11-05 | **Polish Tutorial Popup, Lokalisasi English, Pembersihan Foliage & Tooling/Juice Fix (9.7, 10.4, 16):** Desain ulang visual Tutorial Popup (panel 860x520 MainMenuButtonFrame_Solid, tombol Continue 280x78 PlayButton_Solid font 30px, padding 20px antara gambar dan teks, lokalisasi Bahasa Inggris dengan highlight TMPro #FF2E8A, integrasi ikon tombol PC via TMPro Sprite Asset PCButtonIcons_Atlas, dan transisi pop-in Back-Ease-Out serta pop-out unscaled time). Pembersihan total InteractiveVine (skrip, prefab, material, dan shader VineHangingLit). Guard IsPrefabDiskAsset() pada TilemapCompositeOutline mencegah instansiasi yatim di scene. Pembatasan tilt rotasi MenuButtonJuice hanya saat hover mouse fisik. |
| 0.42 | 2026-11-06 | **MenuButtonJuice Tutorial ConfirmButton, Web PC Focus Integration & Unit Tests (9.7, 10.4):** Penambahan komponen `MenuButtonJuice` pada `ConfirmButton` `TutorialPopupScreen` (efek hover scale up 1.05x dan random tilt miring 2.5 derajat seperti tombol UI lainnya). Integrasi navigasi input `WebPCNavigationFocusDetector` dan `ScreenRouter` untuk `TutorialPopupScreen`: saat popup tutorial terbuka, `IsGameplayHudActive` bernilai `false` sehingga input navigasi keyboard langsung memberikan fokus seleksi pada tombol Continue (`FocusDefaultSelectable`), dan pergerakan mouse langsung membersihkan fokus agar kontrol dialihkan ke kursor mouse. Penambahan EditMode unit test pada `TutorialPopupScreenTests` dan `WebPCNavigationFocusDetectorTests`. |
| 0.43 | 2026-11-06 | **Sprite Sequence Animation Tutorial 1, Perbaikan TutorialPopupScreen & Unit Tests (9.7, 10.4):** Penambahan 9 frame animasi sprite sequence untuk Tutorial 1 (kontrol roket dasar `Tutorial_1_F1.png`–`Tutorial_1_F9.png` di `Assets/_Project/Art/Tutorial/Tutorial 1` dengan kecepatan 6 FPS pada `Tutorial_BasicControls.asset`). Perbaikan logika tampilan `TutorialPopupScreen` (pengaktifan GameObject `animationDisplay` dan inisialisasi instan frame pertama saat coroutine sequence berjalan, serta penonaktifan display dan pembersihan referensi sprite saat frame kosong atau popup ditutup). Penambahan unit tests EditMode di `TutorialPopupScreenTests` untuk validasi 9 frame Tutorial 1 dan siklus aktivasi/reset display animasi. |
| 0.44 | 2026-11-07 | **Door 9-Slice & 2-Frame Open/Close Animation, Tutorial Pop-In/Out Juice & Inline Icon Sharpness (3.2, 9.7, 10.4):** Implementasi 9-slice (`SpriteDrawMode.Sliced`, `BoxCollider2D.autoTiling = true`, PPU 360) serta animasi 2-frame (4 FPS) status tertutup (`WallClose_F1/F2`) dan terbuka (`WallOpen_F1/F2`) pada `Door.cs` & `Door.prefab`. Penyempurnaan efek pop-in overshoot (1.12x, 0.32s) & pop-out anticipation (1.06x, 0.22s) + backdrop fade pada `TutorialPopupScreen`, penyesuaian kecepatan animasi tutorial ke 3 FPS, serta peningkatan ketajaman ikon inline `PCButtonIcons_Atlas` (MipMap + Aniso 4 + glyph scale 1.4). |
| 0.45 | 2026-11-08 | **Perbaikan Sinkronisasi Judul Level HUD saat Scene Dimuat & Opasitas VirtualTouchButton (9.1, 9.3):** Perbaikan bug judul level di `HudScreen` yang tertahan di `LEVEL 01` saat pertama kali masuk ke `Game.unity`, penambahan aset sprite tombol virtual (`VirtualButtonUp`, `VirtualButtonLeft`, `VirtualButtonRight`), serta peningkatan opasitas tombol sentuh saat ditekan (`pressedAlpha`) menjadi 100% (`1.0`). |
| 0.46 | 2026-11-09 | **Kabel Indikator SwitchPad-ke-Door, Inspector Preview Debugger Mobile/PC & Eliminasi Artefak Pixelated (3.2, 3.5, 7.5, 10.4):** Implementasi kabel penghubung visual (`SwitchPadWire`) dengan shader outline `#140A34` (`OutlinedLine2D.shader`), sinkronisasi warna inti sesuai warna SwitchPad, sorting order 0 di belakang pad & pintu, custom editor waypoint koordinat dunia, serta penguncian anchor saat Play Mode agar tidak ikut terombang-ambing saat pad melayang. Penambahan fitur Inspector debugger pada `LevelCameraFitter` untuk beralih instan antara preview Mobile (hybrid zoom) dan PC (overview). Eliminasi total efek pixelated pada objek bergerak/animasi melalui optimasi 53 tekstur `LevelComponent` & 8 tekstur `Rocket` ke Uncompressed RGBA32 tanpa Mipmaps (`FixVisualSharpnessTool`), pengaktifan interpolasi fisika `m_Interpolate = 1` (`Interpolate`) pada `Rocket`, `Box`, dan seluruh level prefab (`Level_01` s/d `Level_20`), serta pengaktifan FXAA pada kamera utama `Game.unity`. |
| 0.47 | 2026-11-09 | **Penyerapan Box Alami, Cue Grid System & Transmisi Data Kabel ke Pintu (3.2, 3.5, 10.4):** Pelepasan kargo alami dengan simulasi fisika penuh hingga menabrak platform `SwitchPad` (`OnCollisionEnter2D`/`OnCollisionStay2D`) sebelum squash, tanpa ditarik paksa ke tengah (posisi X mendarat dipertahankan penuh). Animasi squash vertikal (0.22s) dan semburan letupan spark cerah (tanpa siluet gelap). Indikator kargo grid Cue di atas pad (`Cue<Color>_Empty` dan `Cue<Color>_Fill`, skala 1.45, jarak 1.8). Penundaan terbukanya pintu dengan transmisi sinyal partikel data di sepanjang `SwitchPadWire` (kecepatan 3.6 unit/s, white-hot core, unlit trail, semburan spark elektrik, letupan terminal pada Door, dan jeda mikro 0.10s sebelum pintu terbuka). Pembuatan suite pengujian unit `SwitchPadCueTests.cs` (6 test lulus 100%). |
| 0.48 | 2026-11-10 | **Partikel Debu Pendaratan Box & Pembersihan Technical Debt Audit (3.5, 10.2, 10.4):** Implementasi semburan debu ganda cel-shaded pada Box saat menyentuh tanah (`BoxLandingDustEffect`, `LandingDust` sortingOrder -1, `LandingDustOutline` sortingOrder -2 ber-outline `#140A34` tanpa GC). Pembersihan dead code `MovementInput*` dan `IBoxColorProvider`, eliminasi reflection pada `SwitchPadWire` (migrasi ke public `door.SwitchPad`), penanganan obsolete `FindObjectsSortMode` di Unity 6, serta guard audio thruster loop `AudioPlayer`. Suite unit test `BoxLandingDustEffectTests` (139/139 test lulus 100%). |
| 0.49 | 2026-11-24 | **Sinkronisasi Penuh Repositori (`ba73e93c`):** Pembaruan header ke `v0.49`. Rekonsiliasi `3.3`, `3.4`, `5.4`, `6.`, `14.1` (`OQ-17`, `OQ-25`) dengan implementasi aktual `LandingArea.CheckAllPartsInside()` (wajib 4 bagian roket + kedua thruster menapak + Tip tidak menyentuh) serta gap `TipDetector.hazardLayers = 32513` (`LandingZone` & `StartPad` masih hazard di kode/Physics2D saat ini); sinkronisasi `BoxColorDefinition` + `BoxColorPalette` + `BoxColorType.Any` + `SwitchPadWire` (`6.8 unit/s`, `0.45–0.95s`, jeda `0.06s`, cel-shaded runner); pembaruan `4.1`–`4.2` & `A-14`/`A-32`/`A-38`/`A-42` ke `AddTorque` (`turnTorque = 4.5`, `angularDrag = 5.5`, `maxAngularVelocityDegreesPerSecond = 130`, `spawnDurationSeconds = 0.35`, `winTransitionDelaySeconds = 1.35`, lebar tali `0.28`); dokumentasi Mobile Hybrid Camera (`LevelCameraFitter` + `LevelCameraMath`), warna transisi `#140A34` & timing `LevelTransitionScreen` (`0.65/0.30/0.35/0.75s`), `LevelSelectPager` `NextButton` tampil terkunci saat `<8`, `MainMenu.unity` `ScreenSpaceCamera` & `SceneTransitionSystem` `1920x1080`, Tutorial 1 (`3 FPS`) & Tutorial 2 (`Tutorial_CargoBox`, 14 frame `6 FPS`, Level 4), `RocketScanEffect`, `DoorVisual` (sparks/steam puff), catatan `VineRopeVisual` belum dipasang di level, status kompresi WebGL `ProjectSettings`, serta status 20 slot level (Level 1–4 playable, Level 5–20 stub). |
| 0.50 | 2026-12-02 | **Sinkronisasi Audio & Physics2D (`2d9e763`):** Pembaruan header ke `v0.50`. Koreksi catatan `Physics2DSettings.asset` di 3.4 & 5.4 (matriks kolisi tidak lagi seluruhnya `f`, gap tersisa pada `TipDetector.hazardLayers = 32513`); audio BGM & SFX (`MainBGM.ogg`, `button_click.wav`, `button_hover 1.ogg`, `rocket_explode.ogg`, `rocket_thruster.ogg`, event `ui_hover`, serta ducking BGM saat transisi scene) disinkronkan di `AUDIO_ECHOFORGE.md` & `ARCHITECTURE.md`. |
