using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.Puzzle
{
    /// <summary>
    /// ScriptableObject pemetaan visual per warna (PRD 3.2, 10.4, ARCHITECTURE 9.4, Asumsi A-35).
    /// Memetakan satu BoxColorDefinition (ID) ke triplet sprite: Box, Home Pad, dan Switch Pad.
    /// Sprite dibuat khusus per warna dengan simbol aksesibilitas yang sudah terintegrasi langsung (tanpa tint runtime).
    /// </summary>
    [CreateAssetMenu(fileName = "BoxColorVisualSet", menuName = "Project Rocket/Presentation/Box Color Visual Set")]
    public class BoxColorVisualSet : ScriptableObject
    {
        [Header("Identity Reference")]
        [Tooltip("Definisi/ID warna yang diasosiasikan dengan sprite set ini.")]
        [SerializeField] private BoxColorDefinition colorDefinition;

        [Header("Sprites")]
        [Tooltip("Sprite entitas Box untuk warna ini.")]
        [SerializeField] private Sprite boxSprite;

        [Tooltip("Sprite Home Pad untuk warna ini.")]
        [SerializeField] private Sprite homePadSprite;

        [Tooltip("Sprite Switch Pad untuk warna ini.")]
        [SerializeField] private Sprite switchPadSprite;

        /// <summary>
        /// Mendapatkan definisi/ID warna pemilik visual set ini.
        /// </summary>
        public BoxColorDefinition ColorDefinition => colorDefinition;

        /// <summary>
        /// Mendapatkan sprite Box untuk warna ini.
        /// </summary>
        public Sprite BoxSprite => boxSprite;

        /// <summary>
        /// Mendapatkan sprite Home Pad untuk warna ini.
        /// </summary>
        public Sprite HomePadSprite => homePadSprite;

        /// <summary>
        /// Mendapatkan sprite Switch Pad untuk warna ini.
        /// </summary>
        public Sprite SwitchPadSprite => switchPadSprite;
    }
}
