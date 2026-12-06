# AGENTS.md — Project Rocket (v0.47)

Panduan untuk AI agent yang bekerja di repo ini. File ini terletak di **`Assets/AGENTS.md`**.
Baca seluruhnya sebelum mengerjakan tugas apa pun.

---

## 1. Tentang Proyek

**Project Rocket** adalah game **physics puzzle 2D** untuk **Web (Unity WebGL)**, jalan di PC dan mobile browser. Pemain mengendalikan roket dengan **tiga kontrol** (Thrust, Belok Kiri, Belok Kanan), membawa Box ke Switch Pad untuk membuka Pintu, lalu mendarat di Landing Zone tanpa **ujung atas roket (Tip)** menyentuh apa pun.

- Engine: Unity **6000.6.0f1**, **URP 2D**, C#
- Developer: solo (game designer + programmer)

---

## 2. Dokumen Wajib (Urutan Baca)

| Urutan | File | Isi |
|---|---|---|
| 1 | `Assets/Documentation/PROJECT_ROCKET_PRD.md` | **Apa** yang dibuat: gameplay, aturan win/lose, puzzle, level |
| 2 | `Assets/Documentation/ARCHITECTURE.md` | **Bagaimana** menyusun kode: layer, event, level prefab, **Code Guidelines (Bagian 13)** |
| 3 | `Assets/Documentation/ART_GUIDELINES.md` | **Art:** arah visual, palet, **ukuran aset (vektor Figma, tile 360 x 360 px = 1 unit, PPU 360)**, penamaan file, pengaturan import. Baca saat menyentuh sprite, animasi, atau import aset |
| 4 | `Assets/Documentation/AUDIO_ECHOFORGE.md` | **Audio:** arsitektur port EchoForge (`AudioEventPlayer`, `AudioLibrary`, `OnAudioPlayRequested`, `MusicCrossfader`) |

**Sudah tidak berlaku (abaikan dan jangan dikerjakan):** `PIXEL_TILE_EXPERIMENT.md`, `SmoothPixelSprite.shader`, folder `Experiments/TileExperiment/`, tile 16/32/64 px, pixel art, Krita, gambar level 1280 x 720, `LevelArt_NN.png`, PPU 40. Jika file-file itu masih ada di repo, usulkan penghapusan ke developer; jangan menghapus sendiri.

Aturan prioritas:
- Konflik soal **gameplay/aturan game** → PRD menang.
- Konflik soal **struktur kode/penamaan/gaya** → ARCHITECTURE menang.
- Tanda **[DECIDED]** = final, jangan diubah. **[ASSUMPTION]** = boleh diikuti, beri komentar di kode. Hal yang tidak tertulis = **tanyakan**, jangan menebak.

---

## 3. Aturan Gameplay yang Tidak Boleh Salah

Ringkasan cepat (detail di PRD). Jika kode bertentangan dengan ini, kodenya salah.

- Kontrol: **Thrust** mendorong roket ke arah hadapnya; **Belok Kiri/Kanan** memutar roket, terpisah dari Thrust. Thrust dan Belok bisa ditekan bersamaan.
- Input PC (default, semua binding aktif bersamaan): Thrust = `W`/Panah Atas/Spasi; Belok Kiri = `A`/Panah Kiri; Belok Kanan = `D`/Panah Kanan. Harus bisa di-**rebind** (UI Settings Post-MVP, tapi struktur input mendukungnya sejak awal). Mobile: Thrust di kiri-bawah, Belok Kiri/Kanan di kanan-bawah, dengan multi-touch.
- **Lose hanya satu:** **Tip** menyentuh benda solid apa pun (platform, batas level, Pintu tertutup, **Box yang tidak dibawa**). **Landing Zone dan Start Pad adalah Safe Zone** (bukan benda bahaya bagi Tip). Tidak ada pengecekan sudut miring atau kecepatan jatuh.
- **Win:** roket (bagian mana pun, termasuk Tip) harus berada di **Area Pendaratan** (trigger collider di sisi atas platform Landing Zone) **terus-menerus selama 0,2 detik** (`holdDurationSeconds`; timer reset jika keluar; toleransi `exitGraceSeconds`). Menyentuh platform dari samping atau bawah tanpa di area **tidak** mengisi timer. Sudut dan kecepatan **tidak dicek**; tidak ada syarat mendarat tegak. **Tip menyentuh platform Landing Zone aman**, tetapi Tip menyentuh benda lain tetap lose.
- Win diputuskan **setelah hold selesai**. Tip crash sebelum itu → **Lose**. Jika crash dan hold selesai di frame yang sama → **Win menang**. Hasil hanya diputuskan sekali; laporan setelahnya diabaikan.
- Setelah menang, roket **tidak boleh dibekukan atau dihentikan mendadak**: kontrol dimatikan, physics tetap berjalan, drag dinaikkan bertahap (`RocketWinSettler`, `winSettle*`), nyala thruster memudar, lalu setelah `winTransitionDelaySeconds` terjadi **transisi langsung ke level berikutnya. Tidak ada layar win.** Tidak ada level berikutnya → Level Select.
- Pemain bebas menggerakkan roket (miring, terbalik, menyeret badan). Badan roket menyentuh platform = tabrakan biasa.
- Level **tertutup** oleh Boundary yang berbahaya bagi Tip. **Tidak ada** Kill Plane.
- **Tidak ada** fuel, timer, atau tekanan waktu.
- Roket **muncul dengan efek pop** (skala kecil ke besar) lalu jatuh ke Start Pad. Kontrol mati selama `spawnDurationSeconds` (state `Spawning`), setelah itu `Playing`. **Tidak ada freeze menunggu input** (state `Ready` sudah dihapus).
- **Pause:** hanya dari `Spawning`/`Playing`; semua berhenti termasuk audio (`timeScale = 0` + `AudioListener.pause`); resume langsung; Pause Menu = Resume, Restart, Settings, Level Select (tanpa Main Menu; kembali dari game langsung membuka Level Select). `Esc` menutup lapisan UI teratas. Auto-pause saat tab tersembunyi, tanpa resume otomatis (PRD 9.8).
- Box: diambil **otomatis**, menggantung lewat **`SpringJoint2D`** (ada jarak dari roket, terasa memantul), **maksimal 1 Box dibawa**, **tanpa tabrakan** dengan roket pembawanya, dengan **tali visual** (`RopeVisual`, Verlet, tanpa Rigidbody/collider, tidak memengaruhi physics) dari Grab Point ke Box, lepas otomatis **hanya** di Box Pad **berwarna sama**, bisa diambil lagi setelah `regrabCooldownSeconds`. Pintu terbuka **hanya selama** jumlah Box di Switch Pad ≥ `requiredBoxCount` (awal 1). Box Spawn Pad terpisah dari Switch Pad.
- Box tidak memicu win. Hanya Box yang mengaktifkan Switch Pad.
- Kamera statis (orthographic) mengacu pada **Level Frame 32 x 18 unit (layar referensi 1280 x 720 px hanya untuk UI; bukan ukuran aset)**, berpusat di (0, 0); `LevelRoot` selalu di (0, 0, 0). Semua isi level di dalam frame; kamera menyesuaikan rasio layar lewat `LevelCameraFitter` (PRD 7.5); area di luar frame berwarna latar area. Ukuran frame **hanya** dibaca dari `LevelFrameConfig`, jangan hardcode.

