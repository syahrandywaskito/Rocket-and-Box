using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Titik jangkar pada akar prefab level yang menyimpan referensi penting seperti StartPad dan LandingZone.
    /// </summary>
    public class LevelRoot : MonoBehaviour
    {
        [Header("Level References")]

        /// <summary>Komponen StartPad tempat titik spawn awal roket di level ini.</summary>
        [SerializeField] private StartPad startPad;

        /// <summary>Komponen LandingZone tempat pendaratan sah roket di level ini.</summary>
        [SerializeField] private LandingZone landingZone;

        /// <summary>
        /// Mendapatkan referensi komponen StartPad level ini (otomatis mencari di anak objek jika belum terpasang).
        /// </summary>
        public StartPad StartPad
        {
            get
            {
                if (startPad == null)
                {
                    startPad = GetComponentInChildren<StartPad>();
                }
                return startPad;
            }
        }

        /// <summary>
        /// Mendapatkan referensi komponen LandingZone level ini (otomatis mencari di anak objek jika belum terpasang).
        /// </summary>
        public LandingZone LandingZone
        {
            get
            {
                if (landingZone == null)
                {
                    landingZone = GetComponentInChildren<LandingZone>();
                }
                return landingZone;
            }
        }

        /// <summary>
        /// Mencari referensi StartPad dan LandingZone secara otomatis di children jika belum terisi di Inspector.
        /// </summary>
        private void Reset()
        {
            if (startPad == null)
            {
                startPad = GetComponentInChildren<StartPad>();
            }

            if (landingZone == null)
            {
                landingZone = GetComponentInChildren<LandingZone>();
            }
        }
    }
}
