# Project Rocket — Architecture & Code Guidelines (v0.9)

> Dokumen ini menjelaskan **bagaimana kode dan aset disusun**.
> Untuk **apa yang dibuat** (gameplay, aturan, level), lihat `PROJECT_ROCKET_PRD.md`.
> Ditujukan untuk developer dan AI agent yang bekerja di repo ini.

---

## 0. Cara Membaca Dokumen Ini (untuk Agent)

- Jika ada konflik soal **gameplay/aturan game**, `PROJECT_ROCKET_PRD.md` menang.
- Jika ada konflik soal **struktur kode, penamaan, dan gaya penulisan**, dokumen ini menang.
- **[DECIDED]** = final. **[ASSUMPTION]** = asumsi sementara; beri komentar di kode jika bergantung padanya.
- Sebelum menulis kode: baca Bagian 3 (layer), Bagian 9 (modul), dan **Bagian 13 (Code Guidelines, wajib dipatuhi)**.
- Jangan menambah framework, singleton global, DI container, atau Addressables tanpa persetujuan developer (lihat Bagian 12).
- Jika ragu di mana sebuah kelas harus diletakkan, tanyakan: *"apa satu tugasnya, dan layer mana yang paling rendah yang cukup untuk tugas itu?"*

---

## 1. Tujuan Arsitektur [DECIDED]

1. **Data, Visual, dan Sistem terpisah.** Mengganti art (placeholder → pencil style) atau nilai tuning tidak boleh menyentuh logika.
2. **Modular dan mudah di-extend.** Mekanik baru (misalnya Wind Zone, warna Box baru) ditambah dengan menambah modul, bukan mengubah modul lama.
3. **Membuat level mudah dan cepat.** Level adalah prefab yang digambar/dirakit di editor; menambah level tidak butuh perubahan kode.

Prinsip pendukung: sederhana, mudah dibaca, **tidak over-engineering** (game kecil, satu developer).

---

## 2. Teknologi

| Item | Nilai |
|---|---|
| Engine | Unity **6000.6.0f1**, **URP 2D** |
| Bahasa | C# |
| Target | WebGL (PC dan mobile browser) |
| Level art | Gambar level 1280 x 720 (Krita) sebagai `SpriteRenderer` + `PolygonCollider2D`/`EdgeCollider2D` manual untuk boundary dan platform. **Tanpa SpriteShape** |
| Input | Unity **Input System** package, dibungkus abstraksi `IRocketInputSource` **[DECIDED]**. Tiga aksi (`Thrust`, `TurnLeft`, `TurnRight`) didefinisikan di satu `InputActionAsset`, tiap aksi punya beberapa binding aktif bersamaan (Thrust: `W`/Panah Atas/Spasi; TurnLeft: `A`/Panah Kiri; TurnRight: `D`/Panah Kanan). Struktur ini harus mendukung **rebinding** (UI Settings Post-MVP); override disimpan lewat `SaveService` |
| Fisika | Physics 2D (`Rigidbody2D`), logika fisika di `FixedUpdate` |
| Resolusi referensi | **1280 x 720 px**. Level Frame 32 x 18 unit (40 px per unit). Canvas Scaler UI: *Scale With Screen Size*, reference 1280 x 720, mode *Expand* agar UI tidak terpotong **[ASSUMPTION]** |
| Tidak dipakai | DI container, Addressables, ECS/DOTS, singleton global |

---

## 3. Layer dan Assembly Definition [DECIDED]

Kode dibagi menjadi 5 layer. Tiap layer adalah satu **Assembly Definition** (`.asmdef`) agar compiler sendiri yang menolak dependensi terlarang. Ditambah satu assembly khusus editor.

| Layer | Assembly | Isi | Boleh bergantung pada |
|---|---|---|---|
| **Data** | `ProjectRocket.Data` | ScriptableObject: config, `LevelData`, `LevelCatalog`, definisi warna Box, event channel | tidak ada |
| **Core** | `ProjectRocket.Core` | Aturan game dalam **C# murni** (tanpa MonoBehaviour): state machine, resolver hasil, progression | Data |
| **Gameplay** | `ProjectRocket.Gameplay` | MonoBehaviour di dunia game: roket, Tip, Grabber, Box, pad, Pintu, Landing Zone, `LevelRoot` | Data, Core |
| **Presentation** | `ProjectRocket.Presentation` | VFX, SFX, UI, animasi sprite, efek visual | Data, Core |
| **App** | `ProjectRocket.App` | Composition root: bootstrap, `LevelLoader`, `GameStateManager`, input, save | Data, Core, Gameplay |
| **Editor** | `ProjectRocket.Editor` | Tool editor: validator level, gizmo, play-from-level | semua (hanya Editor) |

**Aturan dependensi (tidak boleh dilanggar):**

```
Data  ←  Core  ←  Gameplay  ←  App
  ↖        ↖
    Presentation   (Presentation TIDAK boleh mereferensi Gameplay maupun App)
```

- Panah hanya boleh mengarah ke layer yang lebih rendah. Tidak ada referensi melingkar.
- **Presentation tidak pernah memanggil Gameplay.** Ia hanya **mendengarkan event** dan membaca data. Inilah yang membuat visual bisa diganti tanpa menyentuh logika.
- **Gameplay tidak tahu Presentation ada.** Ia hanya mengirim event.
- Namespace mengikuti assembly: `ProjectRocket.Data`, `ProjectRocket.Core`, dst.

---

## 4. Struktur Folder [DECIDED]

