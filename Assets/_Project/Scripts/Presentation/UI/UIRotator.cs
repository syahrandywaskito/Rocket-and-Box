using UnityEngine;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Memutar Transform atau RectTransform secara konstan dan terus-menerus (misal untuk rotasi visual Planet).
    /// </summary>
    [DisallowMultipleComponent]
    public class UIRotator : MonoBehaviour
    {
        [Tooltip("Kecepatan rotasi dalam derajat per detik (positif = berlawanan jarum jam, negatif = searah jarum jam).")]
        [SerializeField] private float rotationSpeed = -15f;

        [Tooltip("Gunakan unscaled time agar tetap berotasi saat game di-pause.")]
        [SerializeField] private bool useUnscaledTime = true;

        /// <summary>Kecepatan rotasi dalam derajat per detik.</summary>
        public float RotationSpeed
        {
            get => rotationSpeed;
            set => rotationSpeed = value;
        }

        private void Update()
        {
            if (Mathf.Approximately(rotationSpeed, 0f)) return;
            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            transform.Rotate(0f, 0f, rotationSpeed * dt);
        }
    }
}
