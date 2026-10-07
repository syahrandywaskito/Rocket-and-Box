using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Tombol virtual layar sentuh yang mendukung multi-touch dan memberi umpan balik visual saat ditekan.
    /// </summary>
    public class VirtualTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Header("Visual Feedback")]
        [SerializeField] private Image buttonImage;
        [Range(0.1f, 1f)] [SerializeField] private float normalAlpha = 0.35f;
        [Range(0.1f, 1f)] [SerializeField] private float pressedAlpha = 0.75f;

        public event Action<bool> OnPressedStateChanged;

        /// <summary>Status apakah tombol saat ini sedang disentuh/ditekan.</summary>
        public bool IsPressed { get; private set; }

        private void Awake()
        {
            UpdateVisual();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            SetPressed(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            SetPressed(false);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetPressed(false);
        }

        private void SetPressed(bool pressed)
        {
            if (IsPressed != pressed)
            {
                IsPressed = pressed;
                UpdateVisual();
                OnPressedStateChanged?.Invoke(IsPressed);
            }
        }

        private void UpdateVisual()
        {
            if (buttonImage != null)
            {
                Color c = buttonImage.color;
                c.a = IsPressed ? pressedAlpha : normalAlpha;
                buttonImage.color = c;
            }
        }
    }
}
