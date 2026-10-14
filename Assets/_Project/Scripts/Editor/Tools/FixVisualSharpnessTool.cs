using System.IO;
using UnityEditor;
using UnityEngine;

namespace ProjectRocket.Editor.Tools
{
    /// <summary>
    /// Tool editor untuk menerapkan optimasi ketajaman visual grafis vektor:
    /// 1. Mengaktifkan Mipmap dengan filter Kaiser dan kompresi Uncompressed pada seluruh sprite vektor roket.
    /// 2. Menyesuaikan URP 2D Light Render Texture Scale ke 1.0 (full-res) pada Renderer2D.asset.
    /// 3. Mengaktifkan MSAA 4x pada UniversalRP.asset.
    /// </summary>
    public static class FixVisualSharpnessTool
    {
        private const string RocketTexturesFolder = "Assets/_Project/Art/Rocket";
        private const string Renderer2DAssetPath = "Assets/Settings/Renderer2D.asset";
        private const string UniversalRPAssetPath = "Assets/Settings/UniversalRP.asset";

        /// <summary>
        /// Menerapkan setting tekstur secara otomatis saat Editor dimuat (idempoten, hanya menyentuh tekstur yang belum sesuai).
        /// </summary>
        [InitializeOnLoadMethod]
        private static void AutoApplyTextureSettings()
        {
            EditorApplication.delayCall += () =>
            {
                if (OptimizeRocketTextures() > 0)
                {
                    AssetDatabase.SaveAssets();
                }
            };
        }

        [MenuItem("Tools/Project Rocket/Apply Visual Sharpness Settings", priority = 40)]
        public static void ApplyVisualSharpnessSettings()
        {
            int texturesUpdated = OptimizeRocketTextures();
            bool lightScaleUpdated = OptimizeRenderer2D();
            bool msaaUpdated = OptimizeUniversalRP();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string message = $"Pengaturan ketajaman visual berhasil diterapkan!\n\n" +
                             $"- Tekstur dioptimasi: {texturesUpdated} file (Mipmap Kaiser, Uncompressed, Trilinear)\n" +
                             $"- URP 2D Light Scale: {(lightScaleUpdated ? "1.0 (Full Res)" : "Sudah 1.0 atau tidak ditemukan")}\n" +
                             $"- URP MSAA: {(msaaUpdated ? "4x Anti-Aliasing" : "Sudah 4x atau tidak ditemukan")}\n\n" +
                             $"Silakan verifikasi tampilan visual di Game view pada resolusi 1280x720 (Scale 1x).";

            Debug.Log($"[FixVisualSharpnessTool] {message}");
            EditorUtility.DisplayDialog("Visual Sharpness Applied", message, "OK");
        }

        /// <summary>
        /// Mengoptimasi seluruh tekstur PNG di folder Assets/_Project/Art/Rocket agar tajam saat di-downscale.
        /// </summary>
        private static int OptimizeRocketTextures()
        {
            if (!Directory.Exists(RocketTexturesFolder))
            {
                Debug.LogWarning($"[FixVisualSharpnessTool] Folder tekstur tidak ditemukan: {RocketTexturesFolder}");
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { RocketTexturesFolder });
            int count = 0;

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;

                if (importer == null)
                {
                    continue;
                }

                bool isModified = false;

                // 1. Mipmap dengan filter Kaiser (tajam saat diperkecil)
                if (!importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = true;
                    isModified = true;
                }

                if (importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter)
                {
                    importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                    isModified = true;
                }

                // 2. Filter mode Trilinear (transisi halus antar level mipmap)
                if (importer.filterMode != FilterMode.Trilinear)
                {
                    importer.filterMode = FilterMode.Trilinear;
                    isModified = true;
                }

                // 3. Kompresi None / Uncompressed
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    isModified = true;
                }

                // Perbarui juga platform-specific settings jika ada
                TextureImporterPlatformSettings defaultPlatformSettings = importer.GetDefaultPlatformTextureSettings();
                if (defaultPlatformSettings.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    defaultPlatformSettings.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SetPlatformTextureSettings(defaultPlatformSettings);
                    isModified = true;
                }

                string[] platformNames = { "Standalone", "WebGL", "Android" };
                foreach (string platformName in platformNames)
                {
                    TextureImporterPlatformSettings platformSettings = importer.GetPlatformTextureSettings(platformName);
                    if (platformSettings.overridden && platformSettings.textureCompression != TextureImporterCompression.Uncompressed)
                    {
                        platformSettings.textureCompression = TextureImporterCompression.Uncompressed;
                        importer.SetPlatformTextureSettings(platformSettings);
                        isModified = true;
                    }
                }

                if (isModified)
                {
                    importer.SaveAndReimport();
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Mengatur Light Render Texture Scale ke 1.0 pada Renderer2D.asset.
        /// </summary>
        private static bool OptimizeRenderer2D()
        {
            Object rendererAsset = AssetDatabase.LoadAssetAtPath<Object>(Renderer2DAssetPath);
            if (rendererAsset == null)
            {
                Debug.LogWarning($"[FixVisualSharpnessTool] Asset tidak ditemukan: {Renderer2DAssetPath}");
                return false;
            }

            SerializedObject so = new SerializedObject(rendererAsset);
            SerializedProperty prop = so.FindProperty("m_LightRenderTextureScale");

            if (prop != null)
            {
                if (Mathf.Approximately(prop.floatValue, 1.0f))
                {
                    return false;
                }

                prop.floatValue = 1.0f;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(rendererAsset);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Mengatur MSAA ke 4x pada UniversalRP.asset.
        /// </summary>
        private static bool OptimizeUniversalRP()
        {
            Object urpAsset = AssetDatabase.LoadAssetAtPath<Object>(UniversalRPAssetPath);
            if (urpAsset == null)
            {
                Debug.LogWarning($"[FixVisualSharpnessTool] Asset tidak ditemukan: {UniversalRPAssetPath}");
                return false;
            }

            SerializedObject so = new SerializedObject(urpAsset);
            SerializedProperty prop = so.FindProperty("m_MSAA");

            if (prop != null)
            {
                if (prop.intValue == 4)
                {
                    return false;
                }

                prop.intValue = 4;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(urpAsset);
                return true;
            }

            return false;
        }
    }
}
