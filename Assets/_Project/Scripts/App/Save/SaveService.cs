using System.Collections.Generic;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.App
{
    /// <summary>
    /// Layanan penyimpanan progress game, status tutorial, dan pengaturan (PRD 9.7, ARCHITECTURE 9.5).
    /// Menggunakan PlayerPrefs untuk kompatibilitas WebGL dan browser storage.
    /// </summary>
    public class SaveService : MonoBehaviour
    {
        [Header("Event Channels")]

        [Tooltip("Event channel sinyal pop-up tutorial telah ditutup.")]
        [SerializeField] private TutorialDataEventChannel onTutorialClosedChannel;

        private const string TutorialKeyPrefix = "TutorialSeen_";
        private const string LevelProgressKey = "HighestUnlockedLevel";
        private const string MusicVolumeKey = "Settings_MusicVolume";
        private const string SfxVolumeKey = "Settings_SfxVolume";

        private readonly HashSet<string> seenTutorialsCache = new HashSet<string>();

        private void OnEnable()
        {
            if (onTutorialClosedChannel != null)
            {
                onTutorialClosedChannel.OnEventRaised += HandleTutorialClosed;
            }
        }

        private void OnDisable()
        {
            if (onTutorialClosedChannel != null)
            {
                onTutorialClosedChannel.OnEventRaised -= HandleTutorialClosed;
            }
        }

        private void HandleTutorialClosed(ProjectRocket.Data.TutorialData data)
        {
            if (data != null)
            {
                MarkTutorialSeen(data.MechanicId);
            }
        }

        /// <summary>
        /// Mengecek apakah tutorial dengan ID tertentu sudah pernah dilihat pemain.
        /// </summary>
        public bool IsTutorialSeen(string mechanicId)
        {
            if (string.IsNullOrEmpty(mechanicId))
            {
                return true;
            }

            if (seenTutorialsCache.Contains(mechanicId))
            {
                return true;
            }

            bool seen = PlayerPrefs.GetInt(TutorialKeyPrefix + mechanicId, 0) == 1;
            if (seen)
            {
                seenTutorialsCache.Add(mechanicId);
            }

            return seen;
        }

        /// <summary>
        /// Menandai tutorial dengan ID tertentu sebagai sudah pernah dilihat.
        /// </summary>
        public void MarkTutorialSeen(string mechanicId)
        {
            if (string.IsNullOrEmpty(mechanicId))
            {
                return;
            }

            seenTutorialsCache.Add(mechanicId);
            PlayerPrefs.SetInt(TutorialKeyPrefix + mechanicId, 1);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Menghapus cache dan preferensi tutorial (misal untuk reset progress / debugging).
        /// </summary>
        public void ResetTutorialProgress()
        {
            seenTutorialsCache.Clear();
        }

        /// <summary>
        /// Mendapatkan preferensi volume musik latar yang tersimpan (PRD 9.5, range 0.0 sampai 1.0). Default: 1.0.
        /// </summary>
        public float GetMusicVolume()
        {
            return PlayerPrefs.GetFloat(MusicVolumeKey, 1.0f);
        }

        /// <summary>
        /// Menyimpan preferensi volume musik latar ke penyimpanan lokal.
        /// </summary>
        public void SetMusicVolume(float volume)
        {
            PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(volume));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Mendapatkan preferensi volume efek suara (SFX) yang tersimpan (PRD 9.5, range 0.0 sampai 1.0). Default: 1.0.
        /// </summary>
        public float GetSfxVolume()
        {
            return PlayerPrefs.GetFloat(SfxVolumeKey, 1.0f);
        }

        /// <summary>
        /// Menyimpan preferensi volume efek suara (SFX) ke penyimpanan lokal.
        /// </summary>
        public void SetSfxVolume(float volume)
        {
            PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(volume));
            PlayerPrefs.Save();
        }
    }
}
