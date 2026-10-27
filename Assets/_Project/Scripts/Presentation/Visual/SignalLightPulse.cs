#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class SignalLightPulse : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private SpriteRenderer targetRenderer;

        [Header("Color & Alpha")]
        [SerializeField] private Color lightColor = new Color(0.263f, 1f, 0.384f, 1f); // #43FF62
        [SerializeField, Range(0f, 1f)] private float minAlpha = 0.2f;
        [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.95f;

        [Header("Pulse Speed (Berkedip Pelan)")]
        [SerializeField, Range(0.1f, 10f)] private float pulseSpeed = 2.5f;

        [Header("Scale Pulse Effect")]
        [SerializeField] private bool pulseScale = true;
        [SerializeField] private float minScale = 0.75f;
        [SerializeField] private float maxScale = 1.05f;

        private void Awake()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
            }
        }

        private void Reset()
        {
            targetRenderer = GetComponent<SpriteRenderer>();
            lightColor = new Color(0.263f, 1f, 0.384f, 1f);
        }

        private void Update()
        {
            if (targetRenderer == null) return;

            float currentTime = Application.isPlaying ? Time.time : GetEditorTime();
            float wave = (Mathf.Sin(currentTime * pulseSpeed) + 1f) * 0.5f;

            Color c = lightColor;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, wave);
            targetRenderer.color = c;

            if (pulseScale)
            {
                float s = Mathf.Lerp(minScale, maxScale, wave);
                transform.localScale = new Vector3(s, s, 1f);
            }
        }

        private float GetEditorTime()
        {
#if UNITY_EDITOR
            return (float)EditorApplication.timeSinceStartup;
#else
            return 0f;
#endif
        }
    }
}
