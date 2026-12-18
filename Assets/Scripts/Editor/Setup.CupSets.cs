using System;
using System.IO;
using NightCafe.Config;
using NightCafe.Services;
using UnityEditor;
using UnityEngine;

namespace NightCafe.EditorTools
{
    /// <summary>
    /// 1.3.0 cup sets, repainted from the four painted cups so the ink line stays the artist's:
    /// per set one cup for each order colour (the order colour with the set's pattern, Mode B)
    /// and one in the set's own colour (Mode A, from the cream latte cup).
    /// Files: Assets/Art/screen_v3/cupset_&lt;id&gt;_&lt;slot&gt;.png.
    /// </summary>
    public static partial class NightCafeSetup
    {
        static readonly string[] OrderCupFiles = { "cup_espresso.png", "cup_caramel.png", "cup_latte.png", "cup_decaf.png" };

        /// <summary>The Mode A body, the pattern's ink, and where the pattern lies (u, v in cup heights, v from the top).</summary>
        static readonly (string id, Color body, Color mark, Func<float, float, bool> pattern)[] CupSetArt =
        {
            // white china, a cobalt band and a hairline under it
            ("porcelain", new Color(0.97f, 0.98f, 1f), new Color(0.18f, 0.34f, 0.74f),
                (u, v) => (v > 0.36f && v < 0.47f) || (v > 0.52f && v < 0.545f)),
            // blue enamel, speckled
            ("enamel", new Color(0.36f, 0.58f, 0.86f), new Color(0.08f, 0.16f, 0.38f), Speckles),
            // ice blue with a red zigzag and a row of dots, like a winter jumper
            ("winter", new Color(0.80f, 0.93f, 0.96f), new Color(0.78f, 0.16f, 0.18f),
                (u, v) => Mathf.Abs(v - (0.56f + 0.07f * Mathf.PingPong(u * 5f, 1f))) < 0.03f
                          || Vector2.Distance(new Vector2(Mathf.Repeat(u, 0.15f), v), new Vector2(0.075f, 0.38f)) < 0.028f),
            // pale gold, a deep gold band under the rim and at the foot
            ("gold", new Color(1f, 0.86f, 0.40f), new Color(0.80f, 0.52f, 0.06f),
                (u, v) => (v > 0.30f && v < 0.38f) || (v > 0.78f && v < 0.84f)),
        };

        static bool Speckles(float u, float v)
        {
            const float cell = 0.17f;
            float i = Mathf.Floor(u / cell), j = Mathf.Floor(v / cell);
            float h = Mathf.Repeat(Mathf.Sin(i * 12.9898f + j * 78.233f) * 43758.5453f, 1f);
            var centre = new Vector2((i + 0.3f + 0.4f * h) * cell, (j + 0.3f + 0.4f * Mathf.Repeat(h * 7.3f, 1f)) * cell);
            return Vector2.Distance(new Vector2(u, v), centre) < 0.042f;
        }

        static string CupSetPath(string id, int slot) => $"{ScreenV3Dir}/cupset_{id}_{slot}.png";

        /// <summary>Writes the set sprites (only when their pixels changed); run before the sprite importers are configured.</summary>
        static void GenerateCupSets()
        {
            var sources = new Texture2D[OrderCupFiles.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                string path = $"{ScreenV3Dir}/{OrderCupFiles[i]}";
                if (!File.Exists(path))
                    return; // no painted cups, no sets
                sources[i] = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                sources[i].LoadImage(File.ReadAllBytes(path));
            }

            const int latte = 2;
            foreach ((string id, Color body, Color mark, Func<float, float, bool> pattern) in CupSetArt)
            {
                for (int slot = 0; slot < ScreenStyle.CupSetStride; slot++)
                {
                    bool modeA = slot == ScreenStyle.ModeACup;
                    byte[] png = Repaint(sources[modeA ? latte : slot], modeA ? body : (Color?)null, mark, pattern);
                    string path = CupSetPath(id, slot);
                    if (File.Exists(path) && AsSpan(File.ReadAllBytes(path)).SequenceEqual(png))
                        continue;

                    File.WriteAllBytes(path, png);
                    AssetDatabase.ImportAsset(path);
                }
            }

            foreach (Texture2D source in sources)
                UnityEngine.Object.DestroyImmediate(source);
        }

        static ReadOnlySpan<byte> AsSpan(byte[] bytes) => bytes;

        /// <summary>
        /// The ink line and the paper-white glints stay; the rest takes `body` (keeping its
        /// shading) when given, and the pattern goes on the front of the cup, left of the handle.
        /// </summary>
        static byte[] Repaint(Texture2D source, Color? body, Color mark, Func<float, float, bool> pattern)
        {
            int w = source.width, h = source.height;
            Color[] pixels = source.GetPixels();
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = pixels[y * w + x];
                float value = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                bool ink = value < 0.3f, glint = Mathf.Min(c.r, Mathf.Min(c.g, c.b)) > 0.93f;
                if (c.a < 0.5f || ink || glint)
                    continue;

                float shade = Mathf.Clamp01(value / 0.93f);
                float u = (x + 0.5f) / h, v = 1f - (y + 0.5f) / h;
                Color paint = c;
                if (body.HasValue)
                    paint = body.Value * shade;
                if (v > 0.26f && x < 0.76f * w && pattern(u, v))
                    paint = mark * Mathf.Lerp(0.75f, 1f, shade);

                paint.a = c.a;
                pixels[y * w + x] = paint;
            }

            var result = new Texture2D(w, h, TextureFormat.RGBA32, false);
            result.SetPixels(pixels);
            result.Apply();
            byte[] png = result.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(result);
            return png;
        }

        /// <summary>The style's cupSets array, in catalogue order; a missing file leaves a null (the classic cup shows).</summary>
        static Sprite[] LoadCupSets()
        {
            var sprites = new Sprite[(CupSetCatalog.All.Count - 1) * ScreenStyle.CupSetStride];
            for (int set = 1; set < CupSetCatalog.All.Count; set++)
            for (int slot = 0; slot < ScreenStyle.CupSetStride; slot++)
            {
                sprites[(set - 1) * ScreenStyle.CupSetStride + slot] =
                    AssetDatabase.LoadAssetAtPath<Sprite>(CupSetPath(CupSetCatalog.All[set].Id, slot));
            }

            return sprites;
        }
    }
}
