using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Membuat objek ini bertahan antar scene (<see cref="Object.DontDestroyOnLoad(Object)"/>) dan
    /// menghancurkan salinan ganda yang muncul saat scene awal dimuat ulang. Bukan singleton: tidak ada akses global.
    /// </summary>
    public sealed class PersistAcrossScenes : MonoBehaviour
    {
        private static readonly System.Collections.Generic.HashSet<string> ActivePersistedNames = new System.Collections.Generic.HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ActivePersistedNames.Clear();
        }

        /// <summary>
        /// Menghancurkan diri jika sudah ada salinan lain yang bertahan; jika tidak, ditandai agar tidak ikut dihancurkan saat pindah scene.
        /// </summary>
        private void Awake()
        {
            if (!ActivePersistedNames.Add(gameObject.name))
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (gameObject.scene.name == "DontDestroyOnLoad")
            {
                ActivePersistedNames.Remove(gameObject.name);
            }
        }
    }
}
