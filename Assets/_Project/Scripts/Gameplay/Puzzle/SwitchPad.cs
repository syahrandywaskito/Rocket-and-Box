using System.Collections;
using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Pad sakelar yang mendeteksi keberadaan Box berwarna cocok dan memicu perubahan status buka/tutup pada Pintu.
    /// </summary>
    public class SwitchPad : BoxPad, ISwitchStateProvider
    {
        [Header("Requirement")]

        /// <summary>Jumlah Box berwarna cocok yang harus berada di atas pad agar sakelar aktif (PRD 3.2, ARCHITECTURE 9.4).</summary>
        [Tooltip("Jumlah kargo Box yang harus berada di atas pad agar pintu terbuka (default: 1).")]
        [SerializeField] private int requiredBoxCount = 1;

        /// <summary>Status apakah sakelar sedang aktif (ditekan oleh jumlah Box yang memenuhi syarat).</summary>
        private bool isSwitchActive;

        /// <summary>Status apakah kabel LineRenderer sedang mentransmisikan sinyal data pembuka pintu.</summary>
        private bool isTransmittingSignal;

        /// <summary>Event lokal saat status sakelar berubah (true = aktif/tertekan, false = nonaktif/lepas).</summary>
        public event System.Action<bool> OnSwitchStateChanged;

        /// <summary>Event lokal saat jumlah box di atas sakelar berubah (current, required).</summary>
        public event System.Action<int, int> OnCountChanged;

        /// <summary>Event saat kargo Box telah selesai diserap (animasi squash tuntas) disertai letupan partikel.</summary>
        public event System.Action<Vector3, Color> OnBoxAbsorbed;

        /// <summary>
        /// Mendapatkan jumlah Box yang disyaratkan untuk mengaktifkan sakelar ini.
        /// </summary>
        public int RequiredBoxCount => requiredBoxCount;

        /// <summary>Jumlah kargo Box yang telah masuk dan diserap oleh sakelar ini.</summary>
        private int depositedBoxCount;

        /// <summary>
        /// Mendapatkan jumlah Box yang telah diserap oleh sakelar ini.
        /// </summary>
        public override int OccupyingBoxCount => depositedBoxCount;

        /// <summary>
        /// Mendapatkan jumlah Box yang saat ini telah diserap sakelar ini.
        /// </summary>
        public int CurrentCount => depositedBoxCount;

        /// <summary>
        /// Implementasi antarmuka ISwitchStateProvider untuk current count.
        /// </summary>
        int ISwitchStateProvider.CurrentCount => depositedBoxCount;

        /// <summary>
        /// Mendapatkan status apakah sakelar saat ini sedang aktif ditekan oleh Box yang cocok (jumlah Box >= requiredBoxCount).
        /// </summary>
        public bool IsActive => isSwitchActive;

        /// <summary>
        /// Implementasi antarmuka ISwitchStateProvider untuk required count.
        /// </summary>
        int ISwitchStateProvider.RequiredCount => requiredBoxCount;

        /// <summary>
        /// Mengatur jumlah Box yang dibutuhkan pad ini secara dinamis (misal konfigurasi level atau pengujian unit).
        /// </summary>
        /// <param name="count">Jumlah Box minimal.</param>
        public void SetRequiredBoxCount(int count)
        {
            requiredBoxCount = Mathf.Max(1, count);
            UpdateSwitchState();
            OnCountChanged?.Invoke(OccupyingBoxCount, requiredBoxCount);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            requiredBoxCount = Mathf.Max(1, requiredBoxCount);
            OnCountChanged?.Invoke(OccupyingBoxCount, requiredBoxCount);
        }

        /// <summary>Daftar box yang telah memasuki area trigger pad dan sedang menunggu mendarat/menabrak platform.</summary>
        private readonly System.Collections.Generic.HashSet<Box> pendingBoxes = new System.Collections.Generic.HashSet<Box>();

        /// <summary>Daftar box yang sedang dalam proses animasi penyerapan squash.</summary>
        private readonly System.Collections.Generic.HashSet<Box> absorbingBoxes = new System.Collections.Generic.HashSet<Box>();

        private void OnDisable()
        {
            StopAllCoroutines();
            pendingBoxes.Clear();
            absorbingBoxes.Clear();
            cachedBoxes.Clear();
            isTransmittingSignal = false;
        }

        /// <summary>
        /// Dipanggil saat Box berwarna cocok masuk ke area trigger SwitchPad: melepaskan kargo dari roket,
        /// membiarkan box jatuh bebas secara fisika hingga menyentuh tabrakan/platform solid SwitchPad,
        /// baru kemudian melakukan squash di posisi jatuhnya (tanpa ditarik ke tengah), letupan partikel terang,
        /// dan transmisi data pembuka pintu via LineRenderer.
        /// </summary>
        /// <param name="box">Objek Box yang masuk.</param>
        protected override void OnMatchingBoxEnter(Box box)
        {
            base.OnMatchingBoxEnter(box);
            if (box == null)
            {
                return;
            }

            // Di EditMode (misal unit test), langsung konsumsi dan selesaikan secara sinkron
            if (!Application.isPlaying)
            {
                depositedBoxCount++;
                UpdateSwitchState();
                OnCountChanged?.Invoke(depositedBoxCount, requiredBoxCount);
                box.gameObject.SetActive(false);
                DestroyImmediate(box.gameObject);
                return;
            }

            // Lepaskan kargo dari pengait roket agar jatuh bebas secara fisika ke platform
            if (box.IsCarried)
            {
                box.ReleaseFromCarrier();
            }

            if (!absorbingBoxes.Contains(box) && pendingBoxes.Add(box))
            {
                StartCoroutine(WaitForBoxLandingRoutine(box));
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandlePlatformCollision(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            HandlePlatformCollision(collision);
        }

        private readonly System.Collections.Generic.Dictionary<Collider2D, Box> cachedBoxes =
            new System.Collections.Generic.Dictionary<Collider2D, Box>();

        private void HandlePlatformCollision(Collision2D collision)
        {
            if (collision == null || collision.collider == null)
            {
                return;
            }

            Collider2D col = collision.collider;
            if (!cachedBoxes.TryGetValue(col, out Box candidateBox))
            {
                candidateBox = col.GetComponentInParent<Box>();
                cachedBoxes[col] = candidateBox;
            }

            if (candidateBox != null && IsColorMatching(candidateBox))
            {
                StartAbsorbingBox(candidateBox);
            }
        }

        private IEnumerator WaitForBoxLandingRoutine(Box box)
        {
            float timer = 0f;
            const float maxWaitSeconds = 1.2f;

            while (timer < maxWaitSeconds)
            {
                if (box == null || absorbingBoxes.Contains(box))
                {
                    yield break;
                }

                // Cek apakah box sudah mendarat di permukaan platform atau berhenti meluncur di atas pad
                if (box.Rigidbody != null && Mathf.Abs(box.Rigidbody.linearVelocity.y) < 0.08f && box.transform.position.y <= transform.position.y + 0.6f)
                {
                    StartAbsorbingBox(box);
                    yield break;
                }

                timer += Time.deltaTime;
                yield return null;
            }

            // Fallback timeout pengaman agar gameplay tidak pernah macet
            if (box != null && !absorbingBoxes.Contains(box))
            {
                StartAbsorbingBox(box);
            }
        }

        private void StartAbsorbingBox(Box box)
        {
            if (box == null || absorbingBoxes.Contains(box))
            {
                return;
            }

            if (box.IsCarried)
            {
                box.ReleaseFromCarrier();
            }

            absorbingBoxes.Add(box);
            pendingBoxes.Remove(box);

            StartCoroutine(AbsorbBoxRoutine(box));
        }

        private IEnumerator AbsorbBoxRoutine(Box box)
        {
            if (box == null)
            {
                yield break;
            }

            // Matikan collider dan interaksi fisika saat squash dimulai di permukaan tabrakan pad
            Collider2D[] colliders = box.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }

            if (box.Rigidbody != null)
            {
                box.Rigidbody.linearVelocity = Vector2.zero;
                box.Rigidbody.angularVelocity = 0f;
                box.Rigidbody.simulated = false;
            }

            Transform boxTransform = box.transform;
            Vector3 startScale = boxTransform.localScale;
            Vector3 startPos = boxTransform.position;
            Color boxColor = box.GetCurrentModulateColor();

            const float squashDuration = 0.22f;
            float elapsed = 0f;

            while (elapsed < squashDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / squashDuration);

                // Kurva percepatan squash: melebar horizontal dan memipih vertikal
                float squashT = t * t;
                float currentScaleX = Mathf.Lerp(startScale.x, startScale.x * 1.48f, squashT);
                float currentScaleY = Mathf.Lerp(startScale.y, startScale.y * 0.10f, squashT);
                float currentPosY = Mathf.Lerp(startPos.y, startPos.y - 0.08f, squashT);

                if (boxTransform != null)
                {
                    boxTransform.localScale = new Vector3(currentScaleX, currentScaleY, startScale.z);
                    // Pertahankan posisi X asli tempat box menabrak/mendarat, jangan digeser ke tengah!
                    boxTransform.position = new Vector3(startPos.x, currentPosY, startPos.z);
                }

                yield return null;
            }

            Vector3 finalPos = (boxTransform != null) ? boxTransform.position : startPos;

            if (box != null && box.gameObject != null)
            {
                box.gameObject.SetActive(false);
                Destroy(box.gameObject);
            }

            // Letupan partikel spark terang saat box hilang
            OnBoxAbsorbed?.Invoke(finalPos, boxColor);

            // Tambahkan counter kargo dan perbarui visual Cue (Empty -> Fill)
            depositedBoxCount++;
            OnCountChanged?.Invoke(depositedBoxCount, requiredBoxCount);

            // Jika kuota sakelar terpenuhi, transmisikan data via kabel LineRenderer menuju Door
            if (depositedBoxCount >= requiredBoxCount)
            {
                if (!isSwitchActive && !isTransmittingSignal)
                {
                    SwitchPadWire wire = GetComponent<SwitchPadWire>() ?? GetComponentInChildren<SwitchPadWire>();
                    if (wire != null && wire.TargetDoor != null && Application.isPlaying)
                    {
                        isTransmittingSignal = true;
                        wire.TransmitSignal(() =>
                        {
                            isTransmittingSignal = false;
                            SetSwitchActive(true);
                        });
                    }
                    else
                    {
                        SetSwitchActive(true);
                    }
                }
            }
        }

        /// <summary>
        /// Box yang telah masuk dan diserap oleh SwitchPad bersifat permanen sehingga tidak mengurangi hitungan.
        /// </summary>
        /// <param name="box">Objek Box yang keluar.</param>
        protected override void OnMatchingBoxExit(Box box)
        {
            // Sengaja dikosongkan: Box yang diserap tidak mengurangi counter sakelar
        }

        /// <summary>
        /// Mereset hitungan kargo yang telah diserap (misal saat restart level atau pengujian unit).
        /// </summary>
        public void ResetDepositedBoxes()
        {
            StopAllCoroutines();
            pendingBoxes.Clear();
            absorbingBoxes.Clear();
            isTransmittingSignal = false;
            SwitchPadWire wire = GetComponent<SwitchPadWire>() ?? GetComponentInChildren<SwitchPadWire>();
            if (wire != null)
            {
                wire.ResetSignal();
            }

            depositedBoxCount = 0;
            UpdateSwitchState();
            OnCountChanged?.Invoke(depositedBoxCount, requiredBoxCount);
        }

        /// <summary>
        /// Memperbarui status aktif sakelar berdasarkan jumlah Box saat ini di atas pad.
        /// </summary>
        private void UpdateSwitchState()
        {
            bool shouldBeActive = OccupyingBoxCount >= requiredBoxCount;
            SetSwitchActive(shouldBeActive);
        }

        /// <summary>
        /// Mengubah status aktif sakelar dan menyiarkan sinyal ke seluruh pendengar (seperti Pintu).
        /// </summary>
        /// <param name="active">Status aktif baru.</param>
        public void SetSwitchActive(bool active)
        {
            if (isSwitchActive == active)
            {
                return;
            }

            isSwitchActive = active;
            OnSwitchStateChanged?.Invoke(isSwitchActive);
        }
    }
}
