using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Membuat objek ini bertahan antar scene (<see cref="Object.DontDestroyOnLoad(Object)"/>) dan
    /// menghancurkan salinan ganda yang muncul saat scene awal dimuat ulang. Bukan singleton: tidak ada akses global.
    /// </summary>
    public sealed class PersistAcrossScenes : MonoBehaviour
    {
        /// <summary>
        /// Menghancurkan diri jika sudah ada salinan lain yang bertahan; jika tidak, ditandai agar tidak ikut dihancurkan saat pindah scene.
        /// </summary>
        private void Awake()
        {
            PersistAcrossScenes[] instances = FindObjectsByType<PersistAcrossScenes>(FindObjectsInactive.Include);
            for (int index = 0; index < instances.Length; index++)
            {
                PersistAcrossScenes other = instances[index];
                if (other != this && other.gameObject.name == gameObject.name && other.gameObject.scene.name == "DontDestroyOnLoad")
                {
                    Destroy(gameObject);
                    return;
                }
            }

            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }
    }
}
