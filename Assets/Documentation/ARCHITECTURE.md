# Project Rocket — Architecture & Code Guidelines (v0.3)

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
| Level terrain | Unity 2D **SpriteShape** (package `com.unity.2d.spriteshape`) |
| Input | Unity **Input System** package, dibungkus abstraksi `IMovementInputSource` **[DECIDED]**. Keyboard: Panah Kiri/Kanan dan `A`/`D` aktif bersamaan (satu `InputAction` per tombol logis dengan dua binding) |
| Fisika | Physics 2D (`Rigidbody2D`), logika fisika di `FixedUpdate` |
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
│   ├── Art/                     (sprite, SpriteShape profile, fill texture)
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
 ├─ [root]        Rigidbody2D, body Collider2D, RocketMotor, RocketBodyActivator
 ├─ ThrusterLeft  (Transform: titik gaya)
 ├─ ThrusterRight (Transform: titik gaya)
 ├─ Tip           Collider2D (layer Tip), TipDetector
 ├─ GrabPoint     Grabber, BoxAttachment
 └─ Visual        RocketVisual, ThrusterEffects, audio thruster
```

### 5.3 Placeholder Art [DECIDED]

Fase saat ini memakai **placeholder shape sederhana** (daftar lengkap di PRD 10.4): roket dari persegi panjang + segitiga, platform dari SpriteShape fill polos, pad/Box/Pintu dari persegi berwarna.

- Semua placeholder dipasang di **child `Visual`** setiap prefab. **Dilarang** menaruh sprite placeholder di root logika.
- Pakai sprite bawaan Unity (2D > Sprites) dan warna datar. Tidak ada aset dari Figma dulu.
- **Tip** diberi warna menonjol agar mudah dibedakan.
- Mengganti ke art pencil vector nanti hanya mengubah isi `Visual`, tanpa menyentuh kelas Gameplay atau Core.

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
| `OnMovementInputChanged` | `MovementInput` (kiri, kanan) | `InputReader` | `RocketMotor`, `GameStateManager`, `ThrusterEffects` |
| `OnTipCrashed` | tidak ada | `TipDetector` | `GameStateManager` |
| `OnLandingZoneReached` | tidak ada | `LandingZone` | `GameStateManager` |
| `OnRocketDestroyed` | tidak ada | `GameStateManager` | `ExplosionEffect`, audio, UI |
| `OnLevelCompleted` | tidak ada | `GameStateManager` | `WinScreenUI`, `SaveService` |
| `OnGameStateChanged` | `GameState` | `GameStateManager` | `RocketBodyActivator`, `RocketMotor`, UI |
| `OnLevelLoaded` | `LevelData` | `LevelLoader` | `GameStateManager`, HUD |
| `OnRestartRequested` | tidak ada | `GameStateManager` (setelah jeda lose), tombol Retry | `LevelLoader` |
| `OnNextLevelRequested` | tidak ada | tombol Next | `LevelLoader` |

Catatan:
- `OnTipCrashed` dan `OnLandingZoneReached` adalah **laporan mentah**. `OnRocketDestroyed` dan `OnLevelCompleted` adalah **hasil resmi** setelah diputuskan `OutcomeResolver` (lihat 8.2). Pemisahan ini yang membuat aturan "lose menang jika bersamaan" bisa diterapkan.
- Tipe channel: `VoidEventChannel`, `MovementInputEventChannel`, `GameStateEventChannel`, `LevelDataEventChannel`. Tambah tipe baru hanya jika ada payload baru.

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
 ├─ Terrain       beberapa SpriteShape
 ├─ Boundary      dinding tertutup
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

1. Duplikat `Level_Template.prefab` → ganti nama `Level_NN`.
2. Buka Prefab Mode. Gambar terrain dengan SpriteShape; taruh prefab Box, Pad, Pintu, Landing Zone.
3. Tautkan `Door` ke `SwitchPad` lewat Inspector; pasang warna Box dan Pad (`BoxColorDefinition`).
4. Buat `LevelData` baru → isi nomor, nama, referensi prefab.
5. Seret `LevelData` ke `LevelCatalog`.

**Level Template** sudah berisi Boundary, StartPad, LandingZone, dan `LevelRoot` yang terpasang. **Tidak ada perubahan kode** saat menambah level.

### 7.5 Tool Editor (layer Editor)

| Tool | Fungsi |
|---|---|
| `LevelValidator` | Memeriksa level: ada tepat 1 `StartPad` dan `LandingZone`; setiap Box punya Home Pad dan Switch Pad berwarna sama; Pintu tertaut ke Switch Pad; Boundary tertutup; elemen penting tidak berada di Control Safe Zone (PRD 9.1) |
| `PlayFromLevelTool` | Tombol "Play dari level ini" agar tidak perlu melewati menu |
| `ControlSafeZoneGizmo` | Menampilkan Control Safe Zone di Scene view |
| `LevelTemplateCreator` | Membuat level baru dari template |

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
- **Ready:** roket diam di Start Pad (physics dibekukan oleh `RocketBodyActivator`). Input pertama (tombol mana pun ditekan) memindah ke `Playing`, dan input itu langsung dipakai `RocketMotor`.

### 8.2 OutcomeResolver (Prioritas Win/Lose)

`OutcomeResolver` (C# murni) mengumpulkan laporan dalam satu frame dan memutuskan hasil:

- Jika `OnTipCrashed` pernah dilaporkan → hasil **Lose**.
- Jika tidak, dan `OnLandingZoneReached` dilaporkan → hasil **Win**.
- Hasil hanya diputuskan **sekali** per percobaan; laporan setelah itu diabaikan.
- Keputusan diambil di akhir frame (`LateUpdate`) agar kasus "Tip dan badan menyentuh Landing Zone bersamaan" selalu **Lose**.

---

## 9. Katalog Modul dan Kelas [DECIDED]

Setiap kelas hanya punya **satu tugas**. Jika sebuah kelas mulai mengerjakan dua hal, pecah.

### 9.1 Data

| Kelas | Tugas tunggal |
|---|---|
| `RocketConfig` | Menyimpan parameter tuning roket (thrust, drag, offset, `invertThrusterMapping`, `maxAngularVelocity`) |
| `LevelData` | Menyimpan metadata satu level dan referensi prefab-nya |
| `LevelCatalog` | Menyimpan daftar `LevelData` berurutan |
| `BoxColorDefinition` | Mewakili satu warna Box/Pad (nama, warna, simbol). **Asset, bukan enum**, supaya warna baru cukup menambah asset |
| `VoidEventChannel` dkk | Meneruskan sinyal dari pengirim ke pendengar |

### 9.2 Core

| Kelas | Tugas tunggal |
|---|---|
| `GameState` | Enum state game |
| `GameStateMachine` | Mengelola state saat ini dan transisi yang valid |
| `OutcomeResolver` | Memutuskan hasil win/lose dari laporan dalam satu frame |
| `LevelProgression` | Menghitung level berikutnya dan membatasi indeks |
| `MovementInput` | Struct dua nilai (kiri, kanan) |

### 9.3 Gameplay

| Kelas | Tugas tunggal |
|---|---|
| `RocketMotor` | Menerapkan gaya thruster ke `Rigidbody2D` berdasarkan input |
| `RocketBodyActivator` | Membekukan/mengaktifkan physics roket sesuai state game |
| `TipDetector` | Mendeteksi Tip menyentuh benda solid dan melaporkannya |
| `Grabber` | Memutuskan kapan Box diambil/dilepas (kontak dengan Box dan pad) |
| `BoxAttachment` | Membuat dan menghapus joint penggantung Box |
| `Box` | Menyimpan warna dan status Box (dibawa atau tidak) |
| `BoxPad` | Menerima Box berwarna sama dan melaporkan penerimaannya (kelas dasar) |
| `HomePad` | Pad asal Box; menerima Box-nya sendiri |
| `SwitchPad` | Pad yang melaporkan aktif/nonaktif ke Pintu |
| `Door` | Membuka/menutup collider Pintu berdasarkan status `SwitchPad` |
| `LandingZone` | Mendeteksi bagian roket selain Tip menyentuhnya dan melaporkan win |
| `LevelRoot` | Menyimpan referensi penting satu level (mis. `StartPad`) |

### 9.4 Presentation

| Kelas | Tugas tunggal |
|---|---|
| `RocketVisual` | Mengatur sprite/animasi roket |
| `ThrusterEffects` | Menyalakan partikel thruster sesuai input |
| `ExplosionEffect` | Memainkan efek hancur saat `OnRocketDestroyed` |
| `BoxVisual`, `DoorVisual`, `SwitchPadVisual` | Tampilan dan efek lokal masing-masing entitas |
| `AudioPlayer` | Memutar SFX/musik berdasarkan event |
| `TouchButtonsUI` | Menampilkan dua tombol touch dan mengirim input ke `InputReader` |
| `WinScreenUI`, `PauseMenuUI`, `LevelSelectUI` | Satu layar per kelas |

### 9.5 App

| Kelas | Tugas tunggal |
|---|---|
| `GameBootstrap` | Composition root: membuat dan menyambungkan sistem saat start |
| `GameStateManager` | Menghosting `GameStateMachine` dan `OutcomeResolver`, mendengarkan event |
| `LevelLoader` | Memuat, menghapus, dan memuat ulang prefab level, serta men-spawn roket |
| `InputReader` | Menggabungkan sumber input dan me-raise `OnMovementInputChanged` |
| `KeyboardInputSource` / `TouchInputSource` | Membaca input dari satu jenis perangkat (implementasi `IMovementInputSource`). Keyboard: **Panah Kiri/`A`** = kiri, **Panah Kanan/`D`** = kanan; kedua skema aktif bersamaan |
| `SaveService` | Menyimpan dan membaca progress level |

---

## 10. Layer Fisika dan Tabrakan

Detail aturan ada di PRD 5.4. Berikut pemetaannya ke layer Unity:

| Layer | Dipakai untuk |
|---|---|
| `Rocket` | Body collider roket |
| `Tip` | Collider Tip roket |
| `Platform` | Terrain SpriteShape dan rintangan |
| `Boundary` | Dinding pembatas level |
| `LandingZone` | Collider solid Landing Zone |
| `Box` | Box |
| `BoxPad` | Home Pad dan Switch Pad |
| `Door` | Pintu tertutup |

- Gunakan **layer/tag, bukan nama objek**, untuk membedakan benda.
- Matriks tabrakan (Edit → Project Settings → Physics 2D) diatur agar `Tip` berinteraksi dengan `Platform`, `Boundary`, `LandingZone`, `Door`, `Box`.
- Box yang sedang dibawa **mengabaikan tabrakan** dengan roket pembawanya selama menempel (`Physics2D.IgnoreCollision`).
- `LandingZone` punya collider solid agar roket bisa mendarat. `TipDetector` melaporkan crash saat **Tip** menyentuhnya; `LandingZone` melaporkan win saat **bagian lain** roket menyentuhnya.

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
| Class, struct, enum, interface | **PascalCase** (interface diawali `I`) | `RocketMotor`, `GameState`, `IMovementInputSource` |
| Method, property, event | **PascalCase** | `ApplyThrusterForce()`, `OnRocketDestroyed` |
| Field (private), parameter, variabel lokal | **camelCase**, **tanpa** awalan `_` | `thrustForce`, `leftPressed` |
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
Transform leftThrusterPoint;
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
- Nama fungsi diawali **kata kerja** yang menjelaskan tugasnya: `ApplyThrusterForce`, `AttachBox`, `ResolveOutcome`.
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
//   RocketMotor        → gaya thruster
//   RocketBodyActivator→ bekukan/aktifkan physics
//   TipDetector        → deteksi crash
//   ExplosionEffect    → efek hancur (Presentation)
```

