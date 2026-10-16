using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Parameter lengkap untuk memulai satu suara pada <see cref="AudioVoice"/> atau <see cref="MusicCrossfader"/>.
    /// Dibuat oleh <see cref="AudioEventPlayer"/> dari event suara dan permintaan putar; berupa struct agar tanpa alokasi.
    /// </summary>
    public struct AudioVoiceSettings
    {
        /// <summary>ID event asal suara (dipakai musik untuk mengenali lagu yang sama).</summary>
        public string EventId { get; set; }

        /// <summary>Klip yang diputar.</summary>
        public AudioClip Clip { get; set; }

        /// <summary>Bus audio suara; menentukan pengali volume dari slider.</summary>
        public AudioBus Bus { get; set; }

        /// <summary>Prioritas suara (0 sampai 100) untuk pemotongan saat pemutar penuh.</summary>
        public int Priority { get; set; }

        /// <summary>Volume linear sebelum pengali bus dan fade (0 sampai 1).</summary>
        public float BaseVolume { get; set; }

        /// <summary>Skala pitch.</summary>
        public float Pitch { get; set; }

        /// <summary>True jika suara berulang sampai dihentikan.</summary>
        public bool Loop { get; set; }

        /// <summary>Spatial blend AudioSource: 0 = datar, 1 = berposisi.</summary>
        public float SpatialBlend { get; set; }

        /// <summary>Jarak mulai redaman (unit) untuk suara berposisi.</summary>
        public float MinDistance { get; set; }

        /// <summary>Jarak maksimum terdengar (unit) untuk suara berposisi.</summary>
        public float MaxDistance { get; set; }

        /// <summary>Posisi dunia pemutar suara berposisi.</summary>
        public Vector3 Position { get; set; }

        /// <summary>Jeda sebelum suara mulai (detik).</summary>
        public float DelaySeconds { get; set; }

        /// <summary>Durasi naik volume saat mulai (detik).</summary>
        public float FadeInSeconds { get; set; }

        /// <summary>Durasi turun volume bawaan saat dipudarkan (detik).</summary>
        public float DefaultFadeOutSeconds { get; set; }

        /// <summary>True jika suara tidak ikut berhenti saat AudioListener.pause aktif.</summary>
        public bool IgnoreListenerPause { get; set; }
    }
}
