using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.App
{
    /// <summary>
    /// Memeriksa LevelData dan SaveService setelah level dimuat; jika ada tutorial belum dilihat, memicu event OnTutorialRequested (PRD 9.7, ARCHITECTURE 9.5).
    /// </summary>
    public class TutorialTrigger : MonoBehaviour
    {
        [Header("Event Channels")]

        [Tooltip("Event channel sinyal level telah dimuat.")]
        [SerializeField] private LevelDataEventChannel onLevelLoadedChannel;

        [Tooltip("Event channel permintaan menampilkan pop-up tutorial.")]
        [SerializeField] private TutorialDataEventChannel onTutorialRequestedChannel;

        [Header("References")]

        [Tooltip("Layanan penyimpanan untuk memeriksa apakah tutorial sudah pernah dilihat.")]
        [SerializeField] private SaveService saveService;

        private void Awake()
        {
            if (saveService == null)
            {
                saveService = FindAnyObjectByType<SaveService>();
            }
        }

        private void OnEnable()
        {
            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised += HandleLevelLoaded;
            }
        }

        private void OnDisable()
        {
            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised -= HandleLevelLoaded;
            }
        }

        /// <summary>
        /// Menangani pemuatan level baru dan mencari tutorial yang belum dilihat.
        /// </summary>
        private void HandleLevelLoaded(LevelData levelData)
        {
            if (levelData == null || levelData.Tutorials == null || levelData.Tutorials.Count == 0)
            {
                return;
            }

            int count = levelData.Tutorials.Count;
            for (int i = 0; i < count; i++)
            {
                TutorialData tutorial = levelData.Tutorials[i];
                if (tutorial == null)
                {
                    continue;
                }

                bool alreadySeen = saveService != null && saveService.IsTutorialSeen(tutorial.MechanicId);
                if (!alreadySeen)
                {
                    if (onTutorialRequestedChannel != null)
                    {
                        onTutorialRequestedChannel.RaiseEvent(tutorial);
                    }
                    break; // Tampilkan satu tutorial baru per level (A-33)
                }
            }
        }
    }
}
