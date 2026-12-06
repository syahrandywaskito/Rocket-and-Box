# Project Rocket — Architecture & Code Guidelines (v0.51)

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

1. **Data, Visual, dan Sistem terpisah.** Mengganti art (placeholder → art vektor final) atau nilai tuning tidak boleh menyentuh logika.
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
| Level art | **Unity 2D Tilemap** (Grid 1 x 1 unit) dengan `TilemapCollider2D` + `CompositeCollider2D` untuk platform dan boundary. **Tanpa SpriteShape dan tanpa gambar level penuh** |
| Art | Vektor di Figma, ekspor PNG 1x. Tile 360 x 360 px = 1 unit, target **PPU 360** (`ART_GUIDELINES.md`). Tanpa shader smoothing pixel-art aktif; menggunakan 7 shader URP 2D/UI non-smoothing di `Assets/_Project/Art/Shaders/` (`FlagWaveLit`, `FoliageLit`, `OutlinedLine2D`, `RocketScanLit`, `UIRocketCutout`, `UISpriteHighlight`, `VineLineLit`, plus file obsolete `SmoothPixelSprite.shader`) **[DECIDED]** |
| Input | Unity **Input System** package (`com.unity.inputsystem`), dibungkus abstraksi `IRocketInputSource` **[DECIDED]**. *(Catatan implementasi `HEAD ba73e93c`: `RocketControls.inputactions` **belum dibuat**; `KeyboardInputSource` membaca `Keyboard.current` secara langsung untuk binding default `W`/Panah Atas/Spasi, `A`/Panah Kiri, `D`/Panah Kanan, sedangkan `Assets/Settings/InputSystem_Actions.inputactions` adalah asset template yang tidak dipakai roket.)* Dukungan rebinding tetap target Post-MVP |
| Fisika | Physics 2D (`Rigidbody2D`), logika fisika di `FixedUpdate` |
| Resolusi referensi | **1280 x 720 px**. Level Frame 32 x 18 unit (di 720p, 1 unit tampil sekitar 40 piksel layar). `Game.unity` `UICanvas` memakai *Screen Space - Overlay* (`1280 x 720`, *Expand*); `MainMenu.unity` `UICanvas` memakai *Screen Space - Camera* (`1280 x 720`, *Expand*); `SceneTransitionSystem` memakai *Screen Space - Overlay* (`1920 x 1080`, *MatchWidthOrHeight* `0.5`) **[DECIDED]** |
| Tidak dipakai (dengan pengecualian aktual) | DI container, Addressables, ECS/DOTS. *(Catatan pengecualian di kode `ba73e93c`: terdapat 4 static `Instance` — `SimpleCameraShake.Instance`, `WebPCNavigationFocusDetector.Instance`, `BoxColorPalette.Instance` via `Resources.Load`, dan `ScreenRouter.Instance` — lihat Bagian 12.)* |

---

## 3. Layer dan Assembly Definition [DECIDED]

Kode produksi dibagi menjadi 5 layer + Editor + Test (ditambah 2 assembly eksperimen lama, total **9 `.asmdef`** di proyek):

| Layer | Assembly | Isi | Boleh bergantung pada |
|---|---|---|---|
| **Data** | `ProjectRocket.Data` | ScriptableObject & tipe data dasar: config, `LevelData`, `AreaData`, `LevelCatalog`, `BoxColorDefinition`/`Palette`, `TutorialData`, event channel | tidak ada |
| **Core** | `ProjectRocket.Core` | Aturan game dalam **C# murni** (tanpa MonoBehaviour): `GameStateMachine`, `OutcomeResolver`, `LevelProgression`, `LevelCameraMath`, `ControlSchemeResolver`, `Audio*`, serta `GameState`, `RocketControlInput`, `GameStateEventChannel`, `RocketControlInputEventChannel` | Data |
| **Gameplay** | `ProjectRocket.Gameplay` | MonoBehaviour di dunia game: roket, Tip, Grabber, Box, pad, `SwitchPadWire`, Pintu, Landing Zone/Area, `StartPad`, `LevelRoot` | Data, Core |
| **Presentation** | `ProjectRocket.Presentation` | VFX, SFX, UI, kamera, animasi sprite, efek visual (`Unity.TextMeshPro`, `UnityEngine.UI`, `Unity.InputSystem`, `URP`) | Data, Core |
| **App** | `ProjectRocket.App` | Composition root di scene: `LevelLoader`, `SceneLoader`, `GameStateManager`, input (`Unity.InputSystem`), `SaveService`, `TutorialTrigger`, `TabVisibilityWatcher` | Data, Core, Gameplay |
| **Editor** | `ProjectRocket.Editor` | Tool editor: `LevelValidator`, gizmo, inspector kustom (`SwitchPadWireEditor`, `ScreenRouterEditor`), setup tools, sharpness/template tools | semua (hanya Editor) |
| **Tests** | `ProjectRocket.Tests.EditMode` | 23 file unit test EditMode (**139 test**) | seluruh assembly proyek (`nunit.framework`) |
| **Experiments** *(obsolete)* | `Rocket.Experiments` & `Rocket.Experiments.Editor` | Sisa eksperimen `TileExperiment` (keduanya hanya aktif di platform `Editor`) | — |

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
├── AGENTS.md                    (panduan utama AI agent)
├── _Project/
│   ├── Art/                     (lihat ART_GUIDELINES.md Bagian 9)
│   │   ├── Animation/           (BoxSpawnPad/, LandingPad/, Rocket/, StartPad/)
│   │   ├── Environment/         (Background Area 1.1.png, Tilemap Project Rocket(1).png, Tilemap Area 1.png,
│   │   │                         Tilemap Area 1 Atlas.spriteatlasv2, Area 1 Props/, Tilemap Area 1/ + New Tile Palette.prefab)
│   │   ├── Icon/                (IconButton_*.png, PCButtonIcons_Atlas.png/.asset)
│   │   ├── LevelComponent/      (Box Symbol/, Landing Pad/, Start Pad/, Switch Pad/, Wall/)
│   │   ├── Materials/           (13 .mat: M_AreaOneBush_Foliage, M_AreaOneTree_Foliage, M_AreaOneVine_Line,
│   │   │                         M_BackgroundDustParticle, M_Flag_Waving, M_LevelCompletedStarHighlight,
│   │   │                         M_LevelCutout, M_MenuStarParticle, M_Rocket, M_RocketFlameParticle,
│   │   │                         M_RocketSparkParticle, M_SwitchPadWire, M_TilemapOutline)
│   │   ├── Rocket/              (Rocker_body_F1/F2, Thruster_F1/F2, Rocker_cutout, FlameParticleCircle, SparkParticleSharp, CircleParticle)
│   │   ├── Shaders/             (FlagWaveLit, FoliageLit, OutlinedLine2D, RocketScanLit, UIRocketCutout, UISpriteHighlight, VineLineLit, SmoothPixelSprite [obsolete])
│   │   ├── Tutorial/            (Tutorial 1/Tutorial_1_F1..F9.png, Tutorial 2/Tutorial_2_F1..F14.png)
│   │   └── UI/                  (tombol, ikon, latar menu, planet, slider, virtual touch buttons)
│   ├── Audio/                   (BGM/MainBGM.ogg; SFX/button_click.wav, button_hover 1.ogg, rocket_explode.ogg, rocket_thruster.ogg)
│   ├── Data/                    (asset ScriptableObject)
│   │   ├── Audio/               (AudioLibrary.asset + Events/: music_level, sfx_explosion, sfx_thruster_loop, sfx_win, ui_click, ui_hover)
│   │   ├── BoxColors/           (BoxColor_Red, BoxColor_Green, BoxColor_Blue, BoxColor_Orange, BoxColor_Any)
│   │   ├── BoxColorVisualSet/   (BoxColorVisualSet_Red.asset [placeholder kosong])
│   │   ├── Config/              (RocketConfig.asset, LevelFrameConfig.asset, RopeConfig.asset)
│   │   ├── EventChannels/       (25 asset channel: OnRocketDestroyed, OnAudioPlayRequested, OnNextLevelRequested, OnMainMenuRequested, OnTouchInputChangedChannel, dll.; + 2 di TutorialDataEventChannel/ = 27 total)
│   │   ├── Levels/              (AreaData_01/02.asset, LevelData_01..20.asset, LevelCatalog.asset)
│   │   ├── Session/             (GameSession.asset)
│   │   ├── TutorialDataEventChannel/ (OnTutorialRequested.asset, OnTutorialClosed.asset)
│   │   └── Tutorials/           (Tutorial_BasicControls.asset, Tutorial_CargoBox.asset)
│   ├── Experiments/
│   │   └── TileExperiment/      (sisa eksperimen tile pixel [obsolete]: Editor/, Materials/, Runtime/, Textures/, Tiles/, TileExperiment.unity)
│   ├── Font/                    (FredokaOne-Regular SDF.asset & aset font terkait)
│   ├── Prefabs/
│   │   ├── Environment/         (AreaOneBackground, AreaOneBush_1/2, AreaOneTree, AreaOneVine_1, BackgroundParticles, MenuStarParticles)
│   │   ├── LevelElements/       (Box, BoxSpawnPad, Door, LandingZone, StartPad, SwitchPad)
│   │   ├── Levels/              (Level_Template, Level_01..04 [playable], Level_05..20 [placeholder stubs])
│   │   ├── Rocket/              (Rocket.prefab)
│   │   └── UI/                  (LevelTileView, PauseMenuScreen, SettingsScreen, TutorialPopupScreen)
│   ├── Resources/               (BoxColorPalette.asset)
│   ├── Scenes/
│   │   ├── MainMenu.unity       (menu utama + AudioSystem & SceneTransitionSystem persisten antar scene)
│   │   ├── Game.unity           (scene gameplay permanen)
│   │   └── Sandbox.unity        (scene uji coba kontrol & fisika roket)
│   ├── Scripts/
│   │   ├── Data/                (ProjectRocket.Data.asmdef — Audio/, Color/, Config/, Events/, Input/, Level/, Save/, Session/, Tutorial/)
│   │   ├── Core/                (ProjectRocket.Core.asmdef — Audio/, Camera/, Events/, Input/, Progression/, Puzzle/, Resolution/, Save/, State/)
│   │   ├── Gameplay/            (ProjectRocket.Gameplay.asmdef — Level/, Puzzle/, Rocket/)
│   │   ├── Presentation/        (ProjectRocket.Presentation.asmdef — Audio/, Camera/, Puzzle/, Rocket/, UI/, Visual/)
│   │   ├── App/                 (ProjectRocket.App.asmdef — Input/, Level/, Save/, Scene/, State/, Tutorial/)
│   │   └── Editor/              (ProjectRocket.Editor.asmdef — Gizmos/, Inspectors/, Presentation/UI/, Setup/, Tools/)
│   └── Tests/
│       └── EditMode/            (23 file test termasuk Audio/, total 139 test)
├── Plugins/WebGL/PlatformSignals.jslib
├── Report/                      (3 screenshot laporan visual bug)
├── Scenes/SampleScene.unity     (scene template bawaan)
├── Settings/                    (UniversalRP.asset, Renderer2D.asset, InputSystem_Actions.inputactions, DefaultVolumeProfile, Scenes/URP2DSceneTemplate.unity)
├── TextMesh Pro/                (aset bawaan TMP)
├── WebGLTemplates/Responsive/index.html
└── Documentation/
    ├── PROJECT_ROCKET_PRD.md
    ├── ARCHITECTURE.md
    ├── ART_GUIDELINES.md
    └── AUDIO_ECHOFORGE.md
```

---

## 5. Pemisahan Data / Sistem / Visual [DECIDED]

| Aspek | Tempatnya | Aturan |
|---|---|---|
| **Data** | ScriptableObject (layer Data) | **Read-only saat runtime.** Jangan menyimpan state yang berubah di asset (nilainya bisa "bocor" antar sesi play di editor). State runtime disimpan di field kelas biasa. |
| **Sistem / logika** | Core (C# murni) dan Gameplay (MonoBehaviour) | Tidak merujuk sprite, partikel, atau audio. |
| **Visual** | Presentation, dan child `Visual` di tiap prefab | Hanya mendengarkan event/state. Tidak pernah mengubah logika. |

### 5.1 Pola Prefab Entitas: Root Logika + Child `Visual`

Setiap entitas puzzle (Box, Pintu, pad) memakai pola yang sama:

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
Rocket (prefab) — Base Scale (0.35, 0.35, 0.35)
 ├─ [root]               Rigidbody2D, CapsuleCollider2D, SpriteRenderer (Body, sortingOrder = 12, M_Rocket.mat),
 │                       Animator (body_anim_controller), RocketBodyActivator, RocketThrustMotor, RocketTurnMotor,
 │                       RocketWinSettler, ThrusterEffects, LandingDustEffect, ExplosionEffect, TipDetector,
 │                       RocketSpawnTimer, RocketVisual, RocketScanEffect
 ├─ ThrusterLeft         BoxCollider2D, Animator (thruster_anim_controller), SpriteRenderer (sortingOrder = 12)
 │   ├─ FlameLeft        ParticleSystem (semburan api thruster kiri, sortingOrder = 11)
 │   ├─ FlameLeftOutline ParticleSystem (siluet outline #140A34 di belakang FlameLeft, sortingOrder = 10)
 │   ├─ DustLeft         ParticleSystem (kepulan debu pendaratan thruster kiri, sortingOrder = 11)
 │   └─ DustLeftOutline  ParticleSystem (siluet outline #140A34 di belakang DustLeft, sortingOrder = 10)
 ├─ ThrusterRight        BoxCollider2D, Animator (thruster_anim_controller), SpriteRenderer (sortingOrder = 12)
 │   ├─ FlameRight       ParticleSystem (semburan api thruster kanan, sortingOrder = 11)
 │   ├─ FlameRightOutline ParticleSystem (siluet outline #140A34 di belakang FlameRight, sortingOrder = 10)
 │   ├─ DustRight        ParticleSystem (kepulan debu pendaratan thruster kanan, sortingOrder = 11)
 │   └─ DustRightOutline ParticleSystem (siluet outline #140A34 di belakang DustRight, sortingOrder = 10)
 ├─ Tip                  PolygonCollider2D (layer Tip)
 ├─ GrabPoint            CircleCollider2D, BoxAttachment, Grabber
 ├─ RopeVisual           LineRenderer (sortingOrder = 17), RopeVisual
 ├─ SpawnSpark           ParticleSystem (semburan partikel spark runcing saat roket pop-out spawn, sortingOrder = 15)
 ├─ SpawnSparkOutline    ParticleSystem (siluet outline #140A34 di belakang SpawnSpark, sortingOrder = 14)
 ├─ ExplosionSmoke       ParticleSystem (gumpalan partikel asap abu-abu saat roket meledak, sortingOrder = 18)
 ├─ ExplosionSmokeOutline ParticleSystem (siluet outline #140A34 di belakang ExplosionSmoke, sortingOrder = 17)
 ├─ ExplosionSparks      ParticleSystem (serpihan partikel spark api saat roket meledak, sortingOrder = 20)
 └─ ExplosionSparksOutline ParticleSystem (siluet outline #140A34 di belakang ExplosionSparks, sortingOrder = 19)
```