### 13.7 Dokumentasi Fungsi

**Setiap fungsi** (publik, private, termasuk pesan Unity seperti `FixedUpdate`) wajib punya XML summary. Tambahkan `<param>` dan `<returns>` bila tidak jelas dari nama.

```csharp
/// <summary>
/// Menghitung titik thruster yang menyala untuk satu tombol, memperhitungkan pemetaan terbalik.
/// </summary>
/// <param name="isLeftButton">True jika tombol kiri yang ditekan.</param>
/// <returns>Transform titik gaya thruster yang harus menyala.</returns>
private Transform ResolveThrusterPoint(bool isLeftButton)
{
    bool useLeftThruster = isLeftButton == config.InvertThrusterMapping;
    return useLeftThruster ? leftThrusterPoint : rightThrusterPoint;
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
    /// Menerapkan gaya dorong thruster kiri dan kanan ke Rigidbody2D roket.
    /// </summary>
    public class RocketMotor : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Rigidbody2D roket yang menerima gaya dorong.</summary>
        [SerializeField] private Rigidbody2D rocketBody;

        /// <summary>Titik penerapan gaya thruster kiri (menentukan torsi).</summary>
        [SerializeField] private Transform leftThrusterPoint;

        /// <summary>Titik penerapan gaya thruster kanan (menentukan torsi).</summary>
        [SerializeField] private Transform rightThrusterPoint;

        /// <summary>Parameter tuning roket (besar gaya, pemetaan thruster).</summary>
        [SerializeField] private RocketConfig config;

        /// <summary>True jika tombol kiri sedang ditekan pada langkah fisika ini.</summary>
        private bool isLeftPressed;

        /// <summary>True jika tombol kanan sedang ditekan pada langkah fisika ini.</summary>
        private bool isRightPressed;

        /// <summary>
        /// Menyimpan state input terbaru dari pemain untuk dipakai di langkah fisika berikutnya.
        /// </summary>
        /// <param name="input">State tombol kiri dan kanan.</param>
        public void SetMovementInput(MovementInput input)
        {
            isLeftPressed = input.Left;
            isRightPressed = input.Right;
        }

        /// <summary>
        /// Menerapkan gaya thruster pada setiap langkah fisika.
        /// </summary>
        private void FixedUpdate()
        {
            if (isLeftPressed)
            {
                ApplyThrusterForce(ResolveThrusterPoint(isLeftButton: true));
            }

            if (isRightPressed)
            {
                ApplyThrusterForce(ResolveThrusterPoint(isLeftButton: false));
            }
        }

        /// <summary>
        /// Menerapkan satu gaya dorong ke atas pada titik thruster yang diberikan.
        /// </summary>
        /// <param name="thrusterPoint">Titik penerapan gaya.</param>
        private void ApplyThrusterForce(Transform thrusterPoint)
        {
            Vector2 thrustDirection = rocketBody.transform.up;
            rocketBody.AddForceAtPosition(thrustDirection * config.ThrustForce, thrusterPoint.position);
        }

        /// <summary>
        /// Menentukan titik thruster yang menyala untuk satu tombol, memperhitungkan pemetaan terbalik.
        /// </summary>
        /// <param name="isLeftButton">True jika tombol kiri yang ditekan.</param>
        /// <returns>Titik gaya thruster yang harus menyala.</returns>
        private Transform ResolveThrusterPoint(bool isLeftButton)
        {
            bool useLeftThruster = isLeftButton == config.InvertThrusterMapping;
            return useLeftThruster ? leftThrusterPoint : rightThrusterPoint;
        }
    }
}
```

Catatan contoh: tombol Kanan menyalakan thruster kiri (PRD 4.1) saat `InvertThrusterMapping` bernilai `false`. Nilai default dan arah gaya akan dituning saat playtest.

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