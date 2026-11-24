using System.IO;
using UnityEditor;
using UnityEngine;

namespace ProjectRocket.Editor.Tools
{
    /// <summary>
    /// Tool editor untuk menerapkan optimasi ketajaman visual grafis:
    /// 1. Mengaktifkan Mipmap dengan filter Kaiser dan kompresi Uncompressed pada seluruh sprite vektor roket & UI.
    /// 2. Menambahkan 2px padding transparan secara idempoten pada tombol UI agar tepi rotasi/tilt anti-aliasing sempurna tanpa merusak layout.
    /// 3. Menyesuaikan URP 2D Light Render Texture Scale ke 1.0 (full-res) pada Renderer2D.asset.
    /// 4. Memastikan MSAA tetap 1x (Disabled) demi performa optimal di WebGL Mobile.
    /// </summary>
    public static class FixVisualSharpnessTool
    {
        private const string RocketTexturesFolder = "Assets/_Project/Art/Rocket";
        private const string LevelComponentTexturesFolder = "Assets/_Project/Art/LevelComponent";
        private const string UITexturesFolder = "Assets/_Project/Art/UI";
        private const string Renderer2DAssetPath = "Assets/Settings/Renderer2D.asset";
        private const string UniversalRPAssetPath = "Assets/Settings/UniversalRP.asset";

        private static readonly string[] ButtonTextureNames = new[]
        {
            "BlueButton_Solid_Ingame.png",
            "BlueButton_Solid_pressed_inGame.png",
            "ButtonCue.png",
            "DisabledButton_Solid.png",
            "OtherButton_Solid.png",
            "OtherButton_Solid_Pressed.png",
            "PlayButton_Solid.png",
            "PlayButton_Solid_Pressed.png",
            "YelloButton_Solid_Pressed.png",
            "YellowButton_Solid_Pressed.png",
            "YellowOtherButton_Solid(1).png",
            "YellowOtherButton_Solid_pressed.png"
        };

        // Auto-apply on domain reload dinonaktifkan agar tidak menimpa setting kompresi/mipmap secara diam-diam.
        private static void AutoApplyTextureSettings()
        {
            EditorApplication.delayCall += () =>
            {
                bool modified = false;
                if (OptimizeRocketTextures() > 0) modified = true;
                if (OptimizeLevelComponentTextures() > 0) modified = true;
                if (OptimizeUITextures() > 0) modified = true;
                if (PadButtonTextures(2) > 0) modified = true;
                if (EnsureMSAADisabled()) modified = true;
                if (OptimizeRenderer2D()) modified = true;

                if (modified)
                {
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }
            };
        }

        [MenuItem("Tools/Project Rocket/Apply Visual Sharpness Settings", priority = 40)]
        public static void ApplyVisualSharpnessSettings()
        {
            int rocketCount = OptimizeRocketTextures();
            int levelCompCount = OptimizeLevelComponentTextures();
            int uiCount = OptimizeUITextures();
            int padCount = PadButtonTextures(2);
            bool lightScaleUpdated = OptimizeRenderer2D();
            bool msaaDisabled = EnsureMSAADisabled();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string message = $"Pengaturan ketajaman visual berhasil diterapkan!\n\n" +
                             $"- Tekstur Roket dioptimasi: {rocketCount} file (Uncompressed RGBA32, Bilinear, No Mipmaps)\n" +
                             $"- Tekstur Level Component dioptimasi: {levelCompCount} file (Uncompressed RGBA32, Bilinear, No Mipmaps)\n" +
                             $"- Tekstur UI dioptimasi: {uiCount} file (Uncompressed)\n" +
                             $"- Tombol diberi padding 2px: {padCount} file (Anti-aliased tilt)\n" +
                             $"- URP 2D Light Scale: {(lightScaleUpdated ? "1.0 (Full Res)" : "Sudah 1.0")}\n" +
                             $"- URP MSAA: {(msaaDisabled ? "Ditetapkan ke 1x (Disabled)" : "Sudah 1x (Disabled)")}\n\n" +
                             $"Seluruh sprite bergerak & beranimasi sekarang tajam tanpa artefak kompresi atau pixelated stepping.";

            Debug.Log($"[FixVisualSharpnessTool] {message}");
            EditorUtility.DisplayDialog("Visual Sharpness Applied", message, "OK");
        }

