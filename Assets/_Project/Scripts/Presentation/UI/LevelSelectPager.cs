using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Navigasi pergantian halaman / area pada grid Level Select (tombol Previous dan Next).
    /// Mendukung visual khusus berbasis sprite terpadu (unpressed, pressed, locked, dan lock icon).
    /// </summary>
    public class LevelSelectPager : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TextMeshProUGUI pageIndicatorText;

        [Header("Navigation Button Visual States")]
        [Tooltip("Sprite tombol saat status normal/terbuka.")]
        [SerializeField] private Sprite unlockedButtonSprite;

        [Tooltip("Sprite tombol saat ditekan.")]
        [SerializeField] private Sprite unlockedPressedSprite;

        [Tooltip("Sprite tombol saat terkunci.")]
        [SerializeField] private Sprite lockedButtonSprite;

        [Tooltip("Ikon gembok di tombol Next jika terkunci.")]
        [SerializeField] private GameObject nextLockIcon;

        [Tooltip("Ikon gembok di tombol Prev jika terkunci.")]
        [SerializeField] private GameObject prevLockIcon;

        [Tooltip("Teks panah '>' di dalam NextButton (disembunyikan karena sudah diwakilkan asset tombol).")]
        [SerializeField] private TextMeshProUGUI nextArrowText;

        [Tooltip("Teks panah '<' di dalam PrevButton (disembunyikan karena sudah diwakilkan asset tombol).")]
        [SerializeField] private TextMeshProUGUI prevArrowText;

        public event Action OnPrevClicked;
        public event Action OnNextClicked;

        private void Awake()
        {
            if (prevButton != null)
            {
                prevButton.onClick.AddListener(() => OnPrevClicked?.Invoke());

                if (prevArrowText == null)
                {
                    prevArrowText = prevButton.GetComponentInChildren<TextMeshProUGUI>(true);
                }

                if (prevLockIcon == null)
                {
                    var lockChild = prevButton.transform.Find("LockIcon");
                    if (lockChild != null) prevLockIcon = lockChild.gameObject;
                }

                if (prevArrowText != null)
                {
                    prevArrowText.gameObject.SetActive(false);
                }
            }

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

                if (nextArrowText != null)
                {
                    nextArrowText.gameObject.SetActive(false);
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
        /// Tombol Prev muncul jika area sebelumnya ada.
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
                ApplyButtonVisual(prevButton, prevLockIcon, prevArrowText, isUnlocked: true);
            }

            if (nextButton != null)
            {
                bool hasNextArea = currentArea < totalAreas - 1;
                // Tombol Next selalu muncul jika ada area berikutnya untuk memicu rasa penasaran pemain
                nextButton.gameObject.SetActive(hasNextArea);
                ApplyButtonVisual(nextButton, nextLockIcon, nextArrowText, canUnlockNextArea);
            }

            gameObject.SetActive(true);
        }

        /// <summary>
        /// Menerapkan status visual pada tombol navigasi (Unlocked/Locked, SpriteSwap, dan LockIcon).
        /// </summary>
        public void ApplyButtonVisual(Button button, GameObject lockIcon, TextMeshProUGUI arrowText, bool isUnlocked)
        {
            if (button == null) return;

            button.interactable = isUnlocked;

            var btnImage = button.GetComponent<Image>();
            if (btnImage != null)
            {
                if (isUnlocked)
                {
                    if (unlockedButtonSprite != null) btnImage.sprite = unlockedButtonSprite;
                    btnImage.color = Color.white;
                    button.transition = Selectable.Transition.SpriteSwap;
                    var ss = button.spriteState;
                    if (unlockedPressedSprite != null) ss.pressedSprite = unlockedPressedSprite;
                    button.spriteState = ss;
                }
                else
                {
                    if (lockedButtonSprite != null) btnImage.sprite = lockedButtonSprite;
                    btnImage.color = Color.white;
                    button.transition = Selectable.Transition.None;
                }
            }

            if (lockIcon != null)
            {
                lockIcon.SetActive(!isUnlocked);
            }

            if (arrowText != null)
            {
                arrowText.gameObject.SetActive(false);
            }
        }

        private void ApplyNextButtonVisual(bool isUnlocked)
        {
            ApplyButtonVisual(nextButton, nextLockIcon, nextArrowText, isUnlocked);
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
                bool hasPrev = currentPage > 0;
                ApplyButtonVisual(prevButton, prevLockIcon, prevArrowText, hasPrev);
            }

            if (nextButton != null)
            {
                bool hasNext = currentPage < totalPages - 1;
                ApplyButtonVisual(nextButton, nextLockIcon, nextArrowText, hasNext);
            }

            // Sembunyikan kontrol jika hanya ada 1 halaman
            gameObject.SetActive(totalPages > 1);
        }
    }
}
