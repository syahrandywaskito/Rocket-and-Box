using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Mewakili identitas warna untuk Box dan Pad dalam puzzle (PRD 3.2, ARCHITECTURE 9.4).
    /// Berfungsi murni sebagai ID warna/token pengenal tanpa data visual/tint runtime.
    /// Pemetaan ke sprite spesifik ditangani oleh BoxColorVisualSet pada layer Presentation.
    /// </summary>
    [CreateAssetMenu(fileName = "BoxColorDefinition", menuName = "Project Rocket/Data/Box Color Definition")]
    public class BoxColorDefinition : ScriptableObject
    {
        /// <summary>Nama identitas / ID warna (misal: Red, Blue, Green).</summary>
        [SerializeField] private string colorName = "Red";

        /// <summary>
        /// Mendapatkan nama identitas / ID warna.
        /// </summary>
        public string ColorName => colorName;
    }
}
