using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Memutar musik latar dengan crossfade memakai dua AudioSource terdedikasi:
    /// satu mengecil, satu membesar. Update hanya aktif selama ada fade berjalan.
    /// </summary>
    public sealed class MusicCrossfader : MonoBehaviour, IAudioVoiceControl
    {
        /// <summary>Jumlah channel musik (satu aktif, satu untuk lagu yang sedang memudar).</summary>
        private const int ChannelCount = 2;

        /// <summary>State satu channel musik.</summary>
        private sealed class MusicChannel
        {
            /// <summary>AudioSource channel ini.</summary>
            public AudioSource Source;

            /// <summary>Parameter lagu yang sedang diputar di channel ini.</summary>
            public AudioVoiceSettings Settings;

            /// <summary>True jika channel sedang dipakai (memutar atau memudar).</summary>
            public bool IsActive;

            /// <summary>Pengali volume dari fade (0 sampai 1).</summary>
            public float Gain;

            /// <summary>Target pengali fade.</summary>
            public float TargetGain;

            /// <summary>Kecepatan perubahan pengali fade (per detik).</summary>
            public float GainPerSecond;
        }

        /// <summary>Kedua channel musik.</summary>
        private readonly MusicChannel[] channels = new MusicChannel[ChannelCount];

        /// <summary>Indeks channel yang memutar lagu aktif; -1 jika tidak ada lagu aktif.</summary>
        private int activeChannelIndex = -1;

        /// <summary>Pengali volume bus Musik (slider) yang sedang berlaku.</summary>
        private float busGain = 1f;

        /// <summary>Pengali volume sementara saat transisi scene (1 = normal, 0 = hening).</summary>
        private float duckGain = 1f;

        /// <summary>Target pengali volume ducking.</summary>
        private float duckTargetGain = 1f;

        /// <summary>Kecepatan perubahan ducking (per detik).</summary>
        private float duckGainPerSecond;

        /// <summary>Nomor generasi lagu; naik setiap lagu baru agar handle lama tidak mengendalikan lagu baru.</summary>
        public int Generation { get; private set; }

        /// <summary>
        /// Membuat kedua AudioSource musik.
        /// </summary>
        private void Awake()
        {
            for (int index = 0; index < ChannelCount; index++)
            {
                channels[index] = CreateChannel(index);
            }

            enabled = false;
        }

        /// <summary>
        /// Menggerakkan fade kedua channel.
        /// </summary>
        private void Update()
        {
            for (int index = 0; index < ChannelCount; index++)
            {
                TickChannel(channels[index]);
            }

            TickDuck();
            enabled = HasRunningFade();
        }

        /// <summary>
        /// Memulai lagu baru dengan crossfade. Jika lagu yang sama sedang aktif, tidak melakukan apa-apa.
        /// </summary>
        /// <param name="newSettings">Parameter lagu (fade in dan fade out bawaan dipakai sebagai durasi crossfade).</param>
        /// <param name="newBusGain">Pengali volume bus Musik saat ini.</param>
        /// <returns>Nomor generasi lagu aktif, untuk diikat ke <see cref="AudioHandle"/>.</returns>
        public int PlayMusic(AudioVoiceSettings newSettings, float newBusGain)
        {
            busGain = newBusGain;
            if (IsActiveEvent(newSettings.EventId))
            {
                return Generation;
            }

            FadeOutActiveChannel();
            MusicChannel incoming = channels[FindFreeChannelIndex()];
            StartChannel(incoming, newSettings);
            activeChannelIndex = System.Array.IndexOf(channels, incoming);
            Generation++;
            return Generation;
        }

        /// <summary>
        /// Memudarkan lagu aktif lalu menghentikannya.
        /// </summary>
        /// <param name="fadeSeconds">Durasi pudar (detik); negatif memakai fade out bawaan event.</param>
        public void StopMusic(float fadeSeconds)
        {
            if (activeChannelIndex < 0)
            {
                return;
            }

            FadeChannelOut(channels[activeChannelIndex], fadeSeconds);
            activeChannelIndex = -1;
        }

        /// <summary>
        /// Memperbarui pengali volume bus Musik saat slider berubah.
        /// </summary>
        /// <param name="newBusGain">Pengali volume baru (0 sampai 1).</param>
        public void ApplyBusGain(float newBusGain)
        {
            busGain = newBusGain;
            ApplyAllVolumes();
        }

        /// <summary>
        /// Meredam atau mengembalikan volume musik sementara dengan fade mulus (dipakai saat transisi scene).
        /// </summary>
        /// <param name="targetGain">Target pengali volume (0 = hening, 1 = normal).</param>
        /// <param name="fadeSeconds">Durasi fade dalam detik (unscaled).</param>
        public void FadeDuck(float targetGain, float fadeSeconds)
        {
            duckTargetGain = Mathf.Clamp01(targetGain);
            if (fadeSeconds <= 0f)
            {
                duckGain = duckTargetGain;
                duckGainPerSecond = 0f;
                ApplyAllVolumes();
                enabled = HasRunningFade();
                return;
            }

            duckGainPerSecond = Mathf.Abs(duckTargetGain - duckGain) / fadeSeconds;
            enabled = true;
        }

        /// <summary>
        /// Menyatakan apakah lagu dengan generation ini masih aktif.
        /// </summary>
        /// <param name="generation">Nomor generasi dari handle.</param>
        /// <returns>True jika lagu masih aktif.</returns>
        public bool IsPlaying(int generation)
        {
            return generation == Generation && activeChannelIndex >= 0 && channels[activeChannelIndex].IsActive;
        }

        /// <summary>
        /// Menghentikan lagu dengan generation ini seketika. Diabaikan jika generation usang.
        /// </summary>
        /// <param name="generation">Nomor generasi dari handle.</param>
        public void Stop(int generation)
        {
            if (generation != Generation || activeChannelIndex < 0)
            {
                return;
            }

            StopChannel(channels[activeChannelIndex]);
            activeChannelIndex = -1;
        }

        /// <summary>
        /// Memudarkan lagu dengan generation ini. Diabaikan jika generation usang.
        /// </summary>
        /// <param name="generation">Nomor generasi dari handle.</param>
        /// <param name="fadeSeconds">Durasi pudar (detik); negatif memakai fade out bawaan event.</param>
        public void FadeOut(int generation, float fadeSeconds)
        {
            if (generation == Generation)
            {
                StopMusic(fadeSeconds);
            }
        }

        /// <summary>
        /// Membuat satu channel beserta AudioSource-nya.
        /// </summary>
        /// <param name="index">Nomor channel (untuk nama GameObject).</param>
        /// <returns>Channel baru.</returns>
        private MusicChannel CreateChannel(int index)
        {
            GameObject channelObject = new GameObject("MusicChannel" + index);
            channelObject.transform.SetParent(transform, false);
            AudioSource source = channelObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            MusicChannel channel = new MusicChannel();
            channel.Source = source;
            return channel;
        }

        /// <summary>
        /// Menyatakan apakah event musik tertentu sedang menjadi lagu aktif.
        /// </summary>
        /// <param name="eventId">ID event musik.</param>
        /// <returns>True jika lagu itu sedang aktif dan tidak sedang dipudarkan.</returns>
        private bool IsActiveEvent(string eventId)
        {
            if (activeChannelIndex < 0)
            {
                return false;
            }

            MusicChannel channel = channels[activeChannelIndex];
            return channel.IsActive && channel.TargetGain > 0f && channel.Settings.EventId == eventId;
        }

        /// <summary>
        /// Memudarkan lagu yang sedang aktif (jika ada) sebagai bagian crossfade.
        /// </summary>
        private void FadeOutActiveChannel()
        {
            if (activeChannelIndex >= 0)
            {
                FadeChannelOut(channels[activeChannelIndex], AudioHandle.UseEventFadeOut);
            }
        }

        /// <summary>
        /// Mencari channel yang bebas. Jika keduanya terpakai, channel dengan volume terendah dipotong seketika.
        /// </summary>
        /// <returns>Indeks channel yang bebas dipakai.</returns>
        private int FindFreeChannelIndex()
        {
            for (int index = 0; index < ChannelCount; index++)
            {
                if (!channels[index].IsActive)
                {
                    return index;
                }
            }

            int quietestIndex = channels[0].Gain <= channels[1].Gain ? 0 : 1;
            StopChannel(channels[quietestIndex]);
            return quietestIndex;
        }

        /// <summary>
        /// Memutar lagu pada sebuah channel dengan fade in.
        /// </summary>
        /// <param name="channel">Channel tujuan.</param>
        /// <param name="newSettings">Parameter lagu.</param>
        private void StartChannel(MusicChannel channel, AudioVoiceSettings newSettings)
        {
            channel.Settings = newSettings;
            channel.IsActive = true;
            channel.TargetGain = 1f;
            channel.Gain = newSettings.FadeInSeconds > 0f ? 0f : 1f;
            channel.GainPerSecond = newSettings.FadeInSeconds > 0f ? 1f / newSettings.FadeInSeconds : 0f;

            channel.Source.clip = newSettings.Clip;
            channel.Source.pitch = newSettings.Pitch;
            channel.Source.loop = newSettings.Loop;
            channel.Source.ignoreListenerPause = newSettings.IgnoreListenerPause;
            ApplyVolume(channel);
            channel.Source.Play();
            enabled = HasRunningFade();
        }

        /// <summary>
        /// Memudarkan sebuah channel menuju hening lalu menghentikannya. Durasi nol langsung memotong.
        /// </summary>
        /// <param name="channel">Channel yang dipudarkan.</param>
        /// <param name="fadeSeconds">Durasi pudar (detik); negatif memakai fade out bawaan lagu di channel itu.</param>
        private void FadeChannelOut(MusicChannel channel, float fadeSeconds)
        {
            float resolvedSeconds = fadeSeconds < 0f ? channel.Settings.DefaultFadeOutSeconds : fadeSeconds;
            if (resolvedSeconds <= 0f)
            {
                StopChannel(channel);
                return;
            }

            channel.TargetGain = 0f;
            channel.GainPerSecond = Mathf.Max(channel.Gain, 0.0001f) / resolvedSeconds;
            enabled = true;
        }

        /// <summary>
        /// Menggerakkan fade satu channel dan menghentikannya saat sudah hening.
        /// </summary>
        /// <param name="channel">Channel yang diperbarui.</param>
        private void TickChannel(MusicChannel channel)
        {
            if (!channel.IsActive || Mathf.Approximately(channel.Gain, channel.TargetGain))
            {
                return;
            }

            float deltaSeconds = channel.Settings.IgnoreListenerPause ? Time.unscaledDeltaTime : Time.deltaTime;
            channel.Gain = Mathf.MoveTowards(channel.Gain, channel.TargetGain, channel.GainPerSecond * deltaSeconds);
            ApplyVolume(channel);

            if (channel.TargetGain <= 0f && channel.Gain <= 0f)
            {
                StopChannel(channel);
            }
        }

        /// <summary>
        /// Menyatakan apakah masih ada channel dengan fade yang belum selesai.
        /// </summary>
        /// <returns>True jika Update masih diperlukan.</returns>
        private bool HasRunningFade()
        {
            if (!Mathf.Approximately(duckGain, duckTargetGain))
            {
                return true;
            }

            for (int index = 0; index < ChannelCount; index++)
            {
                MusicChannel channel = channels[index];
                if (channel.IsActive && !Mathf.Approximately(channel.Gain, channel.TargetGain))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Menggerakkan fade ducking transisi menggunakan unscaledDeltaTime.
        /// </summary>
        private void TickDuck()
        {
            if (Mathf.Approximately(duckGain, duckTargetGain))
            {
                return;
            }

            duckGain = Mathf.MoveTowards(duckGain, duckTargetGain, duckGainPerSecond * Time.unscaledDeltaTime);
            ApplyAllVolumes();
        }

        /// <summary>
        /// Memperbarui volume semua channel musik.
        /// </summary>
        private void ApplyAllVolumes()
        {
            for (int index = 0; index < ChannelCount; index++)
            {
                ApplyVolume(channels[index]);
            }
        }

        /// <summary>
        /// Menghentikan sebuah channel seketika dan mengosongkannya.
        /// </summary>
        /// <param name="channel">Channel yang dihentikan.</param>
        private void StopChannel(MusicChannel channel)
        {
            channel.Source.Stop();
            channel.Source.clip = null;
            channel.IsActive = false;
            channel.Gain = 0f;
            channel.TargetGain = 0f;
        }

        /// <summary>
        /// Menghitung volume akhir channel dari volume dasar, fade, dan pengali bus.
        /// </summary>
        /// <param name="channel">Channel yang diperbarui.</param>
        private void ApplyVolume(MusicChannel channel)
        {
            channel.Source.volume = Mathf.Clamp01(channel.Settings.BaseVolume * channel.Gain * busGain * duckGain);
        }
    }
}
