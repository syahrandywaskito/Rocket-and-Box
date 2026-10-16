# AUDIO_ECHOFORGE.md — Port EchoForge (Godot) ke Project Rocket (Unity)

Dokumen tugas untuk developer dan AI agent. Letakkan di `Assets/Documentation/`. Baca bersama `AGENTS.md` dan `ARCHITECTURE.md` (6.1, 9.1, 9.2, 9.4).
Status: kode sudah ditulis dan **lolos compile-check (stub UnityEngine)** serta **13 EditMode test Core lulus**. Belum pernah dijalankan di Unity Editor atau WebGL.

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
| `audio_settings.cfg` mandiri | **Tidak dibawa.** Volume tetap lewat `SaveService` (A-36 dan OQ-33); `AudioEventPlayer.SetBusVolume` hanya menerapkan | |

## 2. Perbedaan yang disengaja

1. **Tanpa singleton.** ARCHITECTURE 12 melarang singleton global, jadi `/root/Audio` diganti `AudioPlayRequestEventChannel`. Karena event tidak bisa mengembalikan nilai, **pemanggil membuat `AudioHandle` dan menyertakannya di `AudioPlayRequest`**; pemutar mengikatnya.
2. **Satu pool.** Godot memakai dua pool (non-spatial dan 2D). `AudioSource` Unity cukup diatur lewat `spatialBlend`, jadi satu pool (`voiceCount`, default 16). Musik memakai 2 `AudioSource` sendiri. Jaga total di bawah 32 (real voice default Unity).
3. **Volume maksimum 0 dB.** `AudioSource.volume` tidak bisa di atas 1. Godot mengizinkan hingga +24 dB.
4. **Tidak ada callback `finished`.** `AudioEventPlayer.Update` memeriksa `AudioSource.isPlaying`. Pemeriksaan **dilewati saat `AudioListener.pause` aktif** (PRD 9.8) kecuali suara berflag `ignoreListenerPause`.
5. **Tambahan Unity: `ignoreListenerPause`** pada event. Wajib dicentang untuk suara UI di Pause Menu, karena pause memakai `AudioListener.pause = true`.
6. **Spatial 3D tidak ada** (game 2D; Godot juga menonaktifkannya). `Spatial2D` memakai `listenerPlaneZ` (default -10, sama dengan Z kamera, PRD 7.5).
7. **Jeda acak dan fade tanpa coroutine/tween** (dijalankan `AudioVoice.Update` yang hanya aktif saat dibutuhkan), sesuai larangan library tween.
8. **Acak tanpa pengulangan langsung** tidak lagi memakai `while` coba-ulang; indeks terakhir dilewati secara langsung.
9. **`priority`** (di Godot hanya field) sekarang dipakai: saat pool penuh, suara berprioritas lebih rendah dipotong **[ASSUMPTION A-59]**. `maxInstances` penuh = permintaan baru ditolak.
10. **Event bus `Music`** diputar lewat crossfade: `fadeInSeconds` event baru = durasi masuk, `fadeOutSeconds` event lama = durasi keluar. Lagu yang sama diminta ulang diabaikan. Jeda acak tidak dipakai untuk musik.

## 3. File (salin ke repo)

```
Assets/_Project/Scripts/Data/Audio/          AudioBus, AudioSelectionMode, AudioSpatialMode, AudioEventDefinition,
                                             AudioLibrary, AudioHandle, IAudioVoiceControl, AudioPlayRequest,
                                             AudioPlayRequestEventChannel
Assets/_Project/Scripts/Core/Audio/          AudioRandomizer, AudioClipSelector, AudioEventRuntimeState,
                                             AudioBusVolumes, AudioDecibelConverter
Assets/_Project/Scripts/Presentation/Audio/  AudioVoiceSettings, AudioVoice, AudioVoicePool, MusicCrossfader,
                                             AudioEventPlayer, AudioTrigger, AudioTrigger2D
Assets/_Project/Tests/EditMode/Audio/        AudioClipSelectorTests, AudioEventRuntimeStateTests, AudioBusVolumesTests
```

Dependensi mengikuti ARCHITECTURE 3: Core hanya ke Data, Presentation ke Data dan Core. Tidak ada referensi ke Gameplay atau App.

## 4. Langkah manual di Unity Editor

1. Salin file ke folder di atas, tunggu kompilasi. Pastikan asmdef Tests EditMode mereferensi `ProjectRocket.Core` dan `ProjectRocket.Data`.
2. Buat asset `OnAudioPlayRequested` (Create > Project Rocket > Events > Audio Play Request Event Channel). `AudioPlayRequestEventChannel` sudah mewarisi `EventChannel<T>` proyek (API: `RaiseEvent`, `OnEventRaised`).
3. Buat `AudioEventDefinition` per suara (mis. `sfx_explosion`, `ui_click`, `music_level`) dan satu `AudioLibrary` berisi semuanya. Console menampilkan peringatan jika ID kosong/ganda atau tanpa klip.
4. Di scene Bootstrap, pada objek yang bertahan antar scene: tambah `AudioEventPlayer`, buat anak `MusicCrossfader`, isi `library`, `playRequestedChannel`, `musicCrossfader`.
5. Centang `ignoreListenerPause` pada semua event bus `Ui`.
6. Sambungkan volume: tempat `AudioPlayer`/`OnSettingsChanged` saat ini menerapkan volume harus memanggil `AudioEventPlayer.SetBusVolume(AudioBus.Music/Sfx/Ui, nilai0sampai1)`. Saya tidak melihat kode `AudioPlayer` dan `SaveService`, jadi bagian ini **dikerjakan agent**.
7. Ubah `AudioPlayer`: alih-alih memutar sendiri, kirim `playRequestedChannel.Raise(AudioPlayRequest.Create("sfx_explosion"))` saat event game datang (`OnRocketDestroyed`, `OnBoxGrabbed`, dst.).

## 5. Contoh pemakaian

```csharp
// Sekali putar (tanpa handle)
playRequestedChannel.Raise(AudioPlayRequest.Create("sfx_explosion"));

// Suara berulang yang bisa dihentikan (mis. thruster)
AudioHandle thrusterHandle = new AudioHandle();          // buat sekali, pakai ulang
thrusterHandle.Reset();
playRequestedChannel.Raise(AudioPlayRequest.Create("sfx_thruster_loop", thrusterHandle));
thrusterHandle.FadeOut();                                // memakai fadeOutSeconds event
```

## 6. Yang belum dikerjakan / perlu keputusan

- **Binder event game ke suara tanpa kode** (event channel apa memicu event suara apa). Butuh kode `VoidEventChannel` yang ada untuk ditulis dengan benar.
- Integrasi ke `AudioPlayer`, `SaveService`, `OnSettingsChanged` (langkah 6 dan 7).
- Uji di **WebGL dan HP nyata** (M10): `AudioSource.isPlaying` saat `AudioListener.pause`, perilaku audio sebelum tap pertama, dan batas real voice.
- A-59 (prioritas memotong suara, `AudioPlayer` menjadi penerjemah event) menunggu konfirmasi.