---

## 4. Aturan Arsitektur yang Tidak Boleh Dilanggar

- 5 layer = 5 Assembly Definition: **Data → Core → Gameplay → App**, plus **Presentation**. Dependensi hanya ke layer lebih rendah.
- **Presentation tidak boleh memanggil Gameplay.** Gameplay tidak tahu Presentation ada. Keduanya berkomunikasi lewat **event**.
- **Data / Sistem / Visual dipisah:** setiap prefab entitas puzzle = root berisi logika + child `Visual` (untuk objek level saat ini memakai **placeholder shape sederhana** PRD 10.4, sedangkan `Rocket.prefab` sudah memakai art vektor final 2-frame dan partikel flat cel-shaded).
- ScriptableObject **read-only saat runtime**; state runtime di field kelas biasa.
- Event lintas sistem = **ScriptableObject event channel**. Di dalam satu prefab = referensi langsung.
- **Level = prefab**, dimuat ke scene `Gameplay` oleh `LevelLoader`. Restart = `SetActive(false)` level lama → `Destroy` → `Instantiate` ulang.
- **UI:** uGUI + Canvas Scaler 1280 x 720 (Expand). **Satu kelas per layar** di Presentation, `ScreenRouter` untuk navigasi. UI **hanya mengirim/mendengarkan event**, tanpa logika game (PRD 9.2 sampai 9.5, ARCHITECTURE 9.6). Game langsung dimulai di `MainMenuScreen` (tanpa Start Screen). Level Select berupa **grid 5 x 3**. Jangan menambah layar di luar daftar PRD tanpa izin.
- **Deteksi platform:** `ControlSchemeDetector` menentukan `ControlScheme` (Keyboard/Touch) dari **gabungan sinyal**, bukan hanya `Application.isMobilePlatform`; skema pindah ke Keyboard **hanya** oleh penekanan tombol keyboard. Tombol virtual, peringatan rotasi, dan tutorial bergantung pada `ControlScheme`; sistem lain **tidak** memeriksa platform sendiri (PRD 9.6, ARCHITECTURE 9.7). **Tutorial pop-up** (PRD 9.7) menampilkan panduan kontrol dan tujuan level dengan panel 860x520 (`MainMenuButtonFrame_Solid.png`), tombol Continue 280x78 (`PlayButton_Solid.png`) dilengkapi `MenuButtonJuice` (hover scale 1.05x, tilt 2.5°), teks Bahasa Inggris dengan highlight TMPro `#FF2E8A`, ikon tombol PC via TMPro Sprite Asset (`PCButtonIcons_Atlas.asset`), integrasi navigasi `WebPCNavigationFocusDetector` & `ScreenRouter` (`IsGameplayHudActive = false` saat popup terbuka), serta transisi pop-in/pop-out unscaled time (`TutorialPopupScreen.cs`).
- **Art & Geometri level = Unity 2D Tilemap** di dalam prefab level (Grid 1 x 1 unit) dengan **CompositeCollider2D** (Geometry Type Polygons/Outlines, Rigidbody2D Static) untuk layer `Platform` dan `Boundary`. **Art = vektor di Figma, diekspor PNG; tile 360 x 360 px = 1 unit, PPU 360** (`ART_GUIDELINES.md`). **Tidak memakai** gambar level penuh, SpriteShape, pixel art, shader smoothing custom, SVG/Vector Graphics, atau Rule Tile/Tilemap Extras tanpa izin (pengecualian shader UI: `UIRocketCutout.shader` untuk mask transisi level). Box, Home Pad, dan Switch Pad punya **sprite sendiri per warna** (bukan tint); `BoxColorDefinition` hanya berisi **ID warna**, pemetaan ke sprite lewat `BoxColorVisualSet` (Presentation).
- **Animasi lewat transformasi di engine** (kode prosedural `RocketVisual`, Animation clip, atau `ParticleSystem`), ditambah **animasi 2-frame *line-boil* (`4 FPS`) pada Body & Thruster Roket** serta urutan sprite untuk tutorial pop-up (PRD 9.7). Jangan menambah library tween tanpa izin.
- **Dilarang** tanpa persetujuan: singleton global, DI container, Addressables, ECS/DOTS, framework baru.

