# AUDIO_ECHOFORGE.md — Port EchoForge (Godot) ke Project Rocket (Unity)

Dokumen referensi dan integrasi untuk developer dan AI agent. Terletak di `Assets/Documentation/`. Baca bersama `AGENTS.md` dan `ARCHITECTURE.md` (6.1, 9.1, 9.2, 9.4).
Status: **Terintegrasi (M8c) dan diuji di WebGL PC & Mobile (M10); disinkronkan pada 2026-12-02 (`2d9e763`)**. Suite **139 EditMode test** pada 23 file mencakup **13 test audio** (`AudioBusVolumesTests`, `AudioClipSelectorTests`, `AudioEventRuntimeStateTests`). Direktori `Assets/_Project/Audio/` kini berisi aset BGM & SFX (`MainBGM.ogg`, `button_click.wav`, `button_hover 1.ogg`, `rocket_explode.ogg`, `rocket_thruster.ogg`) yang sudah terpasang ke `music_level`, `ui_click`, `ui_hover`, `sfx_explosion`, dan `sfx_thruster_loop`; hanya `sfx_win.asset` (`clips: []`) yang masih menunggu klip audio dari developer.

---

## 1. Pemetaan Godot ke Unity

| EchoForge (Godot) | Unity (Project Rocket) | Layer |
|---|---|---|
| `AudioEvent` (Resource) | `AudioEventDefinition` (ScriptableObject, read-only) | Data |
| `AudioLibrary` | `AudioLibrary` (`BuildLookup`, `Validate`, `OnValidate`) | Data |
| `AudioHandle` | `AudioHandle` + `IAudioVoiceControl` (dengan nomor generasi) | Data |
| state di dalam `AudioEvent` (`_last_clip_index`, `_sequential_index`) | `AudioClipSelector` + `AudioEventRuntimeState` | Core |
| `AudioPlayerPool` | `AudioVoicePool` + `AudioVoice` | Presentation |
| `AudioManager` (autoload `/root/Audio`) | `AudioEventPlayer` + event channel `OnAudioPlayRequested` | Presentation |
| 2 player musik crossfade | `MusicCrossfader` | Presentation |
| `AudioTrigger` / `AudioTrigger2D` | `AudioTrigger` / `AudioTrigger2D` | Presentation |
| bus `SFX`/`BGM`/`UI` | enum `AudioBus` (`Sfx`/`Music`/`Ui`) + `AudioBusVolumes` | Data / Core |
| `audio_settings.cfg` mandiri | **Tidak dibawa.** `SettingsScreen` & `SaveService` menyimpan volume ke `PlayerPrefs` (`SaveData` + key legacy); `AudioEventPlayer` membaca `PlayerPrefs` dan menerapkan `SetBusVolume` saat `OnSettingsChanged` | Data / Presentation / App |

## 2. Perbedaan yang disengaja

1. **Tanpa singleton.** ARCHITECTURE 12 melarang singleton global, jadi `/root/Audio` diganti `AudioPlayRequestEventChannel`. Karena event tidak bisa mengembalikan nilai, **pemanggil membuat `AudioHandle` dan menyertakannya di `AudioPlayRequest`**; pemutar mengikatnya.
2. **Satu pool.** Godot memakai dua pool (non-spatial dan 2D). `AudioSource` Unity cukup diatur lewat `spatialBlend`, jadi satu pool (`voiceCount`, default 16). Musik memakai 2 `AudioSource` sendiri. Jaga total di bawah 32 (real voice default Unity).
3. **Volume `AudioSource` maksimum `1` (0 dB).** `AudioSource.volume` Unity tidak bisa melebihi `1`. `AudioEventDefinition.volumeDb` mendukung rentang `[-80, 24]` dB sehingga nilai positif hingga `+24 dB` tetap efektif mengompensasi saat `busGain < 1`.
4. **Tidak ada callback `finished`.** `AudioEventPlayer.Update` memeriksa `AudioSource.isPlaying`. Pemeriksaan **dilewati saat `AudioListener.pause` aktif** (PRD 9.8) kecuali suara berflag `ignoreListenerPause`.
5. **Tambahan Unity: `ignoreListenerPause`** pada event. Wajib dicentang untuk suara UI di Pause Menu, karena pause memakai `AudioListener.pause = true`.
6. **Spatial 3D tidak ada** (game 2D; Godot juga menonaktifkannya). `Spatial2D` memakai `listenerPlaneZ` (default -10, sama dengan Z kamera, PRD 7.5).
7. **Jeda acak dan fade tanpa coroutine/tween** (dijalankan `AudioVoice.Update` yang hanya aktif saat dibutuhkan), sesuai larangan library tween.
8. **Acak tanpa pengulangan langsung** tidak lagi memakai `while` coba-ulang; indeks terakhir dilewati secara langsung.
9. **`priority`** (di Godot hanya field) sekarang dipakai: saat pool penuh, suara berprioritas lebih rendah dipotong **[ASSUMPTION A-59]**. `maxInstances` penuh = permintaan baru ditolak.
10. **Event bus `Music`** diputar lewat crossfade: `fadeInSeconds` event baru = durasi masuk, `fadeOutSeconds` event lama = durasi keluar. Lagu yang sama diminta ulang diabaikan. Jeda acak tidak dipakai untuk musik.

## 3. Struktur File di Repo