### 5.3 Placeholder Art & Art Final Roket [DECIDED]

Objek level (Pad, Box, Pintu, Tile) saat ini masih memakai **placeholder shape sederhana** (daftar lengkap di PRD 10.4), sedangkan **Roket** sudah memakai art vektor final (`Rocker_body_F1/F2.png` dan `Thruster_F1/F2.png` di `Assets/_Project/Art/Rocket/`).

- Semua placeholder objek puzzle dipasang di **child `Visual`** setiap prefab. **Dilarang** menaruh sprite placeholder di root logika objek puzzle. **Pengecualian:** tile placeholder berada di `PlatformTilemap`/`BoundaryTilemap` pada prefab level, dan `Rocket.prefab` menempatkan `SpriteRenderer` Body di root serta `SpriteRenderer` Thruster di `ThrusterLeft`/`ThrusterRight`.
- Mengganti placeholder objek puzzle ke art vektor final (Figma) nanti hanya mengubah isi `Visual`, tanpa menyentuh kelas Gameplay atau Core.

### 5.4 Animasi: Transformasi di Engine & 2-Frame Line-Boil [DECIDED]

- **Animasi berbasis transformasi** (posisi, rotasi, skala, warna/alpha) atau **ParticleSystem**, ditambah **animasi 2-frame *line-boil* (`4 FPS`)** pada Roket (`Body_animation.anim` dan `thruster_animation.anim` berdurasi `0.50s` loop), StartPad, BoxSpawnPad, LandingZone, SwitchPad (thruster), dan Door (`4 FPS`), serta urutan sprite untuk tutorial pop-up.
- Mekanisme: Unity **Animation clip/Animator** atau kode prosedural di Presentation + `ParticleSystem`. **Jangan menambah library tween pihak ketiga** tanpa persetujuan developer.
- **Squish & Stretch Roket saat Terbang & Mendarat (`RocketVisual`) [DECIDED v0.20, diperbarui v0.27]:**
  - **Saat Terbang (Thrust Aktif):**
    - **Body Roket:** peregangan halus sumbu Y (+5%), penyusutan sumbu X (-3.5%), getaran 18 Hz.
    - **Thruster (Pendorong):** berdenyut cepat (+10% Y, -6% X, getaran rapat 34 Hz, dorongan lokal ke atas +0.06 unit) dengan respon `squishSpeed = 28f`.
  - **Saat Mendarat Bertumpu pada Thruster (Single-Cycle Landing Squish) [DECIDED v0.27]:**
    - Dipicu **hanya satu kali** setiap kali roket mendarat setelah mengudara minimal `minAirborneTimeForLanding = 0.18s` (tidak memicu ulang selama masih menapak tanah).
    - Menggunakan gelombang teredam satu siklus (`sin(t * 14) * exp(-t * 9)`, durasi `0.38s`) dengan deformasi proporsional halus (`landingBodyVerticalSquash = 0.10`, `landingBodyHorizontalExpand = 0.075`, `landingThrusterVerticalSquash = 0.08`, `landingThrusterHorizontalExpand = 0.06`, `landingBodyDipOffset = 0.03`, `landingThrusterSplayOffset = 0.025`).
    - Dilengkapi **kompensasi tumpuan bawah thruster (`footAnchorCompensationY`)** agar titik bawah `BoxCollider2D` pada `ThrusterLeft`/`ThrusterRight` tetap menapak tanah saat memipih dan tidak memicu pantulan berulang.
  - **Flame Thruster Dinamis (`ParticleSystem` Flat Cel-Shaded + Cohesive Silhouette Outline) [DECIDED v0.26, diperbarui v0.27/v0.49]:** `FlameLeft` dan `FlameRight` (`sortingOrder = 11` pada `Rocket.prefab`) menggunakan `ParticleSystem` (*World Space*, material `M_RocketFlameParticle.mat` + tekstur bulat tajam `FlameParticleCircle.png`, `GradientMode.Fixed` stepped color bands `#FFE066` → `#F48C2A` → `#FF2E8A` → `#8E729A` selaras palet `Rocker_body_F1.png`, alpha `100%` solid opaque dengan *Size over Lifetime* mengecil ke `0`) yang dikendalikan `ThrusterEffects` lewat modulasi `rateOverTimeMultiplier` (`maxParticleEmissionRate = 75`). Di belakangnya (`sortingOrder = 10`), `FlameLeftOutline` dan `FlameRightOutline` menyalin buffer partikel aktif tanpa alokasi memori di `ThrusterEffects.LateUpdate()` dengan warna outline `#140A34` dan tambahan diameter `particleOutlineThickness = 0.30` sehingga menghasilkan garis tepi siluet menyatu mengelilingi gumpalan api.
  - **Kepulan Debu Pendaratan Dinamis (`LandingDustEffect`) [DECIDED v0.28]:** Saat roket mendarat bertumpu pada thruster, `RocketVisual` menghitung ketinggian jatuh (`fallHeight = peakAirborneY - landingY`) dan memicu `LandingDustEffect.PlayLandingDust(...)` pada `DustLeft`/`DustRight` (`sortingOrder = 11`). Partikel debu menyembur menyamping menyusur tanah dengan kecepatan, jumlah butiran, dan ukuran dinamis berdasarkan ketinggian jatuh (`GradientMode.Fixed` abu-abu bertingkat `#D8D6DF` → `#9E9AA8` → `#686473`, mengecil ke `0`) serta siluet outline `#140A34` pada `DustLeftOutline`/`DustRightOutline` (`sortingOrder = 10`).
  - **Kepulan Debu Pendaratan Box (`BoxLandingDustEffect`) [DECIDED v0.48]:** Saat Box jatuh dan menabrak tanah atau permukaan keras (`OnCollisionEnter2D`), `BoxLandingDustEffect` memicu semburan ganda partikel debu menyusur tanah ke arah kiri dan kanan pada child `LandingDust` (`sortingOrder = -1`) dengan material `M_RocketFlameParticle.mat` (`GradientMode.Fixed` abu-abu bertingkat `#D8D6DF` → `#9E9AA8` → `#686473`), serta siluet outline `#140A34` pada `LandingDustOutline` (`sortingOrder = -2`, `outlineThickness = 0.09`) yang disalin tanpa alokasi memori GC di `LateUpdate()`.
  - **Juicy Pop Spawn & Spark Burst (`RocketSpawnTimer`) [DECIDED v0.29]:** Roket muncul dengan 3 fase pop elastis (Fase 1: Stretch vertikal *EaseOutCubic*, Fase 2: Impact Squash saat menyentuh StartPad, Fase 3: Pantulan elastis ke skala normal) disertai *micro tilt-snap* rotasi dan aksi keterlambatan kaki thruster (*stagger, flare, & splay*), bersamaan dengan letupan partikel spark runcing (`SpawnSpark` dan `SpawnSparkOutline`).
  - **Efek Ledakan, Outlines & Physics Thruster Debris (`ExplosionEffect`) [DECIDED v0.29]:** Saat hancur, seluruh `SpriteRenderer` roket disembunyikan dan partikel aktif lainnya dihentikan. `ExplosionEffect` memanggil `RocketVisual.ForceRestPose()`, memancarkan partikel asap (`ExplosionSmoke`) dan spark runcing (`ExplosionSparks`), menyinkronkan siluet outline `#140A34` (`ExplosionSmokeOutline`, `ExplosionSparksOutline`) tanpa alokasi GC di `LateUpdate()`, serta melontarkan komponen sprite thruster roket asli sebagai debris fisik (`Rigidbody2D`) dengan impuls rotasi acak (`SpawnDebrisPieces`).
  - **Animasi 2-Frame Line-Boil LandingZone & Efek Lampu Sinyal (`SignalLightPulse`) [DECIDED v0.36]:**
    - `LandingZone.prefab` dilengkapi klip animasi 2-frame line-boil 4 FPS di `Art/Animation/LandingPad/`: Root (`LandingPad_animation.anim`, F2->F1), Tower (`LandingPadTower_animation.anim`, F1->F2), Power (`LandingPadPower_animation.anim`, F1->F2), dan Signal (`LandingPadSignal_animation.anim`, F1->F2).
    - Pada kedua menara sinyal (`LandingPadSignal`), terdapat child `SignalLight` dengan komponen `SignalLightPulse`:
      - Menggunakan `SpriteRenderer` glow overlay berbentuk lingkaran lembut (`FlameParticleCircle`) berwarna hijau sinyal `#43FF62`.
      - Berdenyut / berkedip pelan (alpha berosilasi `0.20` s/d `0.95`, skala `0.75` s/d `1.05`, kecepatan `2.5f`).
      - **Aturan Pencahayaan URP 2D:** Komponen `Light2D` **dihindari sama sekali** pada prefab elemen level, karena begitu ada komponen `Light2D` di scene, URP 2D mematikan mode fallback unlit (yang sebelumnya membuat seluruh sprite tampil terang normal) dan mereduksi ambient menjadi hitam legam jika tidak ada `Global Light 2D`. Efek glow dicapai murni melalui `SpriteRenderer` additive/alpha.
  - **Partikel Ambient Debu Melayang di Background (`BackgroundParticles`) & Ketahanan Restart (`PreserveOnLevelRestart`) [DECIDED v0.36]:**
    - Pada `Level_01..04.prefab`, terdapat child `BackgroundParticles` dengan `ParticleSystem` yang menyebarkan butiran debu ambient melayang di latar belakang secara merata ke seluruh layar kamera (shape Box `34 x 20` unit, `prewarm: true`).
    - Menggunakan tekstur lingkaran anti-aliased halus `CircleParticle.png` dan material `M_BackgroundDustParticle.mat` (shader `Sprites/Default` transparan).
    - Berwarna `#FAC5F4` dengan puncak alpha `75%` (`0.75`), berkedip hidup-mati secara perlahan (*Color over Lifetime* siklus `0.0` -> `0.75` -> `0.18` -> `0.75` -> `0.0`), startSize `0.13` - `0.28` unit, serta `sortingOrder = -9` (tepat di depan background level di `-10` dan di belakang gameplay di `>= -2`).
    - **Ketahanan Restart Level:** Dilengkapi komponen `PreserveOnLevelRestart` yang melepaskan objek partikel ke root scene (`transform.SetParent(null)`) pada `Awake()`, mendengarkan `LevelDataEventChannel`, dan mematikan/menghancurkan instansiasi ganda saat level yang sama di-restart. Dengan demikian, partikel terus melayang dan berkedip mulus tanpa terputus, tanpa reset emisi, dan tanpa lonjakan saat level diulang.
  - **Foliage Berayun & Sulur Tanaman Interaktif [DECIDED v0.36, status `ba73e93c`]:**
    - Prefab & shader foliage tersedia (`AreaOneTree`, `AreaOneBush_1/2` memakai `FoliageLit.shader`; `AreaOneVine_1` memakai `VineLineLit.shader` & `VineRopeVisual`), namun saat ini **belum dipasang di `Level_01..20.prefab`** (`AreaOneVine_1.prefab` juga memiliki missing material GUID).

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
| `OnControlInputChanged` | `RocketControlInput` (thrust, belok kiri, belok kanan) | `InputReader` | `RocketThrustMotor`, `RocketTurnMotor`, `GameStateManager`, `ThrusterEffects`, `RocketVisual`, `AudioPlayer` |
| `OnTipCrashed` | tidak ada | `TipDetector` | `GameStateManager` |
| `OnLandingZoneReached` | tidak ada | `LandingArea` | `GameStateManager` |
| `OnRocketDestroyed` | tidak ada | `GameStateManager` | `ExplosionEffect`, `ThrusterEffects`, `LandingDustEffect`, `RocketVisual`, `LevelCameraFitter`, `AudioPlayer`, UI |
| `OnLevelCompleted` | tidak ada | `GameStateManager` | `SaveService`, `AudioPlayer` |
| `OnGameStateChanged` | `GameState` | `GameStateManager` | `RocketBodyActivator`, `RocketThrustMotor`, `RocketTurnMotor`, `RocketWinSettler`, `ThrusterEffects`, `RocketVisual`, UI |
| `OnLevelLoaded` | `LevelData` | `LevelLoader` | `GameStateManager`, `RocketSpawnTimer`, `LevelTransitionScreen`, `LevelCameraFitter`, `TutorialTrigger`, `HudScreen` |
| `OnRestartRequested` | tidak ada | `GameStateManager` (setelah jeda lose), tombol Restart (`HudScreen`/`PauseMenuScreen`) | `LevelLoader` |
| `OnRocketSpawnFinished` | tidak ada | `RocketSpawnTimer` | `GameStateManager` |
| `OnLevelTransitionStarted` | tidak ada | `GameStateManager` (setelah `winTransitionDelaySeconds`) | `LevelTransitionScreen` |
| `OnLevelTransitionCovered` | tidak ada | `LevelTransitionScreen` (cutout sudah menutup penuh) | `LevelLoader` |
| `OnSceneTransitionStarted` | tidak ada | `SceneLoader` (saat berpindah scene `MainMenu` ⇄ `Game`) | `SceneTransitionScreen`, `AudioEventPlayer` (ducking BGM) |
| `OnSceneTransitionCovered` | tidak ada | `SceneTransitionScreen` (tirai wipe sudah menutup penuh) | `SceneLoader` |
| `OnLevelSelectRequested` | tidak ada | `LevelLoader` (tidak ada level berikutnya), `PauseMenuScreen` | `SceneLoader` |
| `OnNextLevelRequested` | tidak ada | UI / peminta level lanjut (`OnNextLevelRequested.asset`) | `LevelLoader` |
| `OnMainMenuRequested` | tidak ada | UI / navigasi menu (`OnMainMenuRequested.asset`; masih terhubung meski Pause Menu mengarah ke Level Select) | `SceneLoader`, `ScreenRouter` |
| `OnTutorialRequested` | `TutorialData` | `TutorialTrigger` | `TutorialPopupScreen`, `GameStateManager` |
| `OnTutorialClosed` | `TutorialData` | `TutorialPopupScreen` | `GameStateManager`, `SaveService` |
| `OnBoxGrabbed` | `RopeAnchors` | `BoxAttachment` | `RopeVisual` |
| `OnBoxReleased` | tidak ada | `BoxAttachment` | `RopeVisual` |
| `OnPauseRequested` | tidak ada | `HudScreen` (tombol, `P`, `Esc`), `TabVisibilityWatcher` (tab tersembunyi) | `GameStateManager` |
| `OnResumeRequested` | tidak ada | `PauseMenuScreen` | `GameStateManager` |
| `OnLevelSelected` | `LevelData` | `MainMenuScreen`, `LevelSelectScreen` | `SceneLoader` |
| `OnSettingsChanged` | tidak ada | `SettingsScreen` | `AudioEventPlayer`, `SaveService` |
| `OnAudioPlayRequested` | `AudioPlayRequest` (ID event, posisi, tambahan jeda, `AudioHandle` opsional) | `AudioTrigger`, `AudioTrigger2D`, `AudioPlayer`, `AudioButtonClick` | `AudioEventPlayer` |
| `OnControlSchemeChanged` | `ControlScheme` | `ControlSchemeDetector` | `TouchButtonsUI`, `RotateDevicePrompt`, `SettingsScreen`, `TutorialPopupScreen` |
| `OnTouchInputChangedChannel` | `RocketControlInput` | `TouchButtonsUI` (`OnTouchInputChangedChannel.asset`) | `InputReader` |

