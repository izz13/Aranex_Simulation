using UnityEngine;

namespace HexapodRobot
{
    /// <summary>
    /// Creates render-pipeline-agnostic materials (URP, HDRP, or Built-in RP)
    /// and a procedural grid texture for the test surface.
    /// </summary>
    public static class HexapodMaterials
    {
        public static Shader FindLitShader()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null) return shader;

            shader = Shader.Find("HDRP/Lit");
            if (shader != null) return shader;

            shader = Shader.Find("Standard");
            if (shader != null) return shader;

            return Shader.Find("Diffuse");
        }

        public static Material CreateLitMaterial(string name, Color color, float metallic = 0.25f, float smoothness = 0.55f, Color? emission = null)
        {
            Material mat = new Material(FindLitShader()) { name = name };

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", smoothness);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", emission.Value);
            }

            return mat;
        }

        public static Material CreateGridGroundMaterial()
        {
            return CreateSpaceStationDeckMaterial();
        }

        /// <summary>
        /// Procedural sci-fi space station hull deck plating with recessed panel seams,
        /// corner bolts, and subtle metallic grating.
        /// </summary>
        public static Material CreateSpaceStationDeckMaterial()
        {
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "SpaceStationDeckTex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };

            Color plateBase = new Color(0.20f, 0.23f, 0.28f, 1f);
            Color plateAlt = new Color(0.17f, 0.20f, 0.25f, 1f);
            Color seamDark = new Color(0.07f, 0.08f, 0.11f, 1f);
            Color bevelLight = new Color(0.32f, 0.36f, 0.43f, 1f);
            Color rivetColor = new Color(0.42f, 0.47f, 0.55f, 1f);
            Color grateDark = new Color(0.12f, 0.14f, 0.18f, 1f);

            int half = size / 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int lx = x % half;
                    int ly = y % half;
                    bool altQuad = (x < half) ^ (y < half);
                    Color c = altQuad ? plateAlt : plateBase;

                    // Subtle brushed metal micro-variation
                    float brush = ((x * 13 + y * 3) % 17) * 0.0018f;
                    c = new Color(c.r + brush, c.g + brush, c.b + brush, 1f);

                    // Recessed tech grating patch inside alternate panels
                    if (altQuad && lx > 44 && lx < half - 44 && ly > 44 && ly < half - 44)
                    {
                        if ((lx % 12 < 3) || (ly % 12 < 3))
                            c = grateDark;
                    }

                    // Major outer seams
                    if (x < 4 || y < 4 || x >= size - 4 || y >= size - 4)
                        c = seamDark;
                    // Sub-panel seams
                    else if (lx < 3 || ly < 3)
                        c = seamDark;
                    // Subtle metallic bevel next to seam
                    else if (lx == 3 || ly == 3 || lx == 4 || ly == 4)
                        c = bevelLight;

                    // Corner rivets/bolts inside each panel
                    int distCornerX = Mathf.Min(lx, half - 1 - lx);
                    int distCornerY = Mathf.Min(ly, half - 1 - ly);
                    if (Mathf.Abs(distCornerX - 18) <= 3 && Mathf.Abs(distCornerY - 18) <= 3)
                    {
                        int dx = distCornerX - 18;
                        int dy = distCornerY - 18;
                        if (dx * dx + dy * dy <= 10)
                            c = rivetColor;
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply(true);

            Material mat = CreateLitMaterial("SpaceStationDeckMat", Color.white, 0.62f, 0.52f);
            ApplyTexture(mat, tex, new Vector2(18f, 18f));
            return mat;
        }

        /// <summary>
        /// Diagonal yellow-and-charcoal safety hazard stripe material for docking edges and ramps.
        /// </summary>
        public static Material CreateHazardStripeMaterial()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "HazardStripeTex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color yellow = new Color(0.92f, 0.68f, 0.08f, 1f);
            Color dark = new Color(0.11f, 0.12f, 0.14f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isYellow = ((x + y) / 24) % 2 == 0;
                    tex.SetPixel(x, y, isYellow ? yellow : dark);
                }
            }

            tex.Apply(true);

            Material mat = CreateLitMaterial("HazardStripeMat", Color.white, 0.25f, 0.45f);
            ApplyTexture(mat, tex, new Vector2(4f, 1f));
            return mat;
        }

        /// <summary>
        /// Deep blue photovoltaic solar array panel material with fine silver cell lines.
        /// </summary>
        public static Material CreateSolarPanelMaterial()
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "SolarPanelTex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear
            };

            Color cellBlue = new Color(0.06f, 0.14f, 0.34f, 1f);
            Color cellLine = new Color(0.45f, 0.58f, 0.78f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool grid = (x % 32 < 2) || (y % 16 < 1);
                    tex.SetPixel(x, y, grid ? cellLine : cellBlue);
                }
            }

            tex.Apply(true);

            Material mat = CreateLitMaterial("SolarPanelMat", Color.white, 0.78f, 0.82f);
            ApplyTexture(mat, tex, new Vector2(6f, 2f));
            return mat;
        }

        /// <summary>
        /// Ribbed metallic silver-aluminum ISS pressurized module skin (Kibo / Columbus / Harmony look)
        /// with circumferential structural rings, riveted seams, and longitudinal stringers.
        /// </summary>
        public static Material CreateISSHullRibbedMaterial()
        {
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "ISSHullRibbedTex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };

            Color aluBase = new Color(0.76f, 0.78f, 0.81f, 1f);
            Color aluLight = new Color(0.86f, 0.88f, 0.90f, 1f);
            Color aluShade = new Color(0.58f, 0.61f, 0.65f, 1f);
            Color seamDark = new Color(0.24f, 0.26f, 0.30f, 1f);
            Color rivet = new Color(0.42f, 0.44f, 0.48f, 1f);

            for (int y = 0; y < size; y++)
            {
                int bandY = y % 64;
                for (int x = 0; x < size; x++)
                {
                    int cellX = x % 128;
                    Color c = aluBase;

                    // Subtle panel brightness variation
                    if (((x / 128) + (y / 64)) % 2 == 0)
                        c = Color.Lerp(aluBase, aluLight, 0.35f);

                    // Circumferential raised structural ribs (strong horizontal highlight + shadow)
                    if (bandY < 4) c = seamDark;
                    else if (bandY < 9) c = aluLight;
                    else if (bandY < 13) c = aluShade;

                    // Longitudinal panel seams
                    if (cellX < 3) c = seamDark;
                    else if (cellX == 3 || cellX == 4) c = aluLight;

                    // Fine rivet row along ribs
                    if ((bandY == 16 || bandY == 58) && (x % 16 < 3))
                        c = rivet;

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply(true);
            Material mat = CreateLitMaterial("ISSHullRibbedMat", Color.white, 0.68f, 0.62f);
            ApplyTexture(mat, tex, new Vector2(5f, 4f));
            return mat;
        }

        /// <summary>
        /// Procedural orbital Earth texture with deep ocean blue and swirling white cloud decks.
        /// </summary>
        public static Material CreateOrbitalEarthMaterial()
        {
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "OrbitalEarthTex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear
            };

            Color deepOcean = new Color(0.08f, 0.28f, 0.62f, 1f);
            Color midOcean = new Color(0.16f, 0.45f, 0.78f, 1f);
            Color cloudBright = new Color(0.95f, 0.97f, 1.0f, 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)size;
                    // Multi-octave Perlin clouds with slight swirl warp
                    float warp = Mathf.PerlinNoise(nx * 3.5f + 1.2f, ny * 3.5f + 4.7f) * 0.35f;
                    float n1 = Mathf.PerlinNoise((nx + warp) * 5.0f, (ny - warp * 0.5f) * 5.0f);
                    float n2 = Mathf.PerlinNoise(nx * 12.0f + 7.1f, ny * 12.0f + 2.3f) * 0.45f;
                    float n3 = Mathf.PerlinNoise(nx * 26.0f + 3.4f, ny * 26.0f + 9.1f) * 0.22f;
                    float cloud = Mathf.Clamp01((n1 + n2 + n3) - 0.52f);
                    cloud = Mathf.SmoothStep(0.12f, 0.68f, cloud);

                    Color ocean = Color.Lerp(deepOcean, midOcean, Mathf.PerlinNoise(nx * 2.5f, ny * 2.5f));
                    Color finalCol = Color.Lerp(ocean, cloudBright, cloud);
                    tex.SetPixel(x, y, finalCol);
                }
            }

            tex.Apply(true);
            Material mat = CreateLitMaterial("OrbitalEarthMat", Color.white, 0.02f, 0.25f, new Color(0.16f, 0.24f, 0.36f));
            ApplyTexture(mat, tex, new Vector2(2f, 2f));
            return mat;
        }

        private static void ApplyTexture(Material mat, Texture2D tex, Vector2 tiling)
        {
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", tex);
                mat.SetTextureScale("_MainTex", tiling);
            }
        }
    }
}
