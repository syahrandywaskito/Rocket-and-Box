using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Menandai titik landasan awal tempat roket dilahirkan (spawn) saat level dimulai.
    /// </summary>
    public class StartPad : MonoBehaviour
    {
        [Header("Spawn Settings")]

        /// <summary>Transform titik posisi spesifik tempat kemunculan roket.</summary>
        [SerializeField] private Transform spawnPoint;

        /// <summary>Jarak offset ketinggian spawn vertikal jika titik spawnPoint khusus tidak ditentukan.</summary>
        [SerializeField] private float verticalSpawnOffset = 0.8f;

        /// <summary>
        /// Mendapatkan titik transform kemunculan roket. Jika tidak diatur, menggunakan transform objek ini.
        /// </summary>
        public Transform SpawnPoint => spawnPoint != null ? spawnPoint : transform;

        /// <summary>
        /// Mengambil koordinat posisi dunia tempat spawn roket di atas permukaan landasan.
        /// </summary>
        /// <returns>Posisi vektor 3D untuk spawn roket.</returns>
        public Vector3 GetSpawnPosition()
        {
            if (spawnPoint != null)
            {
                return spawnPoint.position;
            }

            return transform.position + transform.up * verticalSpawnOffset;
        }

        /// <summary>
        /// Mengambil rotasi dunia untuk orientasi roket saat dilahirkan.
        /// </summary>
        /// <returns>Orientasi rotasi Quaternion roket.</returns>
        public Quaternion GetSpawnRotation()
        {
            if (spawnPoint != null)
            {
                return spawnPoint.rotation;
            }

            return transform.rotation;
        }
    }
}
