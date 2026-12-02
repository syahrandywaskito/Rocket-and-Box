using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.Audio
{
    /// <summary>
    /// Memutar suara klik dan hover UI saat <see cref="Button"/> pada objek yang sama berinteraksi,
    /// dengan mengirim <see cref="AudioPlayRequest"/> lewat <see cref="AudioPlayRequestEventChannel"/>.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class AudioButtonClick : MonoBehaviour, IPointerEnterHandler
    {
        /// <summary>Channel tujuan permintaan putar suara.</summary>
        [SerializeField] private AudioPlayRequestEventChannel playRequestedChannel;

        /// <summary>ID event suara klik di AudioLibrary.</summary>
        [SerializeField] private string eventId = "ui_click";

        /// <summary>ID event suara hover di AudioLibrary.</summary>
        [SerializeField] private string hoverEventId = "ui_hover";

        /// <summary>Tombol yang dipantau.</summary>
        private Button button;

        /// <summary>
        /// Mengambil tombol dan mulai mendengarkan klik.
        /// </summary>
        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(HandleClicked);
        }

        /// <summary>
        /// Berhenti mendengarkan klik saat objek dihancurkan.
        /// </summary>
        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClicked);
            }
        }

        /// <summary>
        /// Memutar suara hover saat pointer masuk ke area tombol yang aktif.
        /// </summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && !button.interactable)
            {
                return;
            }

            RaiseAudioEvent(hoverEventId);
        }

        /// <summary>
        /// Mengirim permintaan putar suara klik.
        /// </summary>
        private void HandleClicked()
        {
            RaiseAudioEvent(eventId);
        }

        /// <summary>
        /// Mengirim permintaan putar suara ke channel jika valid.
        /// </summary>
        private void RaiseAudioEvent(string targetEventId)
        {
            if (playRequestedChannel == null || string.IsNullOrEmpty(targetEventId))
            {
                return;
            }

            playRequestedChannel.RaiseEvent(AudioPlayRequest.Create(targetEventId));
        }
    }
}
