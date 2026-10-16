using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Trigger audio berbasis posisi (padanan <c>AudioTrigger2D</c> di EchoForge Godot): memutar suara
    /// di posisi objek ini saat sebuah collider pada layer yang dipilih masuk ke area trigger.
    /// Collider pada objek ini harus berstatus Is Trigger. Hanya memeriksa layer, tidak mengenal tipe Gameplay.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class AudioTrigger2D : AudioTrigger
    {
        [Header("Trigger")]

        /// <summary>Layer collider yang memicu suara saat masuk area.</summary>
        [SerializeField] private LayerMask triggerLayers;

        /// <summary>Jika true, suara dihentikan saat collider pemicu keluar dari area (berguna untuk suara berulang).</summary>
        [SerializeField] private bool shouldStopOnExit;

        /// <summary>
        /// Memutar suara saat collider pada layer pemicu masuk area.
        /// </summary>
        /// <param name="other">Collider yang masuk.</param>
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsInTriggerLayers(other))
            {
                Play();
            }
        }

        /// <summary>
        /// Menghentikan suara saat collider pada layer pemicu keluar area, jika diminta.
        /// </summary>
        /// <param name="other">Collider yang keluar.</param>
        private void OnTriggerExit2D(Collider2D other)
        {
            if (shouldStopOnExit && IsInTriggerLayers(other))
            {
                Stop();
            }
        }

        /// <summary>
        /// Menyatakan apakah layer collider termasuk layer pemicu.
        /// </summary>
        /// <param name="other">Collider yang diperiksa.</param>
        /// <returns>True jika layernya termasuk layer pemicu.</returns>
        private bool IsInTriggerLayers(Collider2D other)
        {
            return (triggerLayers.value & (1 << other.gameObject.layer)) != 0;
        }
    }
}
