using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.Audio
{
    /// <summary>
    /// Memutar suara klik UI saat <see cref="Button"/> pada objek yang sama diklik,
    /// dengan mengirim <see cref="AudioPlayRequest"/> lewat <see cref="AudioPlayRequestEventChannel"/>.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class AudioButtonClick : MonoBehaviour
    {
        /// <summary>Channel tujuan permintaan putar suara.</summary>
        [SerializeField] private AudioPlayRequestEventChannel playRequestedChannel;

        /// <summary>ID event suara klik di AudioLibrary.</summary>
        [SerializeField] private string eventId = "ui_click";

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
        /// Mengirim permintaan putar suara klik.
        /// </summary>
        private void HandleClicked()
        {
            if (playRequestedChannel == null || string.IsNullOrEmpty(eventId))
            {
                return;
            }

            playRequestedChannel.RaiseEvent(AudioPlayRequest.Create(eventId));
        }
    }
}
