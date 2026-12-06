using System.Collections.Generic;
using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Palet global yang memetakan BoxColorType ke BoxColorDefinition (PRD 3.2, ARCHITECTURE 9.4).
    /// Dapat diakses via Resources.Load atau di-assign pada komponen puzzle.
    /// </summary>
    [CreateAssetMenu(fileName = "BoxColorPalette", menuName = "Project Rocket/Data/Box Color Palette")]
    public class BoxColorPalette : ScriptableObject
    {
        [System.Serializable]
        public struct ColorEntry
        {
            public BoxColorType colorType;
            public BoxColorDefinition definition;
        }

        [SerializeField] private List<ColorEntry> entries = new List<ColorEntry>();

        private static BoxColorPalette cachedInstance;
        private static bool hasAttemptedLoad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            cachedInstance = null;
            hasAttemptedLoad = false;
        }

        /// <summary>
        /// Mengambil instance palet utama dari Resources atau memuat otomatis.
        /// </summary>
        public static BoxColorPalette Instance
        {
            get
            {
                if (cachedInstance == null && !hasAttemptedLoad)
                {
                    hasAttemptedLoad = true;
                    cachedInstance = Resources.Load<BoxColorPalette>("BoxColorPalette");
                }
                return cachedInstance;
            }
        }

        /// <summary>
        /// Mendapatkan BoxColorDefinition berdasarkan BoxColorType.
        /// </summary>
        public BoxColorDefinition GetDefinition(BoxColorType type)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].colorType == type)
                {
                    return entries[i].definition;
                }
            }
            return null;
        }

        /// <summary>
        /// Mengisi daftar entri palet.
        /// </summary>
        public void SetEntries(List<ColorEntry> newEntries)
        {
            entries = newEntries;
        }
    }
}