---

## 5. Aturan Kode (Ringkasan; Lengkap di ARCHITECTURE Bagian 13)

1. Nama variabel, fungsi, class, dan event **jelas** (tidak ada `t`, `flag`, `rb`, `Event1`).
2. **Satu fungsi = satu tugas. Satu class = satu tugas.** Satu class per file, nama file = nama class.
3. **PascalCase** untuk class/struct/enum/interface/method/property/event. **camelCase** untuk field/parameter/variabel lokal, **tanpa** awalan `_`.
4. Event: `On` + Subjek + Kata kerja lampau (`OnRocketDestroyed`); permintaan: `...Requested`; handler: `Handle...`.
5. **Setiap fungsi** (termasuk `FixedUpdate`, dst.) punya `/// <summary>`.
6. **Setiap field/property** punya `/// <summary>` (apa isinya, kenapa ada, satuannya).
7. Field Inspector: **`[SerializeField] private`** + dokumentasi. **Dilarang** `public` field demi Inspector.
8. Identifier **bahasa Inggris**; komentar `///` **Bahasa Indonesia**.
9. Tidak ada nilai tuning yang di-hardcode (pakai `RocketConfig`/ScriptableObject).
10. Tidak ada alokasi di `Update`/`FixedUpdate` (WebGL).

---

## 6. Cara Kerja Agent

**Prinsip Eksekusi Otonom (Autonomous Execution):**
- **Langsung eksekusi, kurangi bertanya.** Jika instruksi pengguna sudah memiliki arah yang jelas, langsung jalankan tindakan konkret (buat/edit file, verifikasi lewat MCP Unity/compiler/test, commit jika diminta) tanpa meminta konfirmasi per langkah kecil.
- Ambil keputusan teknis terbaik berdasarkan aturan PRD dan ARCHITECTURE. Jangan bertanya hal sepele atau opsi implementasi jika ada solusi standar yang valid.
- Tanyakan HANYA bila menemui kendala fatal (*blocker*), kontradiksi aturan PRD yang tidak ada asumsinya, atau keputusan destruktif yang berisiko merusak data/proyek.

**Sebelum mengerjakan:**
1. Baca PRD dan ARCHITECTURE bagian yang relevan.
2. Tentukan **layer** dan **kelas** yang terlibat. Jika kelas baru: apa satu tugasnya?
3. Jika ada hal yang tidak tertulis atau bertentangan, pilih asumsi paling masuk akal sesuai game, eksekusi, dan laporkan asumsi tersebut di akhir sesi (tanyakan sebelum eksekusi hanya jika blocker).

**Saat mengerjakan:**
- Kerjakan tugas secara menyeluruh sampai selesai dan tervalidasi.
- Jangan menambah fitur, mekanik, atau aturan di luar lingkup tugas/PRD.
- Jangan mengubah file di luar lingkup tugas.

**Batasan Unity (penting):**
- Agent **boleh mengoperasikan Unity Editor lewat Unity MCP** (membuat prefab, mengisi referensi Inspector, mengatur layer, membuat asset ScriptableObject, membaca console/compilation error, menjalankan Play Mode). Cek koneksi dulu dengan `unity_editor_ping`. Jika MCP tidak terhubung, tulis kode dan sebutkan **langkah manual di Editor** yang diperlukan.
- Perubahan scene/prefab/asset dilakukan **lewat tool MCP**, bukan menyunting YAML. **Jangan menyunting** file `.unity`, `.prefab`, atau `.asset` secara manual (YAML rawan rusak) kecuali diminta.
- Setelah mengubah kode, cek `unity_get_compilation_errors` dan console; pastikan tidak ada error sebelum melapor selesai.
- Operasi MCP yang mengubah `ProjectSettings/`, paket (`unity_packages_*`), atau melakukan build tetap butuh izin developer (lihat aturan di bawah dan Bagian 8).
- **Jangan menghapus/mengubah** file `.meta`. File baru tanpa `.meta` akan dibuat Unity sendiri.
- Jangan menyentuh `Library/`, `Temp/`, `Logs/`, `UserSettings/`. Jangan mengubah `ProjectSettings/` atau `Packages/manifest.json` tanpa izin.
- Setiap `.asmdef` harus mengikuti tabel dependensi di ARCHITECTURE Bagian 3.

**Setelah selesai, laporkan:**
- Daftar file yang dibuat/diubah.
- Apa yang sudah dikerjakan di Unity Editor lewat MCP, dan **langkah manual** yang masih harus dilakukan developer.
- Asumsi yang diambil.
- Hal yang belum dikerjakan atau butuh keputusan.

---

## 7. Urutan Pengerjaan yang Disarankan (Roadmap MVP)

Centang item saat selesai. Satu milestone per sesi.

