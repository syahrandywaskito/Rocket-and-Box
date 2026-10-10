using UnityEditor;
using UnityEngine;

namespace Rocket.Experiments.Editor
{
    /// <summary>
    /// Menu tool satu klik untuk membangun seluruh aset dan scene eksperimen tile secara otomatis dan idempotent (PIXEL_TILE_EXPERIMENT T2).
    /// Menu: Tools/Rocket/Tile Experiment/Build
    /// </summary>
    public static class TileExperimentBuilder
    {
        [MenuItem("Tools/Rocket/Tile Experiment/Build", false, 100)]
        public static void BuildAll()
        {
            Debug.Log("[TileExperimentBuilder] Memulai pembuatan aset dan scene eksperimen tile...");

            try
            {
                // Langkah 1: Generate file tekstur PNG
                EditorUtility.DisplayProgressBar("Tile Experiment Builder", "1/3 Membuat tekstur placeholder (16 px, 32 px, 64 px)...", 0.2f);
                PlaceholderTextureGenerator.GenerateAllTextures();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                // Langkah 2: Konfigurasi TextureImporter, buat Material, dan buat asset Tile
                EditorUtility.DisplayProgressBar("Tile Experiment Builder", "2/3 Mengatur importer, material, dan asset Tile...", 0.6f);
                ExperimentAssetImporter.ConfigureAllAssets();

                // Langkah 3: Bangun scene TileExperiment.unity
                EditorUtility.DisplayProgressBar("Tile Experiment Builder", "3/3 Membangun scene TileExperiment.unity...", 0.9f);
                ExperimentSceneBuilder.BuildScene();

                Debug.Log("[TileExperimentBuilder] SELESAI! Scene siap di: " + ExperimentSceneBuilder.ScenePath);
                EditorUtility.DisplayDialog(
                    "Tile Experiment Builder",
                    "Semua aset dan scene berhasil dibangun!\n\nScene: " + ExperimentSceneBuilder.ScenePath + "\n\nSilakan buka scene dan tekan Play.",
                    "OK"
                );
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}
