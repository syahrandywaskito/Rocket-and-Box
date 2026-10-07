using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Pad sakelar yang mendeteksi keberadaan Box berwarna cocok dan memicu perubahan status buka/tutup pada Pintu.
    /// </summary>
    public class SwitchPad : BoxPad, ISwitchStateProvider
    {
        /// <summary>Status apakah sakelar sedang aktif (ditekan oleh Box yang cocok).</summary>
        private bool isSwitchActive;

        /// <summary>Event lokal saat status sakelar berubah (true = aktif/tertekan, false = nonaktif/lepas).</summary>
        public event System.Action<bool> OnSwitchStateChanged;

        /// <summary>
        /// Mendapatkan status apakah sakelar saat ini sedang aktif ditekan oleh Box yang cocok.
        /// </summary>
        public bool IsActive => isSwitchActive;

        /// <summary>
        /// Dipanggil saat Box berwarna cocok mendarat di atas SwitchPad, mengaktifkan sakelar dan membuka pintu.
        /// </summary>
        /// <param name="box">Objek Box yang mendarat.</param>
        protected override void OnMatchingBoxEnter(Box box)
        {
            base.OnMatchingBoxEnter(box);
            SetSwitchActive(true);
        }

        /// <summary>
        /// Dipanggil saat Box berwarna cocok diangkat dari SwitchPad, menonaktifkan sakelar dan menutup pintu kembali.
        /// </summary>
        /// <param name="box">Objek Box yang meninggalkan pad.</param>
        protected override void OnMatchingBoxExit(Box box)
        {
            base.OnMatchingBoxExit(box);
            SetSwitchActive(false);
        }

        /// <summary>
        /// Mengubah status aktif sakelar dan menyiarkan sinyal ke seluruh pendengar (seperti Pintu).
        /// </summary>
        /// <param name="active">Status aktif baru.</param>
        public void SetSwitchActive(bool active)
        {
            if (isSwitchActive == active)
            {
                return;
            }

            isSwitchActive = active;
            OnSwitchStateChanged?.Invoke(isSwitchActive);
        }
    }
}