- [x] **M1 Setup proyek:** struktur folder, 5 asmdef + Editor, layer dan matriks Physics 2D, paket (Input System)
- [x] **M2 Data:** `RocketConfig`, `LevelFrameConfig`, event channel (`VoidEventChannel` dkk), `RocketControlInput`, `GameState`, `ControlScheme`
- [x] **M3 Core + tes:** `GameStateMachine`, `OutcomeResolver`, `LevelProgression`, `LandingHoldTimer`, `ControlSchemeResolver` + EditMode tests
- [x] **M4 Input:** `InputActionAsset` (Thrust, TurnLeft, TurnRight dengan banyak binding), `IRocketInputSource`, `KeyboardInputSource`, `TouchInputSource` (3 tombol, multi-touch), `InputReader`; `ControlSchemeDetector`, `PlatformSignalReader` + `Assets/Plugins/WebGL/PlatformSignals.jslib`
- [x] **M5 Roket sandbox:** `RocketThrustMotor`, `RocketTurnMotor`, `RocketBodyActivator`, `TipDetector` di scene uji (tuning kontrol agar mudah dikuasai)
- [x] **M6 Level dasar end-to-end:** `LevelRoot`, `StartPad`, `LandingZone`, `LevelData`, `LevelCatalog`, `LevelLoader`, `GameStateManager`, `LevelCameraFitter`, `RocketWinSettler`; Level 1–4 bisa dimainkan, win/lose/restart jalan
- [x] **M7 Puzzle Box:** `BoxColorDefinition`, `Box`, `Grabber`, `BoxAttachment`, `BoxPad`, `BoxSpawnPad`, `SwitchPad`, `Door`
- [x] **M8 Presentation:** visual **placeholder shape sederhana** (PRD 10.4), efek thruster/ledakan, audio, **UI lengkap** (Main Menu tanpa Start Screen, Level Select grid, Settings, HUD, Pause, peringatan rotasi; PRD 9.2 sampai 9.4), tombol touch + Control Safe Zone
- [x] **M8b Refaktor v0.17** (kode M1–M8 disesuaikan dengan keputusan terbaru; pecah per sub-butir, satu sub-butir per sesi):
  - [x] a. `GameState`: hapus `Ready`, tambah `Spawning` dan `ShowingTutorial`; update `GameStateMachine`, `OutcomeResolver`, dan EditMode tests
  - [x] b. `RocketBodyActivator`: jangan bekukan physics; tambah `RocketSpawnTimer` (termasuk animasi pop spawn) + `OnRocketSpawnFinished`; `RocketConfig` tambah `spawnDurationSeconds`, `regrabCooldownSeconds`, `winTransitionDelaySeconds`
  - [x] c. Hapus `WinScreen`, `EndScreen`, `winScreenDelaySeconds`; tambah `LevelTransitionScreen`, event transisi, `OnLevelSelectRequested`; `LevelLoader` dan `SceneLoader` menyesuaikan
  - [x] d. Layer `StartPad`; `TipDetector` mengabaikan `LandingZone` dan `StartPad`; update matriks Physics 2D
  - [x] e. Box: `SpringJoint2D` (jarak + pantul), `regrabCooldownSeconds` menggantikan aturan keluar-kontak; pastikan tidak ada tabrakan Box dibawa × roket
  - [x] f. `BoxColorDefinition` hanya ID; tambah `BoxColorVisualSet`; hapus tint dan simbol runtime; sprite per warna
  - [x] g. `SwitchPad`: `requiredBoxCount` (awal 1) dan penghitung Box
  - [x] h. HUD: hapus indikator warna Box jika ada
  - [x] i. `ControlSchemeResolver`: pindah ke Keyboard hanya oleh tombol keyboard (update tes)
  - [x] j. Tutorial: `TutorialData`, `LevelData.tutorials`, `TutorialTrigger`, `TutorialPopupScreen`, simpan status di `SaveService` (tanpa isi konten)
  - [x] k. Settings: slider Musik dan slider SFX (volume), tersimpan lewat `SaveService` dan diterapkan `AudioPlayer`. **Tanpa pengaturan grafis.**
  - [x] l. Tali Box: `RopeAnchors`, `RopeAnchorsEventChannel`, `RopeConfig`, event `OnBoxGrabbed`/`OnBoxReleased` dari `BoxAttachment`, `RopeVisual` (Verlet + `LineRenderer`, tanpa alokasi per frame), animasi tarik saat lepas
  - [x] m. Pause: sesuaikan `GameStateManager` (Paused dari Spawning/Playing, `timeScale`, `AudioListener.pause`), hapus `OnMainMenuRequested` dan tombol Main Menu, `Esc` menutup lapisan teratas, `TabVisibilityWatcher` + sinyal `visibilitychange` di `PlatformSignals.jslib`
  - [x] n. Save system: `SaveData`, `IProgressReader`, `SaveService` (JSON di `PlayerPrefs`, simpan saat level selesai/tutorial ditutup/volume diubah), label Play/Continue di `MainMenuScreen`; EditMode tests untuk aturan Continue di `LevelProgression`
