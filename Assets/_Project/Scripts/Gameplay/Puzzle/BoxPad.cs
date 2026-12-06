using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Kelas dasar untuk platform penerima kargo Box yang memeriksa kesesuaian warna dan memicu pelepasan dari pengait roket.
    /// </summary>
    public abstract class BoxPad : MonoBehaviour, IPuzzleColorEntity
    {
        [Header("Color Requirement")]

        /// <summary>Pilihan tipe warna pad dari Inspector.</summary>
        [SerializeField] private BoxColorType acceptedColorType = BoxColorType.Red;

        /// <summary>Definisi warna kargo yang diterima oleh pad ini.</summary>
        [SerializeField] private BoxColorDefinition acceptedColor;

        /// <summary>Event saat definisi warna pad berubah.</summary>
        public event System.Action OnColorDefinitionChanged;

        /// <summary>Event interface IPuzzleColorEntity.</summary>
        public event System.Action OnColorChanged;

        public Color GetCurrentModulateColor()
        {
            if (acceptedColor != null) return acceptedColor.ModulateColor;
            return BoxColorDefinition.GetDefaultColor(acceptedColorType);
        }

        public Sprite GetCurrentSymbolSprite()
        {
            if (acceptedColor != null) return acceptedColor.SymbolSprite;
            return null;
        }

        /// <summary>
        /// Mendapatkan enum tipe warna yang diterima.
        /// </summary>
        public BoxColorType AcceptedColorType => acceptedColorType;

        /// <summary>Implementasi antarmuka IPuzzleColorEntity.</summary>
        public BoxColorType ColorType => acceptedColorType;

        /// <summary>Kargo Box berwarna cocok yang saat ini sedang berada di atas pad (salah satu, untuk kompatibilitas).</summary>
        private Box currentOccupyingBox;

        /// <summary>Daftar seluruh kargo Box berwarna cocok yang saat ini berada di atas pad.</summary>
        private readonly System.Collections.Generic.HashSet<Box> occupyingBoxes = new System.Collections.Generic.HashSet<Box>();

        /// <summary>
        /// Mendapatkan definisi warna yang diterima pad ini.
        /// </summary>
        public BoxColorDefinition AcceptedColor => acceptedColor;

        /// <summary>
        /// Mendapatkan kargo Box yang saat ini sedang berada di atas pad (null jika kosong).
        /// </summary>
        public Box CurrentOccupyingBox => currentOccupyingBox;

        /// <summary>
        /// Mendapatkan jumlah Box berwarna cocok yang saat ini berada di atas pad.
        /// </summary>
        public virtual int OccupyingBoxCount => occupyingBoxes.Count;

        /// <summary>
        /// Mendapatkan status apakah pad saat ini sedang ditempati oleh setidaknya satu Box dengan warna yang cocok.
        /// </summary>
        public virtual bool HasMatchingBox => OccupyingBoxCount > 0;

        /// <summary>
        /// Menginisialisasi komponen dan mencari SpriteRenderer otomatis jika belum diisi.
        /// </summary>
        protected virtual void Awake()
        {
            SyncAcceptedColor();
        }

        protected virtual void OnValidate()
        {
            SyncAcceptedColor();
        }

        /// <summary>
        /// Menyelaraskan AcceptedColor dengan acceptedColorType.
        /// </summary>
        public void SyncAcceptedColor()
        {
            if (acceptedColor == null || acceptedColor.ColorType != acceptedColorType)
            {
                var palette = BoxColorPalette.Instance;
                if (palette != null)
                {
                    var def = palette.GetDefinition(acceptedColorType);
                    if (def != null)
                    {
                        acceptedColor = def;
                    }
                }
            }

            OnColorDefinitionChanged?.Invoke();
            OnColorChanged?.Invoke();
        }

        /// <summary>
        /// Mengatur definisi warna pad secara dinamis (misal pada pengujian unit).
        /// </summary>
        /// <param name="newAcceptedColor">Definisi warna baru.</param>
        public virtual void SetAcceptedColor(BoxColorDefinition newAcceptedColor)
        {
            acceptedColor = newAcceptedColor;
            if (acceptedColor != null)
            {
                acceptedColorType = acceptedColor.ColorType;
            }
            OnColorDefinitionChanged?.Invoke();
            OnColorChanged?.Invoke();
        }

        /// <summary>
        /// Mengatur tipe warna pad secara dinamis lewat enum.
        /// </summary>
        /// <param name="newType">Tipe warna baru.</param>
        public virtual void SetAcceptedColorType(BoxColorType newType)
        {
            acceptedColorType = newType;
            SyncAcceptedColor();
        }

        /// <summary>
        /// Memeriksa apakah warna Box tertentu cocok dengan warna yang diterima pad ini.
        /// </summary>
        /// <param name="box">Objek Box yang diperiksa.</param>
        /// <returns>True jika warna identitas cocok sempurna.</returns>
        public bool IsColorMatching(Box box)
        {
            if (box == null)
            {
                return false;
            }

            if (acceptedColorType == BoxColorType.Any)
            {
                return true;
            }

            if (acceptedColor != null)
            {
                if (box.ColorDefinition != null)
                {
                    return box.ColorDefinition == acceptedColor || box.ColorDefinition.ColorType == acceptedColorType;
                }
                return box.ColorType == acceptedColorType;
            }

            return box.ColorType == acceptedColorType;
        }

        /// <summary>
        /// Memproses kontak saat collider objek lain memasuki area trigger pad.
        /// </summary>
        /// <param name="other">Collider objek yang menyentuh pad.</param>
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null)
            {
                return;
            }

            Box candidateBox = other.GetComponentInParent<Box>();
            if (candidateBox == null || !IsColorMatching(candidateBox))
            {
                return;
            }

            // Lepaskan kargo secara otomatis hanya saat kargo baru masuk ke area pad dari udara
            if (candidateBox.IsCarried)
            {
                candidateBox.ReleaseFromCarrier();
            }

            if (occupyingBoxes.Add(candidateBox))
            {
                currentOccupyingBox = candidateBox;
                OnMatchingBoxEnter(candidateBox);
            }
        }

        private readonly System.Collections.Generic.HashSet<Collider2D> nonBoxColliders = new System.Collections.Generic.HashSet<Collider2D>();
        private readonly System.Collections.Generic.Dictionary<Collider2D, Box> cachedBoxes =
            new System.Collections.Generic.Dictionary<Collider2D, Box>();

        private Box GetCachedBox(Collider2D other)
        {
            if (nonBoxColliders.Contains(other))
            {
                return null;
            }

            if (!cachedBoxes.TryGetValue(other, out Box box))
            {
                box = other.GetComponentInParent<Box>();
                if (box != null)
                {
                    cachedBoxes[other] = box;
                }
                else
                {
                    nonBoxColliders.Add(other);
                }
            }

            return box;
        }

        private void OnDisable()
        {
            cachedBoxes.Clear();
            nonBoxColliders.Clear();
        }

        /// <summary>
        /// Memastikan kargo yang berada di pad tetap tercatat jika belum terdaftar sebelumnya, tanpa memaksa pelepasan.
        /// </summary>
        /// <param name="other">Collider objek yang berada di dalam trigger pad.</param>
        private void OnTriggerStay2D(Collider2D other)
        {
            if (other == null)
            {
                return;
            }

            Box candidateBox = GetCachedBox(other);
            if (candidateBox == null || !IsColorMatching(candidateBox))
            {
                return;
            }

            // Catat kargo yang menempati pad jika belum terdaftar dan tidak sedang dibawa roket
            if (!candidateBox.IsCarried && occupyingBoxes.Add(candidateBox))
            {
                currentOccupyingBox = candidateBox;
                OnMatchingBoxEnter(candidateBox);
            }
        }

        /// <summary>
        /// Memproses saat collider kargo meninggalkan area pad.
        /// </summary>
        /// <param name="other">Collider objek yang keluar.</param>
        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null || occupyingBoxes.Count == 0)
            {
                return;
            }

            Box exitingBox = other.GetComponentInParent<Box>();
            if (exitingBox != null && !exitingBox.IsLocked && occupyingBoxes.Remove(exitingBox))
            {
                if (currentOccupyingBox == exitingBox)
                {
                    currentOccupyingBox = occupyingBoxes.Count > 0 ? GetAnyOccupyingBox() : null;
                }

                OnMatchingBoxExit(exitingBox);
            }
        }

        private Box GetAnyOccupyingBox()
        {
            foreach (Box box in occupyingBoxes)
            {
                return box;
            }

            return null;
        }

        /// <summary>
        /// Hook metode virtual yang dipanggil saat Box berwarna cocok mendarat di atas pad.
        /// </summary>
        /// <param name="box">Objek Box yang mendarat.</param>
        protected virtual void OnMatchingBoxEnter(Box box) { }

        /// <summary>
        /// Hook metode virtual yang dipanggil saat Box berwarna cocok diangkat atau meninggalkan pad.
        /// </summary>
        /// <param name="box">Objek Box yang meninggalkan pad.</param>
        protected virtual void OnMatchingBoxExit(Box box) { }
    }
}
