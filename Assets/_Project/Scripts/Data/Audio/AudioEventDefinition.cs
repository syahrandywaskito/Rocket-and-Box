using System.Collections.Generic;
using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Cetak biru data satu event suara (padanan <c>AudioEvent</c> di EchoForge Godot).
    /// Read-only saat runtime: state yang berubah (urutan klip, cooldown, jumlah instance)
    /// disimpan di Core (<c>AudioEventRuntimeState</c>), bukan di asset ini.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectRocket/Audio/Audio Event", fileName = "AudioEvent_New")]
    public sealed class AudioEventDefinition : ScriptableObject
    {
        [Header("Identity")]

        /// <summary>ID unik event. Dipakai pemanggil untuk meminta suara ini.</summary>
        [SerializeField] private string id;

        /// <summary>Nama tampilan untuk daftar di Inspector.</summary>
        [SerializeField] private string displayName;

        /// <summary>Catatan bebas untuk sound designer.</summary>
        [SerializeField, TextArea] private string description;

        [Header("Clips")]

        /// <summary>Daftar klip yang bisa dipilih untuk event ini.</summary>
        [SerializeField] private AudioClip[] clips;

        /// <summary>Cara memilih klip: acak atau berurutan.</summary>
        [SerializeField] private AudioSelectionMode selectionMode = AudioSelectionMode.Random;

        /// <summary>Jika true, mode acak tidak memilih klip yang sama dua kali berturut-turut.</summary>
        [SerializeField] private bool noImmediateRepeat = true;

        [Header("Routing")]

        /// <summary>Bus audio. Menentukan slider volume yang berlaku dan apakah diputar sebagai musik.</summary>
        [SerializeField] private AudioBus bus = AudioBus.Sfx;

        /// <summary>Mode posisi suara (datar atau berposisi 2D).</summary>
        [SerializeField] private AudioSpatialMode spatialMode = AudioSpatialMode.NonSpatial;

        /// <summary>Jarak (unit) di mana redaman mulai berlaku pada suara Spatial2D.</summary>
        [Tooltip("Jarak (unit) di mana redaman mulai. Hanya untuk Spatial2D.")]
        [SerializeField, Min(0f)] private float spatialMinDistance = 1f;

        /// <summary>Jarak (unit) di mana suara Spatial2D tidak terdengar lagi.</summary>
        [Tooltip("Jarak (unit) di mana suara tidak terdengar. Hanya untuk Spatial2D.")]
        [SerializeField, Min(0.01f)] private float spatialMaxDistance = 40f;

        /// <summary>
        /// Jika true, suara tetap bunyi dan jalan saat game di-pause (AudioListener.pause).
        /// Aktifkan untuk suara UI di Pause Menu.
        /// </summary>
        [Tooltip("Aktifkan untuk suara UI yang harus bunyi saat game di-pause.")]
        [SerializeField] private bool ignoreListenerPause;

        [Header("Volume")]

        /// <summary>
        /// Volume dasar dalam desibel. Maksimum 0 dB karena AudioSource.volume tidak bisa melebihi 1
        /// (perbedaan dari Godot yang mengizinkan hingga +24 dB).
        /// </summary>
        [SerializeField, Range(-80f, 0f)] private float volumeDb = 0f;

        /// <summary>Variasi acak volume (plus minus, dB) agar suara tidak monoton.</summary>
        [SerializeField, Range(0f, 24f)] private float volumeRandomDb = 0f;

        [Header("Pitch")]

        /// <summary>Skala pitch dasar (1 = normal).</summary>
        [SerializeField, Range(0.01f, 4f)] private float pitchScale = 1f;

        /// <summary>Variasi acak pitch (plus minus).</summary>
        [SerializeField, Range(0f, 1f)] private float pitchRandom = 0f;

        [Header("Playback")]

        /// <summary>Jika true, suara berulang sampai dihentikan lewat handle.</summary>
        [SerializeField] private bool loop;

        /// <summary>Jeda minimum antar pemutaran event ini (detik). 0 = tanpa cooldown.</summary>
        [SerializeField, Range(0f, 10f)] private float cooldownSeconds = 0f;

        /// <summary>Batas instance event ini yang boleh bunyi bersamaan.</summary>
        [SerializeField, Range(1, 128)] private int maxInstances = 8;

        /// <summary>
        /// Prioritas 0 sampai 100 (lebih besar = lebih penting). Dipakai saat semua pemutar penuh:
        /// suara berprioritas lebih rendah dapat dipotong.
        /// </summary>
        [SerializeField, Range(0, 100)] private int priority = 50;

        /// <summary>Batas bawah jeda acak sebelum suara mulai (detik).</summary>
        [SerializeField, Range(0f, 5f)] private float randomDelayMinSeconds = 0f;

        /// <summary>Batas atas jeda acak sebelum suara mulai (detik).</summary>
        [SerializeField, Range(0f, 5f)] private float randomDelayMaxSeconds = 0f;

        [Header("Fades")]

        /// <summary>Durasi naik volume saat suara mulai (detik). Untuk musik: durasi crossfade masuk.</summary>
        [SerializeField, Range(0f, 10f)] private float fadeInSeconds = 0f;

        /// <summary>Durasi turun volume bawaan saat dipudarkan (detik). Untuk musik: durasi crossfade keluar.</summary>
        [SerializeField, Range(0f, 10f)] private float fadeOutSeconds = 0f;

        /// <summary>ID unik event.</summary>
        public string Id => id;

        /// <summary>Nama tampilan event.</summary>
        public string DisplayName => displayName;

        /// <summary>Daftar klip (read-only).</summary>
        public IReadOnlyList<AudioClip> Clips => clips;

        /// <summary>Cara memilih klip.</summary>
        public AudioSelectionMode SelectionMode => selectionMode;

        /// <summary>True jika klip acak tidak boleh sama dua kali berturut-turut.</summary>
        public bool NoImmediateRepeat => noImmediateRepeat;

        /// <summary>Bus audio event ini.</summary>
        public AudioBus Bus => bus;

        /// <summary>Mode posisi suara.</summary>
        public AudioSpatialMode SpatialMode => spatialMode;

        /// <summary>Jarak mulai redaman (unit) untuk Spatial2D.</summary>
        public float SpatialMinDistance => spatialMinDistance;

        /// <summary>Jarak maksimum terdengar (unit) untuk Spatial2D.</summary>
        public float SpatialMaxDistance => spatialMaxDistance;

        /// <summary>True jika suara tetap bunyi saat game di-pause.</summary>
        public bool IgnoreListenerPause => ignoreListenerPause;

        /// <summary>Volume dasar (dB).</summary>
        public float VolumeDb => volumeDb;

        /// <summary>Variasi acak volume (dB).</summary>
        public float VolumeRandomDb => volumeRandomDb;

        /// <summary>Skala pitch dasar.</summary>
        public float PitchScale => pitchScale;

        /// <summary>Variasi acak pitch.</summary>
        public float PitchRandom => pitchRandom;

        /// <summary>True jika suara berulang.</summary>
        public bool Loop => loop;

        /// <summary>Cooldown antar pemutaran (detik).</summary>
        public float CooldownSeconds => cooldownSeconds;

        /// <summary>Batas instance bersamaan.</summary>
        public int MaxInstances => maxInstances;

        /// <summary>Prioritas suara (0 sampai 100).</summary>
        public int Priority => priority;

        /// <summary>Batas bawah jeda acak (detik).</summary>
        public float RandomDelayMinSeconds => randomDelayMinSeconds;

        /// <summary>Batas atas jeda acak (detik).</summary>
        public float RandomDelayMaxSeconds => randomDelayMaxSeconds;

        /// <summary>Durasi fade in (detik).</summary>
        public float FadeInSeconds => fadeInSeconds;

        /// <summary>Durasi fade out bawaan (detik).</summary>
        public float FadeOutSeconds => fadeOutSeconds;

        /// <summary>
        /// Menyatakan apakah event siap diputar: punya ID dan minimal satu klip yang terisi.
        /// </summary>
        /// <returns>True jika event valid.</returns>
        public bool IsValidEvent()
        {
            if (string.IsNullOrEmpty(id) || clips == null)
            {
                return false;
            }

            for (int index = 0; index < clips.Length; index++)
            {
                if (clips[index] != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Menjaga batas atas jeda acak tidak lebih kecil dari batas bawah saat nilai diubah di Inspector.
        /// </summary>
        private void OnValidate()
        {
            if (randomDelayMaxSeconds < randomDelayMinSeconds)
            {
                randomDelayMaxSeconds = randomDelayMinSeconds;
            }

            if (spatialMaxDistance < spatialMinDistance)
            {
                spatialMaxDistance = spatialMinDistance;
            }
        }
    }
}
