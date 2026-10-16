using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Komponen untuk memicu suara tanpa menulis skrip (padanan <c>AudioTrigger</c> di EchoForge Godot).
    /// Memutar saat Start, atau dipanggil dari UnityEvent/animasi lewat <see cref="Play"/>.
    /// Mengirim permintaan lewat event channel, bukan memanggil pemutar langsung.
    /// </summary>
    public class AudioTrigger : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Event suara yang dipicu. Dirujuk langsung agar tidak ada salah ketik ID.</summary>
        [SerializeField] private AudioEventDefinition audioEvent;

        /// <summary>Channel tujuan permintaan putar.</summary>
        [SerializeField] private AudioPlayRequestEventChannel playRequestedChannel;

        [Header("Behaviour")]

        /// <summary>Jika true, suara diputar otomatis saat komponen mulai.</summary>
        [SerializeField] private bool playOnStart;

        /// <summary>Jika true, trigger hanya bisa memutar satu kali.</summary>
        [SerializeField] private bool isOneShot;

        /// <summary>Jeda minimum antar pemicu oleh trigger ini (detik).</summary>
        [SerializeField, Min(0f)] private float cooldownSeconds;

        /// <summary>Batas bawah tambahan jeda acak sebelum suara mulai (detik).</summary>
        [SerializeField, Min(0f)] private float extraDelayMinSeconds;

        /// <summary>Batas atas tambahan jeda acak sebelum suara mulai (detik).</summary>
        [SerializeField, Min(0f)] private float extraDelayMaxSeconds;

        /// <summary>True jika trigger ini sudah pernah memutar (untuk mode satu kali).</summary>
        private bool hasPlayed;

        /// <summary>Waktu (detik) pemicu terakhir; sangat kecil agar pemicu pertama tidak terkena cooldown.</summary>
        private double lastPlayTimeSeconds = double.NegativeInfinity;

        /// <summary>Handle yang dipakai ulang untuk setiap pemutaran trigger ini (tanpa alokasi per pemutaran).</summary>
        private readonly AudioHandle activeHandle = new AudioHandle();

        /// <summary>
        /// Memutar otomatis jika diminta.
        /// </summary>
        private void Start()
        {
            if (playOnStart)
            {
                Play();
            }
        }

        /// <summary>
        /// Memutar suara pada posisi objek ini.
        /// </summary>
        /// <returns>Handle untuk menghentikan suara; <see cref="AudioHandle.IsBound"/> false jika permintaan ditolak.</returns>
        public AudioHandle Play()
        {
            return PlayAt(transform.position);
        }

        /// <summary>
        /// Memutar suara pada posisi tertentu (dipakai event berjenis Spatial2D).
        /// </summary>
        /// <param name="worldPosition">Posisi dunia suara.</param>
        /// <returns>Handle untuk menghentikan suara; <see cref="AudioHandle.IsBound"/> false jika permintaan ditolak.</returns>
        public AudioHandle PlayAt(Vector3 worldPosition)
        {
            activeHandle.Reset();
            if (!CanPlay())
            {
                return activeHandle;
            }

            hasPlayed = true;
            lastPlayTimeSeconds = Time.realtimeSinceStartupAsDouble;
            playRequestedChannel.RaiseEvent(AudioPlayRequest.CreateAt(audioEvent.Id, worldPosition, activeHandle, PickExtraDelay()));
            return activeHandle;
        }

        /// <summary>
        /// Menghentikan suara terakhir yang diputar trigger ini.
        /// </summary>
        public void Stop()
        {
            activeHandle.Stop();
        }

        /// <summary>
        /// Memutuskan apakah trigger boleh memutar sekarang (referensi, mode satu kali, cooldown).
        /// </summary>
        /// <returns>True jika boleh memutar.</returns>
        private bool CanPlay()
        {
            if (audioEvent == null || playRequestedChannel == null)
            {
                Debug.LogWarning("[AudioTrigger] Event suara atau channel belum diisi.", this);
                return false;
            }

            if (isOneShot && hasPlayed)
            {
                return false;
            }

            return cooldownSeconds <= 0f || Time.realtimeSinceStartupAsDouble - lastPlayTimeSeconds >= cooldownSeconds;
        }

        /// <summary>
        /// Memilih tambahan jeda acak untuk pemutaran ini.
        /// </summary>
        /// <returns>Tambahan jeda (detik); 0 jika batas atas tidak lebih besar dari batas bawah.</returns>
        private float PickExtraDelay()
        {
            if (extraDelayMaxSeconds <= extraDelayMinSeconds)
            {
                return extraDelayMinSeconds;
            }

            return Random.Range(extraDelayMinSeconds, extraDelayMaxSeconds);
        }
    }
}
