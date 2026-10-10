using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Rocket.Experiments.Editor
{
    /// <summary>
    /// Pembangun scene TileExperiment.unity secara prosedural dan idempotent (PIXEL_TILE_EXPERIMENT Bagian 5).
    /// Mengonfigurasi kamera ortografis, Room_32, Room_64, tilemap identik, props, dan TileExperimentController.
    /// </summary>
    public static class ExperimentSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Experiments/TileExperiment/TileExperiment.unity";

        /// <summary>
        /// Membuat dan menyimpan scene TileExperiment lengkap.
        /// </summary>
        public static void BuildScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Kamera ortografis
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9.0f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.08f, 0.10f, 1f);

            // Muat Material
            Material smoothMat = AssetDatabase.LoadAssetAtPath<Material>(string.Format("{0}/M_SmoothPixel.mat", ExperimentAssetImporter.MaterialsFolderPath));
            Material controlMat = AssetDatabase.LoadAssetAtPath<Material>(string.Format("{0}/M_Control.mat", ExperimentAssetImporter.MaterialsFolderPath));

            List<Renderer> allRenderers = new List<Renderer>();

            // 2. Room_16
            GameObject room16 = BuildRoom(16, smoothMat, allRenderers, out Transform rocket16Transform);
            room16.SetActive(true);

            // 3. Room_32
            GameObject room32 = BuildRoom(32, smoothMat, allRenderers, out Transform rocket32Transform);
            room32.SetActive(false);

            // 4. Room_64
            GameObject room64 = BuildRoom(64, smoothMat, allRenderers, out Transform rocket64Transform);
            room64.SetActive(false);

            // 5. Muat Tekstur untuk controller
            List<Texture2D> textures = LoadExperimentTextures();

            // 6. Controller
            GameObject ctrlGo = new GameObject("TileExperimentController");
            TileExperimentController controller = ctrlGo.AddComponent<TileExperimentController>();

            // Sambungkan referensi private serialized fields via SerializedObject
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("room16").objectReferenceValue = room16;
            so.FindProperty("room32").objectReferenceValue = room32;
            so.FindProperty("room64").objectReferenceValue = room64;
            so.FindProperty("experimentCamera").objectReferenceValue = cam;
            so.FindProperty("rocket16Transform").objectReferenceValue = rocket16Transform;
            so.FindProperty("rocket32Transform").objectReferenceValue = rocket32Transform;
            so.FindProperty("rocket64Transform").objectReferenceValue = rocket64Transform;
            so.FindProperty("smoothPixelMaterial").objectReferenceValue = smoothMat;
            so.FindProperty("controlMaterial").objectReferenceValue = controlMat;

            SerializedProperty renderersProp = so.FindProperty("targetRenderers");
            renderersProp.ClearArray();
            for (int i = 0; i < allRenderers.Count; i++)
            {
                renderersProp.InsertArrayElementAtIndex(i);
                renderersProp.GetArrayElementAtIndex(i).objectReferenceValue = allRenderers[i];
            }

            SerializedProperty texturesProp = so.FindProperty("experimentTextures");
            texturesProp.ClearArray();
            for (int i = 0; i < textures.Count; i++)
            {
                texturesProp.InsertArrayElementAtIndex(i);
                texturesProp.GetArrayElementAtIndex(i).objectReferenceValue = textures[i];
            }

            so.ApplyModifiedProperties();

            // Simpan scene
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log(string.Format("[TileExperiment] Scene berhasil dibangun dan disimpan ke '{0}'!", ScenePath));
        }

        private static GameObject BuildRoom(int n, Material material, List<Renderer> allRenderers, out Transform rocketTransform)
        {
            GameObject room = new GameObject(string.Format("Room_{0}", n));
            room.transform.position = Vector3.zero;

            // Grid & Tilemap
            GameObject gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(room.transform, false);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            GameObject tilemapGo = new GameObject("Tilemap");
            tilemapGo.transform.SetParent(gridGo.transform, false);
            Tilemap tilemap = tilemapGo.AddComponent<Tilemap>();
            TilemapRenderer tmRenderer = tilemapGo.AddComponent<TilemapRenderer>();
            tmRenderer.sharedMaterial = material;
            allRenderers.Add(tmRenderer);

            PopulateTilemap(tilemap, n);

            // Props
            GameObject propsGo = new GameObject("Props");
            propsGo.transform.SetParent(room.transform, false);

            // 1. Box di atas lantai
            GameObject boxGo = new GameObject("Box");
            boxGo.transform.SetParent(propsGo.transform, false);
            boxGo.transform.position = new Vector3(-2f, -5.5f, 0f);
            SpriteRenderer boxRenderer = boxGo.AddComponent<SpriteRenderer>();
            boxRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(string.Format("{0}/Box_{1}.png", PlaceholderTextureGenerator.TexturesFolderPath, n));
            boxRenderer.sharedMaterial = material;
            allRenderers.Add(boxRenderer);

            // 2. Pad di atas platform tengah
            GameObject padGo = new GameObject("Pad");
            padGo.transform.SetParent(propsGo.transform, false);
            padGo.transform.position = new Vector3(0f, 0.75f, 0f);
            SpriteRenderer padRenderer = padGo.AddComponent<SpriteRenderer>();
            padRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(string.Format("{0}/Pad_{1}.png", PlaceholderTextureGenerator.TexturesFolderPath, n));
            padRenderer.sharedMaterial = material;
            allRenderers.Add(padRenderer);

            // 3. Rocket di dekat tengah ruangan
            GameObject rocketGo = new GameObject("Rocket");
            rocketGo.transform.SetParent(propsGo.transform, false);
            rocketGo.transform.position = new Vector3(0f, 3f, 0f);
            SpriteRenderer rocketRenderer = rocketGo.AddComponent<SpriteRenderer>();
            rocketRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(string.Format("{0}/Rocket_{1}.png", PlaceholderTextureGenerator.TexturesFolderPath, n));
            rocketRenderer.sharedMaterial = material;
            allRenderers.Add(rocketRenderer);

            rocketTransform = rocketGo.transform;
            return room;
        }

        private static void PopulateTilemap(Tilemap tilemap, int n)
        {
            Tile tileGround = AssetDatabase.LoadAssetAtPath<Tile>(string.Format("{0}/Tile_Ground_{1}.asset", ExperimentAssetImporter.TilesFolderPath, n));
            Tile tileFill = AssetDatabase.LoadAssetAtPath<Tile>(string.Format("{0}/Tile_Fill_{1}.asset", ExperimentAssetImporter.TilesFolderPath, n));
            Tile tileSlope = AssetDatabase.LoadAssetAtPath<Tile>(string.Format("{0}/Tile_Slope_{1}.asset", ExperimentAssetImporter.TilesFolderPath, n));
            Tile tileBorder = AssetDatabase.LoadAssetAtPath<Tile>(string.Format("{0}/Tile_Border_{1}.asset", ExperimentAssetImporter.TilesFolderPath, n));

            // Frame 32 x 18 tile: X: -16 s/d 15, Y: -9 s/d 8
            // 1. Bingkai Border di sekeliling frame luar
            for (int x = -16; x <= 15; x++)
            {
                tilemap.SetTile(new Vector3Int(x, 8, 0), tileBorder);   // Atas
                tilemap.SetTile(new Vector3Int(x, -9, 0), tileBorder);  // Bawah
            }
            for (int y = -8; y <= 7; y++)
            {
                tilemap.SetTile(new Vector3Int(-16, y, 0), tileBorder); // Kiri
                tilemap.SetTile(new Vector3Int(15, y, 0), tileBorder);  // Kanan
            }

            // 2. Lantai setebal 3 tile di bawah (-8, -7, -6)
            for (int x = -15; x <= 14; x++)
            {
                tilemap.SetTile(new Vector3Int(x, -8, 0), tileFill);
                tilemap.SetTile(new Vector3Int(x, -7, 0), tileFill);
                tilemap.SetTile(new Vector3Int(x, -6, 0), tileGround);
            }

            // 3. Platform melayang di tengah (Y = 0, X: -4 s/d 4)
            for (int x = -4; x <= 4; x++)
            {
                tilemap.SetTile(new Vector3Int(x, 0, 0), tileGround);
                tilemap.SetTile(new Vector3Int(x, -1, 0), tileFill);
            }

            // 4. Tangga diagonal Slope 45° dari lantai ke platform tengah
            // Posisi tangga: (-8, -5), (-7, -4), (-6, -3), (-5, -2)
            for (int i = 0; i < 4; i++)
            {
                int sx = -8 + i;
                int sy = -5 + i;
                tilemap.SetTile(new Vector3Int(sx, sy, 0), tileSlope);

                // Isi bagian bawah tangga dengan Fill agar solid
                for (int fy = -6; fy < sy; fy++)
                {
                    tilemap.SetTile(new Vector3Int(sx, fy, 0), tileFill);
                }
            }

            // 5. Satu pilar vertikal di kanan (X = 8, Y: -5 s/d 3)
            for (int y = -5; y <= 2; y++)
            {
                tilemap.SetTile(new Vector3Int(8, y, 0), tileFill);
            }
            tilemap.SetTile(new Vector3Int(8, 3, 0), tileGround); // Kepala pilar
        }

        private static List<Texture2D> LoadExperimentTextures()
        {
            List<Texture2D> list = new List<Texture2D>();
            int[] sizes = { 16, 32, 64 };
            string[] names = { "TileSet", "Box", "Rocket", "Pad" };

            for (int i = 0; i < sizes.Length; i++)
            {
                for (int j = 0; j < names.Length; j++)
                {
                    string path = string.Format("{0}/{1}_{2}.png", PlaceholderTextureGenerator.TexturesFolderPath, names[j], sizes[i]);
                    Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (tex != null)
                    {
                        list.Add(tex);
                    }
                }
            }

            return list;
        }
    }
}
