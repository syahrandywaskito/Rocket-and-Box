using System.Collections.Generic;
using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Database event suara (padanan <c>AudioLibrary</c> di EchoForge Godot).
    /// Memisahkan daftar aset suara dari kode pemanggil: kode hanya tahu ID event.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectRocket/Audio/Audio Library", fileName = "AudioLibrary")]
    public sealed class AudioLibrary : ScriptableObject
    {
        /// <summary>ID library untuk keperluan debug.</summary>
        [SerializeField] private string libraryId;

        /// <summary>Daftar event suara dalam library ini.</summary>
        [SerializeField] private List<AudioEventDefinition> events = new List<AudioEventDefinition>();

        /// <summary>ID library.</summary>
        public string LibraryId => libraryId;

        /// <summary>
        /// Membangun kamus ID ke event agar pencarian cepat. Event null, ber-ID kosong, atau ber-ID ganda dilewati
        /// (ID ganda: yang pertama dipakai).
        /// </summary>
        /// <returns>Kamus ID event ke definisinya.</returns>
        public Dictionary<string, AudioEventDefinition> BuildLookup()
        {
            Dictionary<string, AudioEventDefinition> lookup = new Dictionary<string, AudioEventDefinition>();
            for (int index = 0; index < events.Count; index++)
            {
                AudioEventDefinition audioEvent = events[index];
                if (audioEvent == null || string.IsNullOrEmpty(audioEvent.Id) || lookup.ContainsKey(audioEvent.Id))
                {
                    continue;
                }

                lookup.Add(audioEvent.Id, audioEvent);
            }

            return lookup;
        }

        /// <summary>
        /// Memeriksa library dan mengumpulkan peringatan: event null, ID kosong, ID ganda, atau event tanpa klip.
        /// </summary>
        /// <returns>Daftar peringatan (kosong jika library bersih).</returns>
        public List<string> Validate()
        {
            List<string> warnings = new List<string>();
            HashSet<string> seenIds = new HashSet<string>();
            for (int index = 0; index < events.Count; index++)
            {
                string warning = ValidateEvent(events[index], index, seenIds);
                if (warning != null)
                {
                    warnings.Add(warning);
                }
            }

            return warnings;
        }

        /// <summary>
        /// Memeriksa satu event dalam library.
        /// </summary>
        /// <param name="audioEvent">Event yang diperiksa.</param>
        /// <param name="index">Indeks event di daftar (untuk pesan).</param>
        /// <param name="seenIds">ID yang sudah dilihat sebelumnya; ditambah jika event ini valid.</param>
        /// <returns>Teks peringatan, atau null jika event bersih.</returns>
        private static string ValidateEvent(AudioEventDefinition audioEvent, int index, HashSet<string> seenIds)
        {
            if (audioEvent == null)
            {
                return "Event kosong (null) pada indeks " + index;
            }

            if (string.IsNullOrEmpty(audioEvent.Id))
            {
                return "Event pada indeks " + index + " tidak punya ID";
            }

            if (!seenIds.Add(audioEvent.Id))
            {
                return "ID event ganda: " + audioEvent.Id;
            }

            if (!audioEvent.IsValidEvent())
            {
                return "Event '" + audioEvent.Id + "' tidak punya klip yang terisi";
            }

            return null;
        }

        /// <summary>
        /// Menampilkan peringatan validasi di Console saat library diubah di Editor.
        /// </summary>
        private void OnValidate()
        {
            List<string> warnings = Validate();
            for (int index = 0; index < warnings.Count; index++)
            {
                Debug.LogWarning("[AudioLibrary] " + warnings[index], this);
            }
        }
    }
}