- [x] **M8c Audio EchoForge:** `AudioEventPlayer` + `MusicCrossfader` + `PersistAcrossScenes` di objek `AudioSystem` (scene MainMenu); asset `OnAudioPlayRequested`, `AudioLibrary` di `Data/Audio/` dan 5 event di `Data/Audio/Events/`; `AudioPlayer` kini hanya menerjemahkan event game menjadi `AudioPlayRequest`; volume Settings diterapkan per bus; `AudioButtonClick` di semua `Button` UI mengirim `ui_click`. **Sudah diuji developer, tetapi klip audio masih kosong** (isi klip di tiap `AudioEventDefinition`)
- [x] **M9b Sinkron tool editor dengan Tilemap (PRD v0.24):** `LevelValidator` memeriksa `Grid` + `PlatformTilemap` + `BoundaryTilemap` (bukan `LevelArt` 1280 x 720 PPU 40), `LevelTemplateCreator` menghasilkan struktur itu. Guard null safety untuk package SpriteShape telah diperbaiki.
- [x] **M10 Build WebGL:** uji di PC **dan perangkat mobile nyata** (performa, multi-touch, memori, audio). Template `PROJECT:Responsive` (fluid + cap DPI 1.5x), Brotli + Decompression Fallback, `RotateDevicePrompt`, dan fix presisi `VirtualTouchButton` sudah diuji di PC, smartphone, dan tablet via itch.io.
  - **Aturan Wajib Packaging `.zip` WebGL (itch.io / Linux Server):** Saat membungkus hasil `Build/WebGL` ke `.zip`, **WAJIB membaca `.agents/rules/webgl_build_zip.md` terlebih dahulu**. Seluruh entri di dalam `.zip` harus menggunakan **forward slash (`/`)** (`index.html`, `Build/WebGL.loader.js`, `Build/WebGL.data`, `Build/WebGL.framework.js`, `Build/WebGL.wasm`). **DILARANG** memakai `Compress-Archive` PowerShell 5.1 karena menghasilkan backslash (`Build\...`) yang menyebabkan 404 Not Found dan game stuck di layar `Loading...` pada server Linux itch.io.
- [x] **M11 Polish VFX, Animasi & Juice:**
  - [x] a. Animasi 2-frame *line-boil* (`4 FPS`) pada Body & Thruster roket (`Rocker_body_F1/F2.png`, `Thruster_F1/F2.png`)
  - [x] b. *Single-cycle landing squish* dengan kompensasi tumpuan bawah `footAnchorCompensationY` di `RocketVisual`
  - [x] c. Partikel thruster flat cel-shaded (`FlameLeft/Right`) & cohesive silhouette outline (`FlameLeft/RightOutline`, `#140A34`)
  - [x] d. Dynamic landing dust menyusur tanah berbasis ketinggian jatuh roket (`LandingDustEffect`)
  - [x] e. 3-fase *juicy spawn pop-out*, micro tilt-snap, staggered thruster flare/splay & spark burst (`RocketSpawnTimer`)
  - [x] f. Camera trauma screen shake dengan roll Z (`LevelCameraFitter`), WebGL mobile haptic vibration (`PlatformSignals.jslib`), dan partikel ledakan asap/spark outline + serpihan fisik thruster (`ExplosionEffect`)
- [x] **M12 Lingkungan, Foliage & Tilemap Area 1:**
  - [x] a. Integrasi Tilemap Area 1 dengan penghilangan seam tile & `TilemapCompositeOutline`
  - [x] b. Shader foliage berayun (`FoliageLit.shader`, `VineLineLit.shader`) untuk pohon, semak, dan sulur
  - [x] c. Sulur tanaman interaktif (`VineRopeVisual`) yang berayun saat tersentuh fisik (InteractiveVine nonaktif dibersihkan)
- [x] **M13 Landing Zone & Background Particles Polish:**
  - [x] a. Animasi 2-frame line-boil 4 FPS pada LandingZone (`LandingPad`, `LandingPadTower`, `LandingPadPower`, `LandingPadSignal`)
  - [x] b. Efek lampu sinyal berkedip pelan (`SignalLightPulse` pada `SignalLight` dengan glow sprite `#43FF62` tanpa komponen `Light2D` agar tidak mematikan fallback unlit scene)
  - [x] c. Partikel ambient debu melayang berkedip di background level (`BackgroundParticles` dengan bentuk lingkaran halus `CircleParticle.png`, warna `#FAC5F4` alpha 75%, sorting order `-9`)
- [x] **M14 Visual Theme Level Select, Pause Toggle, Transisi Menu & Shader Highlight:**
  - [x] a. Transisi panel hitam sapuan vertikal dari bawah ke atas antara `MainMenuScreen` dan `LevelSelectScreen` (`MenuWipeTransition`)
  - [x] b. Screen Switcher di Inspector untuk editing Scene View (`ScreenRouterEditor` + `MainMenuEditorScreen` via `OnValidate`)
  - [x] c. State visual button ubin level: penomoran polos 1, 2, 3...; Completed (`PlayButton_Solid.png` + `LevelCompletedStar.png` dengan GPU sweep highlight shader), Unlocked (`OtherButton_Solid.png`), Locked (`DisabledButton_Solid.png` + `LeveLockIcon.png`)
  - [x] d. Shader highlight sapuan diagonal Godot canvas_item diadaptasi ke Unity UI (`UISpriteHighlight.shader` + `M_LevelCompletedStarHighlight.mat`)
  - [x] e. Tema visual modular `AreaData` (`areaBackgroundSprite`, `planetSprite`, dan 1-3 `backgroundParticleColors`) dengan gradien acak `StarParticles`
  - [x] f. Animasi rotasi planet konstan (`UIRotator`) dan gerakan melayang roket (`UIFloatingBobber` + `MenuRocketThruster` thruster flames)
  - [x] g. Toggle pause/unpause tombol keyboard `P` dan polish hover/press juice pada `PauseMenuScreen`