        /// <summary>
        /// Mengoptimasi seluruh tekstur PNG di folder Assets/_Project/Art/Rocket agar tajam tanpa blur mipmap atau kompresi.
        /// </summary>
        public static int OptimizeRocketTextures()
        {
            return ApplyGameplayTextureSettings(RocketTexturesFolder);
        }

        /// <summary>
        /// Mengoptimasi seluruh tekstur PNG di folder Assets/_Project/Art/LevelComponent agar tajam tanpa kompresi blok.
        /// </summary>
        public static int OptimizeLevelComponentTextures()
        {
            return ApplyGameplayTextureSettings(LevelComponentTexturesFolder);
        }

        /// <summary>
        /// Mengoptimasi seluruh tekstur PNG di folder Assets/_Project/Art/UI:
        /// - Background tetap terkompresi untuk menghemat memori WebGL.
        /// - Tombol dan elemen UI menggunakan Uncompressed.
        /// </summary>
        public static int OptimizeUITextures()
        {
            return ApplyTextureSettings(UITexturesFolder, isUI: true);
        }

        /// <summary>
        /// Menerapkan pengaturan tekstur gameplay 2D murni: Uncompressed RGBA32, Bilinear, tanpa Mipmaps.
        /// Menghindari sampling lower-res mipmap dan artefak kompresi 4x4 blok DXT5/ASTC pada animasi & objek bergerak.
        /// </summary>
        public static int ApplyGameplayTextureSettings(string folder)
        {
            if (!Directory.Exists(folder))
            {
                Debug.LogWarning($"[FixVisualSharpnessTool] Folder tekstur tidak ditemukan: {folder}");
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            int count = 0;

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                bool isModified = false;

                // 1. Matikan mipmap untuk sprite 2D agar tidak blur/pixelated saat kamera zoom out
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    isModified = true;
                }

                // 2. Bilinear filtering untuk sampling lembut subpixel
                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    isModified = true;
                }

                // 3. Kompresi Uncompressed (RGBA32) agar garis outline tajam tanpa artefak blok
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    isModified = true;
                }

