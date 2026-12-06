using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Mewakili identitas warna dan visual metadata untuk Box dan Pad dalam puzzle (PRD 3.2, ARCHITECTURE 9.4).
    /// Mendukung pemilihan warna lewat BoxColorType di Inspector dengan konfigurasi warna HEX & simbol.
    /// </summary>
    [CreateAssetMenu(fileName = "BoxColorDefinition", menuName = "Project Rocket/Data/Box Color Definition")]
    public class BoxColorDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Jenis warna enum puzzle.")]
        [SerializeField] private BoxColorType colorType = BoxColorType.Red;

        [Tooltip("Nama identitas / ID warna (misal: Red, Blue, Green, Orange).")]
        [SerializeField] private string colorName = "Red";

        [Header("Visual Config")]
        [Tooltip("Warna modulasi utama.")]
        [SerializeField] private Color modulateColor = new Color(1f, 0.18f, 0.54f, 1f); // #FF2E8A default

        [Tooltip("Sprite simbol aksesibilitas di Box.")]
        [SerializeField] private Sprite symbolSprite;

        /// <summary>
        /// Mendapatkan enum tipe warna.
        /// </summary>
        public BoxColorType ColorType => colorType;

        /// <summary>
        /// Mendapatkan nama identitas / ID warna.
        /// </summary>
        public string ColorName => colorName;

        /// <summary>
        /// Mendapatkan warna modulasi utama.
        /// </summary>
        public Color ModulateColor => modulateColor;

        /// <summary>
        /// Mendapatkan sprite simbol aksesibilitas.
        /// </summary>
        public Sprite SymbolSprite => symbolSprite;

        private static readonly Color DefaultRed = new Color(1f, 0x2E / 255f, 0x8A / 255f, 1f);
        private static readonly Color DefaultGreen = new Color(0x3C / 255f, 1f, 0xAE / 255f, 1f);
        private static readonly Color DefaultBlue = new Color(0x75 / 255f, 0x9C / 255f, 0xEA / 255f, 1f);
        private static readonly Color DefaultOrange = new Color(1f, 0xB4 / 255f, 0x9E / 255f, 1f);
        private static readonly Color DefaultAny = new Color(0xFD / 255f, 0xF1 / 255f, 1f, 1f);

        /// <summary>
        /// Warna bawaan standar untuk setiap tipe warna:
        /// Merah:  #FF2E8A
        /// Hijau:  #3CFFAE
        /// Biru:   #759CEA
        /// Orange: #FFB49E
        /// Any:    #FDF1FF
        /// </summary>
        public static Color GetDefaultColor(BoxColorType type)
        {
            switch (type)
            {
                case BoxColorType.Red:
                    return DefaultRed;
                case BoxColorType.Green:
                    return DefaultGreen;
                case BoxColorType.Blue:
                    return DefaultBlue;
                case BoxColorType.Orange:
                    return DefaultOrange;
                case BoxColorType.Any:
                    return DefaultAny;
                default:
                    return Color.white;
            }
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(colorName) || colorName == "Red" || colorName == "Green" || colorName == "Blue" || colorName == "Orange" || colorName == "Any")
            {
                colorName = colorType.ToString();
            }
        }
    }
}
