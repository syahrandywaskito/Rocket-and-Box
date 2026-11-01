using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Navigasi pergantian halaman pada grid Level Select (tombol Previous dan Next).
    /// </summary>
    public class LevelSelectPager : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TextMeshProUGUI pageIndicatorText;

        [Header("Next Button Visual States")]
        [Tooltip("Sprite tombol Next saat status normal/terbuka.")]
        [SerializeField] private Sprite unlockedButtonSprite;

        [Tooltip("Sprite tombol Next saat ditekan.")]
        [SerializeField] private Sprite unlockedPressedSprite;

        [Tooltip("Sprite tombol Next saat terkunci.")]
        [SerializeField] private Sprite lockedButtonSprite;

        [Tooltip("Ikon gembok di tombol Next jika terkunci.")]
        [SerializeField] private GameObject nextLockIcon;

        [Tooltip("Teks panah '>' di dalam NextButton yang disembunyikan saat terkunci.")]
        [SerializeField] private TextMeshProUGUI nextArrowText;

        public event Action OnPrevClicked;
        public event Action OnNextClicked;

        private void Awake()
        {
            if (prevButton != null) prevButton.onClick.AddListener(() => OnPrevClicked?.Invoke());
            if (nextButton != null)
            {
                nextButton.onClick.AddListener(() => OnNextClicked?.Invoke());

                if (nextArrowText == null)
                {
                    nextArrowText = nextButton.GetComponentInChildren<TextMeshProUGUI>(true);
                }

                if (nextLockIcon == null)
                {
                    var lockChild = nextButton.transform.Find("LockIcon");
                    if (lockChild != null) nextLockIcon = lockChild.gameObject;
                }
            }
        }

        private void OnDestroy()
        {
            if (prevButton != null) prevButton.onClick.RemoveAllListeners();
            if (nextButton != null) nextButton.onClick.RemoveAllListeners();
        }

        /// <summary>
        /// Memperbarui tampilan navigasi berbasis Area (PRD v0.37, v0.38).
        /// Tombol Next selalu muncul jika area berikutnya ada; status aktif/terkunci mengikuti syarat minimal level.
        /// </summary>
        public void UpdateAreaInfo(int currentArea, int totalAreas, string areaDisplayName, bool canUnlockNextArea)
        {
            if (pageIndicatorText != null)
            {
                pageIndicatorText.text = $"{currentArea + 1} / {Math.Max(1, totalAreas)}";
            }

            if (prevButton != null)
            {
                bool hasPrevArea = currentArea > 0;
                prevButton.gameObject.SetActive(hasPrevArea);
                prevButton.interactable = hasPrevArea;
            }

            if (nextButton != null)
            {
                bool hasNextArea = currentArea < totalAreas - 1;
                // Tombol Next selalu muncul jika ada area berikutnya untuk memicu rasa penasaran pemain
                nextButton.gameObject.SetActive(hasNextArea);

                ApplyNextButtonVisual(canUnlockNextArea);
            }

            gameObject.SetActive(true);
        }

        private void ApplyNextButtonVisual(bool isUnlocked)
        {
            if (nextButton == null) return;

            nextButton.interactable = isUnlocked;

            var btnImage = nextButton.GetComponent<Image>();
            if (btnImage != null)
            {
                if (isUnlocked)
                {
                    if (unlockedButtonSprite != null) btnImage.sprite = unlockedButtonSprite;
                    btnImage.color = Color.white;
                    nextButton.transition = Selectable.Transition.SpriteSwap;
                    var ss = nextButton.spriteState;
                    if (unlockedPressedSprite != null) ss.pressedSprite = unlockedPressedSprite;
                    nextButton.spriteState = ss;
                }
                else
                {
                    if (lockedButtonSprite != null) btnImage.sprite = lockedButtonSprite;
                    btnImage.color = Color.white;
                    nextButton.transition = Selectable.Transition.None;
                }
            }

            if (nextLockIcon != null)
            {
                nextLockIcon.SetActive(!isUnlocked);
            }

            if (nextArrowText != null)
            {
                nextArrowText.gameObject.SetActive(isUnlocked);
            }
        }

        /// <summary>
        /// Memperbarui tampilan tombol dan label halaman terkini (fallback mode).
        /// </summary>
        public void UpdatePageInfo(int currentPage, int totalPages)
        {
            if (pageIndicatorText != null)
            {
                pageIndicatorText.text = $"{currentPage + 1} / {Math.Max(1, totalPages)}";
            }

            if (prevButton != null)
            {
                prevButton.interactable = currentPage > 0;
            }

            if (nextButton != null)
            {
                nextButton.interactable = currentPage < totalPages - 1;
            }

            // Sembunyikan kontrol jika hanya ada 1 halaman
            gameObject.SetActive(totalPages > 1);
        }
    }
}
