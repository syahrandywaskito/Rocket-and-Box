using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Rocket.Experiments.Editor
{
    /// <summary>
    /// Mengatur konfigurasi import tekstur, pembuatan asset Tile, dan material pembanding untuk eksperimen tile (PIXEL_TILE_EXPERIMENT Bagian 5).
    /// </summary>
    public static class ExperimentAssetImporter
    {
        public const string MaterialsFolderPath = "Assets/_Project/Experiments/TileExperiment/Materials";
        public const string TilesFolderPath = "Assets/_Project/Experiments/TileExperiment/Tiles";

        /// <summary>
        /// Mengatur importer untuk semua tekstur eksperimen, lalu membuat material dan asset Tile.
        /// </summary>
        public static void ConfigureAllAssets()
        {
            EnsureFolderExists(MaterialsFolderPath);
            EnsureFolderExists(TilesFolderPath);

            int[] sizes = { 32, 64 };
            for (int i = 0; i < sizes.Length; i++)
            {
                int n = sizes[i];
                ConfigureTileSetImporter(n);
                ConfigureSingleSpriteImporter(string.Format("Box_{0}.png", n), n);
                ConfigureSingleSpriteImporter(string.Format("Rocket_{0}.png", n), n);
                ConfigureSingleSpriteImporter(string.Format("Pad_{0}.png", n), n);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            CreateMaterials();

            for (int i = 0; i < sizes.Length; i++)
            {
                CreateTileAssets(sizes[i]);
            }

            AssetDatabase.SaveAssets();
        }

        private static void ConfigureTileSetImporter(int n)
        {
            string assetPath = string.Format("{0}/TileSet_{1}.png", PlaceholderTextureGenerator.TexturesFolderPath, n);
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null)
            {
                return;
            }

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritePixelsPerUnit = n;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;
            ti.isReadable = false;

            // Buat irisan sprite menggunakan ISpriteEditorDataProvider (Unity 2D Sprite standard)
            UnityEditor.U2D.Sprites.SpriteDataProviderFactories factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
            factory.Init();
            UnityEditor.U2D.Sprites.ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(ti);
            dataProvider.InitSpriteEditorDataProvider();

            UnityEditor.U2D.Sprites.SpriteRect[] sheet = new UnityEditor.U2D.Sprites.SpriteRect[4];
            string[] tileNames = { "Tile_Ground", "Tile_Fill", "Tile_Slope", "Tile_Border" };

            for (int i = 0; i < 4; i++)
            {
                sheet[i] = new UnityEditor.U2D.Sprites.SpriteRect
                {
                    name = tileNames[i],
                    spriteID = GUID.Generate(),
                    rect = new Rect(i * n, 0, n, n),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                };
            }

            dataProvider.SetSpriteRects(sheet);
            dataProvider.Apply();

            EditorUtility.SetDirty(ti);
            ti.SaveAndReimport();
        }

        private static void ConfigureSingleSpriteImporter(string fileName, int n)
        {
            string assetPath = Path.Combine(PlaceholderTextureGenerator.TexturesFolderPath, fileName).Replace('\\', '/');
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null)
            {
                return;
            }

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = n;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;
            ti.isReadable = false;

            EditorUtility.SetDirty(ti);
            ti.SaveAndReimport();
        }

        private static void CreateMaterials()
        {
            // 1. M_SmoothPixel
            string smoothMatPath = string.Format("{0}/M_SmoothPixel.mat", MaterialsFolderPath);
            Material smoothMat = AssetDatabase.LoadAssetAtPath<Material>(smoothMatPath);
            Shader smoothShader = Shader.Find("ProjectRocket/SmoothPixelSprite");
            if (smoothShader == null)
            {
                Debug.LogError("[ExperimentAssetImporter] Shader 'ProjectRocket/SmoothPixelSprite' tidak ditemukan!");
            }

            if (smoothMat == null)
            {
                smoothMat = new Material(smoothShader);
                AssetDatabase.CreateAsset(smoothMat, smoothMatPath);
            }
            else if (smoothShader != null)
            {
                smoothMat.shader = smoothShader;
            }

            smoothMat.EnableKeyword("_SMOOTH_PIXEL");
            smoothMat.SetFloat("_SmoothPixel", 1.0f);
            smoothMat.SetFloat("_EdgeSoftness", 1.0f);
            EditorUtility.SetDirty(smoothMat);

            // 2. M_Control (Sprite standard URP 2D / Sprites-Default)
            string controlMatPath = string.Format("{0}/M_Control.mat", MaterialsFolderPath);
            Material controlMat = AssetDatabase.LoadAssetAtPath<Material>(controlMatPath);
            Shader controlShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit");
            if (controlShader == null)
            {
                controlShader = Shader.Find("Sprites/Default");
            }

            if (controlMat == null)
            {
                controlMat = new Material(controlShader);
                AssetDatabase.CreateAsset(controlMat, controlMatPath);
            }
            else if (controlShader != null)
            {
                controlMat.shader = controlShader;
            }

            EditorUtility.SetDirty(controlMat);
        }

        private static void CreateTileAssets(int n)
        {
            string tileSetPath = string.Format("{0}/TileSet_{1}.png", PlaceholderTextureGenerator.TexturesFolderPath, n);
            Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(tileSetPath);

            Dictionary<string, Sprite> spriteMap = new Dictionary<string, Sprite>();
            for (int i = 0; i < allAssets.Length; i++)
            {
                if (allAssets[i] is Sprite sprite)
                {
                    spriteMap[sprite.name] = sprite;
                }
            }

            string[] tileNames = { "Tile_Ground", "Tile_Fill", "Tile_Slope", "Tile_Border" };
            for (int i = 0; i < tileNames.Length; i++)
            {
                string tName = tileNames[i];
                if (spriteMap.TryGetValue(tName, out Sprite sprite))
                {
                    string tileAssetPath = string.Format("{0}/{1}_{2}.asset", TilesFolderPath, tName, n);
                    Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tileAssetPath);
                    if (tile == null)
                    {
                        tile = ScriptableObject.CreateInstance<Tile>();
                        tile.sprite = sprite;
                        AssetDatabase.CreateAsset(tile, tileAssetPath);
                    }
                    else
                    {
                        tile.sprite = sprite;
                        EditorUtility.SetDirty(tile);
                    }
                }
            }
        }

        private static void EnsureFolderExists(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
        }
    }
}
