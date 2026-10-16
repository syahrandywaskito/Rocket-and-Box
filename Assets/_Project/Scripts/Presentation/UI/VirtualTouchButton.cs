using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Tombol virtual layar sentuh yang mendukung multi-touch dan memberi umpan balik visual saat ditekan.
    /// Melacak ID pointer aktif agar geseran jari keluar batas visual tombol (ketika masih ditahan)
    /// atau sentuhan jari lain tidak membatalkan penekanan tombol ini secara prematur.
    /// </summary>
    public class VirtualTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        /// <summary>Nilai penanda bahwa tidak ada jari/pointer yang sedang menekan tombol ini.</summary>
        private const int NoPointerId = int.MinValue;

        [Header("Visual Feedback")]

        /// <summary>Komponen gambar tombol yang diubah transparansinya saat ditekan.</summary>
        [SerializeField] private Image buttonImage;

        /// <summary>Nilai opasitas tombol saat diam (0 sampai 1).</summary>
        [Range(0.1f, 1f)] [SerializeField] private float normalAlpha = 0.35f;

        /// <summary>Nilai opasitas tombol saat ditekan (0 sampai 1).</summary>
        [Range(0.1f, 1f)] [SerializeField] private float pressedAlpha = 0.75f;

        /// <summary>ID pointer/jari yang sedang menahan tombol ini.</summary>
        private int activePointerId = NoPointerId;

        /// <summary>Event yang dipicu ketika status tekan tombol berubah.</summary>
        public event Action<bool> OnPressedStateChanged;

        /// <summary>Status apakah tombol saat ini sedang disentuh/ditekan.</summary>
        public bool IsPressed { get; private set; }

        /// <summary>
        /// Menyiapkan tampilan opasitas awal tombol.
        /// </summary>
        private void Awake()
        {
            UpdateVisual();
        }

        /// <summary>
        /// Melepaskan status tekan secara paksa apabila tombol dinonaktifkan saat masih ditahan.
        /// </summary>
        private void OnDisable()
        {
            activePointerId = NoPointerId;
            SetPressed(false);
        }

        /// <summary>
        /// Menangani sentuhan/klik masuk pada tombol dan mengunci pointer ID pertama yang menyentuh.
        /// </summary>
        /// <param name="eventData">Data event pointer dari EventSystem.</param>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId == NoPointerId)
            {
                activePointerId = eventData.pointerId;
                SetPressed(true);
            }
        }

        /// <summary>
        /// Menangani pelepasan sentuhan/klik jika berasal dari pointer ID yang menahan tombol ini.
        /// </summary>
        /// <param name="eventData">Data event pointer dari EventSystem.</param>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == activePointerId)
            {
                activePointerId = NoPointerId;
                SetPressed(false);
            }
        }

        /// <summary>
        /// Memperbarui state tekan, visual, dan menyiarkan event jika state berubah.
        /// </summary>
        /// <param name="pressed">True jika tombol ditekan.</param>
        private void SetPressed(bool pressed)
        {
            if (IsPressed != pressed)
            {
                IsPressed = pressed;
                UpdateVisual();
                OnPressedStateChanged?.Invoke(IsPressed);
            }
        }

        /// <summary>
        /// Mengubah nilai alpha pada gambar tombol sesuai status tekan.
        /// </summary>
        private void UpdateVisual()
        {
            if (buttonImage != null)
            {
                Color color = buttonImage.color;
                color.a = IsPressed ? pressedAlpha : normalAlpha;
                buttonImage.color = color;
            }
        }
    }
}