```
Assets/
├── _Project/
│   ├── Art/                     (gambar level, sprite objek; lihat ART_GUIDELINES.md)
│   ├── Audio/
│   ├── Data/                    (asset ScriptableObject)
│   │   ├── Config/              (RocketConfig.asset)
│   │   ├── Levels/              (LevelData_01.asset, ..., LevelCatalog.asset)
│   │   ├── BoxColors/           (BoxColor_Red.asset, ...)
│   │   └── EventChannels/       (OnRocketDestroyed.asset, ...)
│   ├── Prefabs/
│   │   ├── Rocket/
│   │   ├── LevelElements/       (Box, Pads, Door, LandingZone, Platform)
│   │   └── Levels/              (Level_Template, Level_01, ...)
│   ├── Scenes/
│   │   ├── Bootstrap.unity
│   │   ├── MainMenu.unity
│   │   └── Gameplay.unity
│   ├── Scripts/
│   │   ├── Data/                (ProjectRocket.Data.asmdef)
│   │   ├── Core/                (ProjectRocket.Core.asmdef)
│   │   ├── Gameplay/            (ProjectRocket.Gameplay.asmdef)
│   │   │   ├── Rocket/
│   │   │   └── Level/
│   │   ├── Presentation/        (ProjectRocket.Presentation.asmdef)
│   │   ├── App/                 (ProjectRocket.App.asmdef)
│   │   └── Editor/              (ProjectRocket.Editor.asmdef)
│   └── Tests/
│       └── EditMode/            (tes untuk Core)
└── Docs/
    ├── PROJECT_ROCKET_PRD.md
    └── ARCHITECTURE.md
```

---

## 5. Pemisahan Data / Sistem / Visual [DECIDED]

