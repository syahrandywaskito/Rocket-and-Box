using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Menyimulasikan interaksi fisik sulur tanaman/tali yang tergantung dari langit-langit (ceiling).
    /// Berayun lembut dengan angin saat diam, dan saat ditabrak/disenggol roket akan terdorong ke samping
    /// secara elastis persis seperti tali, lalu berayun pendulum (spring-damped oscillation).
    /// Mengirimkan parameter deformasi ke VineHangingLit.shader via MaterialPropertyBlock.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    public class InteractiveVine : MonoBehaviour
    {
        [Header("Physics & Pendulum Tuning")]
        [Tooltip("Kekakuan pegas ayunan tali setelah dilepas.")]
        [SerializeField] private float springStiffness = 28f;

        [Tooltip("Peredam osilasi ayunan (semakin besar semakin cepat tenang).")]
        [SerializeField] private float damping = 3.2f;

        [Tooltip("Maksimum simpangan dorongan horizontal dalam satuan local unit.")]
        [SerializeField] private float maxPushOffset = 2.2f;

        [Tooltip("Pengali impuls tendangan saat roket keluar dari sulur.")]
        [SerializeField] private float exitImpulseMultiplier = 0.6f;

        [Header("Anchor Dimensions")]
        [Tooltip("Titik anchor langit-langit (ujung atas yang terkunci).")]
        [SerializeField] private float ceilingY = 4.52f;

        [Tooltip("Ujung bawah sulur yang bebas menggantung.")]
        [SerializeField] private float tipY = -4.52f;

        [Header("Interaction Filter")]
        [Tooltip("Layer objek yang dapat mendorong sulur.")]
        [SerializeField] private LayerMask interactableLayers = ~0;

        private SpriteRenderer spriteRenderer;
        private MaterialPropertyBlock propBlock;

        private float currentPushOffset;
        private float currentPushVelocity;
        private float currentContactY;
        private float currentTipLag;

        private Rigidbody2D currentInteractingBody;
        private Vector2 lastBodyVelocity;
        private float lastInteractionTime;

        private static readonly int PropPushOffset = Shader.PropertyToID("_PushOffset");
        private static readonly int PropContactY = Shader.PropertyToID("_ContactY");
        private static readonly int PropTipLag = Shader.PropertyToID("_TipLag");
        private static readonly int PropCeilingY = Shader.PropertyToID("_CeilingY");
        private static readonly int PropTipY = Shader.PropertyToID("_TipY");

        private void Awake()
        {
            Initialize();
        }

        private void OnEnable()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (propBlock == null)
            {
                propBlock = new MaterialPropertyBlock();
            }

            if (spriteRenderer != null && spriteRenderer.sprite != null)
            {
                Bounds bounds = spriteRenderer.sprite.bounds;
                ceilingY = bounds.max.y;
                tipY = bounds.min.y;
            }

            currentContactY = (ceilingY + tipY) * 0.5f;
            UpdateShaderProperties();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleTriggerContact(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HandleTriggerContact(other);
        }

        private void HandleTriggerContact(Collider2D other)
        {
            if (!IsInteractable(other, out Rigidbody2D rb))
            {
                return;
            }

            currentInteractingBody = rb;
            lastBodyVelocity = rb.linearVelocity;
            lastInteractionTime = Time.time;

            Vector3 worldPos = other.bounds.center;
            Vector3 localPos = transform.InverseTransformPoint(worldPos);

            // Batasi titik kontak Y
            currentContactY = Mathf.Clamp(localPos.y, tipY + 0.3f, ceilingY - 0.3f);

            // Tentukan arah dorongan dari kecepatan roket atau deviasi posisi
            float pushDir = 1f;
            if (Mathf.Abs(rb.linearVelocity.x) > 0.05f)
            {
                pushDir = Mathf.Sign(rb.linearVelocity.x);
            }
            else if (Mathf.Abs(localPos.x) > 0.02f)
            {
                pushDir = Mathf.Sign(localPos.x);
            }

            // Hitung seberapa jauh sulur harus terdorong keluar dari badan roket
            float colliderRadius = Mathf.Max(other.bounds.extents.x, 0.6f);
            float penetration = Mathf.Clamp01(1.0f - (Mathf.Abs(localPos.x) / (colliderRadius + 0.5f)));
            float velocityBoost = Mathf.Abs(rb.linearVelocity.x) * 0.15f;

            float targetPush = pushDir * (penetration * 1.2f + velocityBoost + 0.3f);
            targetPush = Mathf.Clamp(targetPush, -maxPushOffset, maxPushOffset);

            // Interpolasi dorongan tali
            float lerpSpeed = Application.isPlaying ? (Time.deltaTime * 24f) : 1f;
            currentPushOffset = Mathf.Lerp(currentPushOffset, targetPush, lerpSpeed);
            currentPushVelocity = rb.linearVelocity.x * 0.4f;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (currentInteractingBody != null && other.attachedRigidbody == currentInteractingBody)
            {
                // Lepaskan dengan sentakan impuls kecepatan roket
                currentPushVelocity = lastBodyVelocity.x * exitImpulseMultiplier;
                currentInteractingBody = null;
            }
        }

        private void Update()
        {
            float dt = Application.isPlaying ? Time.deltaTime : 0.016f;

            // Timeout pelindung jika OnTriggerExit2D terlewat karena teleportasi/disable roket
            if (currentInteractingBody != null && Time.time - lastInteractionTime > 0.15f)
            {
                currentInteractingBody = null;
            }

            // Simulasi fisika bandul pegas (harmonic oscillation) saat bebas
            if (currentInteractingBody == null)
            {
                float springForce = -springStiffness * currentPushOffset;
                float dampingForce = -damping * currentPushVelocity;

                currentPushVelocity += (springForce + dampingForce) * dt;
                currentPushOffset += currentPushVelocity * dt;
            }

            // Efek lag inersia ujung bawah tali
            currentTipLag = Mathf.Lerp(currentTipLag, -currentPushVelocity * 0.15f, dt * 10f);

            UpdateShaderProperties();
        }

        private void UpdateShaderProperties()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.GetPropertyBlock(propBlock);
            propBlock.SetFloat(PropPushOffset, currentPushOffset);
            propBlock.SetFloat(PropContactY, currentContactY);
            propBlock.SetFloat(PropTipLag, currentTipLag);
            propBlock.SetFloat(PropCeilingY, ceilingY);
            propBlock.SetFloat(PropTipY, tipY);
            spriteRenderer.SetPropertyBlock(propBlock);
        }

        private bool IsInteractable(Collider2D col, out Rigidbody2D rb)
        {
            rb = null;
            if (col == null)
            {
                return false;
            }

            int layerMask = 1 << col.gameObject.layer;
            if ((interactableLayers.value & layerMask) == 0)
            {
                return false;
            }

            rb = col.attachedRigidbody;
            return rb != null;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.7f);
            Vector3 top = transform.TransformPoint(new Vector3(0, ceilingY, 0));
            Vector3 bot = transform.TransformPoint(new Vector3(0, tipY, 0));
            Gizmos.DrawLine(top, bot);
            Gizmos.DrawWireSphere(top, 0.15f);
            Gizmos.DrawWireSphere(bot, 0.15f);
        }
    }
}