- [x] **M15 Easter Egg Level Select, Focus Detector Web PC & Kompatibilitas Safari WebGL:**
  - [x] a. Easter egg roket (`LevelSelectRocketInteraction`, klik 7x meluncur & meledak) dan planet (`LevelSelectPlanetInteraction`, 10% shrink per klik dengan squash, hilang di klik ke-5)
  - [x] b. Tombol navigasi Area Next/Prev berbasis sprite (`AreaButtonUnpressed_Open`, `AreaButtonPressed_Open`, `AreaButton_Locked`, `LeveLockIcon_Light`) tanpa teks TMP
  - [x] c. Focus detector `WebPCNavigationFocusDetector` untuk WebGL Desktop (clear focus saat mouse aktif, restore saat navigasi keyboard)
  - [x] d. Kompatibilitas Safari WebGL iOS/iPad: WebGL memory tuning 256MB/512MB & `#orientation-overlay` responsif di template HTML
- [x] **M16 Polish Tutorial Popup, Pembersihan Foliage & Tooling/Juice Fix:**
  - [x] a. Desain ulang Tutorial Popup: panel diperlebar 860x520 (`MainMenuButtonFrame_Solid.png`), tombol Continue 280x78 (`PlayButton_Solid.png`, font 30px), padding 20px antara ilustrasi dan teks deskripsi.
  - [x] b. Lokalisasi teks tutorial ke Bahasa Inggris (English) dengan highlight TMPro warna merah roket (`#FF2E8A`) pada aksi dan kontrol penting.
  - [x] c. Integrasi grafis ikon tombol PC (W, A, D, Arrow keys) melalui TextMesh Pro Sprite Asset (`PCButtonIcons_Atlas.asset`).
  - [x] d. Animasi transisi jendela pop-in (Back-Ease-Out) dan pop-out (quadratic ease-in) berbasis unscaled time di `TutorialPopupScreen.cs`.
  - [x] e. Pembersihan menyeluruh `InteractiveVine`: menghapus `InteractiveVine.cs`, `AreaOneVine_2.prefab`, `M_AreaOneVine_Foliage.mat`, dan `VineHangingLit.shader` (sulur Area 1 murni memakai `VineRopeVisual` dan `VineLineLit.shader`).
  - [x] f. Tooling guard `TilemapCompositeOutline`: penambahan `IsPrefabDiskAsset()` agar asset prefab di disk tidak membuang GameObject yatim (`_GeneratedOutlines`) ke scene `MainMenu.unity`.
  - [x] g. Respon visual `MenuButtonJuice`: tilt rotasi dibatasi murni pada hover fisik kursor mouse; seleksi keyboard/gamepad atau default focus tetap tegak lurus (0°).
  - [x] h. Integrasi `MenuButtonJuice` & Web PC Focus pada `TutorialPopupScreen`: komponen `MenuButtonJuice` pada `ConfirmButton` (hover scale up 1.05x dan random tilt 2.5°), isolasi `IsGameplayHudActive` saat popup aktif di `ScreenRouter` (input keyboard langsung fokus tombol Continue, gerak mouse membersihkan fokus ke kursor), serta penambahan unit test di `TutorialPopupScreenTests` dan `WebPCNavigationFocusDetectorTests`.
  - [x] i. Animasi Sprite Sequence Tutorial 1 & Perbaikan `TutorialPopupScreen`: integrasi 9 frame animasi sprite sequence (`Tutorial_1_F1.png`..`F9.png`) pada 6 FPS di `Tutorial_BasicControls.asset`, perbaikan penanganan aktif/nonaktif display image dan inisialisasi frame pertama pada `TutorialPopupScreen`, serta penambahan unit tests di `TutorialPopupScreenTests`.
- [x] **M17 Partikel Pendaratan Box, Pembersihan Technical Debt Ponytail & Graphify Knowledge Graph:**
  - [x] a. Partikel debu pendaratan cel-shaded pada Box (`BoxLandingDustEffect`, `LandingDust`, `LandingDustOutline` pada `Box.prefab`) dengan outline `#140A34`, gradasi warna `#D8D6DF` → `#9E9AA8` → `#686473`, dan filter kontak permukaan tanah `normal.y >= 0.25f`.
  - [x] b. Pembersihan refleksi ilegal `System.Reflection` di `SwitchPadWire.cs` menggantikan `Door.switchPad` menjadi akses properti publik `door.SwitchPad`.
  - [x] c. Pembersihan subsistem input mati (dead code / YAGNI): penghapusan `MovementInput.cs`, `IMovementInputSource.cs`, `MovementInputEventChannel.cs`, dan `MovementInputEventChannel.asset` beserta file `.meta`-nya.
  - [x] d. Penghapusan ghost interface `IBoxColorProvider` dari `IPuzzleVisualInterfaces.cs` (0 implementor).
  - [x] e. Perbaikan deprecated API Unity 6 (`FindObjectsSortMode`) pada `MobileNavigationUtility.cs`, `LevelCameraFitter.cs`, dan `SwitchPadWire.cs`.
  - [x] f. Guard check audio loop thruster di `AudioPlayer.cs` guna mencegah spam warning berulang saat klip audio kosong.
  - [x] g. Instalasi dan integrasi Graphify knowledge graph (`graphify-out/` dan `.graphify/` diisolasi di luar `Assets/` serta di-ignore di `.gitignore`).
  - [x] h. Suite pengujian unit `BoxLandingDustEffectTests.cs` (139/139 EditMode tests lolos 100%).

---

## 8. Kapan Harus Bertanya

Tanyakan ke developer HANYA jika:
- Menemukan kontradiksi fatal di aturan PRD yang tidak memiliki jalan keluar logis.
- Perubahan akan melanggar aturan layer mendasar atau menambah framework besar baru.
- Ada kebutuhan menghapus aset penting atau tindakan destruktif terhadap repositori.

*Di luar kondisi di atas, agen diharapkan mengambil keputusan terbaik, mengimplementasikannya secara langsung, dan melaporkan keputusannya di ringkasan akhir.*

