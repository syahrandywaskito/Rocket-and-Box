using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Permintaan memutar satu event suara. Menjadi payload <see cref="AudioPlayRequestEventChannel"/>.
    /// Handle opsional dibuat pemanggil (bukan nilai kembalian) karena komunikasi lewat event channel
    /// tidak bisa mengembalikan nilai.
    /// </summary>
    public struct AudioPlayRequest
    {
        /// <summary>ID event suara yang diminta (lihat <c>AudioEventDefinition.Id</c>).</summary>
        public string EventId { get; private set; }

        /// <summary>Posisi dunia 2D suara. Hanya dipakai jika <see cref="HasPosition"/> true dan event berjenis Spatial2D.</summary>
        public Vector3 Position { get; private set; }

        /// <summary>True jika pemanggil menyertakan posisi.</summary>
        public bool HasPosition { get; private set; }

        /// <summary>Tambahan jeda sebelum suara mulai (detik), di luar jeda acak milik event.</summary>
        public float ExtraDelaySeconds { get; private set; }

        /// <summary>Handle yang akan diisi pemutar agar pemanggil bisa menghentikan suara. Boleh null.</summary>
        public AudioHandle Handle { get; private set; }

        /// <summary>
        /// Membuat permintaan non-spatial.
        /// </summary>
        /// <param name="eventId">ID event suara.</param>
        /// <param name="handle">Handle opsional untuk mengendalikan suara.</param>
        /// <param name="extraDelaySeconds">Tambahan jeda sebelum mulai (detik).</param>
        /// <returns>Permintaan putar.</returns>
        public static AudioPlayRequest Create(string eventId, AudioHandle handle = null, float extraDelaySeconds = 0f)
        {
            AudioPlayRequest request = new AudioPlayRequest();
            request.EventId = eventId;
            request.Handle = handle;
            request.ExtraDelaySeconds = extraDelaySeconds;
            return request;
        }

        /// <summary>
        /// Membuat permintaan berposisi di dunia 2D.
        /// </summary>
        /// <param name="eventId">ID event suara.</param>
        /// <param name="position">Posisi dunia suara.</param>
        /// <param name="handle">Handle opsional untuk mengendalikan suara.</param>
        /// <param name="extraDelaySeconds">Tambahan jeda sebelum mulai (detik).</param>
        /// <returns>Permintaan putar berposisi.</returns>
        public static AudioPlayRequest CreateAt(string eventId, Vector3 position, AudioHandle handle = null, float extraDelaySeconds = 0f)
        {
            AudioPlayRequest request = Create(eventId, handle, extraDelaySeconds);
            request.Position = position;
            request.HasPosition = true;
            return request;
        }
    }
}
