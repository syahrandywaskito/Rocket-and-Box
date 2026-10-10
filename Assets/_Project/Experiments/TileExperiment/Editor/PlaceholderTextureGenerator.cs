using System.IO;
using UnityEngine;

namespace Rocket.Experiments.Editor
{
    /// <summary>
    /// Generator tekstur placeholder pixel art flat untuk eksperimen tile 16 px, 32 px, dan 64 px (PRD / PIXEL_TILE_EXPERIMENT Bagian 5).
    /// Menghasilkan file PNG tanpa anti-aliasing dengan kelipatan piksel penuh.
    /// </summary>
    public static class PlaceholderTextureGenerator
    {
        public const string TexturesFolderPath = "Assets/_Project/Experiments/TileExperiment/Textures";

        /// <summary>
        /// Membuat seluruh tekstur placeholder (TileSet, Box, Rocket, Pad) untuk ukuran N = 16, N = 32, dan N = 64.
        /// </summary>
        public static void GenerateAllTextures()
        {
            if (!Directory.Exists(TexturesFolderPath))
            {
                Directory.CreateDirectory(TexturesFolderPath);
            }

            int[] sizes = { 16, 32, 64 };
            for (int i = 0; i < sizes.Length; i++)
            {
                int n = sizes[i];
                GenerateTileSetTexture(n);
                GenerateBoxTexture(n);
                GenerateRocketTexture(n);
                GeneratePadTexture(n);
            }
        }

        /// <summary>
        /// Membuat tekstur TileSet berukuran 4N x N berisi 4 tile: Ground, Fill, Slope 45°, dan Border.
        /// </summary>
        private static void GenerateTileSetTexture(int n)
        {
            int width = 4 * n;
            int height = n;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

            Color groundBase = new Color(0.20f, 0.20f, 0.22f, 1f);
            Color groundTop = new Color(0.53f, 0.53f, 0.56f, 1f);
            Color fillBase = new Color(0.13f, 0.13f, 0.15f, 1f);
            Color fillDot = new Color(0.24f, 0.24f, 0.28f, 1f);
            Color borderBase = new Color(0.08f, 0.08f, 0.10f, 1f);
            Color borderEdge = new Color(0.04f, 0.04f, 0.06f, 1f);
            Color clear = new Color(0f, 0f, 0f, 0f);

            int topThickness = Mathf.Max(1, n / 8);
            int dotSpacing = Mathf.Max(4, n / 4);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int tileIndex = x / n;
                    int localX = x % n;
                    int localY = y;

                    Color pixelColor;
                    switch (tileIndex)
                    {
                        case 0: // 1. Ground
                            pixelColor = (localY >= n - topThickness) ? groundTop : groundBase;
                            break;

                        case 1: // 2. Fill
                            bool isDot = (localX % dotSpacing == dotSpacing / 2) && (localY % dotSpacing == dotSpacing / 2);
                            pixelColor = isDot ? fillDot : fillBase;
                            break;

                        case 2: // 3. Slope 45° (diagonal solid sisi kiri bawah ke kanan atas)
                            if (localY <= localX)
                            {
                                bool isSlopeTop = (localX - localY) < topThickness;
                                pixelColor = isSlopeTop ? groundTop : groundBase;
                            }
                            else
                            {
                                pixelColor = clear;
                            }
                            break;

                        case 3: // 4. Border (frame solid sangat gelap)
                        default:
                            bool isOuterBorder = localX == 0 || localX == n - 1 || localY == 0 || localY == n - 1;
                            pixelColor = isOuterBorder ? borderEdge : borderBase;
                            break;
                    }

                    tex.SetPixel(x, y, pixelColor);
                }
            }

