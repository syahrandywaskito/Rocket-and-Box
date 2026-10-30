using UnityEngine;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menghubungkan visibilitas objek eksternal (seperti MainMenuRocket) agar otomatis aktif hanya saat MainMenuScreen aktif,
    /// dan otomatis mati (hide) saat user berpindah ke Level Select atau layar lainnya.
    /// </summary>
    [DisallowMultipleComponent]
    public class ScreenLinkedVisibility : MonoBehaviour
    {
        [Tooltip("Daftar GameObject yang visibilitasnya akan mengikuti status aktif komponen ini.")]
        [SerializeField] private GameObject[] targetObjects;

        private void OnEnable()
        {
            SetTargetsActive(true);
        }

        private void OnDisable()
        {
            SetTargetsActive(false);
        }

        private void SetTargetsActive(bool active)
        {
            if (targetObjects == null) return;

            for (int i = 0; i < targetObjects.Length; i++)
            {
                if (targetObjects[i] != null)
                {
                    targetObjects[i].SetActive(active);
                }
            }
        }
    }
}
