using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Pad sakelar yang mendeteksi keberadaan Box berwarna cocok dan memicu perubahan status buka/tutup pada Pintu.
    /// </summary>
    public class SwitchPad : BoxPad, ISwitchStateProvider
    {
        [Header("Requirement")]

        /// <summary>Jumlah Box berwarna cocok yang harus berada di atas pad agar sakelar aktif (PRD 3.2, ARCHITECTURE 9.4).</summary>
        [Tooltip("Jumlah kargo Box yang harus berada di atas pad agar pintu terbuka (default: 1).")]
        [SerializeField] private int requiredBoxCount = 1;

        /// <summary>Status apakah sakelar sedang aktif (ditekan oleh jumlah Box yang memenuhi syarat).</summary>
        private bool isSwitchActive;

        /// <summary>Event lokal saat status sakelar berubah (true = aktif/tertekan, false = nonaktif/lepas).</summary>
        public event System.Action<bool> OnSwitchStateChanged;

        /// <summary>Event lokal saat jumlah box di atas sakelar berubah (current, required).</summary>
        public event System.Action<int, int> OnCountChanged;

        /// <summary>
        /// Mendapatkan jumlah Box yang disyaratkan untuk mengaktifkan sakelar ini.
        /// </summary>
        public int RequiredBoxCount => requiredBoxCount;

        /// <summary>
        /// Mendapatkan jumlah Box yang saat ini sedang berada di atas sakelar.
        /// </summary>
        public int CurrentCount => OccupyingBoxCount;

        /// <summary>
        /// Mendapatkan status apakah sakelar saat ini sedang aktif ditekan oleh Box yang cocok (jumlah Box >= requiredBoxCount).
        /// </summary>
        public bool IsActive => isSwitchActive;

        /// <summary>
        /// Implementasi antarmuka ISwitchStateProvider untuk required count.
        /// </summary>
        int ISwitchStateProvider.RequiredCount => requiredBoxCount;

        /// <summary>
        /// Mengatur jumlah Box yang dibutuhkan pad ini secara dinamis (misal konfigurasi level atau pengujian unit).
        /// </summary>
        /// <param name="count">Jumlah Box minimal.</param>
        public void SetRequiredBoxCount(int count)
        {
            requiredBoxCount = Mathf.Max(1, count);
            UpdateSwitchState();
            OnCountChanged?.Invoke(OccupyingBoxCount, requiredBoxCount);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            requiredBoxCount = Mathf.Max(1, requiredBoxCount);
            OnCountChanged?.Invoke(OccupyingBoxCount, requiredBoxCount);
        }

        /// <summary>
        /// Dipanggil saat Box berwarna cocok mendarat di atas SwitchPad, mengevaluasi status sakelar.
        /// </summary>
        /// <param name="box">Objek Box yang mendarat.</param>
        protected override void OnMatchingBoxEnter(Box box)
        {
            base.OnMatchingBoxEnter(box);
            if (box != null)
            {
                box.LockOnSwitchPad();
            }
            UpdateSwitchState();
            OnCountChanged?.Invoke(OccupyingBoxCount, requiredBoxCount);
        }

        /// <summary>
        /// Dipanggil saat Box berwarna cocok diangkat dari SwitchPad, mengevaluasi status sakelar.
        /// </summary>
        /// <param name="box">Objek Box yang meninggalkan pad.</param>
        protected override void OnMatchingBoxExit(Box box)
        {
            base.OnMatchingBoxExit(box);
            UpdateSwitchState();
            OnCountChanged?.Invoke(OccupyingBoxCount, requiredBoxCount);
        }

        /// <summary>
        /// Memperbarui status aktif sakelar berdasarkan jumlah Box saat ini di atas pad.
        /// </summary>
        private void UpdateSwitchState()
        {
            bool shouldBeActive = OccupyingBoxCount >= requiredBoxCount;
            SetSwitchActive(shouldBeActive);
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
