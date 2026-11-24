using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Menjaga objek partikel background tetap aktif dan berjalan mulus saat level di-restart.
    /// Melepaskan objek ke root scene saat pertama dimuat dan mematikan/menghancurkan instansiasi ganda
    /// saat level yang sama diulang.
    /// </summary>
    [DisallowMultipleComponent]
    public class PreserveOnLevelRestart : MonoBehaviour
    {
        [Header("Event Channels")]
        [Tooltip("Channel event untuk mendeteksi pergantian level")]
        [SerializeField] private LevelDataEventChannel onLevelLoadedChannel;

        private static PreserveOnLevelRestart activeInstance;
        private static LevelData activeLevelData;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            activeInstance = null;
            activeLevelData = null;
        }

        private void Awake()
        {
            if (activeInstance != null && activeInstance != this)
            {
                // Partikel dari sesi sebelumnya masih aktif berjalan mulus di root scene.
                // Matikan seketika dan jadwalkan destroy agar duplikat baru ini tidak memancarkan partikel dobel.
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            activeInstance = this;
            // Lepaskan dari hirarki prefab level agar tidak ikut hancur saat level di-cleanup oleh LevelLoader
            transform.SetParent(null);
        }

        private void OnEnable()
        {
            // Hanya instance utama yang mendengarkan event
            if (activeInstance != this)
            {
                return;
            }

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

        private void HandleLevelLoaded(LevelData newLevelData)
        {
            if (activeInstance != this)
            {
                return;
            }

            if (newLevelData == null)
            {
                return;
            }

            // Jika berpindah ke area yang berbeda, hancurkan partikel lama agar area baru bisa menggunakan visualnya sendiri
            if (activeLevelData != null && activeLevelData.AreaNumber != newLevelData.AreaNumber)
            {
                activeInstance = null;
                activeLevelData = null;
                Destroy(gameObject);
                return;
            }

            activeLevelData = newLevelData;
        }

        private void OnDestroy()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
                activeLevelData = null;
            }
        }
    }
}