Catatan:
- `OnTipCrashed` dan `OnLandingZoneReached` adalah **laporan mentah**. `OnRocketDestroyed` dan `OnLevelCompleted` adalah **hasil resmi** setelah diputuskan `OutcomeResolver` (lihat 8.2). Pemisahan ini yang membuat aturan prioritas ("win menang jika bersamaan") bisa diterapkan di satu tempat.
- Tipe channel: di **Data** (`VoidEventChannel`, `LevelDataEventChannel`, `ControlSchemeEventChannel`, `TutorialDataEventChannel`, `RopeAnchorsEventChannel`, `AudioPlayRequestEventChannel`) dan di **Core/Events** (`GameStateEventChannel`, `RocketControlInputEventChannel`).

---

## 7. Sistem Level [DECIDED]

### 7.1 Konsep

- **Satu scene `Game` (`Game.unity`) permanen** berisi hal yang sama di semua level.
- **Setiap level = satu prefab** yang dimuat ke dalam `LevelRoot` saat runtime.
- **`LevelData`** (ScriptableObject) menautkan metadata level ke prefab-nya.
- **`LevelCatalog`** (ScriptableObject) berisi daftar `AreaData` (`areas`) dan daftar `LevelData` (`levels`).

```
Game (Game.unity)
 ├─ Systems       GameStateManager, LevelLoader, InputReader, SaveService, ControlSchemeDetector, TutorialTrigger, TabVisibilityWatcher
 ├─ Main Camera   (orthographic; statis Overview di PC, Mobile Hybrid Camera di Mobile/Touch; FXAA aktif)
 ├─ UI Canvas     tombol touch, HUD, pause, tutorial pop-up, level transition cutout
 └─ LevelRoot     (kosong; tempat prefab level di-instantiate)

Level_05 (prefab)
 ├─ [root]        komponen LevelRoot (referensi StartPad, dll)
 ├─ Grid          Grid (Cell Size 1 x 1 unit)
 │   ├─ PlatformTilemap  Tilemap, TilemapRenderer, TilemapCollider2D + CompositeCollider2D (Layer Platform)
 │   └─ BoundaryTilemap  Tilemap, TilemapRenderer, TilemapCollider2D + CompositeCollider2D (Layer Boundary)
 ├─ StartPad
 ├─ LandingZone
 ├─ BoxSpawnPad_Red  + Box_Red
 ├─ SwitchPad_Red
 └─ Door_A        (ditautkan ke SwitchPad_Red lewat Inspector)
```

Roket **bukan** bagian prefab level. Roket adalah prefab terpisah yang dibuat `LevelLoader` di posisi `StartPad`. Komponen `LevelRoot` di akar prefab level menyimpan referensi `StartPad` sehingga `LevelLoader` tidak mencari berdasarkan nama.

### 7.2 Alur Runtime

```
MainMenu: Pilih level / Play → MainMenuScreen / LevelSelectScreen me-raise OnLevelSelected
→ SceneLoader menyimpan LevelData ke GameSession
→ SceneLoader memuat scene "Game"
→ Game: LevelLoader membaca LevelData dari GameSession (fallback: initialLevelIndex)
→ Instantiate prefab level ke LevelRoot
→ Spawn roket di StartPad
→ OnLevelLoaded → (jika ada mekanik baru: OnTutorialRequested → ShowingTutorial → OnTutorialClosed)
→ state Spawning (efek pop, kontrol mati) → OnRocketSpawnFinished → Playing
→ Win  (OnLevelCompleted)      → roket mengendap → OnLevelTransitionStarted → layar menutup → OnLevelTransitionCovered
                               → LevelLoader memuat level berikutnya (atau OnLevelSelectRequested jika tidak ada) → OnLevelLoaded → layar membuka
→ Lose (OnRocketDestroyed)     → jeda singkat → OnRestartRequested → LevelLoader memuat ulang level yang sama
→ Level Select requested        → PauseMenuScreen me-raise OnLevelSelectRequested → SceneLoader memuat scene "MainMenu" yang langsung membuka Level Select (flag di `GameSession`)
```

### 7.3 Restart = Instantiate Ulang [DECIDED]

Restart dilakukan dengan **menghapus prefab level lama lalu meng-instantiate yang baru**. Seluruh isi level (Box, Pintu, Switch Pad) otomatis kembali ke kondisi awal, tanpa fungsi `Reset()` per objek.

Langkah wajib di `LevelLoader`:
1. `SetActive(false)` pada level lama terlebih dulu, karena `Destroy()` baru berlaku di akhir frame dan trigger/tabrakan level lama masih bisa memicu win/lose ganda.
2. `Destroy` level lama.
3. `Instantiate` prefab yang sama.
4. Spawn roket baru (atau pindahkan roket ke `StartPad` dan reset state-nya).
5. Raise `OnLevelLoaded`.

### 7.4 Membuat Level Baru (Alur Kerja Developer) [DECIDED; direvisi v0.18]

1. Buka wizard pembuatan level via `Tools > Project Rocket > Create Level from Template...` (atau duplikat `Level_Template.prefab` → ganti nama `Level_NN`).
2. Buka Prefab Mode. Gunakan Tile Palette untuk menggambar:
   - Terrain/rintangan solid pada `PlatformTilemap` (Layer `Platform`).
   - Dinding pembatas luar pada `BoundaryTilemap` di sekeliling Level Frame (Layer `Boundary`).
   - Keduanya otomatis menghasilkan collider halus via `TilemapCollider2D` + `CompositeCollider2D`.
3. Posisikan `StartPad` dan `LandingZone` di koordinat yang diinginkan (pastikan di luar Control Safe Zone).
4. Taruh prefab objek puzzle (Box, Pad, Pintu); pilih tipe warna lewat `BoxColorType` / `BoxColorDefinition` (warna & simbol datang dari `BoxColorPalette`); tautkan `Door` ke `SwitchPad`.
5. Buat atau perbarui `LevelData` baru → isi nomor, nama, referensi prefab → masukkan ke `LevelCatalog`.
6. Buka `Tools > Project Rocket > Level Validator` untuk memvalidasi kelengkapan level.

**Level Template** berisi `LevelRoot`, `Grid` (dengan `PlatformTilemap` dan `BoundaryTilemap`), `StartPad`, dan `LandingZone` yang sudah terpasang. **Tidak ada perubahan kode** saat menambah level.

### 7.5 Tool Editor (layer Editor)

| Tool | Fungsi |
|---|---|
| `LevelValidator` | Memeriksa level: ada tepat 1 `StartPad` dan `LandingZone` (dengan child `LandingArea` berupa trigger); `Grid` ber-cell size 1 x 1 dengan `PlatformTilemap` (layer `Platform`) dan `BoundaryTilemap` (layer `Boundary`), masing-masing memiliki `TilemapCollider2D` (Used By Composite), `CompositeCollider2D`, dan `Rigidbody2D` Static; `BoundaryTilemap` menutup seluruh tepi Level Frame tanpa celah; setiap Box punya Box Spawn Pad dan Switch Pad berwarna sama; Pintu tertaut ke Switch Pad; semua tile, collider, dan renderer berada di dalam Level Frame; elemen penting tidak berada di Control Safe Zone (PRD 9.1) |
| `PlayFromLevelTool` | Tombol "Play dari level ini" agar tidak perlu melewati menu |
| `ControlSafeZoneGizmo` | Menampilkan Control Safe Zone di Scene view |
| `LevelFrameGizmo` | Menggambar kotak Level Frame di Scene view (termasuk di Prefab Mode) memakai `LevelFrameConfig`, sebagai acuan saat menggambar level |
| `LandingAreaGizmo` | Menampilkan `LandingArea` di Scene view (area tidak digambar di art) |
| `LevelTemplateCreator` | Membuat level baru dari template |
| `TouchControlsSetupTool` | Memasang tiga tombol virtual kontrol sentuh (Thrust, Belok Kiri/Kanan) ke `UICanvas` di `Game.unity` secara idempoten |
| `FixVisualSharpnessTool` | Menerapkan setting ketajaman visual (`[InitializeOnLoadMethod]` + MenuItem): sprite gameplay (`Rocket/`, `LevelComponent/`) → **Uncompressed RGBA32, Bilinear, tanpa Mipmap**; UI non-background (`UI/`) → **Uncompressed, Trilinear, Mipmap KaiserFilter + padding 2 px**; `Renderer2D` Light Render Texture Scale `1.0`; **`EnsureMSAADisabled()` menetapkan MSAA = `1x (Disabled)`** di `UniversalRP.asset` (sedangkan kamera `Game.unity` memakai FXAA) |
| `SwitchPadWireEditor` | Custom Inspector & Scene View handle editor untuk `SwitchPadWire` (`Editor/Inspectors/`) |
| `ScreenRouterEditor` | Custom Inspector tombol 1-klik ganti layar di `MainMenu.unity` pada EditMode (`Editor/Presentation/UI/`) |
| `SetupLandingAreaAndControlScheme`, `SetupPauseMenu`, `SetupRopeVisual`, `SetupSettingsSliders`, `SetupSwitchPadWire` | Lima setup helper script di `Editor/Setup/` untuk wiring prefab/scene komponen secara terotomasi |

### 7.6 Level Frame dan Kamera [DECIDED]

Detail aturan dan nilai ada di PRD 7.5. Ringkasan implementasi:

- **`LevelFrameConfig`** (Data) menyimpan ukuran frame. Kamera, gizmo, validator, dan Control Safe Zone membaca nilai yang sama.
- **Level di-instantiate di `LevelRoot` yang berada di (0, 0, 0)**, dan semua level digambar berpusat di (0, 0). Dengan begitu koordinat di Prefab Mode sama dengan koordinat di game.
- **`LevelCameraFitter`** (Presentation) + **`LevelCameraMath`** (Core) mengatur framing kamera:
  - Pada **PC / Keyboard**: statis `Overview` menghitung `orthographicSize = max(tinggiFrame / 2, lebarFrame / (2 * rasioLayar))` di `(0, 0, -10)` saat `OnLevelLoaded` dan perubahan ukuran layar.
  - Pada **Mobile / Touch** (`enableMobileHybridCamera = true` aktif di `Game.unity`, dapat diuji di Editor lewat `forceHybridInEditor`): **Mobile Hybrid Camera** (`CameraFramingMode`: `Overview` → `TransitioningToRocket` → `FollowRocket` → `TransitioningToOverview`) melakukan zoom-in ke `mobileZoomOrthoSize = 6.8` saat input pertama (`zoomOnFirstInput = true`) dan mengikuti roket halus (`followSmoothTime = 0.28s`, dead zone `0.8 x 0.8` unit) dengan clamping ke batas Level Frame.
- **Screen Shake (Guncangan Kamera) saat Crash [DECIDED v0.29]:** Saat `OnRocketDestroyed` terpancar, `LevelCameraFitter` memicu trauma decay eksponensial/kuadratik (`TriggerScreenShake(shakeAmplitude, shakeDuration)`) dengan pergeseran posisi berbasis Perlin noise dan kemiringan mikro sudut Z (`shakeRollDegrees`), yang mereda halus menggunakan `Time.unscaledDeltaTime` kembali ke posisi dasar `(0, 0, -10)`.
- **Background** dibuat cukup besar untuk menutupi area tambahan di rasio layar ekstrem.
- **UI** memakai Canvas Scaler (*Scale With Screen Size*, reference 1280 x 720, *Expand*) dan `Screen.safeArea` untuk posisi tombol touch.
- **WebGL:** canvas mengisi container portal; Unity secara default menyamakan resolusi render dengan ukuran canvas. Jika perlu mengatur sendiri (misalnya `devicePixelRatio` untuk performa mobile), lakukan di template `index.html` **[DECIDED]**; tidak ada pengaturan grafis untuk pemain (A-36 ditolak).

---

## 8. Core: Game State dan Hasil

### 8.1 Game State

```
Loading → (ShowingTutorial) → Spawning → Playing → Won → transisi → level berikutnya
                                           ↘ Lost → (restart) → Spawning
                              Paused (dari Spawning atau Playing; kembali ke state asal)
```

