using System.Collections.Generic;
using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Pemutar event audio pusat (padanan <c>AudioManager</c> autoload di EchoForge Godot).
    /// Bukan singleton: pemanggil mengirim <see cref="AudioPlayRequest"/> lewat
    /// <see cref="AudioPlayRequestEventChannel"/>, dan kelas ini yang mendengarkan.
    /// Letakkan di objek Bootstrap yang bertahan antar scene.
    /// </summary>
    public sealed class AudioEventPlayer : MonoBehaviour
    {
        /// <summary>Batas bawah pitch agar tidak nol atau negatif.</summary>
        private const float MinimumPitchScale = 0.01f;

        [Header("References")]

        /// <summary>Database event suara yang bisa diputar.</summary>
        [SerializeField] private AudioLibrary library;

        /// <summary>Channel permintaan putar yang didengarkan.</summary>
        [SerializeField] private AudioPlayRequestEventChannel playRequestedChannel;

        /// <summary>Pemutar musik crossfade (anak objek ini).</summary>
        [SerializeField] private MusicCrossfader musicCrossfader;

        /// <summary>Channel yang menandakan slider volume Settings berubah (OnSettingsChanged).</summary>
        [SerializeField] private VoidEventChannel settingsChangedChannel;

        /// <summary>Channel yang menandakan transisi antar scene dimulai (untuk meredam musik sementara).</summary>
        [SerializeField] private VoidEventChannel sceneTransitionStartedChannel;

        /// <summary>Durasi pudar turun musik saat transisi scene dimulai (detik).</summary>
        [SerializeField, Min(0f)] private float transitionFadeOutSeconds = 0.45f;

        /// <summary>Durasi pudar naik musik setelah scene baru selesai dimuat (detik).</summary>
        [SerializeField, Min(0f)] private float transitionFadeInSeconds = 0.65f;

        [Header("Pool")]

        /// <summary>Jumlah pemutar suara yang dibuat di awal. Tambah musik 2 pemutar; jaga total di bawah batas real voice (default Unity 32).</summary>
        [Tooltip("Jumlah pemutar suara. Dengan 2 pemutar musik, jaga total di bawah 32 (batas real voice default Unity).")]
        [SerializeField, Min(1)] private int voiceCount = 16;

        [Header("Spatial")]

        /// <summary>
        /// Posisi Z bidang dunia 2D tempat suara berposisi diletakkan, disamakan dengan Z kamera/AudioListener
        /// (PRD 7.5: kamera di (0, 0, -10)) supaya jarak Z tidak ikut meredam suara.
        /// </summary>
        [SerializeField] private float listenerPlaneZ = -10f;

        /// <summary>Kamus ID ke event yang valid.</summary>
        private readonly Dictionary<string, AudioEventDefinition> eventLookup = new Dictionary<string, AudioEventDefinition>();

        /// <summary>Kamus ID ke state runtime event (selector klip, cooldown, jumlah instance).</summary>
        private readonly Dictionary<string, AudioEventRuntimeState> eventStates = new Dictionary<string, AudioEventRuntimeState>();

        /// <summary>Kolam pemutar suara.</summary>
        private readonly AudioVoicePool voicePool = new AudioVoicePool();

        /// <summary>Pengali volume per bus (slider Musik dan SFX).</summary>
        private readonly AudioBusVolumes busVolumes = new AudioBusVolumes();

        /// <summary>Pengacak untuk pemilihan klip dan variasi.</summary>
        private AudioRandomizer randomizer;

        /// <summary>
        /// Menyiapkan kamus event dan pool pemutar.
        /// </summary>
        private void Awake()
        {
            randomizer = new AudioRandomizer();
            BuildEventTables();
            voicePool.Setup(transform, voiceCount, HandleVoiceReleased);
        }

        /// <summary>
        /// Mulai mendengarkan permintaan putar.
        /// </summary>
        private void OnEnable()
        {
            if (playRequestedChannel != null)
            {
                playRequestedChannel.OnEventRaised += HandleAudioPlayRequested;
            }

            if (settingsChangedChannel != null)
            {
                settingsChangedChannel.OnEventRaised += HandleSettingsChanged;
            }

            if (sceneTransitionStartedChannel != null)
            {
                sceneTransitionStartedChannel.OnEventRaised += HandleSceneTransitionStarted;
            }

            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        /// <summary>
        /// Berhenti mendengarkan permintaan putar dan perubahan pengaturan.
        /// </summary>
        private void OnDisable()
        {
            if (playRequestedChannel != null)
            {
                playRequestedChannel.OnEventRaised -= HandleAudioPlayRequested;
            }

            if (settingsChangedChannel != null)
            {
                settingsChangedChannel.OnEventRaised -= HandleSettingsChanged;
            }

            if (sceneTransitionStartedChannel != null)
            {
                sceneTransitionStartedChannel.OnEventRaised -= HandleSceneTransitionStarted;
            }

            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        /// <summary>
        /// Menerapkan volume tersimpan di awal supaya pengaturan pemain langsung berlaku sebelum slider disentuh.
        /// </summary>
        private void Start()
        {
            ApplySavedVolumes();
        }

        /// <summary>
        /// Menerapkan ulang volume bus saat slider Settings berubah.
        /// </summary>
        private void HandleSettingsChanged()
        {
            ApplySavedVolumes();
        }

        /// <summary>
        /// Meredam musik sementara saat transisi antar scene dimulai.
        /// </summary>
        private void HandleSceneTransitionStarted()
        {
            if (musicCrossfader != null)
            {
                musicCrossfader.FadeDuck(0f, transitionFadeOutSeconds);
            }
        }

        /// <summary>
        /// Mengembalikan volume musik dengan fade in setelah scene baru selesai dimuat.
        /// </summary>
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (musicCrossfader != null)
            {
                musicCrossfader.FadeDuck(1f, transitionFadeInSeconds);
            }
        }

        /// <summary>
        /// Membaca volume Musik dan SFX dari PlayerPrefs (sumber yang sama dengan SettingsScreen dan SaveService)
        /// lalu menerapkannya ke bus. Bus Ui mengikuti slider SFX.
        /// </summary>
        private void ApplySavedVolumes()
        {
            float musicVolume = PlayerPrefs.GetFloat(UI.SettingsScreen.MusicVolumeKey, 1f);
            float sfxVolume = PlayerPrefs.GetFloat(UI.SettingsScreen.SfxVolumeKey, 1f);
            SetBusVolume(AudioBus.Music, musicVolume);
            SetBusVolume(AudioBus.Sfx, sfxVolume);
            SetBusVolume(AudioBus.Ui, sfxVolume);
        }

        /// <summary>
        /// Mengembalikan pemutar yang klipnya sudah selesai ke pool (Unity tidak punya callback selesai).
        /// </summary>
        private void Update()
        {
            ReleaseFinishedVoices();
        }

        /// <summary>
        /// Mengatur volume satu bus (dipanggil saat slider Musik atau SFX berubah) dan menerapkannya
        /// ke suara yang sedang bunyi.
        /// </summary>
        /// <param name="bus">Bus yang diatur.</param>
        /// <param name="linearGain">Pengali volume linear (0 sampai 1).</param>
        public void SetBusVolume(AudioBus bus, float linearGain)
        {
            busVolumes.SetGain(bus, linearGain);
            if (bus == AudioBus.Music && musicCrossfader != null)
            {
                musicCrossfader.ApplyBusGain(busVolumes.GetGain(AudioBus.Music));
            }

            RefreshActiveVoiceVolumes();
        }

        /// <summary>
        /// Menghentikan semua suara efek yang sedang bunyi (tidak termasuk musik).
        /// </summary>
        public void StopAllVoices()
        {
            voicePool.StopAll();
        }

        /// <summary>
        /// Menangani permintaan putar: memutuskan boleh atau tidak, lalu memutar sebagai musik atau efek.
        /// </summary>
        /// <param name="request">Permintaan putar.</param>
        private void HandleAudioPlayRequested(AudioPlayRequest request)
        {
            AudioEventDefinition definition;
            AudioEventRuntimeState state;
            if (!TryResolveEvent(request.EventId, out definition, out state))
            {
                return;
            }

            if (!state.CanPlay(Time.realtimeSinceStartupAsDouble, definition.CooldownSeconds, definition.MaxInstances))
            {
                return;
            }

            if (definition.Bus == AudioBus.Music)
            {
                PlayMusic(definition, state, request);
                return;
            }

            PlaySoundEffect(definition, state, request);
        }

        /// <summary>
        /// Memutar event pada bus Sfx atau Ui lewat satu pemutar dari pool.
        /// </summary>
        /// <param name="definition">Event yang diputar.</param>
        /// <param name="state">State runtime event.</param>
        /// <param name="request">Permintaan putar.</param>
        private void PlaySoundEffect(AudioEventDefinition definition, AudioEventRuntimeState state, AudioPlayRequest request)
        {
            AudioVoiceSettings voiceSettings;
            if (!TryBuildVoiceSettings(definition, state, request, out voiceSettings))
            {
                return;
            }

            AudioVoice voice = AcquireVoice(definition.Priority);
            if (voice == null)
            {
                return;
            }

            voice.EventState = state;
            voice.Begin(voiceSettings, busVolumes.GetGain(definition.Bus));
            state.RegisterPlay(Time.realtimeSinceStartupAsDouble);
            BindHandle(request, voice, voice.Generation);
        }

        /// <summary>
        /// Memutar event pada bus Music lewat crossfade. Jeda acak tidak dipakai untuk musik.
        /// </summary>
        /// <param name="definition">Event musik.</param>
        /// <param name="state">State runtime event.</param>
        /// <param name="request">Permintaan putar.</param>
        private void PlayMusic(AudioEventDefinition definition, AudioEventRuntimeState state, AudioPlayRequest request)
        {
            AudioVoiceSettings voiceSettings;
            if (!TryBuildVoiceSettings(definition, state, request, out voiceSettings))
            {
                return;
            }

            if (musicCrossfader == null)
            {
                return;
            }

            voiceSettings.DelaySeconds = 0f;
            int generation = musicCrossfader.PlayMusic(voiceSettings, busVolumes.GetGain(AudioBus.Music));
            BindHandle(request, musicCrossfader, generation);
        }

        /// <summary>
        /// Mengikat handle milik pemanggil (jika ada) ke suara yang baru dimulai.
        /// </summary>
        /// <param name="request">Permintaan putar.</param>
        /// <param name="control">Pengendali suara.</param>
        /// <param name="generation">Nomor generasi suara.</param>
        private static void BindHandle(AudioPlayRequest request, IAudioVoiceControl control, int generation)
        {
            if (request.Handle != null)
            {
                request.Handle.Bind(control, generation);
            }
        }

        /// <summary>
        /// Menyusun parameter suara dari event: memilih klip, menghitung variasi volume dan pitch, jeda, dan posisi.
        /// </summary>
        /// <param name="definition">Event suara.</param>
        /// <param name="state">State runtime event.</param>
        /// <param name="request">Permintaan putar.</param>
        /// <param name="voiceSettings">Hasil parameter suara.</param>
        /// <returns>False jika tidak ada klip yang bisa diputar.</returns>
        private bool TryBuildVoiceSettings(
            AudioEventDefinition definition,
            AudioEventRuntimeState state,
            AudioPlayRequest request,
            out AudioVoiceSettings voiceSettings)
        {
            voiceSettings = new AudioVoiceSettings();
            int clipIndex = state.Selector.PickIndex(definition.Clips.Count, definition.SelectionMode, definition.NoImmediateRepeat);
            AudioClip clip = clipIndex >= 0 ? definition.Clips[clipIndex] : null;
            if (clip == null)
            {
                return false;
            }

            bool isSpatial = definition.SpatialMode == AudioSpatialMode.Spatial2D && request.HasPosition;
            float volumeDb = definition.VolumeDb + randomizer.NextSignedOffset(definition.VolumeRandomDb);

            voiceSettings.EventId = definition.Id;
            voiceSettings.Clip = clip;
            voiceSettings.Bus = definition.Bus;
            voiceSettings.Priority = definition.Priority;
            voiceSettings.BaseVolume = AudioDecibelConverter.ToLinear(volumeDb);
            voiceSettings.Pitch = Mathf.Max(MinimumPitchScale, definition.PitchScale + randomizer.NextSignedOffset(definition.PitchRandom));
            voiceSettings.Loop = definition.Loop;
            voiceSettings.SpatialBlend = isSpatial ? 1f : 0f;
            voiceSettings.MinDistance = definition.SpatialMinDistance;
            voiceSettings.MaxDistance = definition.SpatialMaxDistance;
            voiceSettings.Position = isSpatial ? new Vector3(request.Position.x, request.Position.y, listenerPlaneZ) : Vector3.zero;
            voiceSettings.DelaySeconds = randomizer.NextRange(definition.RandomDelayMinSeconds, definition.RandomDelayMaxSeconds) + request.ExtraDelaySeconds;
            voiceSettings.FadeInSeconds = definition.FadeInSeconds;
            voiceSettings.DefaultFadeOutSeconds = definition.FadeOutSeconds;
            voiceSettings.IgnoreListenerPause = definition.IgnoreListenerPause;
            return true;
        }

        /// <summary>
        /// Mengambil pemutar dari pool. Jika penuh, memotong suara berprioritas lebih rendah.
        /// </summary>
        /// <param name="priority">Prioritas suara baru.</param>
        /// <returns>Pemutar, atau null jika penuh dan tidak ada suara yang boleh dipotong.</returns>
        private AudioVoice AcquireVoice(int priority)
        {
            AudioVoice voice = voicePool.Acquire();
            if (voice != null)
            {
                return voice;
            }

            AudioVoice victim = voicePool.FindLowestPriorityBelow(priority);
            if (victim == null)
            {
                return null;
            }

            victim.Stop(victim.Generation);
            return voicePool.Acquire();
        }

        /// <summary>
        /// Mencari event berdasarkan ID dan memberi peringatan jika tidak ditemukan.
        /// </summary>
        /// <param name="eventId">ID event.</param>
        /// <param name="definition">Event yang ditemukan.</param>
        /// <param name="state">State runtime event.</param>
        /// <returns>True jika event ditemukan.</returns>
        private bool TryResolveEvent(string eventId, out AudioEventDefinition definition, out AudioEventRuntimeState state)
        {
            state = null;
            if (!string.IsNullOrEmpty(eventId) && eventLookup.TryGetValue(eventId, out definition))
            {
                return eventStates.TryGetValue(eventId, out state);
            }

            definition = null;
            Debug.LogWarning("[AudioEventPlayer] Event suara tidak ditemukan di library: '" + eventId + "'", this);
            return false;
        }

        /// <summary>
        /// Membangun kamus event dan state runtime dari library; event yang tidak valid dilewati dengan peringatan.
        /// </summary>
        private void BuildEventTables()
        {
            if (library == null)
            {
                Debug.LogError("[AudioEventPlayer] AudioLibrary belum diisi.", this);
                return;
            }

            foreach (KeyValuePair<string, AudioEventDefinition> pair in library.BuildLookup())
            {
                if (!pair.Value.IsValidEvent())
                {
                    Debug.LogWarning("[AudioEventPlayer] Event '" + pair.Key + "' dilewati karena tidak punya klip.", this);
                    continue;
                }

                eventLookup.Add(pair.Key, pair.Value);
                eventStates.Add(pair.Key, new AudioEventRuntimeState(new AudioClipSelector(randomizer)));
            }
        }

        /// <summary>
        /// Mengembalikan semua pemutar yang sudah selesai ke pool. Iterasi dari belakang karena pool menghapus saat berhenti.
        /// </summary>
        private void ReleaseFinishedVoices()
        {
            IReadOnlyList<AudioVoice> activeVoices = voicePool.ActiveVoices;
            for (int index = activeVoices.Count - 1; index >= 0; index--)
            {
                AudioVoice voice = activeVoices[index];
                if (voice.HasFinished())
                {
                    voice.Stop(voice.Generation);
                }
            }
        }

        /// <summary>
        /// Menerapkan pengali bus terbaru ke semua suara yang sedang bunyi.
        /// </summary>
        private void RefreshActiveVoiceVolumes()
        {
            IReadOnlyList<AudioVoice> activeVoices = voicePool.ActiveVoices;
            for (int index = 0; index < activeVoices.Count; index++)
            {
                AudioVoice voice = activeVoices[index];
                voice.ApplyBusGain(busVolumes.GetGain(voice.Bus));
            }
        }

        /// <summary>
        /// Dipanggil pemutar saat berhenti: mencatat berhenti pada event lalu mengembalikan pemutar ke pool.
        /// </summary>
        /// <param name="voice">Pemutar yang berhenti.</param>
        private void HandleVoiceReleased(AudioVoice voice)
        {
            if (voice.EventState != null)
            {
                voice.EventState.RegisterStop();
                voice.EventState = null;
            }

            voicePool.Release(voice);
        }
    }
}
