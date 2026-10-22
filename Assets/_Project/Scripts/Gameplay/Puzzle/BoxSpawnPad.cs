using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Pad dudukan tempat Box spawn/diletakkan pada awal level; menerima Box-nya sendiri dan tidak mengendalikan pintu.
    /// Sebelumnya bernama HomePad.
    /// </summary>
    [AddComponentMenu("Project Rocket/Gameplay/Box Spawn Pad")]
    public class BoxSpawnPad : BoxPad
    {
        [Header("Initial Setup")]

        /// <summary>Kargo Box awal yang ditempatkan pada dudukan ini saat level dimulai.</summary>
        [SerializeField] private Box initialBox;

        /// <summary>
        /// Mendapatkan kargo awal yang terkait dengan dudukan BoxSpawnPad ini.
        /// </summary>
        public Box InitialBox => initialBox;

        /// <summary>
        /// Mengatur referensi kargo awal pad ini.
        /// </summary>
        /// <param name="box">Objek Box awal.</param>
        public void SetInitialBox(Box box)
        {
            initialBox = box;
            SyncInitialBoxColor();
        }

        protected override void Awake()
        {
            base.Awake();
            SyncInitialBoxColor();
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            SyncInitialBoxColor();
        }

        /// <summary>
        /// Otomatis menyelaraskan warna InitialBox di atas BoxSpawnPad agar cocok dengan warna BoxSpawnPad.
        /// </summary>
        public void SyncInitialBoxColor()
        {
            if (initialBox != null)
            {
                if (initialBox.ColorType != AcceptedColorType)
                {
                    initialBox.SetColorType(AcceptedColorType);
                }
            }
        }

        public override void SetAcceptedColorType(BoxColorType newType)
        {
            base.SetAcceptedColorType(newType);
            SyncInitialBoxColor();
        }

        public override void SetAcceptedColor(BoxColorDefinition newColorDef)
        {
            base.SetAcceptedColor(newColorDef);
            SyncInitialBoxColor();
        }
    }
}
