using ProjectRocket.Presentation.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectRocket.Editor.Setup
{
    /// <summary>
    /// Alat otomatisasi untuk mengganti MusicToggle dan SfxToggle dengan UI Slider standar di scene MainMenu.unity.
    /// Menu: Tools/Rocket/Setup/Setup Settings Sliders in MainMenu
    /// </summary>
    public static class SetupSettingsSliders
    {
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        [MenuItem("Tools/Rocket/Setup/Setup Settings Sliders in MainMenu", false, 55)]
        public static void ExecuteSetup()
        {
            Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[SetupSettingsSliders] Gagal membuka scene: {MainMenuScenePath}");
                return;
            }

            SettingsScreen settingsScreen = Object.FindAnyObjectByType<SettingsScreen>(FindObjectsInactive.Include);
            if (settingsScreen == null)
            {
                foreach (GameObject rootGo in scene.GetRootGameObjects())
                {
                    settingsScreen = rootGo.GetComponentInChildren<SettingsScreen>(true);
                    if (settingsScreen != null)
                    {
                        break;
                    }
                }
            }

            if (settingsScreen == null)
            {
                Debug.LogError("[SetupSettingsSliders] Komponen SettingsScreen tidak ditemukan di MainMenu.unity!");
                return;
            }

            Transform container = settingsScreen.transform;

            // 1. Setup Music Slider
            Slider musicSlider = SetupSlider(container, "MusicSlider", "MusicToggle", new Vector2(0f, 80f), "Music Volume");

            // 2. Setup SFX Slider
            Slider sfxSlider = SetupSlider(container, "SfxSlider", "SfxToggle", new Vector2(0f, 15f), "SFX Volume");

            // 3. Sambungkan referensi ke SettingsScreen
            SerializedObject so = new SerializedObject(settingsScreen);
            so.FindProperty("musicVolumeSlider").objectReferenceValue = musicSlider;
            so.FindProperty("sfxVolumeSlider").objectReferenceValue = sfxSlider;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(settingsScreen);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[SetupSettingsSliders] SELESAI! MusicSlider dan SfxSlider berhasil dipasang dan disambungkan di MainMenu.unity.");
            EditorUtility.DisplayDialog("Setup Settings Sliders", "Slider musik dan SFX berhasil dipasang dan disambungkan ke SettingsScreen di MainMenu.unity!", "OK");
        }

        private static Slider SetupSlider(Transform container, string sliderName, string oldToggleName, Vector2 anchoredPos, string labelText)
        {
            Transform existingSlider = container.Find(sliderName);
            GameObject sliderGo;

            if (existingSlider != null)
            {
                sliderGo = existingSlider.gameObject;
            }
            else
            {
                // Buat Slider standar menggunakan DefaultControls bawaan Unity UI
                DefaultControls.Resources uiResources = new DefaultControls.Resources();
                sliderGo = DefaultControls.CreateSlider(uiResources);
                sliderGo.name = sliderName;
                sliderGo.transform.SetParent(container, false);
            }

            RectTransform rt = sliderGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(240f, 28f);

            Slider slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            // Hapus Toggle lama jika masih ada
            Transform oldToggle = container.Find(oldToggleName);
            if (oldToggle == null)
            {
                foreach (Toggle toggle in container.GetComponentsInChildren<Toggle>(true))
                {
                    if (toggle.gameObject.name == oldToggleName)
                    {
                        oldToggle = toggle.transform;
                        break;
                    }
                }
            }

            if (oldToggle != null)
            {
                Object.DestroyImmediate(oldToggle.gameObject);
                Debug.Log($"[SetupSettingsSliders] Objek lama {oldToggleName} dihapus.");
            }

            return slider;
        }
    }
}
