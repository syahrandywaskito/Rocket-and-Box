using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Kolam pemutar suara siap pakai (padanan <c>AudioPlayerPool</c> Godot). Semua pemutar dibuat di awal
    /// sehingga tidak ada pembuatan GameObject saat game berjalan (penting untuk WebGL).
    /// </summary>
    public sealed class AudioVoicePool
    {
        /// <summary>Pemutar yang menganggur dan siap dipakai.</summary>
        private readonly Stack<AudioVoice> available = new Stack<AudioVoice>();

        /// <summary>Pemutar yang sedang dipakai.</summary>
        private readonly List<AudioVoice> active = new List<AudioVoice>();

        /// <summary>Pemutar yang sedang dipakai (read-only). Iterasi dari belakang jika memanggil Stop di dalam perulangan.</summary>
        public IReadOnlyList<AudioVoice> ActiveVoices => active;

        /// <summary>Jumlah pemutar yang sedang dipakai.</summary>
        public int ActiveCount => active.Count;

        /// <summary>Jumlah seluruh pemutar di pool.</summary>
        public int TotalCount => available.Count + active.Count;

        /// <summary>
        /// Membuat semua pemutar di bawah parent.
        /// </summary>
        /// <param name="parent">Transform induk pemutar.</param>
        /// <param name="size">Jumlah pemutar.</param>
        /// <param name="releaseCallback">Dipanggil pemutar saat berhenti agar dikembalikan ke pool.</param>
        public void Setup(Transform parent, int size, Action<AudioVoice> releaseCallback)
        {
            available.Clear();
            active.Clear();
            for (int index = 0; index < size; index++)
            {
                available.Push(CreateVoice(parent, index, releaseCallback));
            }
        }

        /// <summary>
        /// Mengambil satu pemutar yang menganggur.
        /// </summary>
        /// <returns>Pemutar, atau null jika semua sedang dipakai.</returns>
        public AudioVoice Acquire()
        {
            if (available.Count == 0)
            {
                return null;
            }

            AudioVoice voice = available.Pop();
            active.Add(voice);
            return voice;
        }

        /// <summary>
        /// Mengembalikan pemutar ke pool. Diabaikan jika pemutar tidak sedang dipakai.
        /// </summary>
        /// <param name="voice">Pemutar yang dikembalikan.</param>
        public void Release(AudioVoice voice)
        {
            int index = active.IndexOf(voice);
            if (index < 0)
            {
                return;
            }

            int lastIndex = active.Count - 1;
            active[index] = active[lastIndex];
            active.RemoveAt(lastIndex);
            available.Push(voice);
        }

        /// <summary>
        /// Mencari pemutar aktif berprioritas terendah yang masih lebih rendah dari batas.
        /// </summary>
        /// <param name="priorityLimit">Hanya pemutar dengan prioritas di bawah nilai ini yang dipertimbangkan.</param>
        /// <returns>Pemutar yang boleh dipotong, atau null jika tidak ada.</returns>
        public AudioVoice FindLowestPriorityBelow(int priorityLimit)
        {
            AudioVoice lowest = null;
            for (int index = 0; index < active.Count; index++)
            {
                AudioVoice candidate = active[index];
                if (candidate.Priority < priorityLimit && (lowest == null || candidate.Priority < lowest.Priority))
                {
                    lowest = candidate;
                }
            }

            return lowest;
        }

        /// <summary>
        /// Menghentikan semua pemutar yang sedang dipakai.
        /// </summary>
        public void StopAll()
        {
            for (int index = active.Count - 1; index >= 0; index--)
            {
                AudioVoice voice = active[index];
                voice.Stop(voice.Generation);
            }
        }

        /// <summary>
        /// Membuat satu pemutar baru sebagai anak parent.
        /// </summary>
        /// <param name="parent">Transform induk.</param>
        /// <param name="index">Nomor pemutar (untuk nama GameObject).</param>
        /// <param name="releaseCallback">Callback pengembalian ke pool.</param>
        /// <returns>Pemutar baru yang sudah diinisialisasi.</returns>
        private static AudioVoice CreateVoice(Transform parent, int index, Action<AudioVoice> releaseCallback)
        {
            GameObject voiceObject = new GameObject("EchoForgeVoice" + index);
            voiceObject.transform.SetParent(parent, false);
            AudioVoice voice = voiceObject.AddComponent<AudioVoice>();
            voice.Initialize(releaseCallback);
            return voice;
        }
    }
}
