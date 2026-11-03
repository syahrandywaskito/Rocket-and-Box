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
                    ColorUtility.TryParseHtmlString("#FF2E8A", out Color red);
                    return red;
                case BoxColorType.Green:
                    ColorUtility.TryParseHtmlString("#3CFFAE", out Color green);
                    return green;
                case BoxColorType.Blue:
                    ColorUtility.TryParseHtmlString("#759CEA", out Color blue);
                    return blue;
                case BoxColorType.Orange:
                    ColorUtility.TryParseHtmlString("#FFB49E", out Color orange);
                    return orange;
                case BoxColorType.Any:
                    ColorUtility.TryParseHtmlString("#FDF1FF", out Color any);
                    return any;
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