                // 4. Pastikan override platform WebGL & Standalone juga Uncompressed RGBA32
                string[] platforms = new[] { "WebGL", "Standalone" };
                foreach (string p in platforms)
                {
                    TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(p);
                    if (settings.overridden && (settings.format != TextureImporterFormat.RGBA32 || settings.textureCompression != TextureImporterCompression.Uncompressed))
                    {
                        settings.textureCompression = TextureImporterCompression.Uncompressed;
                        settings.format = TextureImporterFormat.RGBA32;
                        importer.SetPlatformTextureSettings(settings);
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

        private static int ApplyTextureSettings(string folder, bool isUI)
        {
            if (!Directory.Exists(folder))
            {
                Debug.LogWarning($"[FixVisualSharpnessTool] Folder tekstur tidak ditemukan: {folder}");
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            int count = 0;

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;

                if (importer == null) continue;

                string fileName = Path.GetFileName(assetPath);
                bool isBackground = isUI && fileName.ToLowerInvariant().Contains("background");

                bool isModified = false;

                if (isBackground)
                {
                    // Background tidak membutuhkan Mipmap karena ukurannya pas 1280x720 layar dan menghemat VRAM
                    if (importer.mipmapEnabled)
                    {
                        importer.mipmapEnabled = false;
                        isModified = true;
                    }
                    if (importer.filterMode != FilterMode.Bilinear)
                    {
                        importer.filterMode = FilterMode.Bilinear;
                        isModified = true;
                    }
                }
                else
                {
                    // 1. Mipmap dengan filter Kaiser (tajam & anti-shimmering saat downscale)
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

                    // 3. Kompresi Uncompressed untuk mencegah artefak blok/buram
                    if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                    {
                        importer.textureCompression = TextureImporterCompression.Uncompressed;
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
        /// Menambahkan padding transparan 2px di tepi sprite tombol secara idempoten.
        /// Ini menghilangkan jagged geometric edge saat tombol dirotasi/tilt tanpa merusak layout 9-slice.
        /// </summary>
        public static int PadButtonTextures(int padding = 2)
        {
            int modifiedCount = 0;

            foreach (string btnName in ButtonTextureNames)
            {
                string path = Path.Combine(UITexturesFolder, btnName).Replace("\\", "/");
                if (!File.Exists(path)) continue;

                byte[] bytes = File.ReadAllBytes(path);
                Texture2D oldTex = new Texture2D(2, 2);
                if (!oldTex.LoadImage(bytes))
                {
                    Object.DestroyImmediate(oldTex);
                    continue;
                }

                int oldW = oldTex.width;
                int oldH = oldTex.height;

                // Cek apakah perimeter sudah 100% transparan (idempoten, jika sudah ada padding jangan ditambah lagi)
                bool hasOpaqueBorder = false;
                for (int y = 0; y < oldH; y++)
                {
                    if (oldTex.GetPixel(0, y).a > 0.01f || oldTex.GetPixel(oldW - 1, y).a > 0.01f)
                    {
                        hasOpaqueBorder = true;
                        break;
                    }
                }

                if (!hasOpaqueBorder)
                {
                    for (int x = 0; x < oldW; x++)
                    {
                        if (oldTex.GetPixel(x, 0).a > 0.01f || oldTex.GetPixel(x, oldH - 1).a > 0.01f)
                        {
                            hasOpaqueBorder = true;
                            break;
                        }
                    }
                }

                if (!hasOpaqueBorder)
                {
                    // Sudah memiliki padding transparan
                    Object.DestroyImmediate(oldTex);
                    continue;
                }

                // Buat tekstur baru yang dipad dengan Color.clear
                int newW = oldW + padding * 2;
                int newH = oldH + padding * 2;
                Texture2D newTex = new Texture2D(newW, newH, TextureFormat.RGBA32, false);
                Color32[] clearPixels = new Color32[newW * newH];
                newTex.SetPixels32(clearPixels);
                newTex.SetPixels(padding, padding, oldW, oldH, oldTex.GetPixels());
                newTex.Apply();

                byte[] newPngBytes = newTex.EncodeToPNG();
                File.WriteAllBytes(path, newPngBytes);

                Object.DestroyImmediate(oldTex);
                Object.DestroyImmediate(newTex);

                // Perbarui SpriteMetaData dan border di TextureImporter
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    SpriteMetaData[] sheet = importer.spritesheet;
                    if (sheet != null && sheet.Length > 0)
                    {
                        for (int i = 0; i < sheet.Length; i++)
                        {
                            sheet[i].rect = new Rect(0, 0, newW, newH);
                            if (sheet[i].border != Vector4.zero)
                            {
                                sheet[i].border = new Vector4(
                                    sheet[i].border.x + padding,
                                    sheet[i].border.y + padding,
                                    sheet[i].border.z + padding,
                                    sheet[i].border.w + padding
                                );
                            }
                        }
                        importer.spritesheet = sheet;
                    }

                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                    modifiedCount++;
                }
            }

            return modifiedCount;
        }

        /// <summary>
        /// Mengatur Light Render Texture Scale ke 1.0 pada Renderer2D.asset.
        /// </summary>
        public static bool OptimizeRenderer2D()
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
        /// Memastikan MSAA tetap 1x (Disabled) pada UniversalRP.asset untuk efisiensi WebGL Mobile.
        /// </summary>
        public static bool EnsureMSAADisabled()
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
                if (prop.intValue == 1)
                {
                    return false;
                }

                prop.intValue = 1;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(urpAsset);
                return true;
            }

            return false;
        }
    }
}