- `GameStateMachine` (C# murni) memegang state dan aturan transisi yang valid.
- `GameStateManager` (MonoBehaviour di App) menghosting mesin itu, mendengarkan event, dan me-raise `OnGameStateChanged`.
- **ShowingTutorial:** hanya jika `LevelData` memuat tutorial yang belum dilihat (`TutorialTrigger`). Game dijeda sampai `OnTutorialClosed`. **[ASSUMPTION A-33]**
- **Spawning [DECIDED, menggantikan `Ready`]:** roket muncul dengan efek pop dan jatuh ke Start Pad. Motor tidak menerima input, **physics tidak dibekukan**. `RocketSpawnTimer` me-raise `OnRocketSpawnFinished` setelah `spawnDurationSeconds` → `Playing`. **Tidak ada state menunggu input pertama.**
- **Playing:** motor menerima input.
- **Won [DECIDED: tidak freeze, tanpa layar win]:** roket **tidak dibekukan**. Motor dimatikan, physics tetap berjalan, `RocketWinSettler` menaikkan drag secara bertahap, `ThrusterEffects` memudarkan nyala, efek win dimainkan. Setelah `winTransitionDelaySeconds`, `GameStateManager` me-raise `OnLevelTransitionStarted`; level berikutnya dimuat setelah `OnLevelTransitionCovered` (alur di 7.2).
- **Lost:** efek hancur, jeda singkat, `OnRestartRequested`, lalu `Spawning` lagi.
- **Paused [DECIDED]:** hanya dari `Spawning` atau `Playing`; `GameStateManager` menyimpan state asal, menerapkan `Time.timeScale = 0` dan `AudioListener.pause = true` **[ASSUMPTION A-44]**, dan memulihkannya saat resume. Diabaikan di `Won`, `Lost`, `ShowingTutorial`, dan transisi level. Animasi UI Pause memakai waktu tanpa skala. Input dibaca polling sehingga tombol yang masih ditekan langsung berlaku saat resume.

### 8.2 OutcomeResolver (Prioritas Win/Lose)

`OutcomeResolver` (C# murni) mengumpulkan laporan dalam satu frame dan memutuskan hasil:

- Jika `OnLandingZoneReached` dilaporkan (hold di Landing Zone **selesai**) → hasil **Win**.
- Jika tidak, dan `OnTipCrashed` dilaporkan → hasil **Lose**.
- **Win menang** jika keduanya terjadi pada frame yang sama **[DECIDED]**.
- Jika Tip crash terjadi **sebelum** hold selesai, hasilnya **Lose**: win baru ada setelah hold selesai.
- Hasil hanya diputuskan **sekali** per percobaan; laporan setelah itu (termasuk `OnTipCrashed` setelah menang) diabaikan.
- Keputusan diambil di akhir frame (`LateUpdate`) agar urutan callback fisika dalam satu frame tidak memengaruhi hasil.

---

## 9. Katalog Modul dan Kelas [DECIDED]

Setiap kelas hanya punya **satu tugas**. Jika sebuah kelas mulai mengerjakan dua hal, pecah.

### 9.1 Data (`ProjectRocket.Data`)

| Kelas | Tugas tunggal |
|---|---|
| `RocketConfig` | Menyimpan parameter tuning roket (`thrustForce = 22`, `turnTorque = 4.5`, `linearDrag = 0.8`, `angularDrag = 5.5`, `maxAngularVelocityDegreesPerSecond = 130`, `spawnDurationSeconds = 0.35`, `regrabCooldownSeconds = 0.5`, `grabJointDistance = 0.8`, `grabJointFrequency = 4`, `grabJointDampingRatio = 0.5`, `winSettleDurationSeconds = 1`, `winTransitionDelaySeconds = 1.35`, `winSettleLinearDrag = 3.5`, `winSettleAngularDrag = 9`) |
| `ControlScheme` | Enum `Keyboard`/`Touch`. **Di Data** karena menjadi payload `ControlSchemeEventChannel` |
| `LevelFrameConfig` | Menyimpan lebar dan tinggi Level Frame (default 32 x 18 unit). **Satu-satunya sumber** ukuran frame untuk kamera, gizmo, validator, dan Safe Zone |
| `AreaData` | Metadata & tema visual per Area (`areaNumber`, `areaDisplayName`, `requiredLevelsToUnlockNext`, daftar `levels`, `areaBackgroundSprite`, `planetSprite`, `backgroundParticleColors`) |
| `LevelData` | Menyimpan metadata satu level (`levelNumber`, `areaNumber`, `levelInAreaNumber`, `levelDisplayName`), referensi prefab-nya, dan daftar `TutorialData` |
| `LevelCatalog` | Menyimpan daftar hierarkis `AreaData` (`areas`) serta daftar `LevelData` (`levels`) |
| `BoxColorType` | Enum tipe warna puzzle: `Red`, `Green`, `Blue`, `Orange`, `Any` |
| `BoxColorDefinition` | ScriptableObject definisi warna puzzle: `colorType`, `colorName`, `modulateColor` (`SpriteRenderer.color`), dan `symbolSprite` aksesibilitas |
| `BoxColorPalette` | ScriptableObject palet global di `Resources/BoxColorPalette.asset` (dengan `BoxColorPalette.Instance` via `Resources.Load`) yang memetakan `BoxColorType` ke `BoxColorDefinition` |
| `TutorialData` | Satu tutorial: ID mekanik, teks per `ControlScheme`, referensi animasi (`Tutorial_BasicControls`: 9 frame `3 FPS`; `Tutorial_CargoBox`: 14 frame `6 FPS`, atau animasi transformasi). Tanpa logika |
| `RopeAnchors` | Struct payload event: Transform Grab Point roket dan Transform titik kait Box. Hanya dibaca posisinya |
| `SaveData` | Kelas serializable data simpanan (`saveVersion = 2`): `highestCompletedLevelNumber`, `completedLevelNumbers`, `completedLevelKeys`, `seenTutorialIds`, `musicVolume`, `sfxVolume`. Tanpa logika |
| `RopeConfig` | Parameter tali: jumlah titik (`8`), iterasi (`3`), faktor kendur (`1.05`), gravitasi (`9.81`), redaman (`0.95`), lebar aktual (`0.28`), warna, offset lokal ujung tali di roket, durasi tarik (`0.15s`). Read-only saat runtime |
| `GameSession` | ScriptableObject penyimpan state sesi aktif antar scene (`currentLevelData`, posisi roket untuk cutout, flag transisi, dll.) |
| `AudioEventDefinition` | Data satu event suara (ID, klip, bus, volume/pitch acak, loop, cooldown, `maxInstances`, prioritas, jeda acak, fade). Read-only saat runtime |
| `AudioLibrary` | Database `AudioEventDefinition` + validasi (ID kosong/ganda, klip kosong) |
| `AudioBus`, `AudioSelectionMode`, `AudioSpatialMode` | Enum routing, cara memilih klip, dan mode posisi (`NonSpatial`/`Spatial2D`; tanpa 3D) |
| `AudioPlayRequest` | Struct payload `OnAudioPlayRequested`: ID event, posisi, tambahan jeda, `AudioHandle` opsional |
| `AudioHandle`, `IAudioVoiceControl` | Pegangan untuk menghentikan/memudarkan suara; `IAudioVoiceControl` diimplementasi Presentation |
| `EventChannel<T>`, `VoidEventChannel`, `LevelDataEventChannel`, `ControlSchemeEventChannel`, `TutorialDataEventChannel`, `RopeAnchorsEventChannel`, `AudioPlayRequestEventChannel` | Channel event lintas sistem (dengan `TryGetLastValue` pada `EventChannel<T>`) |

### 9.2 Core (`ProjectRocket.Core`)

| Kelas | Tugas tunggal |
|---|---|
| `GameState`, `RocketControlInput` | Enum state game dan `readonly struct` input kendali (`Thrust`/`IsThrusting`, `TurnLeft`, `TurnRight`, `TurnDirection`) — secara fisik berada di `Core/State` & `Core/Input` |
| `GameStateEventChannel`, `RocketControlInputEventChannel` | Event channel bertipe `GameState` & `RocketControlInput` — secara fisik berada di `Core/Events` |
| `GameStateMachine` | Mengelola state saat ini dan transisi yang valid |
| `OutcomeResolver`, `OutcomeResult` | Memutuskan hasil win/lose (`OutcomeResult`) dari laporan dalam satu frame |
| `LevelProgression`, `LevelTileStatus` | Menghitung level berikutnya, status ubin (`Locked`/`Unlocked`/`Completed`), syarat buka Area (`>= 8`), dan level tujuan tombol Continue |
| `IProgressReader`, `ProgressReaderScope` | Antarmuka read-only progress & helper scope-nya; diimplementasi `SaveService`, dibaca Presentation tanpa bergantung pada App |
| `LevelCameraMath` | Kalkulasi murni C# untuk ukuran orthographic Overview, clamped soft-follow target, dead zone, dan interpolasi Mobile Hybrid Camera |
| `IPuzzleVisualInterfaces` (`IDoorStateProvider`, `ISwitchStateProvider`, `IBoxStateProvider`, `IPuzzleColorEntity`) | Kontrak decoupling agar Presentation dapat mengamati state/warna puzzle Gameplay tanpa referensi langsung ke assembly Gameplay |
| `LandingHoldTimer` | Menghitung durasi roket berada di Area Pendaratan (reset jika keluar, dengan toleransi `exitGraceSeconds`) dan menyatakan hold selesai |
| `ControlSchemeResolver` | Menentukan `ControlScheme` dari sinyal platform dan input terakhir (aturan di PRD 9.6). C# murni, bisa dites |
| `AudioClipSelector` | Memilih indeks klip sebuah event (acak tanpa pengulangan langsung, atau berurutan). State pemilihan tinggal di sini, bukan di asset |
| `AudioEventRuntimeState` | Cooldown dan jumlah instance aktif satu event; memutuskan `CanPlay` |
| `AudioBusVolumes`, `AudioDecibelConverter`, `AudioRandomizer` | Pengali volume per bus, konversi dB ke linear, dan pengacak yang bisa di-seed untuk tes |

### 9.3 Gameplay (`ProjectRocket.Gameplay`)

| Kelas | Tugas tunggal |
|---|---|
| `RocketThrustMotor` | Menerapkan gaya dorong ke arah hadap roket saat Thrust ditekan |
| `RocketTurnMotor` | Menerapkan torsi rotasi (`AddTorque(currentTurnDirection * config.TurnTorque)`), `angularDamping`, dan `ClampAngularVelocity()` (`MaxAngularVelocityDegreesPerSecond`) |
| `RocketBodyActivator` | Mengendalikan simulasi fisika `Rigidbody2D` roket sesuai `GameState`: memanggil `ActivatePhysics()` (`simulated = true`) pada `Spawning`/`Playing`/`Won` dan `FreezePhysics()` (`simulated = false`, nolkan kecepatan) pada `ShowingTutorial`/`Lost`/`Paused` (kontrol motor sendiri diatur di `RocketThrustMotor` & `RocketTurnMotor` lewat `isControlEnabled = (newState == GameState.Playing)`) |
| `RocketSpawnTimer` | Menghitung `spawnDurationSeconds` (`0.35s`) setelah `OnLevelLoaded`, memainkan animasi 3-fase pop elastis (stretch-squash-settle) roket dengan micro tilt-snap rotasi, staggered thruster flare/splay, dan semburan spark, lalu me-raise `OnRocketSpawnFinished` |
| `RocketWinSettler` | Setelah `Won`, menaikkan drag linear dan angular roket secara bertahap (durasi dan nilai dari `RocketConfig`) agar roket berhenti lembut tanpa dibekukan |
| `TipDetector` | Mendeteksi Tip menyentuh benda solid dan melaporkannya ke `OnTipCrashed`. *(Catatan aktual `ba73e93c`: `hazardLayers = 32513` hanya mengecualikan trigger `LandingArea` dan Box yang sedang dibawa, sehingga kontak ke `LandingZone` dan `StartPad` saat ini masih memicu crash.)* |
| `Grabber` | Memutuskan kapan Box diambil/dilepas (kontak dengan Box dan pad) dan menerapkan `regrabCooldownSeconds` |
| `BoxAttachment` | Mengaitkan dan melepaskan `SpringJoint2D` penggantung Box dengan reuse komponen joint (`enabled`/`connectedBody`, tanpa `AddComponent`/`Destroy` per grab) |
| `Box` | Menyimpan warna (`BoxColorType`/`BoxColorDefinition`) dan status Box (dibawa atau tidak); mengimplementasikan `IBoxStateProvider` & `IPuzzleColorEntity` |
| `BoxPad` | Menerima Box berwarna sama (atau `BoxColorType.Any`) dan melaporkan penerimaannya (kelas dasar) |
| `BoxSpawnPad` | Pad asal Box; menerima Box-nya sendiri dan menyelaraskan warna `InitialBox` |
| `SwitchPad` | Menghitung Box yang diserap (`requiredBoxCount`), memproses tabrakan fisik mendarat (`OnCollisionEnter2D`/`OnCollisionStay2D`), dan memicu transmisi sinyal data via `SwitchPadWire` sebelum membuka Pintu |
| `SwitchPadWire` | Menggambar jalur kabel ber-outline (`OutlinedLine2D.shader`, ketebalan `0.22`, sorting order `0`, lock anchor Play Mode) antara `SwitchPad` dan `Door`, serta menjalankan transmisi sinyal data cel-shaded (`signalSpeed = 6.8f`, `0.45–0.95s`, runner `TrailOutline`/`TrailCore`/`CelOutline`/`CelCore`/`CelHighlight` + `WireArrivalBurst` + jeda `0.06s`) *(secara fisik berada di `ProjectRocket.Gameplay`)* |
| `Door` | Membuka/menutup collider & animasi 2-frame 9-slice (`WallClose/Open_F1/F2`) Pintu berdasarkan status `SwitchPad` |
| `LandingZone` | Komponen platform Landing Zone (menyimpan referensi ke `LandingArea` dan umpan balik area) |
| `LandingArea` | Trigger di sisi atas platform Landing Zone: memeriksa `CheckAllPartsInside()` (keempat bagian `Rocket`, `Tip`, `ThrusterLeft`, `ThrusterRight` di dalam batas horizontal + kedua thruster menapak `platformCollider` + `Tip` tidak menyentuh `platformCollider`), memperbarui `LandingHoldTimer`, dan melaporkan `OnLandingZoneReached` |
| `StartPad` | Komponen penanda posisi spawn roket pada prefab level |
| `LevelRoot` | Menyimpan referensi penting satu level (mis. `StartPad`) |

### 9.4 Presentation (`ProjectRocket.Presentation` / `.Audio` / `.Puzzle` / `.UI` / `.Visual`)

| Kelas | Tugas tunggal |
|---|---|
| `RocketVisual` | Mengatur animasi prosedural squish & stretch saat Thrust aktif, melacak ketinggian jatuh (`peakAirborneY`), memicu *single-cycle landing squish* (dengan kompensasi tumpuan bawah `footAnchorCompensationY`) dan kepulan debu pendaratan (`LandingDustEffect`) saat mendarat bertumpu pada `ThrusterLeft`/`ThrusterRight`, serta mereset visual via `ForceRestPose()` saat ledakan |
| `RocketScanEffect` | Menjalankan efek shader scanning holografik vertikal (`RocketScanLit.shader` / `M_Rocket.mat`) dari thruster ke tip saat `GameState.Won` |
| `ThrusterEffects` | Mengendalikan semburan partikel thruster flat cel-shaded (`ParticleSystem` pada `FlameLeft`/`FlameRight` di `sortingOrder = 11`) beserta siluet outline `#140A34` (`FlameLeftOutline`/`FlameRightOutline` di `sortingOrder = 10` via salinan buffer tanpa alokasi di `LateUpdate`), memodulasi laju emisi saat Thrust ditekan, memudarkannya saat bukan `Playing`, dan menghentikannya saat `OnRocketDestroyed` |
| `LandingDustEffect` | Menampilkan kepulan partikel debu pendaratan bergaya flat cel-shaded (`DustLeft`/`DustRight` di `sortingOrder = 11` dengan gradasi `#D8D6DF` → `#9E9AA8` → `#686473` + siluet outline `#140A34` pada `DustLeftOutline`/`DustRightOutline` di `sortingOrder = 10`) sesuai ketinggian jatuh roket |
| `ExplosionEffect` | Memainkan efek hancur roket: menyembunyikan seluruh `SpriteRenderer` Body & Thruster, menghentikan partikel aktif lain, memancarkan asap (`ExplosionSmoke` `18`/`17`) dan spark api (`ExplosionSparks` `20`/`19`) beserta sinkronisasi outline `#140A34`, serta melontarkan debris fisik (`SpawnDebrisPieces`) saat `OnRocketDestroyed` |
| `LevelCameraFitter` | Mengatur posisi & ukuran kamera: Overview statis di PC dan **Mobile Hybrid Camera** (`CameraFramingMode`) di Mobile/Touch via `LevelCameraMath`, plus trauma screen shake prosedural (`TriggerScreenShake`) saat `OnRocketDestroyed` |
| `SimpleCameraShake` | Singleton ringan (`SimpleCameraShake.Instance`) untuk memicu trauma/impulse camera shake pada kamera utama (mis. saat `DoorVisual` terbuka atau easter egg di Level Select) |
| `BoxVisual`, `DoorVisual`, `SwitchPadVisual`, `BoxPadVisual`, `BoxSpawnPadVisual` | Tampilan dan animasi transformasi lokal. `BoxVisual` menerapkan modulasi warna, simbol aksesibilitas, dan efek spawn pop-out elastis; `DoorVisual` menangani pop mekanik, flash energi, letupan terminal sparks + steam puff `#FDF1FF`, serta impulse shake via `SimpleCameraShake`; `BoxSpawnPadVisual` mengatur hover bobbing & thruster flame; `BoxPadVisual`/`SwitchPadVisual` menerapkan modulasi warna pad, overlay `DropZone`, grid indikator `Cue`, dan partikel spark |
| `BoxLandingDustEffect` | Menangani kepulan debu pendaratan ganda cel-shaded saat Box jatuh menyentuh tanah (`LandingDust` `-1` / `LandingDustOutline` `-2` `#140A34` tanpa alokasi GC di `LateUpdate()`) |
| `SignalLightPulse` | Mengatur efek denyut/kedip pelan pada lampu sinyal LandingZone (`LandingPadSignal`) dengan memodulasi alpha dan skala `SpriteRenderer` glow `#43FF62` secara periodik tanpa memicu pipeline lit URP 2D |
| `PreserveOnLevelRestart` | Menjaga `BackgroundParticles` tetap hidup saat level di-restart tanpa reset emisi (memisahkan diri ke root scene dan menghancurkan salinan ganda) |
| `TilemapCompositeOutline` | Menghasilkan garis tepi luar solid menyatu pada `CompositeCollider2D` Tilemap platform dan boundary (`sortingOrder = 14`, di atas `TilemapRenderer` `13` dan `Rocket` `12`, dengan guard `IsPrefabDiskAsset()`) |
| `VineRopeVisual` | Menyimulasikan visual sulur tanaman daun (Verlet) dan interaksi ayunan teredam saat tersentuh roket/box *(prefab/script tersedia, belum dipasang di `Level_01..20`)* |
| `BoxColorVisualSet` | Asset per warna (opsional / fallback di `ProjectRocket.Presentation.Puzzle`; `BoxColorVisualSet_Red.asset` saat ini kosong karena runtime memakai `BoxColorDefinition`/`BoxColorPalette`) |
| `RopeVisual` | Menyimulasikan tali (Verlet) dan menggambarnya lewat `LineRenderer` (`sortingOrder = 17` di `Rocket.prefab`). Mendengarkan `OnBoxGrabbed`/`OnBoxReleased`; panjang tali mengikuti jarak aktual roket-Box |
| `LevelTransitionScreen` | **Transisi Antar Level (Cutout Siluet Roket).** Menutup layar dengan cutout siluet roket (`Rocker_cutout.png` + `UIRocketCutout.shader`, warna luar `#140A34`, default timing `0.65s / 0.30s / 0.35s / 0.75s`), me-raise `OnLevelTransitionCovered`, lalu membuka kembali saat `OnLevelLoaded` **[DECIDED v0.25; detail A-64 s/d A-67]** |
| `SceneTransitionScreen` | **Transisi Antar Scene (Wipe Kiri → Kanan).** Menyapu viewport dari kiri ke kanan menggunakan panel tirai `#140A34` (atau `transitionSprite` `1280 x 720`) khusus perpindahan `MainMenu` ⇄ `Game`. Bertahan lintas scene (`PersistAcrossScenes`) **[DECIDED v0.25; direvisi PRD v0.29]** |
| `TutorialPopupScreen` | Menampilkan tutorial dengan panel solid 860x520 (`MainMenuButtonFrame_Solid.png`), tombol Continue 280x78 (`PlayButton_Solid.png`, font 30px) + `MenuButtonJuice`, animasi sprite sequence (`animationDisplay`), konten bahasa Inggris + highlight `#FF2E8A` + `PCButtonIcons_Atlas.asset`, integrasi fokus Web PC, dan pop-in/pop-out unscaled time; me-raise `OnTutorialClosed` |
| `AudioPlayer` | (`ProjectRocket.Presentation.Audio`) Menerjemahkan event game (`OnControlInputChanged`, `OnRocketDestroyed`, `OnLevelCompleted`) menjadi `OnAudioPlayRequested` dan memanggil `UnlockAudio()` di `Start()` |
| `AudioEventPlayer` | **Pemutar audio pusat (port EchoForge).** Mendengarkan `OnAudioPlayRequested`, `OnSettingsChanged`, `OnSceneTransitionStarted`, dan `SceneManager.sceneLoaded`; membaca volume dari `PlayerPrefs` (`SettingsScreen.MusicVolumeKey`/`SfxVolumeKey`), memilih klip, menerapkan cooldown/`maxInstances`/prioritas, memutar lewat `AudioVoicePool` atau `MusicCrossfader` (termasuk `FadeDuck` saat transisi scene), dan menerapkan `SetBusVolume` **[ASSUMPTION A-59]** |
| `AudioVoice`, `AudioVoicePool` | Satu pemutar `AudioSource` yang dipakai ulang (jeda awal, fade in/out) dan pool yang membuatnya di awal |
| `MusicCrossfader` | Dua `AudioSource` musik untuk crossfade antar lagu + `FadeDuck(targetGain, fadeSeconds)` (unscaled time) saat transisi scene |
| `AudioTrigger`, `AudioTrigger2D` | Komponen pemicu suara tanpa skrip yang mengirim `OnAudioPlayRequested` |
| `AudioButtonClick` | (`ProjectRocket.Presentation.Audio`) Komponen pemicu suara klik (`ui_click`) dan hover (`ui_hover` via `IPointerEnterHandler`) pada `Button` melalui `OnAudioPlayRequested` |
| `PersistAcrossScenes` | Menjaga GameObject sistem (`AudioSystem`, `SceneTransitionSystem`) bertahan antar scene (`DontDestroyOnLoad`) |
| `TouchButtonsUI`, `VirtualTouchButton` | Tombol touch on-screen (tampil hanya saat `ControlScheme` = Touch) dengan pelacakan multi-touch `activePointerId` |
| `ScreenRouter`, `ScreenLinkedVisibility` | Mengelola panel layar aktif (`ScreenRouter.Instance`) dengan integrasi `TutorialPopupScreen` & `WebPCNavigationFocusDetector`, serta sinkronisasi visibilitas objek pendamping layar (`ScreenLinkedVisibility`) |
| `MainMenuScreen`, `MainMenuRocketInteraction`, `MenuRocketThruster` | Layar Main Menu (`Play`/`Continue` via `IProgressReader`), interaksi klik roket di Main Menu (`MainMenuRocketInteraction`), dan kontrol partikel thruster menu (`MenuRocketThruster`) |
| `LevelSelectScreen`, `LevelTileView`, `LevelSelectPager` | Layar Level & Area Select terpadu (`1..10` per area, 3 status ubin `LevelTileView`, tema modular `AreaData`, tombol `Next` selalu tampil saat ada area berikutnya dan terkunci bila `< 8` level selesai) |
| `MenuWipeTransition` | Transisi sapuan tirai `#140A34` dari bawah ke atas (`0.28s + 0.04s + 0.28s = 0.60s` total, unscaled time) antara `MainMenuScreen` dan `LevelSelectScreen` |
| `MenuButtonJuice`, `ClickSquishEffect`, `SliderKnobJuice` (+ `SliderSelectForwarder`), `UIFloatingBobber`, `UIRotator` | Efek UI juice: hover/press tombol (`MenuButtonJuice`), squish klik (`ClickSquishEffect`), animasi knop slider (`SliderKnobJuice`), bobbing (`UIFloatingBobber`), dan rotasi konstan (`UIRotator`) |
| `LevelSelectRocketInteraction`, `LevelSelectPlanetInteraction` | Easter egg klik 7x roket & klik 5x planet di `LevelSelectScreen` |
| `WebPCNavigationFocusDetector`, `MobileNavigationUtility` | Singleton (`WebPCNavigationFocusDetector.Instance`, `DontDestroyOnLoad`) manajemen fokus keyboard vs mouse di WebGL Desktop, serta helper deteksi/isolasi navigasi mobile (`MobileNavigationUtility`) |
| `SettingsScreen` | Modal popup slider volume Musik dan SFX; menyimpan ke `PlayerPrefs` dan memicu `OnSettingsChanged`/`SaveService` |
| `HudScreen`, `PauseMenuScreen`, `RotateDevicePrompt` | Nomor level & tombol Pause/Restart (`HudScreen`), menu jeda (`PauseMenuScreen`), dan peringatan orientasi portrait pada Touch (`RotateDevicePrompt`) |

### 9.5 App

> **Catatan Composition Root:** Penyambungan sistem dilakukan langsung lewat referensi Inspector di scene `MainMenu.unity` dan `Game.unity` ditambah event channel (tanpa class `GameBootstrap` terpisah).

| Kelas | Tugas tunggal |
|---|---|
| `GameStateManager` | Menghosting `GameStateMachine` dan `OutcomeResolver`, mendengarkan event |
| `LevelLoader` | Memuat, menghapus, dan memuat ulang prefab level, serta men-spawn roket. Setelah `OnLevelTransitionCovered` memuat level berikutnya; jika tidak ada, me-raise `OnLevelSelectRequested` |
| `TutorialTrigger` | Setelah `OnLevelLoaded`, memeriksa `LevelData` dan `SaveService`; jika ada tutorial belum dilihat me-raise `OnTutorialRequested` |
| `TabVisibilityWatcher` | Menerima sinyal tab tersembunyi dari plugin JS dan me-raise `OnPauseRequested` bila state `Spawning`/`Playing`. Tidak melakukan resume otomatis. **[ASSUMPTION A-49]** |
| `InputReader` | Menggabungkan sumber input dan me-raise `OnControlInputChanged` |
| `KeyboardInputSource` / `TouchInputSource` | Membaca input dari satu jenis perangkat (implementasi `IRocketInputSource`). `KeyboardInputSource` membaca langsung `Keyboard.current` (`W`/Panah Atas/Spasi, `A`/Panah Kiri, `D`/Panah Kanan) tanpa `RocketControls.inputactions`; `TouchInputSource` menerima sinyal dari `TouchButtonsUI` |
| `ControlRebindingService` | **[Post-MVP — belum diimplementasi]** Menjalankan rebinding tombol dan menyimpan override lewat `SaveService` |
| `SaveService` | Menyimpan dan membaca `SaveData` sebagai satu JSON di `PlayerPrefs`; mengimplementasi `IProgressReader`. Menyimpan segera saat `OnLevelCompleted`, `OnTutorialClosed`, dan `OnSettingsChanged`; memanggil `PlayerPrefs.Save()` tiap penulisan (WebGL); fallback ke data awal jika data rusak. **[ASSUMPTION A-51 s/d A-55]** |
| `GameSession` | Menyimpan level terpilih, posisi dunia roket terakhir untuk cutout transisi level (`A-64`), status flag transisi level/scene aktif (`IsLevelTransitionActive`, `IsSceneTransitionActive`), dan data sesi aktif (`ScriptableObject` di Data/Session) |
| `SceneLoader` | Memuat scene (`MainMenu`, `Game`) atas event `OnLevelSelected` dan `OnLevelSelectRequested` berkoordinasi dengan `SceneTransitionScreen` |
| `ControlSchemeDetector` | Mengumpulkan sinyal platform dan input, memanggil `ControlSchemeResolver`, dan me-raise `OnControlSchemeChanged`. Punya field `forcedControlScheme` untuk uji di Editor |
| `PlatformSignalReader` | Membaca sinyal platform: `Application.isMobilePlatform` dan, di build WebGL, sinyal browser lewat plugin JS `PlatformSignals.jslib` |

### 9.6 UI [DECIDED]

Detail layar dan alur ada di PRD 9.2 sampai 9.5. Ringkasan struktur:

- **Teknologi:** uGUI + Canvas Scaler (Scale With Screen Size, reference 1280 x 720, mode Expand) **[DECIDED]** — pada `Game.unity` memakai *Screen Space - Overlay*, sedangkan pada `MainMenu.unity` (`UICanvas`) memakai ***Screen Space - Camera***, dan `SceneTransitionSystem` memakai *Screen Space - Overlay* (`1920 x 1080`, *MatchWidthOrHeight* `0.5`).
- **Scene:**
  - `MainMenu` (`MainMenu.unity`): `MainMenuScreen`, `LevelSelectScreen`, `SettingsScreen`, `RotateDevicePrompt`, `ControlSchemeDetector`, `SceneLoader`, serta objek persisten antar scene (`AudioSystem` dan `SceneTransitionScreen` dengan `PersistAcrossScenes`) **[DECIDED: DontDestroyOnLoad]**.
  - `Game` (`Game.unity`): `HudScreen`, `PauseMenuScreen`, `SettingsScreen`, `TutorialPopupScreen`, `LevelTransitionScreen` (cutout posisi roket), `TouchButtonsUI`, `RotateDevicePrompt`.
- **Satu kelas per layar** (SRP). `ScreenRouter` hanya mengatur layar mana yang tampil.
- **Urutan Layering Canvas (Sorting Order) di `MainMenu.unity` [DECIDED v0.38]:**
  - `Order -2`: `OffsiteBackground` (Canvas override)
  - `Order -1`: `LevelSelectBackground` (Canvas override)
  - `Order  0`: UI Buttons, Grid Level, dan `StarParticles` latar belakang
  - `Order  1`: Partikel outline roket thruster
  - `Order  2`: Partikel api roket thruster
  - `Order  3`: `SelectLevelRocket` (Canvas override agar bodi roket berada di depan semburan partikel)
- **UI tidak berisi logika game.** UI mengirim event (`OnPauseRequested`, `OnLevelSelected`, ...) dan mendengarkan event/state (`OnGameStateChanged`, `OnLevelCompleted`). Ini mengikuti aturan layer: Presentation tidak memanggil Gameplay.
- **Alur level terpilih:** `LevelSelectScreen` / `MainMenuScreen` me-raise `OnLevelSelected` → `SceneLoader` mencatat level ke `GameSession` dan memuat scene `Game` → `LevelLoader` membaca `GameSession`.
- **Progress dan pengaturan** disimpan lewat `SaveService` (penyimpanan browser).
- `RotateDevicePrompt` memeriksa perubahan ukuran layar dengan membandingkan nilai sebelumnya di `Update` (tanpa alokasi).
- **Multi-touch** tombol kontrol harus diuji di perangkat nyata.

### 9.7 Deteksi Platform dan Control Scheme [DECIDED]

Kebutuhan dan perilaku per skema ada di PRD 9.6. Ringkasan implementasi:

- **`ControlScheme`** (`Keyboard`/`Touch`) adalah satu-satunya hasil yang dipakai sistem lain. Sistem lain **tidak** memeriksa platform sendiri; mereka membaca `ControlScheme` lewat event `OnControlSchemeChanged` atau nilai terakhir di `GameSession`.
- **Alur:**
  1. `PlatformSignalReader` (App) mengumpulkan sinyal: `Application.isMobilePlatform`, dan di WebGL: pointer kasar (`pointer: coarse`), jumlah titik sentuh, serta user agent (termasuk iPad yang melapor sebagai Mac).
  2. `ControlSchemeDetector` (App) meneruskan sinyal ke `ControlSchemeResolver` (Core, C# murni) dan me-raise `OnControlSchemeChanged`.
  3. `InputReader` melaporkan jenis input aktual (sentuh atau keyboard); detector memanggil resolver lagi sehingga skema bisa berpindah (laptop touchscreen, tablet dengan keyboard).
- **Plugin JS & Kompatibilitas WebGL Safari:** `Assets/Plugins/WebGL/PlatformSignals.jslib`, dipanggil lewat `[DllImport("__Internal")]` hanya pada build WebGL (`#if UNITY_WEBGL && !UNITY_EDITOR`). Di Editor dan platform lain, `PlatformSignalReader` mengembalikan nilai default. Plugin yang sama juga membawa sinyal `visibilitychange` untuk auto-pause (`TabVisibilityWatcher`, A-49), deteksi iPad (`navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1`), dan pembuka kunci audio WebAudio (unlock context).
- **Pengaturan Memori & Orientasi Safari (iOS/iPadOS):**
  - **Memori WebGL:** `webGLInitialMemorySize: 256` (MB) dan `webGLMaximumMemorySize: 512` (MB) di `ProjectSettings.asset` untuk mencegah crash Jetsam OOM WebKit saat resize heap WebAssembly dinamis.
  - **Orientasi Mobile:** Safari iOS membatasi `screen.orientation.lock()`. Oleh karena itu, template `Assets/WebGLTemplates/Responsive/index.html` menggunakan `#orientation-overlay` yang dikontrol fungsi JavaScript `updateOrientationCheck()` (`isTouchDevice && window.innerHeight > window.innerWidth` pada event `resize` & `orientationchange`) untuk memandu pemain memutar perangkat secara fisik, tanpa memutar paksa canvas lewat CSS atau media query `@media`.
- **Aturan resolver** **[DECIDED]**: Touch jika flag mobile Unity **atau** user agent mobile **atau** (pointer kasar **dan** ada titik sentuh); selain itu Keyboard. Sinyal input aktual dapat mengubahnya: **hanya penekanan tombol keyboard** yang memindahkan skema Touch → Keyboard (bukan gerakan mouse).
- **Dijalankan sekali di `Bootstrap` sebelum UI pertama tampil**; hasil terakhir disimpan di `GameSession` agar scene baru langsung tahu skemanya **[DECIDED]**.
- **Tes:** EditMode tests untuk `ControlSchemeResolver` dengan tabel kasus: desktop, ponsel Android, iPhone, iPad (user agent Mac + sentuh), laptop touchscreen, dan perpindahan skema oleh input aktual.
- **Catatan:** dokumentasi Unity menyebut `Application.isMobilePlatform` di browser bisa true atau false dan tidak selalu akurat karena privasi. Itu alasan memakai gabungan sinyal.
- **Tutorial:** struktur dan visual ada di PRD 9.7 (`TutorialData`, `TutorialTrigger`, `TutorialPopupScreen`). Konten dilokalisasi ke Bahasa Inggris dengan penekanan aksi menggunakan tag TMPro warna `#FF2E8A`, integrasi sprite ikon PC `PCButtonIcons_Atlas.asset`, panel 860x520 (`MainMenuButtonFrame_Solid.png`), tombol Continue 280x78 (`PlayButton_Solid.png`) dengan `MenuButtonJuice` (hover scale 1.05x, tilt 2.5°), navigasi fokus otomatis via `WebPCNavigationFocusDetector` & `ScreenRouter` (fokus tombol Continue saat keyboard aktif, clear fokus saat kursor mouse bergerak), serta transisi pop-in kurva Back-Ease-Out dan pop-out unscaled time.

---

## 10. Layer Fisika dan Tabrakan

Detail aturan ada di PRD 5.4. Berikut pemetaannya ke layer Unity:

| Layer | Dipakai untuk |
|---|---|
| `Rocket` | Body collider roket |
| `Tip` | Collider Tip roket |
| `Platform` | Collider `PlatformTilemap` (terrain) dan rintangan |
| `Boundary` | Collider `BoundaryTilemap` (dinding pembatas level) |
| `LandingZone` | Collider solid platform Landing Zone |
| `LandingArea` | Trigger di sisi atas Landing Zone (deteksi hold) |
| `StartPad` | Platform Start Pad (Tip aman) |
| `Box` | Box |
| `BoxPad` | Box Spawn Pad dan Switch Pad |
| `Door` | Pintu tertutup |

- Gunakan **layer/tag, bukan nama objek**, untuk membedakan benda.
- `Rigidbody2D` roket memakai **Collision Detection: Continuous**, agar roket tidak menembus collider tilemap yang tipis.
- Matriks tabrakan target desain (Edit → Project Settings → Physics 2D): `Tip` hanya menganggap berbahaya `Platform`, `Boundary`, `Door`, dan `Box` (sedangkan `LandingZone` & `StartPad` Safe Zone).
- **Status implementasi aktual (`HEAD 2d9e763`):** `ProjectSettings/Physics2DSettings.asset` (`serializedVersion: 11`) sudah memakai `m_LayerCollisionMatrix` selektif, namun `TipDetector.cs` / `Rocket.prefab` masih menetapkan `hazardLayers = 32513` (mencakup `Default`, `Platform`, `Boundary`, `LandingZone`, `Box`, `BoxPad`, `Door`, `StartPad`), hanya mengecualikan trigger `LandingArea` dan `Box` yang sedang dibawa.
- Box yang sedang dibawa **mengabaikan tabrakan** dengan roket pembawanya selama menempel (`Physics2D.IgnoreCollision`).
- Prefab `LandingZone` = **platform solid** (layer `LandingZone`) + child **`LandingArea`** (trigger, layer `LandingArea`) di sisi atasnya. Implementasi aktual `LandingArea.CheckAllPartsInside()` mewajibkan keempat bagian (`Rocket`, `Tip`, `ThrusterLeft`, `ThrusterRight`) berada di dalam batas horizontal `LandingArea`, kedua thruster menapak `LandingZone`, dan `Tip` tidak menyentuh `LandingZone`.

---

## 11. Cara Menambah Fitur (Panduan Extend)

| Ingin menambah | Langkah |
|---|---|
| **Warna Box baru** | Buat asset `BoxColorDefinition` baru (`colorType`, `modulateColor`, `symbolSprite`) dan daftarkan di `Resources/BoxColorPalette.asset` → pilih tipe warna di Box dan Pad. Tanpa kode. |
| **Tutorial baru** | Buat asset `TutorialData` → tambahkan ke `LevelData` level yang memperkenalkan mekanik itu. Tanpa kode. |
| **Level baru** | Lihat 7.4. Tanpa kode. |
| **Mekanik baru** (mis. Wind Zone) | Buat satu komponen Gameplay baru (satu tugas) + prefab + (opsional) `Visual` child. Daftarkan di `LevelValidator` jika punya aturan. Jangan ubah komponen lama. |
| **Event baru** | Buat asset event channel; tambahkan baris di tabel 6.1; ikuti penamaan di 13.4. |
| **Efek/suara baru** | Tambah kelas Presentation yang mendengarkan event yang sudah ada. Gameplay tidak diubah. |
| **Mode kamera Follow** | **Sudah diimplementasikan untuk Mobile/Touch** via `LevelCameraFitter` (`enableMobileHybridCamera = true` di `Game.unity`) dan `LevelCameraMath` (`CameraFramingMode`). |

---

## 12. Yang Sengaja Tidak Dipakai (Hindari Over-engineering)

- **Singleton global / service locator (prinsip umum).** Sistem disambungkan langsung di scene (`MainMenu.unity` / `Game.unity`) dan lewat event channel. *(Catatan kondisi kode `ba73e93c`: saat ini ada 4 static `Instance` — `SimpleCameraShake.Instance`, `WebPCNavigationFocusDetector.Instance`, `BoxColorPalette.Instance`, dan `ScreenRouter.Instance`.)*
- **DI container** (VContainer, Zenject, Reflex). Composition root manual di Inspector cukup untuk game ini.
- **Addressables.** Build kecil; ScriptableObject yang dimuat lewat Addressables juga bisa berperilaku berbeda antara editor dan build.
- **ECS/DOTS.** Hanya ada beberapa objek fisika.
- **SpriteShape** & **pixel art dengan shader smoothing custom** tidak dipakai di level aktif (`Level_01` masih memiliki child nonaktif `Open Sprite Shape`, dan `SmoothPixelSprite.shader` tersisa sebagai file obsolete). Animasi level/karakter memakai transformasi, partikel, 2-frame *line-boil* (`4 FPS`), dan sprite sequence tutorial.
- **Paket di `Packages/manifest.json`:** `com.unity.2d.tilemap.extras@9.0.0`, `com.unity.2d.spriteshape@16.0.0`, dan `com.unity.modules.vectorgraphics@1.0.0` saat ini terpasang di manifest, meski level aktif hanya memakai Tilemap grid standar.
- **Event channel untuk semuanya.** Hanya untuk hal lintas sistem (lihat 6).

Pertimbangan **WebGL**: hindari alokasi di `Update`/`FixedUpdate` (tanpa LINQ, tanpa `new` di loop panas); gunakan pooling untuk partikel/efek yang sering muncul; jangan memakai thread; jangan bergantung pada file sistem atau `Resources.Load` *(catatan aktual: `BoxColorPalette.Instance` saat ini memakai `Resources.Load<BoxColorPalette>("BoxColorPalette")` dan `SwitchPadWire` memakai fallback `Resources.Load<Sprite>("UI/Skin/Knob.psd")`)*.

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
//   RocketBodyActivator→ aktifkan/bekukan simulasi physics Rigidbody2D sesuai GameState
//   TipDetector        → deteksi crash
//   ExplosionEffect    → efek hancur (Presentation)
```

### 13.7 Dokumentasi Fungsi

**Setiap fungsi** (publik, private, termasuk pesan Unity seperti `FixedUpdate`) wajib punya XML summary. Tambahkan `<param>` dan `<returns>` bila tidak jelas dari nama.

```csharp
/// <summary>
/// Mengatur status masukan putaran secara langsung (bisa dipanggil via test atau modul lain).
/// </summary>
/// <param name="input">Struct RocketControlInput terbaru.</param>
public void SetControlInput(RocketControlInput input)
{
    currentTurnDirection = isControlEnabled ? input.TurnDirection : 0f;
}

/// <summary>
/// Menerapkan torsi putaran ke badan roket jika tombol belok sedang ditekan.
/// </summary>
private void ApplyTurnTorque()
{
    if (Mathf.Abs(currentTurnDirection) > 0.001f)
    {
        rocketBody.AddTorque(currentTurnDirection * config.TurnTorque);
    }
}

/// <summary>
/// Membatasi kecepatan sudut putaran roket agar tidak melampaui batas toleransi maksimum.
/// </summary>
private void ClampAngularVelocity()
{
    float maxAngularVelocity = config.MaxAngularVelocityDegreesPerSecond;
    float currentAngularVelocity = rocketBody.angularVelocity;

    if (Mathf.Abs(currentAngularVelocity) > maxAngularVelocity)
    {
        rocketBody.angularVelocity = Mathf.Sign(currentAngularVelocity) * maxAngularVelocity;
    }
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

## 14. Testing [DECIDED]

- **EditMode Tests (`Assets/_Project/Tests/EditMode/`, 23 file, 139 test):** menguji logika Core (`GameStateMachine`, `OutcomeResolver`, `LevelProgression`, `LandingHoldTimer`, `ControlSchemeResolver`, `LevelCameraMath`, `Audio*`), Data (`RocketConfig`, `RopeConfig`, `LevelFrameConfig`), dan komponen Gameplay/Presentation/App (`SaveService`, `HudScreen`, `MenuButtonJuice`, `TutorialPopupScreen`, `WebPCNavigationFocusDetector`, `BoxPadColorMatching`, `SwitchPadCue`, `BoxLandingDustEffect`, `LevelSelectPager`, `LevelSelectEasterEgg`, `RocketControlInput`).
- Gameplay dan Presentation diuji lewat playtest di editor dan **di perangkat mobile nyata (WebGL)**. (Belum ada PlayMode test assembly.)
- `LevelValidator` dijalankan sebelum commit level baru.

---

## 15. Keputusan dan Asumsi

| Hal | Status |
|---|---|
| Penamaan: PascalCase untuk class/struct/enum/interface/method/property/event, camelCase untuk field/parameter/variabel lokal | **[DECIDED]** |
| Identifier dalam bahasa Inggris, komentar dokumentasi dalam Bahasa Indonesia | **[DECIDED]** |
| Input memakai Unity Input System package (`Keyboard.current` langsung di `KeyboardInputSource`; `RocketControls.inputactions` belum dibuat) | **[DECIDED]** |
| Perilaku kontrol: Thrust searah hadap roket, Belok independen via `AddTorque` + `ClampAngularVelocity` + `angularDrag` (PRD 4.1, `RocketTurnMotor.cs`) | **[DECIDED aktual]** |
| Jenis joint untuk Box | **[DECIDED]** memakai `SpringJoint2D` (ada jarak dari roket, terasa memantul); parameter dituning lewat `RocketConfig` |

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
| 0.10 | 2026-10-03 | Win butuh hold di Landing Zone: `LandingHoldTimer` (Core), `LandingZone` melaporkan setelah hold selesai; `OutcomeResolver` diperbarui. **UI dilengkapi:** daftar layar per kelas, event navigasi, `GameSession`, `SceneLoader`, Bagian 9.6. |
| 0.11 | 2026-10-03 | Hold di Landing Zone memakai `LandingArea` (trigger di sisi atas platform); `exitGraceSeconds`; layer `LandingArea`; `LandingAreaGizmo`. **Ditambah 9.7:** deteksi platform dan `ControlScheme` (`ControlSchemeResolver` di Core, `ControlSchemeDetector` dan `PlatformSignalReader` di App, plugin `PlatformSignals.jslib`). |
| 0.12 | 2026-10-08 | **Sinkron PRD v0.17:** state `Ready` diganti `Spawning` (+ `ShowingTutorial`); layar win dihapus, diganti alur transisi (`LevelTransitionScreen`, event transisi, `OnLevelSelectRequested`); layer `StartPad` aman bagi Tip; joint `SpringJoint2D` dan `regrabCooldown`; `BoxColorDefinition` hanya ID + `BoxColorVisualSet`; tutorial pop-up (`TutorialData`, `TutorialTrigger`, `TutorialPopupScreen`); `SwitchPad.requiredBoxCount`; kualitas grafis (`RenderScaleApplier`). Asumsi yang dikonfirmasi diubah menjadi [DECIDED]. |
| 0.13 | 2026-10-09 | **Tali Box (visual):** `RopeVisual` (Presentation), event `OnBoxGrabbed`/`OnBoxReleased` dengan payload `RopeAnchors`, `RopeConfig`. Physics tetap `SpringJoint2D`. |
| 0.14 | 2026-10-09 | `RopeConfig` ditambah warna, offset ujung tali di roket, dan nilai awal ringan; panjang tali mengikuti jarak roket-Box. A-39 s/d A-43 dikonfirmasi. |
| 0.15 | 2026-10-09 | Pengaturan kualitas grafis dibatalkan (`RenderScaleApplier` dihapus). `SettingsScreen` = slider Musik dan SFX. Spawn pop memakai easing in-out. A-32 s/d A-38 dikonfirmasi. |
| 0.16 | 2026-10-09 | **Pause:** state `Paused` dari `Spawning`/`Playing` dengan `timeScale = 0` + `AudioListener.pause`; `OnMainMenuRequested` dihapus (Pause Menu → `OnLevelSelectRequested`, langsung membuka Level Select); `TabVisibilityWatcher` untuk auto-pause. |
| 0.17 | 2026-10-09 | **Save system:** `SaveData` (Data), `IProgressReader` dan aturan Continue di `LevelProgression` (Core), `SaveService` diperinci (App), label Play/Continue di `MainMenuScreen`. |
| 0.18 | 2026-10-12 | **Level Authoring migrasi ke Unity 2D Tilemap (7.1, 7.4):** menggantikan alur gambar 1280x720 terpisah per level. Prefab level memuat Grid dengan Tilemap Platform dan Boundary memakai TilemapCollider2D + CompositeCollider2D. |
| 0.19 | 2026-10-13 | **Efek Squish & Stretch Roket (5.4, 9.4):** Implementasi `RocketVisual` di Presentation untuk menangani deformasi dinamis squish & stretch serta dorongan vertikal ke atas pada SpriteRenderer Body dan kedua Thruster saat tombol dorong (Thrust) aktif. |
| 0.20 | 2026-10-13 | **Penyempurnaan Squish & Crash Visual (5.4):** Penyesuaian `RocketVisual` dengan pemisahan squish Body (~5%, 18 Hz) dan Thruster (~10%, 34 Hz, punchy), serta memastikan seluruh SpriteRenderer Thruster disembunyikan saat crash via `ExplosionEffect`. |
| 0.21 | 2026-10-14 | **Sinkron arah art (ART_GUIDELINES v0.8):** vektor Figma, tile 360 x 360 px = 1 unit, PPU 360, tanpa pixel art dan shader custom. Tabel teknologi (2), folder (4, `Documentation/`), placeholder (5.3), `LevelValidator` (7.5, memeriksa Tilemap bukan `LevelArt`), layer fisika (10), dan 12 dibersihkan dari sisa gambar level penuh. Perbaikan 7.6: tidak ada pengaturan grafis pemain. |
| 0.22 | 2026-10-15 | **Audio EchoForge (port dari Godot):** `AudioEventDefinition`, `AudioLibrary`, `AudioHandle`, `AudioPlayRequest` (Data); `AudioClipSelector`, `AudioEventRuntimeState`, `AudioBusVolumes` dkk (Core, dengan EditMode tests); `AudioEventPlayer`, `AudioVoice(Pool)`, `MusicCrossfader`, `AudioTrigger(2D)` (Presentation); event `OnAudioPlayRequested`. Autoload `/root/Audio` diganti event channel agar tidak ada singleton. A-59. |
| 0.23 | 2026-10-16 | **Integrasi M8c & Optimasi WebGL Mobile (M10):** `PersistAcrossScenes` dan `AudioButtonClick` (Presentation); `AudioPlayer` diubah menjadi penerjemah event game ke `AudioPlayRequest`. Custom WebGL Template `Assets/WebGLTemplates/Responsive/` (fluid 100% viewport + batas `devicePixelRatio` 1.5 di mobile). Wiring `ControlSchemeDetector` dan `RotateDevicePrompt` di scene `MainMenu` & `Game`. Perbaikan `VirtualTouchButton` dengan pelacakan `activePointerId` tanpa pembatalan `OnPointerExit`. |
| 0.24 | 2026-10-16 | **Audit & Sinkronisasi Dokumentasi:** Struktur folder Bagian 4 dan daftar scene Bagian 9.6 disinkronkan dengan repo (`MainMenu.unity`, `Game.unity`, `Plugins/WebGL/`, `WebGLTemplates/Responsive/`, `AUDIO_ECHOFORGE.md`). Katalog kelas Bagian 9.4 dilengkapi (`VirtualTouchButton`, `AudioButtonClick`, `PersistAcrossScenes`). Status joint Box di Bagian 15 diperbarui menjadi `[DECIDED]` (`SpringJoint2D`). |
| 0.25 | 2026-10-16 | **Desain Transisi Antar Scene & Cutout Transisi Level (9.4, 9.5, 9.6):** Penambahan `SceneTransitionScreen` (wipe kiri ke kanan dengan prinsip animasi juice untuk perpindahan `MainMenu` ⇄ `Game`, bertahan lintas scene) dan pembaruan `LevelTransitionScreen` menjadi efek cutout/iris wipe yang mengikuti posisi roket di layar (A-60 s/d A-67, OQ-35 s/d OQ-39). |
| 0.26 | 2026-10-17 | **Partikel Thruster Flat Cel-Shaded (5.2, 5.4, 9.4):** Pembaruan struktur `Rocket.prefab` (`FlameLeft` dan `FlameRight`) dan `ThrusterEffects` dengan `ParticleSystem` bergaya flat cel-shaded (`GradientMode.Fixed` stepped color bands `#FFE066` → `#F48C2A` → `#FF2E8A` → `#8E729A`, alpha solid `100%`, *Size over Lifetime* mengecil ke `0`). |
| 0.27 | 2026-10-17 | **Animasi 2-Frame Line-Boil Roket, Single-Cycle Landing Squish & Audit Dokumentasi (4, 5.2, 5.4, 6.1, 9.3–9.5, 12):** Dokumentasi `Animator` 2-frame (`4 FPS`) pada Body dan Thruster roket (`Rocket.prefab` skala dasar `0.35`), efek *single-cycle landing squish* dengan kompensasi tumpuan bawah `footAnchorCompensationY` di `RocketVisual`, serta sinkronisasi penuh struktur folder (`Data/Audio/Events/`, `BoxColorVisualSet/`, `TutorialDataEventChannel/`, `Art/Animation/Rocket/`, `Art/Shaders/`), tabel event (`OnSceneTransitionStarted`/`Covered`), dan katalog kelas dengan repo aktual. |
| 0.28 | 2026-10-17 | **Dynamic Landing Dust (5.2, 5.4, 9.4):** Implementasi `LandingDustEffect` pada tumpuan thruster roket dengan kecepatan semburan menyamping, jumlah butiran, dan ukuran partikel dinamis berdasarkan ketinggian jatuh roket (`fallHeight`), lengkap dengan siluet outline `#140A34`. |
| 0.29 | 2026-10-17 | **Juicy Spawn Pop, Spark Burst & Transition Sync (5.2, 5.4, 9.3, 9.5):** Implementasi 3-fase elastis pop-out, rotasi micro tilt-snap, staggered thruster flare/splay, dan partikel spark burst (`SpawnSpark`/`SpawnSparkOutline`) pada `RocketSpawnTimer`; koordinasi status transisi level/scene di `GameSession`. |
| 0.30 | 2026-10-17 | **Camera Screen Shake, Explosion Outlines & Physics Thruster Debris (5.2, 5.4, 6.1, 7.5, 7.6, 9.4):** Procedural screen shake dengan quadratic trauma decay dan roll Z di `LevelCameraFitter` via `OnRocketDestroyed`; sinkronisasi siluet outline asap & spark ledakan tanpa alokasi GC serta lontaran serpihan sprite thruster asli roket berbobot fisika (`SpawnDebrisPieces`) pada `ExplosionEffect`. Dokumentasi `TouchControlsSetupTool` dan `FixVisualSharpnessTool`. |
| 0.31 | 2026-10-20 | **Async Loading Session & WebGL Memory Optimization (7.2, 9.4, 9.5):** Implementasi pemuatan scene asynchronous (`SceneManager.LoadSceneAsync`) berlatar belakang di `SceneLoader` selama fase penutupan tirai `SceneTransitionScreen`, koordinasi status muat via `SceneManager.sceneLoaded`, dan indikator pemuatan ("Loading...") adaptif pada `SceneTransitionScreen`. *(Koreksi audit v0.49: `Resources.UnloadUnusedAssets()` tidak dipanggil di `SceneLoader.cs` maupun `LevelLoader.cs` saat ini.)* |
| 0.32 | 2026-10-22 | **Sistem 4 Warna Puzzle, Modulasi Hex & Pad Counter (4, 5.3, 9.4):** Implementasi `BoxColorType` (Merah, Hijau, Biru, Orange), `BoxColorPalette` di Resources, modulasi `SpriteRenderer.color`, simbol aksesibilitas di child `BoxSymbol`, antarmuka `IPuzzleColorEntity`, komponen `BoxPadVisual`, serta counter angka TextMeshPro pada `SwitchPadVisual`. |
| 0.33 | 2026-10-22 | **Refactor BoxSpawnPad, Animasi 2-frame Line-Boil, Hover Bobbing & Thruster Flame (4, 5.4, 9.4):** Mengubah nama HomePad menjadi BoxSpawnPad, penambahan animasi 4 FPS line-boil (SpawnPadBody, Thrusters, SpawnPad), floating hover & thruster push, serta ParticleSystem thruster dengan modulasi warna hex 4 tipe puzzle. |
| 0.34 | 2026-10-22 | **Polish Visual BoxSpawnPad Thruster & Simbol Buta Warna (5.4, 9.4):** Penyesuaian ukuran partikel thruster flame agar pas dengan corong thruster pad, penambahan siluet outline #140A34 (FlameLeftOutline/FlameRightOutline) dengan sinkronisasi Size over Lifetime, penerapan 3-key cel-shaded color gradient (#FFE066 -> #F48C2A -> Warna Pad pada 1.0), dan perlindungan sprite simbol aksesibilitas (PadSymbol) tetap putih murni tanpa modulasi. |
| 0.35 | 2026-10-22 | **Juicy Pop-out Efek Spawn Box dengan Variasi Acak (5.4, 9.4):** Implementasi animasi elastis 3 fase (melenting vertikal, squash melebar saat mendarat, pantulan settle) disertai micro-tilt acak organik (±14°), offset gerak horizontal, serta semburan partikel bintang tajam ber-outline #140A34 pada prefab Box. |
| 0.36 | 2026-10-28 | **LandingZone 2-Frame Animations, Signal Light Glow, Ambient Background Particles & Foliage Integration (5.2, 5.4, 9.4):** Animasi 2-frame line-boil 4 FPS pada LandingZone, lampu sinyal redup-terang via sprite glow SignalLightPulse, partikel debu ambient background berkedip melayang BackgroundParticles dengan sorting order -9 dan ketahanan restart via PreserveOnLevelRestart, shader foliage interaktif (FoliageLit, InteractiveVine), serta siluet outline Tilemap via TilemapCompositeOutline. |
| 0.37 | 2026-10-31 | **Sistem Area-Based Level, Popup Settings, Slider Juice & Tipografi FredokaOne (4, 7.3, 8.1, 9.2, 9.4, 9.5):** Penyatuan Level & Area Select (LevelSelectScreen & LevelSelectPager) dengan grid 10 level per Area (5x2, label 1-1 s/d 1-10), syarat buka area baru minimal 8 level selesai (2 opsional), tombol Next Area muncul dinamis. Penambahan AreaData (Data), pembaruan LevelCatalog hierarkis, SaveData skema v2, dan logika unlock di LevelProgression. Restrukturisasi SettingsScreen menjadi modal popup window beranimasi popout dengan dimmer overlay, visual slider dengan knop pink lingkaran #FF2E8A + SliderKnobJuice, bar kapsul rounded #140A34. Penerapan MenuButtonJuice dan standardisasi font FredokaOne-Regular SDF. |
| 0.38 | 2026-11-01 | **Tema Visual Level Select, Shader Highlight Bintang, Transisi Menu & Toggle Pause (4, 9.2, 9.4, 9.5, 9.6):** Implementasi MenuWipeTransition (sapuan tirai hitam bawah-ke-atas), ScreenRouterEditor (toolbar switcher Scene View 1-klik), ubin level 3 state (Completed dengan bintang shader highlight GPU UISpriteHighlight.shader, Unlocked, Locked), AreaData visual modular (areaBackgroundSprite, planetSprite, backgroundParticleColors), rotasi konstan UIRotator pada Planet, bobbing UIFloatingBobber pada SelectLevelRocket, keyboard toggle 'P' pada PauseMenuScreen, serta standarisasi hierarki sorting order Canvas. |

| 0.39 | 2026-11-03 | **Easter Egg Level Select, Navigasi Area Sprite, Focus Detector Web PC & Kompatibilitas Safari (7.2, 9.4, 9.6, 9.7):** Implementasi LevelSelectRocketInteraction (klik 7x meluncur & meledak) dan LevelSelectPlanetInteraction (10% shrink per klik dengan squash, klik 5 hilang & respawn). Navigasi Next/Prev di LevelSelectPager beralih ke sprite-based tanpa teks (AreaButtonUnpressed_Open, AreaButtonPressed_Open, AreaButton_Locked, LeveLockIcon_Light). Detektor fokus UI WebPCNavigationFocusDetector untuk WebGL Desktop (clear focus saat mouse aktif, restore saat keyboard ditekan). Optimasi memori WebGL Safari iPad (heap awal 256 MB / maks 512 MB) dan template HTML #orientation-overlay responsif untuk memandu rotasi perangkat tanpa CSS canvas transform. |
| 0.40 | 2026-11-04 | **SwitchPad Universal Any, Hover Bobbing, Sharpness UI & Isolasi Navigasi Ingame (4, 5.4, 7.2, 9.4, 9.6):** Penambahan enum BoxColorType.Any (#FDF1FF) dan asset BoxColor_Any.asset di Resources palette. Peningkatan BoxPad.IsColorMatching agar tipe Any menerima seluruh box, serta penambahan properti ColorType pada IPuzzleColorEntity untuk integrasi de-coupled Gameplay-Presentation. Refactor SwitchPadVisual menghapus deformasi squash (scale paten 0.3), menambahkan pemetaan sprite DropZone dinamis (DropZone_Red, Green, Blue, Orange, Any 1), dan floating hover bobbing (2.5 Hz) serta thruster flame gradient & outline sync. Isolasi tombol Pause & Restart HUD di Game.unity (m_Mode = 0) mencegah tabrakan kontrol keyboard WASD/Panah roket dengan navigasi UI. Penyelesaian pixelated UI button via MipMap, Trilinear filtering, dan 2-4px edge padding. Perbaikan kontinuitas partikel thruster LevelSelectRocket saat respawn pop. Penambahan EditMode unit test BoxPadColorMatchingTests.cs. |
| 0.41 | 2026-11-05 | **Polish Tutorial Popup, Pembersihan Foliage & Tooling/Juice Fix (4, 5.4, 9.4, 9.6, 9.7):** Implementasi perombakan visual `TutorialPopupScreen` (panel 860x520 MainMenuButtonFrame_Solid, tombol Continue 280x78 PlayButton_Solid font 30px, padding 20px antara ilustrasi dan deskripsi, integrasi TMPro Sprite Asset PCButtonIcons_Atlas, lokalisasi Bahasa Inggris dengan highlight TMPro #FF2E8A, serta transisi pop-in kurva overshoot Back-Ease-Out dan pop-out unscaled time). Pembersihan total `InteractiveVine` (skrip, prefab AreaOneVine_2, material, dan shader VineHangingLit). Guard `IsPrefabDiskAsset()` pada `TilemapCompositeOutline` untuk mencegah instansiasi kontainer outline yatim pada prefab disk asset. Pembatasan tilt rotasi `MenuButtonJuice` murni pada mouse hover fisik, mempertahankan sudut tegak lurus (0°) saat fokus/seleksi keyboard. |
| 0.42 | 2026-11-06 | **MenuButtonJuice Tutorial ConfirmButton, Web PC Focus Integration & Unit Tests (9.4, 9.6, 9.7):** Penambahan komponen `MenuButtonJuice` pada `ConfirmButton` `TutorialPopupScreen` (efek hover scale up 1.05x dan random tilt 2.5°). Integrasi navigasi input `WebPCNavigationFocusDetector` dan `ScreenRouter` untuk `TutorialPopupScreen`: saat popup tutorial terbuka, `IsGameplayHudActive` menjadi `false` sehingga input keyboard langsung memberikan fokus seleksi pada tombol Continue via `FocusDefaultSelectable()`, dan pergerakan mouse langsung membersihkan fokus agar kendali dialihkan ke kursor. Penambahan unit test EditMode pada `TutorialPopupScreenTests` dan `WebPCNavigationFocusDetectorTests`. |
| 0.43 | 2026-11-06 | **Sprite Sequence Animation Tutorial 1, Perbaikan TutorialPopupScreen & Unit Tests (9.1, 9.4):** Penambahan 9 frame animasi sprite sequence Tutorial 1 (`Assets/_Project/Art/Tutorial/Tutorial 1`, fps 6 pada `Tutorial_BasicControls.asset`). Perbaikan logika `TutorialPopupScreen` (mengaktifkan GameObject `animationDisplay` dan menginisialisasi sprite frame pertama secara instan saat coroutine sequence berjalan, serta menonaktifkan display dan membersihkan referensi sprite saat frame kosong atau popup ditutup). Penambahan unit tests EditMode di `TutorialPopupScreenTests` untuk memverifikasi kelengkapan 9 frame aset tutorial dan perilaku aktivasi/reset display sprite. |
| 0.44 | 2026-11-07 | **Door 9-Slice & 2-Frame Open/Close Animation, Tutorial Pop-In/Out Juice & Inline Icon Sharpness (9.1, 9.3, 9.4):** Implementasi 9-slice (`SpriteDrawMode.Sliced`, `BoxCollider2D.autoTiling = true`, PPU 360) serta animasi 2-frame (4 FPS) status tertutup (`WallClose_F1/F2`) dan terbuka (`WallOpen_F1/F2`) pada `Door.cs` & `Door.prefab` dengan pelestarian `SpriteRenderer.size`. Penyempurnaan efek pop-in overshoot (1.12x, 0.32s) & pop-out anticipation (1.06x, 0.22s) + backdrop alpha fade pada `TutorialPopupScreen`, penyesuaian kecepatan animasi tutorial ke 3 FPS, serta peningkatan ketajaman ikon inline `PCButtonIcons_Atlas` (MipMap + Aniso 4 + glyph scale 1.4). |
| 0.45 | 2026-11-08 | **Perbaikan Sinkronisasi Judul Level HUD saat Scene Dimuat & Opasitas VirtualTouchButton (6.1, 9.4, 9.6):** Perbaikan bug teks judul level di `HudScreen` yang tertahan pada nilai default saat pertama kali masuk ke `Game.unity` (mengaktifkan `HudScreen` di `ScreenRouter.InitializeScreens()` dan `ApplyEditorScreen()`, serta menambahkan `EventChannel<T>.TryGetLastValue` yang dibaca pada `HudScreen.OnEnable()`). Pembaruan `pressedAlpha = 1f` (100%) pada `VirtualTouchButton` beserta aset sprite `VirtualButtonUp/Left/Right.png`. |
| 0.46 | 2026-11-09 | **Kabel Indikator SwitchPad-ke-Door, Inspector Preview Debugger Mobile/PC & Eliminasi Artefak Pixelated (4, 5.4, 7.5, 7.6, 9.4):** Implementasi `SwitchPadWire.cs` (Presentation) dengan shader `OutlinedLine2D.shader` (outline `#140A34`, modulasi warna inti mengikuti warna SwitchPad, sorting order 0, waypoint koordinat dunia bebas distorsi skala, dan lock anchor Play Mode) serta custom editor `SwitchPadWireEditor.cs`. Penambahan fitur preview debugger Mobile/PC di Inspector `LevelCameraFitter`. Eliminasi efek pixelated pada objek bergerak/animasi melalui optimasi 53 tekstur `LevelComponent` & 8 tekstur `Rocket` ke Uncompressed RGBA32 tanpa Mipmaps (`FixVisualSharpnessTool.cs`), pengaktifan interpolasi fisika `m_Interpolate = 1` (`Interpolate`) pada `Rocket`, `Box`, dan seluruh level prefab (`Level_01` s/d `Level_20`), serta pengaktifan FXAA pada kamera utama `Game.unity`. |
| 0.47 | 2026-11-09 | **Penyerapan Box Alami, Cue Grid System & Transmisi Data Kabel ke Pintu (4, 5.4, 9.3, 9.4):** Implementasi penyerapan Box berbasis tabrakan fisik mendarat (`OnCollisionEnter2D`/`OnCollisionStay2D` pada `SwitchPad`), animasi squash vertikal in-place tanpa geser ke tengah, dan semburan spark terang tanpa partikel gelap (`SwitchPadVisual`). Sistem grid indikator Cue di atas SwitchPad (`Cue<Color>_Empty/Fill`, skala 1.45, jarak 1.8). Modul transmisi sinyal data kabel (`SwitchPadWire.TransmitSignal`) berkecepatan 3.6 unit/s dengan white-hot core, unlit trail, semburan spark elektrik, letupan terminal pada Door, dan penundaan pembukaan pintu sampai sinyal tiba. Suite pengujian unit `SwitchPadCueTests.cs` (6 test lulus 100%). |
| 0.48 | 2026-11-10 | **Partikel Debu Pendaratan Box & Pembersihan Technical Debt Audit (5.4, 9.4):** Implementasi `BoxLandingDustEffect` pada `Box.prefab` (`LandingDust` & `LandingDustOutline`, material `M_RocketFlameParticle.mat`, palet abu-abu selaras roket `#D8D6DF` → `#9E9AA8` → `#686473`, outline `#140A34` tanpa alokasi GC). Pembersihan dead code input lama (`MovementInput*`), penghapusan ghost interface `IBoxColorProvider`, eliminasi reflection pada `SwitchPadWire` menjadi direct property access `door.SwitchPad`, penanganan obsolete API `FindObjectsSortMode` di Unity 6, dan guard `AudioPlayer` untuk thruster audio clip kosong. Penambahan unit tests EditMode `BoxLandingDustEffectTests`. |
| 0.49 | 2026-11-24 | **Sinkronisasi Penuh Repositori (`ba73e93c`):** Pembaruan header ke `v0.49`. Pembaruan Bagian 2–4 (daftar 8 shader, status `RocketControls.inputactions` belum ada / `Keyboard.current` di `KeyboardInputSource`, `MainMenu` `ScreenSpaceCamera` & `SceneTransitionSystem` `1920x1080`, 9 `.asmdef`, pohon folder lengkap `Assets/` termasuk `Art/Environment`, `Art/Tutorial`, `Art/UI`, `Data/Tutorials`, `Resources`, `Experiments`, `Font`, `Report`, `Settings`); Bagian 5–7 (`RocketScanEffect`, sorting order `Rocket.prefab` `10..20`, `OnNextLevelRequested`/`OnMainMenuRequested`/`OnTouchInputChangedChannel`, listener `AudioEventPlayer` pada `OnSettingsChanged`, lokasi fisik `Core/Events`, scene `Game.unity`, `FixVisualSharpnessTool` Gameplay No Mipmap/Bilinear/Uncompressed + MSAA `1x Disabled` + FXAA, 5 script `Editor/Setup/`, Mobile Hybrid Camera `LevelCameraFitter` + `LevelCameraMath`); Bagian 9–16 (relokasi `GameState`/`RocketControlInput` ke Core, `SwitchPadWire` ke Gameplay dengan `6.8 unit/s`, `SwitchPadWireEditor` ke Editor, `BoxColorDefinition`/`BoxColorPalette` ke Data, perbaikan field `RocketConfig`/`SaveData`/`RopeConfig`, penambahan kelas Data/Core/Gameplay/Presentation yang hilang, `#orientation-overlay` JS di `index.html`, rekonsiliasi matriks Physics2D & `TipDetector.hazardLayers = 32513`, status pengecualian singleton/`Resources`/paket manifest, koreksi catatan v0.31 `UnloadUnusedAssets`, serta 139 EditMode test di 23 file). |
| 0.50 | 2026-12-02 | **Sinkronisasi Audio, Eksperimen Assembly & Physics2D (`2d9e763`):** Pembaruan header ke `v0.50`. Pembaruan Bagian 3 (`Rocket.Experiments` kini `Editor`-only); Bagian 4 (`Assets/_Project/Audio/` terisi `MainBGM.ogg`, `button_click.wav`, `button_hover 1.ogg`, `rocket_explode.ogg`, `rocket_thruster.ogg`; event baru `ui_hover.asset`); Bagian 6.1 & 9.4 (`AudioEventPlayer` + `MusicCrossfader.FadeDuck` meredam BGM saat `OnSceneTransitionStarted` dan mengembalikan saat `SceneManager.sceneLoaded`; `AudioButtonClick` mendukung `ui_hover` via `IPointerEnterHandler`); Bagian 10 (koreksi catatan `Physics2DSettings.asset` yang sudah memakai `m_LayerCollisionMatrix` selektif). |
| 0.51 | 2026-12-06 | **Audit WebGL Performance, Pad Thruster Fix & Tilemap Sorting Order:** Pembaruan header ke `v0.51`. Optimasi WebGL & zero-GC (`SaveService` defer volume save, `MobileNavigationUtility.AllSelectablesNoAlloc`, pooling partikel `DoorVisual`/`SwitchPadVisual`, reuse `SpringJoint2D` di `BoxAttachment`, cache collider lookup di Gameplay, cleanup `EventChannel` & `MenuWipeTransition`). Perbaikan api thruster `SwitchPad.prefab` & `BoxSpawnPad.prefab` (`playOnAwake: 1` + auto-`Play()` di `ApplyCelShadedGradient`). Peningkatan `TilemapRenderer` (`sortingOrder = 13`) & `TilemapCompositeOutline` (`sortingOrder = 14`) di seluruh 21 level prefab agar berada di atas body/thruster `Rocket.prefab` (`12`). |