            tex.Apply();
            SaveTextureToFile(tex, string.Format("TileSet_{0}.png", n));
        }

        /// <summary>
        /// Membuat tekstur Box berukuran N x N berwarna oranye #FD971F dengan tepi 1 px lebih gelap dan simbol silang.
        /// </summary>
        private static void GenerateBoxTexture(int n)
        {
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color orangeBase = new Color(0.992f, 0.592f, 0.122f, 1f); // #FD971F
            Color orangeBorder = new Color(0.776f, 0.443f, 0.063f, 1f);
            Color orangeSymbol = new Color(1f, 0.88f, 0.51f, 1f);

            int center = n / 2;
            int symbolSize = Mathf.Max(2, n / 4);

            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    bool isBorder = x == 0 || x == n - 1 || y == 0 || y == n - 1;
                    if (isBorder)
                    {
                        tex.SetPixel(x, y, orangeBorder);
                        continue;
                    }

                    // Simbol plus/silang sederhana di tengah
                    bool isSymbolX = Mathf.Abs(x - center) <= 1 && Mathf.Abs(y - center) <= symbolSize;
                    bool isSymbolY = Mathf.Abs(y - center) <= 1 && Mathf.Abs(x - center) <= symbolSize;

                    tex.SetPixel(x, y, (isSymbolX || isSymbolY) ? orangeSymbol : orangeBase);
                }
            }

            tex.Apply();
            SaveTextureToFile(string.Format("Box_{0}.png", n), tex);
        }

        /// <summary>
        /// Membuat tekstur roket berukuran N x 2N dengan badan abu terang, Tip lancip berwarna pink #F92672, dan api bawah.
        /// </summary>
        private static void GenerateRocketTexture(int n)
        {
            int width = n;
            int height = 2 * n;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

            Color tipColor = new Color(0.976f, 0.149f, 0.447f, 1f); // #F92672 (pink)
            Color bodyColor = new Color(0.82f, 0.82f, 0.85f, 1f);
            Color bodyDark = new Color(0.68f, 0.68f, 0.72f, 1f);
            Color flameColor = new Color(1f, 0.6f, 0f, 1f); // oranye api
            Color clear = new Color(0f, 0f, 0f, 0f);

            int centerX = width / 2;
            int bodyWidth = Mathf.Max(4, (width * 3) / 5);
            int halfBody = bodyWidth / 2;
            int tipStart = (height * 3) / 4;
            int flameStart = height / 6;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int dx = Mathf.Abs(x - centerX);

                    if (y >= tipStart)
                    {
                        // Ujung lancip Tip segitiga
                        float tipProgress = (float)(height - 1 - y) / (height - tipStart);
                        int tipWidthAtY = Mathf.RoundToInt(halfBody * tipProgress);
                        if (dx <= tipWidthAtY)
                        {
                            tex.SetPixel(x, y, tipColor);
                        }
                        else
                        {
                            tex.SetPixel(x, y, clear);
                        }
                    }
                    else if (y >= flameStart)
                    {
                        // Badan utama
                        if (dx <= halfBody)
                        {
                            bool isShade = x > centerX;
                            tex.SetPixel(x, y, isShade ? bodyDark : bodyColor);
                        }
                        else if (y < flameStart + (height / 4) && dx <= halfBody + (width / 5))
                        {
                            // Sayap samping (Fins)
                            tex.SetPixel(x, y, tipColor);
                        }
                        else
                        {
                            tex.SetPixel(x, y, clear);
                        }
                    }
                    else
                    {
                        // Nyala api bawah
                        float flameProgress = (float)y / flameStart;
                        int flameWidthAtY = Mathf.RoundToInt((halfBody / 2) * flameProgress);
                        if (dx <= flameWidthAtY)
                        {
                            tex.SetPixel(x, y, flameColor);
                        }
                        else
                        {
                            tex.SetPixel(x, y, clear);
                        }
                    }
                }
            }

            tex.Apply();
            SaveTextureToFile(string.Format("Rocket_{0}.png", n), tex);
        }

        /// <summary>
        /// Membuat tekstur Pad berukuran 2N x N/2 berwarna hijau #A6E22E.
        /// </summary>
        private static void GeneratePadTexture(int n)
        {
            int width = 2 * n;
            int height = Mathf.Max(2, n / 2);
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

            Color greenBase = new Color(0.651f, 0.886f, 0.180f, 1f); // #A6E22E
            Color greenTop = new Color(0.82f, 0.96f, 0.45f, 1f);
            Color baseLegs = new Color(0.28f, 0.30f, 0.35f, 1f);
            Color clear = new Color(0f, 0f, 0f, 0f);

            int topLipHeight = Mathf.Max(1, height / 4);
            int platformHeight = (height * 3) / 4;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (y >= height - topLipHeight)
                    {
                        tex.SetPixel(x, y, greenTop);
                    }
                    else if (y >= height - platformHeight)
                    {
                        tex.SetPixel(x, y, greenBase);
                    }
                    else
                    {
                        // Kaki platform kiri dan kanan
                        bool isLeftLeg = x >= (width / 6) && x <= (width / 4);
                        bool isRightLeg = x >= (3 * width / 4) && x <= (5 * width / 6);
                        tex.SetPixel(x, y, (isLeftLeg || isRightLeg) ? baseLegs : clear);
                    }
                }
            }

            tex.Apply();
            SaveTextureToFile(string.Format("Pad_{0}.png", n), tex);
        }

        private static void SaveTextureToFile(string fileName, Texture2D tex)
        {
            string fullPath = Path.Combine(TexturesFolderPath, fileName);
            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(fullPath, bytes);
            Object.DestroyImmediate(tex);
        }

        private static void SaveTextureToFile(Texture2D tex, string fileName)
        {
            SaveTextureToFile(fileName, tex);
        }
    }
}
