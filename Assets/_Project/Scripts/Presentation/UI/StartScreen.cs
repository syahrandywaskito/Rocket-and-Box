using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Layar klik/tap pertama yang membuka kebijakan audio browser WebGL dan melanjutkan ke Main Menu.
    /// </summary>
    public class StartScreen : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Button startButton;

        [Header("Router Reference")]
        [SerializeField] private ScreenRouter screenRouter;

        /// <summary>Event aksi yang dipicu saat pemain melakukan klik pertama.</summary>
        public event Action OnStartInteracted;

        private void Awake()
        {
            if (startButton != null)
            {
                startButton.onClick.AddListener(HandleStartClicked);
            }
        }

        private void OnDestroy()
        {
            if (startButton != null)
            {
                startButton.onClick.RemoveListener(HandleStartClicked);
            }
        }

        private void HandleStartClicked()
        {
            ScreenRouter.HasPassedStartScreen = true;
            OnStartInteracted?.Invoke();

            if (screenRouter != null)
            {
                screenRouter.ShowMainMenu();
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