Format pertanyaan (jika memang blocker): jelaskan singkat masalahnya, beri 2–3 opsi, tandai rekomendasimu.

---

## 9. Definition of Done (Per Tugas)

- [ ] Sesuai PRD (tidak menambah/menyimpang dari aturan game)
- [ ] Sesuai layer dan dependensi di ARCHITECTURE
- [ ] Checklist Code Guidelines (ARCHITECTURE 13.11) terpenuhi
- [ ] Setiap fungsi dan variabel terdokumentasi
- [ ] Tidak ada nilai hardcode, tidak ada alokasi di loop panas
- [ ] Laporan akhir menyebut langkah manual di Unity Editor dan asumsi yang diambil

---

## 10. Changelog

| Versi | Tanggal | Perubahan |
|---|---|---|
| 0.31 | 2026-10-18 | **Sinkronisasi Roadmap & Dokumen:** Menambahkan milestone M11 (Polish VFX, Animasi & Juice), penomoran header (v0.31), sinkronisasi aturan dokumen dengan PRD v0.31, ARCHITECTURE v0.30, dan ART_GUIDELINES v0.10. |
| 0.32 | 2026-10-20 | **Prinsip Eksekusi Otonom (Autonomous Execution):** Memperbarui Bagian 6 dan 8 agar AI agent langsung mengeksekusi tugas tanpa konfirmasi kecil berulang, mengambil keputusan teknis terbaik, dan hanya bertanya bila ada blocker fatal. |
| 0.36 | 2026-10-28 | **Sinkronisasi Milestone M12 & M13:** Menambahkan M12 (Lingkungan, Foliage & Tilemap Area 1) dan M13 (Animasi LandingZone, Sinyal Lampu Berkedip Pelan, & Partikel Background Ambient). Penyelarasan aturan pencahayaan URP 2D (menghindari komponen `Light2D` di prefab agar mempertahankan unlit fallback di seluruh level). |
| 0.37 | 2026-10-31 | **Sistem Area-Based Level & UI Polish:** Penyatuan Level & Area Select format 10 level per area (5x2), modal popup SettingsScreen, visual slider rounded + SliderKnobJuice, MenuButtonJuice, dan standardisasi font FredokaOne-Regular SDF. |
| 0.38 | 2026-11-01 | **Level Select Visual Theme, Star Shader, Menu Transition & Pause Toggle (M14):** Transisi sapuan bawah-ke-atas MenuWipeTransition, Inspector switcher ScreenRouterEditor, visual tile 3 state (Completed + GPU sweep highlight shader, Unlocked, Locked), tema modular AreaData (background, planet, 1-3 warna partikel), rotasi planet UIRotator, bobbing SelectLevelRocket, toggle tombol pause 'P', serta sinkronisasi layer rendering UI. |
| 0.39 | 2026-11-03 | **Easter Egg Level Select, Navigasi Area Sprite, Focus Detector Web PC & Kompatibilitas Safari (M15):** Menambahkan milestone M15 mencakup interaksi easter egg roket/planet Level Select, tombol navigasi area sprite-based, detector navigasi mouse/keyboard Web PC, serta konfigurasi memori & orientasi responsif Safari iOS/iPad WebGL. |
| 0.40 | 2026-11-04 | **SwitchPad Universal 'Any', Hover Bobbing, Sharpness UI & Isolasi Navigasi Ingame:** Penambahan tipe puzzle `BoxColorType.Any`, visual DropZone dinamis, efek hover bobbing & thruster push, isolasi tombol HUD dari input WASD, anti-aliasing sprite button UI (Trilinear + MipMap). |
| 0.41 | 2026-11-05 | **Polish Tutorial Popup, Pembersihan Foliage & Stabilitas UI/Tooling (M16):** Desain ulang Tutorial Popup (panel 860x520 MainMenuButtonFrame_Solid, tombol Continue 280x78 PlayButton_Solid font 30px, padding 20px ilustrasi-teks, konten bahasa Inggris dengan highlight TMPro #FF2E8A, integrasi TMPro Sprite Asset PCButtonIcons_Atlas, serta transisi pop-in Back-Ease-Out dan pop-out unscaled time). Pembersihan total InteractiveVine (skrip, prefab, material, shader). Guard IsPrefabDiskAsset() pada TilemapCompositeOutline untuk mencegah GameObject yatim di scene. Pembatasan tilt rotasi MenuButtonJuice murni saat hover fisik mouse. |
| 0.42 | 2026-11-06 | **MenuButtonJuice Tutorial ConfirmButton, Web PC Focus Integration & Unit Tests:** Penambahan komponen `MenuButtonJuice` pada `ConfirmButton` `TutorialPopupScreen` (hover scale up 1.05x dan random tilt 2.5°), integrasi navigasi input `WebPCNavigationFocusDetector` dan `ScreenRouter` (saat popup tutorial aktif, `IsGameplayHudActive` menjadi `false` sehingga input keyboard langsung memberikan fokus seleksi pada tombol Continue, dan pergerakan mouse langsung membersihkan fokus agar kontrol dialihkan ke kursor), serta penambahan unit test di `TutorialPopupScreenTests` dan `WebPCNavigationFocusDetectorTests`. |
| 0.43 | 2026-11-06 | **Sprite Sequence Animation Tutorial 1, Perbaikan TutorialPopupScreen & Unit Tests:** Penambahan 9 frame animasi sprite sequence untuk Tutorial 1 (`Assets/_Project/Art/Tutorial/Tutorial 1`, fps 6 pada `Tutorial_BasicControls.asset`). Perbaikan logika `TutorialPopupScreen` (mengaktifkan `animationDisplay` dan langsung memuat frame pertama saat animasi dimulai, serta menonaktifkan dan mereset sprite bila frame kosong atau saat popup ditutup). Penambahan unit tests di `TutorialPopupScreenTests` untuk memverifikasi 9 frame tutorial dan perilaku aktivasi/reset display sprite. |
| 0.44 | 2026-11-07 | **Door 9-Slice & 2-Frame Open/Close Animation, Tutorial Pop-In/Out Juice & Inline Icon Sharpness:** Implementasi 9-slice (`SpriteDrawMode.Sliced`, `BoxCollider2D.autoTiling = true`, PPU 360) serta animasi 2-frame (4 FPS) status tertutup (`WallClose_F1/F2`) dan terbuka (`WallOpen_F1/F2`) pada `Door.cs` & `Door.prefab`. Penyempurnaan efek pop-in overshoot (1.12x, 0.32s) & pop-out anticipation (1.06x, 0.22s) + backdrop fade pada `TutorialPopupScreen`, penyesuaian kecepatan animasi tutorial ke 3 FPS, serta peningkatan ketajaman ikon inline `PCButtonIcons_Atlas` (MipMap + Aniso 4 + glyph scale 1.4). |
| 0.45 | 2026-11-08 | **Perbaikan Sinkronisasi Judul Level HUD saat Scene Dimuat & Opasitas VirtualTouchButton:** Perbaikan bug teks judul level (`LevelTitleText`) di `HudScreen` yang tertahan di `LEVEL 01` saat pertama kali masuk ke `Game.unity` (mengaktifkan `HudScreen` di `ScreenRouter.InitializeScreens()` dan `ApplyEditorScreen()`, serta menambahkan `EventChannel<T>.TryGetLastValue` yang dibaca saat `HudScreen.OnEnable()`). Menaikkan `pressedAlpha` pada `VirtualTouchButton` menjadi `1.0` (100%) dan menambahkan aset sprite tombol virtual (`VirtualButtonUp`, `VirtualButtonLeft`, `VirtualButtonRight`). |
| 0.46 | 2026-11-09 | **Kabel Indikator SwitchPad-ke-Door (`SwitchPadWire`), Inspector Debugger Mobile/PC & Eliminasi Artefak Pixelated:** Implementasi `SwitchPadWire` dengan shader `OutlinedLine2D` (`#140A34` outline, inner color matching warna pad, sorting order 0 di belakang pad & pintu, custom editor waypoint koordinat dunia bebas distorsi skala, dan lock anchor Play Mode). Penambahan toggle preview Mobile/PC di Inspector `LevelCameraFitter`. Eliminasi total efek pixelated pada objek bergerak/animasi melalui optimasi 53 tekstur `LevelComponent` & 8 tekstur `Rocket` ke Uncompressed RGBA32 tanpa Mipmaps (`FixVisualSharpnessTool.cs`), pengaktifan interpolasi fisika `m_Interpolate = 1` (`Interpolate`) pada `Rocket.prefab`, `Box.prefab`, dan seluruh level prefab (`Level_01` s/d `Level_20`), serta pengaktifan FXAA pada kamera utama `Game.unity`. |
| 0.47 | 2026-11-09 | **Penyerapan Box Alami, Cue Grid System & Transmisi Data Kabel ke Pintu:** Box masuk area pad dilepas dari roket dan dibiarkan jatuh bebas dengan fisika penuh hingga menabrak platform `SwitchPad` (`OnCollisionEnter2D`/`OnCollisionStay2D`) sebelum squash, tanpa ditarik paksa ke tengah (posisi X mendarat dipertahankan penuh). Animasi squash vertikal (0.22s) dan semburan letupan spark cerah (tanpa siluet gelap). Indikator kargo grid Cue di atas pad (`Cue<Color>_Empty` dan `Cue<Color>_Fill`, skala 1.45, jarak 1.8). Penundaan terbukanya pintu dengan transmisi sinyal partikel data di sepanjang `SwitchPadWire` (kecepatan 3.6 unit/s, white-hot core, unlit trail, semburan spark elektrik, letupan terminal pada Door, dan jeda mikro 0.10s sebelum pintu terbuka). Pembuatan suite pengujian unit `SwitchPadCueTests.cs` (6 test lulus 100%). |
| 0.48 | 2026-11-10 | **Partikel Pendaratan Box, Pembersihan Technical Debt Ponytail & Graphify Knowledge Graph (M17):** Implementasi partikel debu cel-shaded pendaratan tanah pada Box (`BoxLandingDustEffect`, `LandingDust`, `LandingDustOutline` pada `Box.prefab`, material `M_RocketFlameParticle`, warna `#D8D6DF` → `#9E9AA8` → `#686473`, outline `#140A34`). Eliminasi refleksi ilegal `System.Reflection` di `SwitchPadWire.cs` beralih ke properti publik `door.SwitchPad`. Pembersihan tuntas subsistem input mati (`MovementInput*`) dan interface tanpa implementor `IBoxColorProvider`. Pembaruan deprecated API Unity 6 (`FindObjectsSortMode` ke overloads modern). Penambahan guard audio thruster loop di `AudioPlayer.cs` guna mencegah spam warning. Instalasi Graphify knowledge graph (2,811 nodes, 7,095 edges, diisolasi di luar `Assets/` dan ditambahkan ke `.gitignore`). Suite unit test `BoxLandingDustEffectTests.cs` (139/139 EditMode tests lolos 100%). |