| Aspek | Tempatnya | Aturan |
|---|---|---|
| **Data** | ScriptableObject (layer Data) | **Read-only saat runtime.** Jangan menyimpan state yang berubah di asset (nilainya bisa "bocor" antar sesi play di editor). State runtime disimpan di field kelas biasa. |
| **Sistem / logika** | Core (C# murni) dan Gameplay (MonoBehaviour) | Tidak merujuk sprite, partikel, atau audio. |
| **Visual** | Presentation, dan child `Visual` di tiap prefab | Hanya mendengarkan event/state. Tidak pernah mengubah logika. |

### 5.1 Pola Prefab Entitas: Root Logika + Child `Visual`

Setiap entitas (roket, Box, Pintu, pad) memakai pola yang sama:

```
Box (prefab)
 ├─ [root]   Rigidbody2D, Collider2D, Box (script logika)
 └─ Visual   SpriteRenderer, BoxVisual (script visual), efek/suara lokal
```

- Script di root = **logika**. Script di `Visual` = **tampilan**.
- `Visual` boleh dibuang atau diganti tanpa membuat game rusak (game tetap jalan tanpa visual).
- `Visual` mendengarkan **event lokal** komponen root (C# event) untuk hal yang hanya relevan pada entitas itu (misalnya Pintu terbuka), dan **event channel global** hanya untuk hal lintas sistem.

### 5.2 Struktur Prefab Roket

```
Rocket (prefab)
 ├─ [root]        Rigidbody2D, body Collider2D, RocketThrustMotor, RocketTurnMotor, RocketBodyActivator
 ├─ Thruster      (Transform: posisi nyala api; hanya untuk visual/VFX)
 ├─ Tip           Collider2D (layer Tip), TipDetector
 ├─ GrabPoint     Grabber, BoxAttachment
 └─ Visual        RocketVisual, ThrusterEffects, audio thruster
```

### 5.3 Placeholder Art [DECIDED]

Fase saat ini memakai **placeholder shape sederhana** (daftar lengkap di PRD 10.4): roket dari persegi panjang + segitiga, gambar level placeholder berupa blok abu gelap, pad/Box/Pintu dari persegi berwarna.

- Semua placeholder dipasang di **child `Visual`** setiap prefab. **Dilarang** menaruh sprite placeholder di root logika.
- Pakai sprite bawaan Unity (2D > Sprites) dan warna datar. Tidak ada aset final dulu.
- **Tip** diberi warna menonjol agar mudah dibedakan.
- Mengganti ke art pencil vector nanti hanya mengubah isi `Visual`, tanpa menyentuh kelas Gameplay atau Core.

### 5.4 Animasi: Transformasi di Engine [DECIDED]

- **Tidak ada animasi sprite per frame.** Animasi dibuat lewat **transformasi** (posisi, rotasi, skala, warna/alpha) pada satu sprite per elemen, atau lewat **ParticleSystem**.
- Mekanisme: Unity **Animation clip/Animator** (kurva Transform dan warna `SpriteRenderer`) atau ParticleSystem dengan sprite sederhana. **Jangan menambah library tween pihak ketiga** tanpa persetujuan developer.
- Semua animasi berada di child **`Visual`** dan dipicu oleh event/state. Animasi **tidak boleh** mengubah collider atau logika (collider berada di root, bukan di `Visual`).
- Contoh **[ASSUMPTION]**: nyala thruster = sprite `Rocket_Flame` yang skalanya berdenyut saat Thrust; ledakan = ParticleSystem + roket di-scale/fade; Pintu = bergeser/berskala; Box/Pad = "pop" skala saat grab/release.
- Daftar dan aturan art-nya: `ART_GUIDELINES.md` Bagian 7.

---

## 6. Komunikasi Antar Sistem [DECIDED]

Dua jalur, dipilih berdasarkan jangkauan:

| Jangkauan | Mekanisme | Contoh |
|---|---|---|
| **Dalam satu prefab** | Referensi langsung (`[SerializeField]`) atau C# event lokal | `Door` mendengarkan `SwitchPad` yang ditautkan lewat Inspector |
| **Lintas sistem** | **ScriptableObject event channel** | `OnRocketDestroyed` dari Gameplay ke UI dan efek |

Event channel yang berlebihan membuat alur sulit dilacak. **Jangan jadikan semuanya event channel.** Jika dua objek hidup di prefab yang sama, pakai referensi langsung.

### 6.1 Daftar Event Channel Global

Penamaan dan aturan event: lihat 13.4.

| Event | Payload | Dikirim oleh | Didengar oleh |
|---|---|---|---|
| `OnControlInputChanged` | `RocketControlInput` (thrust, belok kiri, belok kanan) | `InputReader` | `RocketThrustMotor`, `RocketTurnMotor`, `GameStateManager`, `ThrusterEffects` |
| `OnTipCrashed` | tidak ada | `TipDetector` | `GameStateManager` |
| `OnLandingZoneReached` | tidak ada | `LandingZone` | `GameStateManager` |
| `OnRocketDestroyed` | tidak ada | `GameStateManager` | `ExplosionEffect`, audio, UI |
| `OnLevelCompleted` | tidak ada | `GameStateManager` | `WinScreenUI`, `SaveService` |
| `OnGameStateChanged` | `GameState` | `GameStateManager` | `RocketBodyActivator`, `RocketThrustMotor`, `RocketTurnMotor`, UI |
| `OnLevelLoaded` | `LevelData` | `LevelLoader` | `GameStateManager`, HUD |
| `OnRestartRequested` | tidak ada | `GameStateManager` (setelah jeda lose), tombol Retry | `LevelLoader` |
| `OnNextLevelRequested` | tidak ada | tombol Next | `LevelLoader` |

Catatan:
- `OnTipCrashed` dan `OnLandingZoneReached` adalah **laporan mentah**. `OnRocketDestroyed` dan `OnLevelCompleted` adalah **hasil resmi** setelah diputuskan `OutcomeResolver` (lihat 8.2). Pemisahan ini yang membuat aturan prioritas ("win menang jika bersamaan") bisa diterapkan di satu tempat.
- Tipe channel: `VoidEventChannel`, `RocketControlInputEventChannel`, `GameStateEventChannel`, `LevelDataEventChannel`. Tambah tipe baru hanya jika ada payload baru.

---

## 7. Sistem Level [DECIDED]

### 7.1 Konsep

- **Satu scene `Gameplay` permanen** berisi hal yang sama di semua level.
- **Setiap level = satu prefab** yang dimuat ke dalam `LevelRoot` saat runtime.
- **`LevelData`** (ScriptableObject) menautkan metadata level ke prefab-nya.
- **`LevelCatalog`** (ScriptableObject) berisi daftar `LevelData` berurutan.

```
Gameplay (Scene)
 ├─ Systems       GameStateManager, LevelLoader, InputReader
 ├─ Main Camera   (orthographic, statis)
 ├─ UI Canvas     tombol touch, layar win, pause
 └─ LevelRoot     (kosong; tempat prefab level di-instantiate)

Level_05 (prefab)
 ├─ [root]        komponen LevelRoot (referensi StartPad, dll)
 ├─ LevelArt      SpriteRenderer (gambar level 1280 x 720, PPU 40, posisi (0, 0))
 ├─ Collision     PolygonCollider2D / EdgeCollider2D (layer Platform dan Boundary)
 ├─ StartPad
 ├─ LandingZone
 ├─ HomePad_Red  + Box_Red
 ├─ SwitchPad_Red
 └─ Door_A        (ditautkan ke SwitchPad_Red lewat Inspector)
```

Roket **bukan** bagian prefab level. Roket adalah prefab terpisah yang dibuat `LevelLoader` di posisi `StartPad`. Komponen `LevelRoot` di akar prefab level menyimpan referensi `StartPad` sehingga `LevelLoader` tidak mencari berdasarkan nama.

### 7.2 Alur Runtime

```
Pilih level → LevelLoader membaca LevelData dari LevelCatalog
→ Instantiate prefab level ke LevelRoot
→ Spawn roket di StartPad
→ OnLevelLoaded → state Ready
→ input pertama → Playing
→ Win  (OnLevelCompleted)      → LevelLoader memuat level berikutnya
→ Lose (OnRocketDestroyed)     → jeda singkat → OnRestartRequested → LevelLoader memuat ulang level yang sama
```

### 7.3 Restart = Instantiate Ulang [DECIDED]

Restart dilakukan dengan **menghapus prefab level lama lalu meng-instantiate yang baru**. Seluruh isi level (Box, Pintu, Switch Pad) otomatis kembali ke kondisi awal, tanpa fungsi `Reset()` per objek.

Langkah wajib di `LevelLoader`:
1. `SetActive(false)` pada level lama terlebih dulu, karena `Destroy()` baru berlaku di akhir frame dan trigger/tabrakan level lama masih bisa memicu win/lose ganda.
2. `Destroy` level lama.
3. `Instantiate` prefab yang sama.
4. Spawn roket baru (atau pindahkan roket ke `StartPad` dan reset state-nya).
5. Raise `OnLevelLoaded`.

### 7.4 Membuat Level Baru (Alur Kerja Developer)

1. Gambar level di Krita (1280 x 720), ekspor PNG (`ART_GUIDELINES.md` Bagian 6).
2. Duplikat `Level_Template.prefab` → ganti nama `Level_NN`.
3. Buka Prefab Mode. Ganti sprite pada `LevelArt` dengan gambar level baru (PPU 40, posisi (0, 0)).
4. Edit `PolygonCollider2D`/`EdgeCollider2D` di `Collision` mengikuti gambar untuk **boundary dan platform saja** (layer `Platform`/`Boundary`).
5. Taruh prefab objek (Box, Pad, Pintu, Landing Zone); atur warna lewat `BoxColorDefinition`; tautkan `Door` ke `SwitchPad`.
6. Buat `LevelData` baru → isi nomor, nama, referensi prefab → seret ke `LevelCatalog`.

**Level Template** berisi `LevelRoot`, `LevelArt` (kosong), `Collision` (collider boundary frame), `StartPad`, dan `LandingZone` yang sudah terpasang. **Tidak ada perubahan kode** saat menambah level.

### 7.5 Tool Editor (layer Editor)

| Tool | Fungsi |
|---|---|
| `LevelValidator` | Memeriksa level: ada tepat 1 `StartPad` dan `LandingZone`; `LevelArt` berukuran 1280 x 720 di (0, 0) dengan PPU 40; collider boundary menutup frame dan tepat di tepi; setiap Box punya Home Pad dan Switch Pad berwarna sama; Pintu tertaut ke Switch Pad; semua collider/renderer berada di dalam Level Frame; elemen penting tidak berada di Control Safe Zone (PRD 9.1). **Tidak bisa** memeriksa kesesuaian gambar dengan collider |
| `PlayFromLevelTool` | Tombol "Play dari level ini" agar tidak perlu melewati menu |
| `ControlSafeZoneGizmo` | Menampilkan Control Safe Zone di Scene view |
| `LevelFrameGizmo` | Menggambar kotak Level Frame di Scene view (termasuk di Prefab Mode) memakai `LevelFrameConfig`, sebagai acuan saat menggambar level |
| `LevelTemplateCreator` | Membuat level baru dari template |

### 7.6 Level Frame dan Kamera [DECIDED]

Detail aturan dan nilai ada di PRD 7.5. Ringkasan implementasi:

- **`LevelFrameConfig`** (Data) menyimpan ukuran frame. Kamera, gizmo, validator, dan Control Safe Zone membaca nilai yang sama.
- **Level di-instantiate di `LevelRoot` yang berada di (0, 0, 0)**, dan semua level digambar berpusat di (0, 0). Dengan begitu koordinat di Prefab Mode sama dengan koordinat di game.
- **`LevelCameraFitter`** (Presentation) menghitung ukuran kamera: `orthographicSize = max(tinggiFrame / 2, lebarFrame / (2 * rasioLayar))`, dan memposisikan kamera di (0, 0, -10). Dijalankan saat `OnLevelLoaded` dan saat ukuran layar berubah. Perubahan ukuran layar dideteksi dengan membandingkan nilai `Screen.width`/`Screen.height` sebelumnya di `Update` (tanpa alokasi).
- **Background** dibuat cukup besar untuk menutupi area tambahan di rasio layar ekstrem.
- **UI** memakai Canvas Scaler (*Scale With Screen Size*, reference 1280 x 720, *Expand*) dan `Screen.safeArea` untuk posisi tombol touch.
- **WebGL:** canvas mengisi container portal; Unity secara default menyamakan resolusi render dengan ukuran canvas. Jika perlu mengatur sendiri (misalnya `devicePixelRatio` untuk performa mobile), lakukan di template `index.html` **[ASSUMPTION]**.

---

## 8. Core: Game State dan Hasil

### 8.1 Game State

```
Ready → Playing → Won
                ↘ Lost → (restart) → Ready
        Paused (dari Playing)
```

- `GameStateMachine` (C# murni) memegang state dan aturan transisi yang valid.
- `GameStateManager` (MonoBehaviour di App) menghosting mesin itu, mendengarkan event, dan me-raise `OnGameStateChanged`.
- **Ready:** roket diam di Start Pad (physics dibekukan oleh `RocketBodyActivator`). Input pertama (tombol mana pun ditekan) memindah ke `Playing`, dan input itu langsung dipakai `RocketThrustMotor` dan `RocketTurnMotor`.
- **Won [DECIDED: tidak freeze]:** roket **tidak dibekukan**. Motor dimatikan (tidak menerima input), physics tetap berjalan, `RocketWinSettler` menaikkan drag secara bertahap agar roket berhenti lembut, `ThrusterEffects` memudarkan nyala, efek win dimainkan, dan `GameStateManager` menampilkan layar win setelah jeda `winScreenDelaySeconds` (serialized field). `RocketBodyActivator` hanya membekukan saat `Ready`.

### 8.2 OutcomeResolver (Prioritas Win/Lose)

`OutcomeResolver` (C# murni) mengumpulkan laporan dalam satu frame dan memutuskan hasil:

- Jika `OnLandingZoneReached` dilaporkan → hasil **Win** (Landing Zone adalah Safe Zone).
- Jika tidak, dan `OnTipCrashed` dilaporkan → hasil **Lose**.
- **Win menang** jika keduanya terjadi pada frame yang sama **[ASSUMPTION]**.
- Hasil hanya diputuskan **sekali** per percobaan; laporan setelah itu (termasuk `OnTipCrashed` setelah menang) diabaikan.
- Keputusan diambil di akhir frame (`LateUpdate`) agar urutan callback fisika dalam satu frame tidak memengaruhi hasil.

---

## 9. Katalog Modul dan Kelas [DECIDED]

Setiap kelas hanya punya **satu tugas**. Jika sebuah kelas mulai mengerjakan dua hal, pecah.

### 9.1 Data

| Kelas | Tugas tunggal |
|---|---|
| `RocketConfig` | Menyimpan parameter tuning roket (`thrustForce`, `turnSpeedDegreesPerSecond`, `turnAcceleration`, `linearDrag`, `gravityScale`, massa Box, parameter joint, `winSettleDurationSeconds`, `winSettleLinearDrag`, `winSettleAngularDrag`) |
| `GameState` | Enum state game. **Di Data** karena menjadi payload `GameStateEventChannel` |
| `RocketControlInput` | Struct tiga nilai (`IsThrusting`, `IsTurningLeft`, `IsTurningRight`). **Di Data** karena menjadi payload event channel |
| `LevelFrameConfig` | Menyimpan lebar dan tinggi Level Frame (default 32 x 18 unit). **Satu-satunya sumber** ukuran frame untuk kamera, gizmo, validator, dan Safe Zone |
| `LevelData` | Menyimpan metadata satu level dan referensi prefab-nya |
| `LevelCatalog` | Menyimpan daftar `LevelData` berurutan |
| `BoxColorDefinition` | Mewakili satu warna Box/Pad (nama, warna, simbol). **Asset, bukan enum**, supaya warna baru cukup menambah asset |
| `VoidEventChannel` dkk | Meneruskan sinyal dari pengirim ke pendengar |

### 9.2 Core

| Kelas | Tugas tunggal |
|---|---|
| `GameStateMachine` | Mengelola state saat ini dan transisi yang valid |
| `OutcomeResolver` | Memutuskan hasil win/lose dari laporan dalam satu frame |
| `LevelProgression` | Menghitung level berikutnya dan membatasi indeks |

### 9.3 Gameplay

| Kelas | Tugas tunggal |
|---|---|
| `RocketThrustMotor` | Menerapkan gaya dorong ke arah hadap roket saat Thrust ditekan |
| `RocketTurnMotor` | Memutar roket ke kiri/kanan menuju kecepatan sudut target saat Belok ditekan |
| `RocketBodyActivator` | Membekukan physics roket hanya saat `Ready` dan mengaktifkannya saat `Playing`; **tidak** membekukan saat `Won` |
| `RocketWinSettler` | Setelah `Won`, menaikkan drag linear dan angular roket secara bertahap (durasi dan nilai dari `RocketConfig`) agar roket berhenti lembut tanpa dibekukan |
| `TipDetector` | Mendeteksi Tip menyentuh benda solid (kecuali layer `LandingZone`) dan melaporkannya |
| `Grabber` | Memutuskan kapan Box diambil/dilepas (kontak dengan Box dan pad) |
| `BoxAttachment` | Membuat dan menghapus joint penggantung Box |
| `Box` | Menyimpan warna dan status Box (dibawa atau tidak) |
| `BoxPad` | Menerima Box berwarna sama dan melaporkan penerimaannya (kelas dasar) |
| `HomePad` | Pad asal Box; menerima Box-nya sendiri |
| `SwitchPad` | Pad yang melaporkan aktif/nonaktif ke Pintu |
| `Door` | Membuka/menutup collider Pintu berdasarkan status `SwitchPad` |
| `LandingZone` | Mendeteksi kontak bagian roket mana pun (termasuk Tip) dan melaporkan win (Safe Zone) |
| `LevelRoot` | Menyimpan referensi penting satu level (mis. `StartPad`) |

### 9.4 Presentation

| Kelas | Tugas tunggal |
|---|---|
| `RocketVisual` | Mengatur sprite/animasi roket |
| `ThrusterEffects` | Menganimasikan nyala thruster (skala/alpha pada sprite flame atau partikel) saat Thrust ditekan, dan **memudarkannya** saat state bukan `Playing` (tanpa terputus mendadak) |
| `ExplosionEffect` | Memainkan efek hancur (partikel + animasi transformasi) saat `OnRocketDestroyed` |
| `LevelCameraFitter` | Mengatur posisi dan ukuran kamera agar seluruh Level Frame selalu terlihat penuh di rasio layar apa pun |
| `BoxVisual`, `DoorVisual`, `SwitchPadVisual` | Tampilan dan animasi transformasi lokal. Visual Box/Pad memberi **tint** dari `BoxColorDefinition` pada sprite dasar yang sama dan menampilkan simbolnya |
| `AudioPlayer` | Memutar SFX/musik berdasarkan event |
| `TouchButtonsUI` | Menampilkan tiga tombol touch (Thrust di kiri-bawah; Belok Kiri dan Belok Kanan di kanan-bawah) dan mengirim input ke `InputReader` |
| `WinScreenUI`, `PauseMenuUI`, `LevelSelectUI` | Satu layar per kelas |

### 9.5 App

| Kelas | Tugas tunggal |
|---|---|
| `GameBootstrap` | Composition root: membuat dan menyambungkan sistem saat start |
| `GameStateManager` | Menghosting `GameStateMachine` dan `OutcomeResolver`, mendengarkan event |
| `LevelLoader` | Memuat, menghapus, dan memuat ulang prefab level, serta men-spawn roket |
| `InputReader` | Menggabungkan sumber input dan me-raise `OnControlInputChanged` |
| `KeyboardInputSource` / `TouchInputSource` | Membaca input dari satu jenis perangkat (implementasi `IRocketInputSource`). Keyboard memakai binding default: Thrust = `W`/Panah Atas/Spasi; Belok Kiri = `A`/Panah Kiri; Belok Kanan = `D`/Panah Kanan; semua binding aktif bersamaan |
| `ControlRebindingService` | **[Post-MVP]** Menjalankan rebinding tombol dan menyimpan override lewat `SaveService` |
| `SaveService` | Menyimpan dan membaca progress level |

---

## 10. Layer Fisika dan Tabrakan

Detail aturan ada di PRD 5.4. Berikut pemetaannya ke layer Unity:

| Layer | Dipakai untuk |
|---|---|
| `Rocket` | Body collider roket |
| `Tip` | Collider Tip roket |
| `Platform` | Collider platform pada gambar level, dan rintangan |
| `Boundary` | Dinding pembatas level |
| `LandingZone` | Collider solid Landing Zone |
| `Box` | Box |
| `BoxPad` | Home Pad dan Switch Pad |
| `Door` | Pintu tertutup |

- Gunakan **layer/tag, bukan nama objek**, untuk membedakan benda.
- `Rigidbody2D` roket memakai **Collision Detection: Continuous**, terutama jika boundary memakai `EdgeCollider2D` tipis, agar roket tidak menembus.
- Matriks tabrakan (Edit → Project Settings → Physics 2D) diatur agar `Tip` berinteraksi dengan `Platform`, `Boundary`, `Door`, `Box`. **`LandingZone` tidak dianggap bahaya bagi Tip.**
- Box yang sedang dibawa **mengabaikan tabrakan** dengan roket pembawanya selama menempel (`Physics2D.IgnoreCollision`).
- `LandingZone` punya collider solid agar roket bisa mendarat/bersandar di atasnya. **Kontak bagian roket mana pun, termasuk Tip,** dilaporkan `LandingZone` sebagai win. `TipDetector` **mengabaikan** kontak dengan layer `LandingZone`.

---

## 11. Cara Menambah Fitur (Panduan Extend)

| Ingin menambah | Langkah |
|---|---|
| **Warna Box baru** | Buat asset `BoxColorDefinition` baru → pilih di Box dan Pad. Tanpa kode. |
| **Level baru** | Lihat 7.4. Tanpa kode. |
| **Mekanik baru** (mis. Wind Zone) | Buat satu komponen Gameplay baru (satu tugas) + prefab + (opsional) `Visual` child. Daftarkan di `LevelValidator` jika punya aturan. Jangan ubah komponen lama. |
| **Event baru** | Buat asset event channel; tambahkan baris di tabel 6.1; ikuti penamaan di 13.4. |
| **Efek/suara baru** | Tambah kelas Presentation yang mendengarkan event yang sudah ada. Gameplay tidak diubah. |
| **Mode kamera Follow** | Tambah field mode kamera di `LevelData` (default Static), kelas kamera baru di Presentation. |

---

## 12. Yang Sengaja Tidak Dipakai (Hindari Over-engineering)

- **Singleton global / service locator.** Sistem disambungkan di `GameBootstrap` dan lewat event channel.
- **DI container** (VContainer, Zenject, Reflex). Composition root manual cukup untuk game ini.
- **Addressables.** Build kecil; ScriptableObject yang dimuat lewat Addressables juga bisa berperilaku berbeda antara editor dan build.
- **ECS/DOTS.** Hanya ada beberapa objek fisika.
- **SpriteShape** dan **animasi sprite per frame.** Level berupa gambar penuh dengan collider manual, dan animasi lewat transformasi (5.4).
- **Event channel untuk semuanya.** Hanya untuk hal lintas sistem (lihat 6).

Pertimbangan **WebGL**: hindari alokasi di `Update`/`FixedUpdate` (tanpa LINQ, tanpa `new` di loop panas); gunakan pooling untuk partikel/efek yang sering muncul; jangan memakai thread; jangan bergantung pada `Resources` atau file sistem.

---

## 13. Code Guidelines [DECIDED: WAJIB DIPATUHI]

Semua kode (oleh developer maupun agent) harus mengikuti aturan ini.

### 13.1 Ringkasan Aturan

1. Nama **variabel** harus jelas.
2. Nama **event** harus jelas.
3. **Fungsi** mematuhi Single Responsibility: satu fungsi, satu tugas.
4. **Class** mematuhi Single Responsibility: satu class, satu tugas.
5. Penamaan memakai **CamelCase** (lihat 13.2).
6. **Setiap fungsi** memiliki summary.
7. **Setiap variabel** memiliki dokumentasi.
8. Variabel yang tampil di Inspector memakai **`[SerializeField] private`** dan juga didokumentasikan.

### 13.2 Aturan Penamaan (CamelCase) [DECIDED: konvensi C#]

| Elemen | Gaya | Contoh |
|---|---|---|
| Class, struct, enum, interface | **PascalCase** (interface diawali `I`) | `RocketThrustMotor`, `GameState`, `IRocketInputSource` |
| Method, property, event | **PascalCase** | `ApplyThrust()`, `OnRocketDestroyed` |
| Field (private), parameter, variabel lokal | **camelCase**, **tanpa** awalan `_` | `thrustForce`, `isThrusting` |
| Konstanta | PascalCase | `DefaultRestartDelaySeconds` |
| Enum value | PascalCase | `GameState.Playing` |

- Satu class per file; **nama file = nama class**.
- Hindari singkatan yang tidak umum. Tulis `rigidbody`, bukan `rb`; `position`, bukan `pos`.
- Nilai ber-satuan menyertakan satuannya: `restartDelaySeconds`, `maxTiltDegrees`.
- Boolean diawali `is`, `has`, `can`, atau `should`: `isCarryingBox`, `canGrabBox`.
- Identifier ditulis dalam **bahasa Inggris**. Komentar dokumentasi (`///`) ditulis dalam **Bahasa Indonesia** **[DECIDED]**.

### 13.3 Nama Variabel yang Jelas

Nama harus menjawab "apa ini?" tanpa perlu membaca kode sekitarnya.

```csharp
// Buruk
float t;
bool flag;
int n;
Transform p;

// Baik
float regrabCooldownSeconds;
bool isCarryingBox;
int currentLevelIndex;
Transform thrusterEffectPoint;
```

### 13.4 Nama Event yang Jelas

| Jenis | Pola | Contoh |
|---|---|---|
| Event (sesuatu **sudah terjadi**) | `On` + Subjek + Kata kerja lampau | `OnRocketDestroyed`, `OnLevelCompleted`, `OnSwitchPadActivated` |
| Event permintaan (sesuatu **diminta**) | `On` + Subjek + `Requested` | `OnRestartRequested`, `OnNextLevelRequested` |
| Asset event channel | Nama event (+ tipe jika perlu) | `OnRocketDestroyed.asset` |
| Method pemroses event | `Handle` + nama event tanpa `On` | `HandleRocketDestroyed()` |

```csharp
// Buruk
public event Action Hit;        // hit apa? oleh siapa?
public event Action Event1;
public event Action Died;       // tidak jelas siapa

// Baik
public event Action OnRocketDestroyed;
public event Action OnSwitchPadActivated;
```

### 13.5 Fungsi: Single Responsibility

- Satu fungsi mengerjakan **satu tugas**. Jika deskripsinya membutuhkan kata "dan", pecah.
- Nama fungsi diawali **kata kerja** yang menjelaskan tugasnya: `ApplyThrust`, `AttachBox`, `ResolveOutcome`.
- Fungsi pendek (panduan: sekitar **20 baris**, bukan batas keras). Jika makin panjang, cari bagian yang bisa diberi nama sendiri.
- Fungsi yang **memutuskan** dipisah dari fungsi yang **melakukan**.
- `Update`/`FixedUpdate`/`OnCollisionEnter2D` hanya **mendelegasikan** ke fungsi bernama; jangan menaruh logika panjang di dalamnya.

```csharp
// Buruk: satu fungsi melakukan terlalu banyak hal
private void OnCollisionEnter2D(Collision2D collision)
{
    if (collision.collider.CompareTag("Platform"))
    {
        Destroy(gameObject);
        explosionParticles.Play();
        audioSource.PlayOneShot(explosionClip);
        levelLoader.Restart();
        saveService.IncrementDeathCount();
    }
}

// Baik: hanya melaporkan; pihak lain yang bereaksi lewat event
private void OnCollisionEnter2D(Collision2D collision)
{
    if (IsSolidHazard(collision.collider))
    {
        ReportTipCrashed();
    }
}
```

### 13.6 Class: Single Responsibility

- Satu class punya **satu alasan untuk berubah**.
- MonoBehaviour dibuat **tipis**: menyambungkan Unity (Inspector, callback fisika) ke logika. Aturan game yang bisa murni dipindah ke Core.
- Gameplay hanya **melaporkan** (event); keputusan dan reaksi ada di class lain.
- Tanda class terlalu besar: namanya mengandung `Manager`/`Controller` tanpa batas jelas, lebih dari satu alasan untuk diubah, atau menyentuh Gameplay sekaligus visual.

```csharp
// Buruk: satu class melakukan input, fisika, deteksi crash, efek, dan restart
public class RocketController : MonoBehaviour { /* ... */ }

// Baik: dipecah per tugas
//   RocketThrustMotor  → gaya dorong
//   RocketTurnMotor    → belok
//   RocketBodyActivator→ bekukan/aktifkan physics
//   TipDetector        → deteksi crash
//   ExplosionEffect    → efek hancur (Presentation)
```

### 13.7 Dokumentasi Fungsi

**Setiap fungsi** (publik, private, termasuk pesan Unity seperti `FixedUpdate`) wajib punya XML summary. Tambahkan `<param>` dan `<returns>` bila tidak jelas dari nama.

```csharp
/// <summary>
/// Menghitung kecepatan sudut target dari state input belok.
/// Belok kiri (berlawanan arah jarum jam) bernilai positif, belok kanan bernilai negatif.
/// </summary>
/// <param name="input">State kontrol terbaru dari pemain.</param>
/// <returns>Kecepatan sudut target (derajat per detik); nol jika tidak berbelok atau kedua tombol ditekan.</returns>
private float ResolveTargetAngularVelocity(RocketControlInput input)
{
    if (input.IsTurningLeft == input.IsTurningRight)
    {
        return 0f;
    }

    return input.IsTurningLeft ? config.TurnSpeedDegreesPerSecond : -config.TurnSpeedDegreesPerSecond;
}
```

### 13.8 Dokumentasi Variabel

**Setiap field dan property** (termasuk private dan lokal yang penting) wajib punya komentar `/// <summary>` yang menjelaskan **apa isinya dan kenapa ada**, termasuk satuannya bila ada.

### 13.9 Variabel di Inspector

- Gunakan **`[SerializeField] private`**. **Dilarang** `public` field hanya agar tampil di Inspector.
- Tetap wajib didokumentasikan dengan `/// <summary>`. Boleh ditambah `[Tooltip]` agar dokumentasi juga muncul di Inspector untuk level designer.
- Jika class lain perlu membacanya, buka lewat **property read-only**.
- Kelompokkan dengan `[Header]` bila field banyak.

### 13.10 Contoh Lengkap (Template)

```csharp
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Mendorong roket ke arah hadapnya saat tombol Thrust ditekan.
    /// </summary>
    public class RocketThrustMotor : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Rigidbody2D roket yang menerima gaya dorong.</summary>
        [SerializeField] private Rigidbody2D rocketBody;

        /// <summary>Parameter tuning roket (besar gaya dorong, dll).</summary>
        [SerializeField] private RocketConfig config;

        /// <summary>True jika tombol Thrust sedang ditekan pada langkah fisika ini.</summary>
        private bool isThrusting;

        /// <summary>
        /// Menyimpan state kontrol terbaru dari pemain untuk dipakai di langkah fisika berikutnya.
        /// </summary>
        /// <param name="input">State kontrol terbaru (Thrust, Belok Kiri, Belok Kanan).</param>
        public void SetControlInput(RocketControlInput input)
        {
            isThrusting = input.IsThrusting;
        }

        /// <summary>
        /// Menerapkan gaya dorong pada setiap langkah fisika jika Thrust ditekan.
        /// </summary>
        private void FixedUpdate()
        {
            if (isThrusting)
            {
                ApplyThrust();
            }
        }

        /// <summary>
        /// Menerapkan gaya dorong searah sumbu atas roket di pusat massa.
        /// </summary>
        private void ApplyThrust()
        {
            Vector2 thrustDirection = rocketBody.transform.up;
            rocketBody.AddForce(thrustDirection * config.ThrustForce);
        }
    }
}
```

Catatan contoh: Thrust diterapkan sebagai gaya murni di pusat massa (`AddForce`) agar **tidak menimbulkan torsi**; rotasi sepenuhnya urusan `RocketTurnMotor`. Pada implementasi, komponen ini berlangganan ke event channel `OnControlInputChanged` dan memanggil `SetControlInput`. Nilai `ThrustForce` dituning saat playtest.

### 13.11 Checklist Sebelum Menyerahkan Kode

- [ ] Nama variabel, fungsi, class, dan event jelas dan mengikuti 13.2 sampai 13.4
- [ ] Setiap fungsi hanya mengerjakan satu tugas dan punya `<summary>`
- [ ] Setiap class hanya punya satu tugas; satu class per file
- [ ] Setiap field/property punya `<summary>`
- [ ] Field Inspector memakai `[SerializeField] private` dan terdokumentasi
- [ ] Tidak ada dependensi yang melanggar aturan layer (Bagian 3)
- [ ] Presentation tidak memanggil Gameplay; Gameplay tidak merujuk visual
- [ ] Tidak ada nilai tuning yang di-hardcode (pakai `RocketConfig`/ScriptableObject)
- [ ] Tidak ada alokasi di `Update`/`FixedUpdate`
- [ ] Tidak menambah singleton, DI, atau framework baru

---

## 14. Testing [ASSUMPTION]

- Kode **Core** (C# murni) diuji dengan **EditMode tests**: `GameStateMachine`, `OutcomeResolver`, `LevelProgression`.
- Gameplay dan Presentation diuji lewat playtest di editor dan **di perangkat mobile nyata (WebGL)**.
- `LevelValidator` dijalankan sebelum commit level baru.

---

## 15. Keputusan dan Asumsi

| Hal | Status |
|---|---|
| Penamaan: PascalCase untuk class/struct/enum/interface/method/property/event, camelCase untuk field/parameter/variabel lokal | **[DECIDED]** |
| Identifier dalam bahasa Inggris, komentar dokumentasi dalam Bahasa Indonesia | **[DECIDED]** |
| Input memakai Unity Input System package | **[DECIDED]** |
| Perilaku kontrol: Thrust searah hadap roket, Belok independen via kecepatan sudut target (PRD 4.1) | [ASSUMPTION], dikonfirmasi lewat playtest |
| Jenis joint untuk Box (`Hinge`/`Distance`/`Spring`) | Ditentukan saat implementasi `BoxAttachment`; tuning lewat `RocketConfig` |

Asumsi lain yang masih bertanda **[ASSUMPTION]** di dokumen ini (misalnya pendekatan testing di Bagian 14) boleh diikuti, tetapi beri komentar di kode jika bergantung padanya.

---

## 16. Changelog

| Versi | Tanggal | Perubahan |
|---|---|---|
| 0.1 | 2026-10-03 | Draft awal: layer + asmdef, pemisahan Data/Sistem/Visual, event channel, sistem level prefab, katalog modul, code guidelines |
| 0.1.1 | 2026-10-03 | Perbaikan referensi silang ke Code Guidelines (Bagian 13) |
| 0.2 | 2026-10-03 | Asumsi dikonfirmasi: PascalCase/camelCase C#, komentar Bahasa Indonesia dan identifier Inggris, Unity Input System. |
| 0.3 | 2026-10-03 | Input PC: Panah dan A/D aktif bersamaan. Ditambah 5.3 Placeholder Art (shape sederhana di child Visual). |
| 0.4 | 2026-10-03 | **Kontrol direvisi** ke Thrust + Belok Kiri + Belok Kanan: `RocketMotor` dipecah jadi `RocketThrustMotor` dan `RocketTurnMotor`; event `OnControlInputChanged`; `RocketControlInput`; `IRocketInputSource`; dukungan rebinding. **Perbaikan:** `GameState` dan `RocketControlInput` dipindah ke layer Data karena menjadi payload event channel (sebelumnya melanggar aturan dependensi). |
| 0.5 | 2026-10-03 | Ditambah 7.6 Level Frame dan Kamera: `LevelFrameConfig` (Data), `LevelCameraFitter` (Presentation), `LevelFrameGizmo` (Editor), cek frame di `LevelValidator`; resolusi referensi 1280 x 720. |
| 0.6 | 2026-10-03 | Level = gambar penuh per level + collision manual (boundary dan platform); SpriteShape dihapus. Animasi lewat transformasi di engine (5.4). Template level, validator, dan tabel Visual disesuaikan. |
| 0.7 | 2026-10-03 | Landing Zone = Safe Zone: Tip menyentuhnya tidak crash, kontak apa pun = win; prioritas simultan win menang; state Won tidak membekukan roket. |
| 0.8 | 2026-10-03 | Perilaku `Won` dikunci: tidak freeze. Ditambah `RocketWinSettler` (peredaman bertahap), parameter `winSettle*` di `RocketConfig`, dan fade nyala thruster. |
| 0.9 | 2026-10-03 | Tool art diganti ke Krita (referensi di 2, 5.3, dan 7.4). |