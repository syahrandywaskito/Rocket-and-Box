using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// ScriptableObject data tutorial untuk satu mekanik baru (PRD 9.7, ARCHITECTURE 9.4).
    /// Struktur siap pakai untuk teks dan animasi per ControlScheme tanpa isi konten hardcoded.
    /// </summary>
    [CreateAssetMenu(fileName = "TutorialData", menuName = "Project Rocket/Data/Tutorial Data")]
    public class TutorialData : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("ID unik mekanik (misal: 'CargoGrab', 'SwitchPad').")]
        [SerializeField] private string mechanicId = "NewMechanic";

        [Header("Text Content")]
        [Tooltip("Penjelasan singkat untuk skema kontrol Keyboard.")]
        [TextArea(2, 4)]
        [SerializeField] private string keyboardDescription;

        [Tooltip("Penjelasan singkat untuk skema kontrol Touch.")]
        [TextArea(2, 4)]
        [SerializeField] private string touchDescription;

        [Header("Animation - Sprite Sequence (Utama)")]
        [Tooltip("Urutan frame sprite untuk diputar berulang.")]
        [SerializeField] private Sprite[] animationFrames;

        [Tooltip("Kecepatan frame per detik (fps).")]
        [SerializeField] private float framesPerSecond = 8f;

        [Header("Animation - Transform Preset (Cadangan)")]
        [Tooltip("Nama/ID preset animasi engine jika tidak memakai sprite sequence.")]
        [SerializeField] private string transformAnimationPreset;

        /// <summary>
        /// Mendapatkan ID unik mekanik ini.
        /// </summary>
        public string MechanicId => mechanicId;

        /// <summary>
        /// Mendapatkan deskripsi tutorial sesuai skema kontrol aktif.
        /// </summary>
        public string GetDescription(ControlScheme scheme)
        {
            return scheme == ControlScheme.Touch ? touchDescription : keyboardDescription;
        }

        /// <summary>
        /// Frame animasi urutan sprite.
        /// </summary>
        public Sprite[] AnimationFrames => animationFrames;

        /// <summary>
        /// Kecepatan fps animasi.
        /// </summary>
        public float FramesPerSecond => framesPerSecond;

        /// <summary>
        /// Preset animasi engine alternatif.
        /// </summary>
        public string TransformAnimationPreset => transformAnimationPreset;
    }
}