```
Assets/_Project/Scripts/Data/Audio/          AudioBus, AudioSelectionMode, AudioSpatialMode, AudioEventDefinition,
                                             AudioLibrary, AudioHandle, IAudioVoiceControl, AudioPlayRequest,
                                             AudioPlayRequestEventChannel
Assets/_Project/Scripts/Core/Audio/          AudioRandomizer, AudioClipSelector, AudioEventRuntimeState,
                                             AudioBusVolumes, AudioDecibelConverter
Assets/_Project/Scripts/Presentation/Audio/  Namespace ProjectRocket.Presentation.Audio: AudioButtonClick, AudioPlayer
                                             Namespace ProjectRocket.Presentation: AudioVoiceSettings, AudioVoice,
                                             AudioVoicePool, MusicCrossfader, AudioEventPlayer, AudioTrigger,
                                             AudioTrigger2D, PersistAcrossScenes
Assets/_Project/Tests/EditMode/Audio/        AudioClipSelectorTests, AudioEventRuntimeStateTests, AudioBusVolumesTests
Assets/_Project/Audio/BGM/                    MainBGM.ogg
Assets/_Project/Audio/SFX/                    button_click.wav, button_hover 1.ogg, rocket_explode.ogg,
                                             rocket_thruster.ogg
Assets/_Project/Data/Audio/                  AudioLibrary.asset
Assets/_Project/Data/Audio/Events/           sfx_thruster_loop.asset, sfx_explosion.asset, sfx_win.asset,
                                             ui_click.asset, ui_hover.asset, music_level.asset
Assets/_Project/Data/EventChannels/          OnAudioPlayRequested.asset
```

Dependensi mengikuti ARCHITECTURE 3: Core hanya ke Data, Presentation ke Data dan Core. Tidak ada referensi ke Gameplay atau App.

## 4. Integrasi di Scene & Asset (Sudah Terpasang di M8c)

1. Asset `OnAudioPlayRequested.asset` berada di `Assets/_Project/Data/EventChannels/` (`AudioPlayRequestEventChannel` mewarisi `EventChannel<AudioPlayRequest>`, API: `RaiseEvent` / `OnEventRaised`).
2. `AudioLibrary.asset` berada di `Assets/_Project/Data/Audio/`, berisi enam `AudioEventDefinition` (`sfx_thruster_loop`, `sfx_explosion`, `sfx_win`, `ui_click`, `ui_hover`, `music_level`) di `Assets/_Project/Data/Audio/Events/`. Event `ui_click` (`volumeDb: -5`, `pitchRandom: 0.25`) dan `ui_hover` (`volumeDb: 5`, `pitchRandom: 0.25`) memakai bus `Ui` dengan `ignoreListenerPause = true`.
3. Di `MainMenu.unity`, GameObject `AudioSystem` memiliki `PersistAcrossScenes` (`DontDestroyOnLoad`), `AudioEventPlayer`, `AudioPlayer`, dan child `MusicCrossfader` yang semuanya sudah ditautkan ke `AudioLibrary`, `OnAudioPlayRequested`, dan `OnSceneTransitionStarted`.
4. `AudioPlayer` menerjemahkan event game (`OnControlInputChanged`, `OnRocketDestroyed`, `OnLevelCompleted`) menjadi `AudioPlayRequest` ke `OnAudioPlayRequested` (juga memanggil `UnlockAudio()` di `Start()` untuk memulai `music_level`). Sementara itu, `AudioEventPlayer` mendengarkan `OnSettingsChanged` secara langsung untuk membaca `PlayerPrefs` (`SettingsScreen.MusicVolumeKey`, `SettingsScreen.SfxVolumeKey`) dan menerapkan `SetBusVolume(AudioBus.Music / Sfx / Ui)` (bus `Ui` mengikuti volume `Sfx`), serta mendengarkan `OnSceneTransitionStarted` & `SceneManager.sceneLoaded` untuk meredam/mengembalikan BGM via `MusicCrossfader.FadeDuck` (`transitionFadeOutSeconds = 0.45s`, `transitionFadeInSeconds = 0.65s`, memakai `Time.unscaledDeltaTime`).
5. Seluruh `Button` UI di `MainMenu.unity` dan `Game.unity` dilengkapi komponen `AudioButtonClick` (`IPointerEnterHandler`) yang mengirim `ui_click` saat diklik dan `ui_hover` saat pointer masuk (bila `button.interactable`).

## 5. Contoh Pemakaian

```csharp
// Sekali putar (tanpa handle)
playRequestedChannel.RaiseEvent(AudioPlayRequest.Create("sfx_explosion"));

// Suara berulang yang bisa dihentikan (mis. thruster)
AudioHandle thrusterHandle = new AudioHandle();          // buat sekali, pakai ulang
thrusterHandle.Reset();
playRequestedChannel.RaiseEvent(AudioPlayRequest.Create("sfx_thruster_loop", thrusterHandle));
thrusterHandle.FadeOut();                                // memakai fadeOutSeconds event
```

## 6. Langkah Selanjutnya untuk Developer (Konten Audio)

- Status pengisian klip audio (`.wav` / `.ogg`) pada `Assets/_Project/Data/Audio/Events/`:
  - `sfx_thruster_loop.asset` — terisi (`rocket_thruster.ogg`)
  - `sfx_explosion.asset` — terisi (`rocket_explode.ogg`)
  - `ui_click.asset` — terisi (`button_click.wav`)
  - `ui_hover.asset` — terisi (`button_hover 1.ogg`)
  - `music_level.asset` — terisi (`MainBGM.ogg`)
  - `sfx_win.asset` — **belum diisi** (`clips: []`, menunggu SFX menang / mendarat)
