using System.Collections.Generic;
using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.App
{
    /// <summary>
    /// Layanan penyimpanan terpadu untuk progress game, status tutorial, dan volume audio (PRD 8.1, ARCHITECTURE 7.3 & 8.1, A-51 s/d A-55).
    /// Menggunakan PlayerPrefs berbasis JSON untuk kompatibilitas WebGL dan browser local storage.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class SaveService : MonoBehaviour, IProgressReader
    {
        [Header("Data References")]

        [Tooltip("Wadah penyimpanan sesi aktif untuk membaca level yang sedang dimainkan saat menang.")]
        [SerializeField] private GameSession gameSession;

        [Header("Event Channels")]

        [Tooltip("Event channel sinyal level berhasil diselesaikan.")]
        [SerializeField] private VoidEventChannel onLevelCompletedChannel;

        [Tooltip("Event channel sinyal pop-up tutorial telah ditutup.")]
        [SerializeField] private TutorialDataEventChannel onTutorialClosedChannel;

        [Tooltip("Event channel sinyal pengaturan volume telah berubah.")]
        [SerializeField] private VoidEventChannel onSettingsChangedChannel;

        private const string SaveKey = "ProjectRocket_SaveData";
        private const string LegacyMusicVolumeKey = "Settings_MusicVolume";
        private const string LegacySfxVolumeKey = "Settings_SfxVolume";
        private const string LegacyTutorialKeyPrefix = "TutorialSeen_";

        private SaveData currentSaveData;

        /// <summary>Nomor level tertinggi yang telah diselesaikan (1-indexed; 0 jika belum ada level tamat).</summary>
        public int HighestCompletedLevelNumber => currentSaveData != null ? currentSaveData.highestCompletedLevelNumber : 0;

        /// <summary>
        /// Memeriksa apakah level dengan nomor urut tertentu telah berhasil diselesaikan.
        /// </summary>
        public bool IsLevelCompleted(int levelNumber)
        {
            if (currentSaveData == null || levelNumber <= 0) return false;
            return currentSaveData.completedLevelNumbers != null && currentSaveData.completedLevelNumbers.Contains(levelNumber);
        }

        /// <summary>
        /// Memeriksa apakah level dengan key Area-Level (misal "1-1") telah diselesaikan.
        /// </summary>
        public bool IsLevelKeyCompleted(string levelKey)
        {
            if (string.IsNullOrEmpty(levelKey) || currentSaveData == null) return false;
            return currentSaveData.completedLevelKeys != null && currentSaveData.completedLevelKeys.Contains(levelKey);
        }

        /// <summary>Nilai preferensi volume musik latar yang tersimpan (0.0 sampai 1.0).</summary>
        public float MusicVolume => currentSaveData != null ? currentSaveData.musicVolume : 1.0f;

        /// <summary>Nilai preferensi volume efek suara (SFX) yang tersimpan (0.0 sampai 1.0).</summary>
        public float SfxVolume => currentSaveData != null ? currentSaveData.sfxVolume : 1.0f;

        private void Awake()
        {
            Load();
            ProgressReaderScope.Current = this;
        }

        private void OnDestroy()
        {
            if (ProgressReaderScope.Current == (IProgressReader)this)
            {
                ProgressReaderScope.Current = null;
            }
        }

        private void OnEnable()
        {
            if (onLevelCompletedChannel != null)
            {
                onLevelCompletedChannel.OnEventRaised += HandleLevelCompleted;
            }

            if (onTutorialClosedChannel != null)
            {
                onTutorialClosedChannel.OnEventRaised += HandleTutorialClosed;
            }

            if (onSettingsChangedChannel != null)
            {
                onSettingsChangedChannel.OnEventRaised += HandleSettingsChanged;
            }
        }

        private bool hasPendingSettingsSave;

        private void OnDisable()
        {
            FlushPendingSettingsSave();
            if (onLevelCompletedChannel != null)
            {
                onLevelCompletedChannel.OnEventRaised -= HandleLevelCompleted;
            }

            if (onTutorialClosedChannel != null)
            {
                onTutorialClosedChannel.OnEventRaised -= HandleTutorialClosed;
            }

            if (onSettingsChangedChannel != null)
            {
                onSettingsChangedChannel.OnEventRaised -= HandleSettingsChanged;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) FlushPendingSettingsSave();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) FlushPendingSettingsSave();
        }

        private void OnApplicationQuit()
        {
            FlushPendingSettingsSave();
        }

        private void FlushPendingSettingsSave()
        {
            if (hasPendingSettingsSave)
            {
                hasPendingSettingsSave = false;
                Save();
            }
        }

        /// <summary>
        /// Memuat data simpanan dari PlayerPrefs atau melakukan inisialisasi awal / migrasi (PRD A-51, A-54).
        /// </summary>
        public void Load()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                string json = PlayerPrefs.GetString(SaveKey, string.Empty);
                try
                {
                    currentSaveData = JsonUtility.FromJson<SaveData>(json);
                    if (currentSaveData == null)
                    {
                        currentSaveData = new SaveData();
                    }
                }
                catch (System.Exception)
                {
                    // PRD A-54: Fallback ke data awal tanpa crash
                    currentSaveData = new SaveData();
                }
            }
            else
            {
                currentSaveData = new SaveData();

                // Migrasi nilai legacy jika ada
                if (PlayerPrefs.HasKey(LegacyMusicVolumeKey))
                {
                    currentSaveData.musicVolume = PlayerPrefs.GetFloat(LegacyMusicVolumeKey, 1.0f);
                }
                if (PlayerPrefs.HasKey(LegacySfxVolumeKey))
                {
                    currentSaveData.sfxVolume = PlayerPrefs.GetFloat(LegacySfxVolumeKey, 1.0f);
                }

                Save();
            }
        }

        /// <summary>
        /// Menyimpan data simpanan aktif ke PlayerPrefs sebagai JSON (PRD A-51: PlayerPrefs.Save() dipanggil setiap penulisan).
        /// </summary>
        public void Save()
        {
            if (currentSaveData == null)
            {
                currentSaveData = new SaveData();
            }

            string json = JsonUtility.ToJson(currentSaveData);
            PlayerPrefs.SetString(SaveKey, json);

            // Selaraskan juga ke legacy keys untuk keamanan
            PlayerPrefs.SetFloat(LegacyMusicVolumeKey, currentSaveData.musicVolume);
            PlayerPrefs.SetFloat(LegacySfxVolumeKey, currentSaveData.sfxVolume);

            PlayerPrefs.Save();
        }

        /// <summary>
        /// Menangani event saat suatu level berhasil ditamatkan (PRD A-52).
        /// </summary>
        private void HandleLevelCompleted()
        {
            if (gameSession != null && gameSession.CurrentLevelData != null)
            {
                MarkLevelCompleted(gameSession.CurrentLevelData);
            }
        }

        /// <summary>
        /// Menangani event saat pop-up tutorial ditutup (PRD A-52).
        /// </summary>
        private void HandleTutorialClosed(TutorialData data)
        {
            if (data != null && !string.IsNullOrEmpty(data.MechanicId))
            {
                MarkTutorialSeen(data.MechanicId);
            }
        }

        /// <summary>
        /// Menangani event saat pengaturan audio diubah dari UI Settings.
        /// </summary>
        private void HandleSettingsChanged()
        {
            if (currentSaveData == null)
            {
                currentSaveData = new SaveData();
            }

            currentSaveData.musicVolume = PlayerPrefs.GetFloat(LegacyMusicVolumeKey, currentSaveData.musicVolume);
            currentSaveData.sfxVolume = PlayerPrefs.GetFloat(LegacySfxVolumeKey, currentSaveData.sfxVolume);
            hasPendingSettingsSave = true;
        }

        /// <summary>
        /// Menandai level sebagai selesai dengan data level lengkap.
        /// </summary>
        public void MarkLevelCompleted(LevelData levelData)
        {
            if (levelData == null) return;
            MarkLevelCompleted(levelData.LevelNumber, levelData.FormattedLevelLabel);
        }

        /// <summary>
        /// Menandai level sebagai selesai berdasarkan nomor urut dan key opsional.
        /// </summary>
        public void MarkLevelCompleted(int levelNumber, string levelKey = null)
        {
            if (currentSaveData == null)
            {
                currentSaveData = new SaveData();
            }

            bool changed = false;

            if (currentSaveData.completedLevelNumbers == null)
            {
                currentSaveData.completedLevelNumbers = new List<int>();
            }
            if (levelNumber > 0 && !currentSaveData.completedLevelNumbers.Contains(levelNumber))
            {
                currentSaveData.completedLevelNumbers.Add(levelNumber);
                changed = true;
            }

            if (!string.IsNullOrEmpty(levelKey))
            {
                if (currentSaveData.completedLevelKeys == null)
                {
                    currentSaveData.completedLevelKeys = new List<string>();
                }
                if (!currentSaveData.completedLevelKeys.Contains(levelKey))
                {
                    currentSaveData.completedLevelKeys.Add(levelKey);
                    changed = true;
                }
            }

            if (levelNumber > currentSaveData.highestCompletedLevelNumber)
            {
                currentSaveData.highestCompletedLevelNumber = levelNumber;
                changed = true;
            }

            if (changed)
            {
                Save();
            }
        }

        /// <summary>
        /// Memperbarui nomor level tertinggi yang diselesaikan jika nomor baru lebih besar.
        /// </summary>
        /// <param name="levelNumber">Nomor level yang diselesaikan.</param>
        public void SetHighestCompletedLevel(int levelNumber)
        {
            MarkLevelCompleted(levelNumber);
        }

        /// <summary>
        /// Memeriksa apakah mekanik tutorial tertentu sudah pernah dilihat pemain.
        /// </summary>
        /// <param name="mechanicId">ID mekanik tutorial.</param>
        /// <returns>True jika sudah dilihat.</returns>
        public bool HasSeenTutorial(string mechanicId)
        {
            if (string.IsNullOrEmpty(mechanicId) || currentSaveData == null)
            {
                return true;
            }

            return currentSaveData.seenTutorialIds != null && currentSaveData.seenTutorialIds.Contains(mechanicId);
        }

        /// <summary>
        /// Alias untuk kompatibilitas pengecekan tutorial yang sudah dilihat.
        /// </summary>
        public bool IsTutorialSeen(string mechanicId)
        {
            return HasSeenTutorial(mechanicId);
        }

        /// <summary>
        /// Menandai tutorial dengan ID tertentu sebagai sudah dilihat dan menyimpannya (PRD A-52).
        /// </summary>
        /// <param name="mechanicId">ID mekanik tutorial.</param>
        public void MarkTutorialSeen(string mechanicId)
        {
            if (string.IsNullOrEmpty(mechanicId))
            {
                return;
            }

            if (currentSaveData == null)
            {
                currentSaveData = new SaveData();
            }

            if (currentSaveData.seenTutorialIds == null)
            {
                currentSaveData.seenTutorialIds = new List<string>();
            }

            if (!currentSaveData.seenTutorialIds.Contains(mechanicId))
            {
                currentSaveData.seenTutorialIds.Add(mechanicId);
                PlayerPrefs.SetInt(LegacyTutorialKeyPrefix + mechanicId, 1);
                Save();
            }
        }

        /// <summary>
        /// Mengosongkan data tutorial yang telah dilihat.
        /// </summary>
        public void ResetTutorialProgress()
        {
            if (currentSaveData != null && currentSaveData.seenTutorialIds != null)
            {
                DeleteLegacyTutorialKeys(currentSaveData.seenTutorialIds);
                currentSaveData.seenTutorialIds.Clear();
                Save();
            }
        }

        private static void DeleteLegacyTutorialKeys(List<string> tutorialIds)
        {
            if (tutorialIds == null) return;
            for (int i = 0; i < tutorialIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(tutorialIds[i]))
                {
                    PlayerPrefs.DeleteKey(LegacyTutorialKeyPrefix + tutorialIds[i]);
                }
            }
        }

        /// <summary>
        /// Mengambil preferensi volume musik latar.
        /// </summary>
        public float GetMusicVolume()
        {
            return MusicVolume;
        }

        /// <summary>
        /// Menetapkan preferensi volume musik latar dan menyimpannya.
        /// </summary>
        /// <param name="volume">Volume (0.0 sampai 1.0).</param>
        public void SetMusicVolume(float volume)
        {
            if (currentSaveData == null)
            {
                currentSaveData = new SaveData();
            }

            currentSaveData.musicVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(LegacyMusicVolumeKey, currentSaveData.musicVolume);
            hasPendingSettingsSave = true;
        }

        /// <summary>
        /// Mengambil preferensi volume efek suara (SFX).
        /// </summary>
        public float GetSfxVolume()
        {
            return SfxVolume;
        }

        /// <summary>
        /// Menetapkan preferensi volume efek suara (SFX) dan menandai penyimpanan tertunda agar tidak memicu hitch IndexedDB per frame di WebGL.
        /// </summary>
        /// <param name="volume">Volume (0.0 sampai 1.0).</param>
        public void SetSfxVolume(float volume)
        {
            if (currentSaveData == null)
            {
                currentSaveData = new SaveData();
            }

            currentSaveData.sfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(LegacySfxVolumeKey, currentSaveData.sfxVolume);
            hasPendingSettingsSave = true;
        }

        /// <summary>
        /// Mengatur ulang seluruh data simpanan ke kondisi bawaan (reset progress).
        /// </summary>
        public void ResetSaveData()
        {
            if (currentSaveData != null)
            {
                DeleteLegacyTutorialKeys(currentSaveData.seenTutorialIds);
            }
            hasPendingSettingsSave = false;
            currentSaveData = new SaveData();
            Save();
        }
    }
}
