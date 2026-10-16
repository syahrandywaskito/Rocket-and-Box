using System;
using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Satu pemutar suara yang dipakai ulang dari pool (padanan player di <c>AudioPlayerPool</c> Godot).
    /// Mengurus jeda awal, fade in, fade out, dan melaporkan diri ke pool saat berhenti.
    /// Komponen ini hanya aktif (Update berjalan) ketika sedang menunda atau memudar.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioVoice : MonoBehaviour, IAudioVoiceControl
    {
        /// <summary>Tahap hidup sebuah suara.</summary>
        private enum VoiceState
        {
            /// <summary>Menganggur di pool.</summary>
            Idle,

            /// <summary>Menunggu jeda sebelum mulai.</summary>
            Delaying,

            /// <summary>Sedang diputar.</summary>
            Playing,

            /// <summary>Sedang memudar menuju berhenti.</summary>
            FadingOut
        }

        /// <summary>AudioSource yang memutar klip.</summary>
        private AudioSource audioSource;

        /// <summary>Dipanggil saat suara berhenti agar pool mengembalikan pemutar ini.</summary>
        private Action<AudioVoice> releaseCallback;

        /// <summary>Tahap hidup saat ini.</summary>
        private VoiceState state = VoiceState.Idle;

        /// <summary>Parameter suara yang sedang diputar.</summary>
        private AudioVoiceSettings settings;

        /// <summary>Sisa jeda sebelum mulai (detik).</summary>
        private float delayRemainingSeconds;

        /// <summary>Pengali volume dari fade saat ini (0 sampai 1).</summary>
        private float fadeGain = 1f;

        /// <summary>Target pengali fade (1 saat fade in, 0 saat fade out).</summary>
        private float fadeTargetGain = 1f;

        /// <summary>Kecepatan perubahan pengali fade (per detik).</summary>
        private float fadeGainPerSecond;

        /// <summary>Pengali volume bus (slider) yang sedang berlaku.</summary>
        private float busGain = 1f;

        /// <summary>Nomor generasi; naik setiap suara baru agar handle lama tidak mengendalikan suara baru.</summary>
        public int Generation { get; private set; }

        /// <summary>Prioritas suara yang sedang diputar.</summary>
        public int Priority => settings.Priority;

        /// <summary>Bus suara yang sedang diputar.</summary>
        public AudioBus Bus => settings.Bus;

        /// <summary>State runtime event asal suara; dipakai untuk mencatat berhenti.</summary>
        public AudioEventRuntimeState EventState { get; set; }

        /// <summary>
        /// Menyiapkan pemutar setelah dibuat oleh pool.
        /// </summary>
        /// <param name="newReleaseCallback">Dipanggil saat suara berhenti.</param>
        public void Initialize(Action<AudioVoice> newReleaseCallback)
        {
            releaseCallback = newReleaseCallback;
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            enabled = false;
        }

        /// <summary>
        /// Memulai suara baru pada pemutar ini.
        /// </summary>
        /// <param name="newSettings">Parameter suara.</param>
        /// <param name="newBusGain">Pengali volume bus saat ini.</param>
        public void Begin(AudioVoiceSettings newSettings, float newBusGain)
        {
            settings = newSettings;
            busGain = newBusGain;
            Generation++;
            ConfigureSource();
            StartFade(newSettings.FadeInSeconds);

            if (newSettings.DelaySeconds > 0f)
            {
                BeginDelay(newSettings.DelaySeconds);
                return;
            }

            StartPlayback();
        }

        /// <summary>
        /// Menyatakan apakah suara dengan generation ini masih berjalan (menunda, memutar, atau memudar).
        /// </summary>
        /// <param name="generation">Nomor generasi dari handle.</param>
        /// <returns>True jika masih berjalan.</returns>
        public bool IsPlaying(int generation)
        {
            return generation == Generation && state != VoiceState.Idle;
        }

        /// <summary>
        /// Menghentikan suara seketika dan mengembalikan pemutar ke pool. Diabaikan jika generation usang.
        /// </summary>
        /// <param name="generation">Nomor generasi dari handle.</param>
        public void Stop(int generation)
        {
            if (state == VoiceState.Idle || generation != Generation)
            {
                return;
            }

            StopPlayback();
        }

        /// <summary>
        /// Memudarkan suara lalu menghentikannya. Diabaikan jika generation usang.
        /// </summary>
        /// <param name="generation">Nomor generasi dari handle.</param>
        /// <param name="fadeSeconds">Durasi pudar (detik); negatif memakai fade out bawaan event.</param>
        public void FadeOut(int generation, float fadeSeconds)
        {
            if (state == VoiceState.Idle || generation != Generation)
            {
                return;
            }

            float resolvedSeconds = fadeSeconds < 0f ? settings.DefaultFadeOutSeconds : fadeSeconds;
            if (resolvedSeconds <= 0f || state == VoiceState.Delaying)
            {
                StopPlayback();
                return;
            }

            state = VoiceState.FadingOut;
            fadeTargetGain = 0f;
            fadeGainPerSecond = Mathf.Max(fadeGain, 0.0001f) / resolvedSeconds;
            enabled = true;
        }

        /// <summary>
        /// Menyatakan apakah klip sudah selesai diputar dan pemutar siap dikembalikan ke pool.
        /// Tidak dianggap selesai saat game di-pause (kecuali suara yang mengabaikan pause).
        /// </summary>
        /// <returns>True jika sudah selesai.</returns>
        public bool HasFinished()
        {
            if (state == VoiceState.Idle || state == VoiceState.Delaying)
            {
                return false;
            }

            bool isHeldByListenerPause = AudioListener.pause && !settings.IgnoreListenerPause;
            return !isHeldByListenerPause && !audioSource.isPlaying;
        }

        /// <summary>
        /// Memperbarui pengali volume bus saat slider berubah.
        /// </summary>
        /// <param name="newBusGain">Pengali volume bus baru (0 sampai 1).</param>
        public void ApplyBusGain(float newBusGain)
        {
            busGain = newBusGain;
            ApplyVolume();
        }

        /// <summary>
        /// Menjalankan jeda awal dan fade. Hanya aktif saat dibutuhkan.
        /// </summary>
        private void Update()
        {
            float deltaSeconds = settings.IgnoreListenerPause ? Time.unscaledDeltaTime : Time.deltaTime;
            if (state == VoiceState.Delaying)
            {
                TickDelay(deltaSeconds);
                return;
            }

            TickFade(deltaSeconds);
        }

        /// <summary>
        /// Menerapkan parameter suara ke AudioSource.
        /// </summary>
        private void ConfigureSource()
        {
            transform.position = settings.Position;
            audioSource.clip = settings.Clip;
            audioSource.pitch = settings.Pitch;
            audioSource.loop = settings.Loop;
            audioSource.spatialBlend = settings.SpatialBlend;
            audioSource.minDistance = settings.MinDistance;
            audioSource.maxDistance = settings.MaxDistance;
            audioSource.ignoreListenerPause = settings.IgnoreListenerPause;
        }

        /// <summary>
        /// Menyiapkan fade in. Durasi nol atau kurang berarti suara langsung penuh.
        /// </summary>
        /// <param name="fadeInSeconds">Durasi fade in (detik).</param>
        private void StartFade(float fadeInSeconds)
        {
            fadeTargetGain = 1f;
            if (fadeInSeconds <= 0f)
            {
                fadeGain = 1f;
                fadeGainPerSecond = 0f;
                return;
            }

            fadeGain = 0f;
            fadeGainPerSecond = 1f / fadeInSeconds;
        }

        /// <summary>
        /// Memasuki tahap menunggu jeda sebelum mulai.
        /// </summary>
        /// <param name="delaySeconds">Lama jeda (detik).</param>
        private void BeginDelay(float delaySeconds)
        {
            state = VoiceState.Delaying;
            delayRemainingSeconds = delaySeconds;
            ApplyVolume();
            enabled = true;
        }

        /// <summary>
        /// Memutar klip dan menentukan apakah Update masih diperlukan untuk fade in.
        /// </summary>
        private void StartPlayback()
        {
            state = VoiceState.Playing;
            ApplyVolume();
            audioSource.Play();
            enabled = fadeGain < fadeTargetGain;
        }

        /// <summary>
        /// Mengurangi sisa jeda dan memulai pemutaran saat jeda habis.
        /// </summary>
        /// <param name="deltaSeconds">Waktu yang berlalu (detik).</param>
        private void TickDelay(float deltaSeconds)
        {
            delayRemainingSeconds -= deltaSeconds;
            if (delayRemainingSeconds <= 0f)
            {
                StartPlayback();
            }
        }

        /// <summary>
        /// Menggerakkan pengali fade menuju target dan menyelesaikan fade in atau fade out.
        /// </summary>
        /// <param name="deltaSeconds">Waktu yang berlalu (detik).</param>
        private void TickFade(float deltaSeconds)
        {
            fadeGain = Mathf.MoveTowards(fadeGain, fadeTargetGain, fadeGainPerSecond * deltaSeconds);
            ApplyVolume();

            if (state == VoiceState.FadingOut && fadeGain <= 0f)
            {
                StopPlayback();
                return;
            }

            if (state == VoiceState.Playing && fadeGain >= fadeTargetGain)
            {
                enabled = false;
            }
        }

        /// <summary>
        /// Menghitung volume akhir dari volume dasar, fade, dan pengali bus.
        /// </summary>
        private void ApplyVolume()
        {
            audioSource.volume = Mathf.Clamp01(settings.BaseVolume * fadeGain * busGain);
        }

        /// <summary>
        /// Menghentikan AudioSource, mereset state, lalu memberi tahu pool agar pemutar dikembalikan.
        /// </summary>
        private void StopPlayback()
        {
            audioSource.Stop();
            audioSource.clip = null;
            state = VoiceState.Idle;
            enabled = false;

            if (releaseCallback != null)
            {
                releaseCallback(this);
            }
        }
    }
}
