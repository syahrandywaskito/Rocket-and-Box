using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Mewakili identitas warna dan simbol visual untuk Box dan Pad dalam puzzle.
    /// </summary>
    [CreateAssetMenu(fileName = "BoxColorDefinition", menuName = "Project Rocket/Data/Box Color Definition")]
    public class BoxColorDefinition : ScriptableObject
    {
        /// <summary>Nama identitas warna (misal: Red, Blue, Green).</summary>
        [SerializeField] private string colorName = "Red";

        /// <summary>Warna visual yang digunakan untuk merender Box dan Pad.</summary>
        [SerializeField] private Color displayColor = Color.red;

        /// <summary>Sprite simbol khusus untuk aksesibilitas pemain buta warna (misal: bintang, segitiga, lingkaran).</summary>
        [SerializeField] private Sprite symbolSprite;

        /// <summary>
        /// Mendapatkan nama identitas warna.
        /// </summary>
        public string ColorName => colorName;

        /// <summary>
        /// Mendapatkan warna visual.
        /// </summary>
        public Color DisplayColor => displayColor;

        /// <summary>
        /// Mendapatkan sprite simbol aksesibilitas.
        /// </summary>
        public Sprite SymbolSprite => symbolSprite;
    }
}
