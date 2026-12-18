using System;
using System.IO;
using NightCafe.Audio;
using NightCafe.Config;
using NightCafe.Core;
using NightCafe.Gameplay;
using NightCafe.Services;
using NightCafe.InputLayer;
using NightCafe.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightCafe.EditorTools
{
    public static partial class NightCafeSetup
    {
        static void BuildGameScene(ModeConfig[] modeConfigs, LaneConfig laneConfig,
            DeviceConfig deviceConfig, AudioConfig audioConfig, TMP_FontAsset monoFont)
        {
            EnsureFolder(SceneDir);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Asset handles taken before the scene switch are invalidated and would silently
            // serialise as null references, so everything is loaded from here on.
            var cupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CupPrefabPath)
                .GetComponent<CupController>();
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            var lcdTexture = AssetDatabase.LoadAssetAtPath<RenderTexture>(LcdRenderTexturePath);

            // Two cameras: the LCD scene renders into a texture, the device camera looks at the model.
            Camera lcdCamera = BuildLcdCamera(volumeProfile, lcdTexture);
            Camera deviceCamera = BuildDeviceCamera(deviceConfig, UniversalRendererIndex);
            BuildLighting();
            (DeviceShellView deviceShell, MeshCollider screenFace) = BuildDevice(deviceConfig, deviceCamera, lcdTexture, monoFont);

            // The 2D scene sits at the origin at scale 1: LCD units are world units, and the LCD
            // camera frames screen_bg exactly.
            Transform screenRoot = Child("ScreenRoot", null).transform;

            BuildScreenArt(screenRoot, laneConfig);
            SpriteRenderer[] planks = BuildPlanks(screenRoot, laneConfig);
            SpriteRenderer[] steps = BuildSteps(screenRoot, laneConfig);
            LadderView[] ladders = BuildLadderViews(screenRoot, laneConfig, steps);
            BlackCatView blackCat = BuildBlackCat(screenRoot, laneConfig);
            SteamFx steam = BuildSteam(screenRoot);

            Transform cupRoot = Child("CupPoolRoot", screenRoot).transform;
            TimedSpriteFx[] brokenFx = BuildBrokenCupFx(screenRoot, laneConfig);
            PlayerPositionController barista = BuildBarista(screenRoot, laneConfig);
            CatCrossingView cat = BuildCat(screenRoot, laneConfig, modeConfigs[0]);
            StainStripView stains = BuildStains(screenRoot, laneConfig, modeConfigs[0].maxStains);
            (FlashFx neon, FlashFx dim) = BuildScreenFx(screenRoot);
            SpriteSequenceFx neonCat = BuildNeonCat(screenRoot, laneConfig);
            WindowLifeView windowLife = BuildWindowLife(screenRoot);
            SpriteRenderer tipCoin = BuildTipCoin(screenRoot);
            OrderPanelView orderPanel = BuildOrderPanel(screenRoot, laneConfig, monoFont);
            (HudView hud, TitleToggleView toggles, ClockWidget clock, TitleProps titleProps) = BuildHud(screenRoot, monoFont);
            ScreenStyleApplier styleApplier = BuildStyleApplier(screenRoot, laneConfig, planks, steps, barista, cat, stains, brokenFx, orderPanel,
                hud, toggles, clock, titleProps);
            var artStyle = AssetDatabase.LoadAssetAtPath<ScreenStyle>(ArtStylePath);

            SetLayerRecursively(screenRoot.gameObject, LayerMask.NameToLayer(LcdLayerName));

            var context = new GameObject("GameContext");
            var spawner = context.AddComponent<LaneSpawner>();
            var laneInput = context.AddComponent<LaneInput>();
            AudioService audioService = BuildAudio(context, audioConfig);
            LcdPointer pointer = BuildPointer(context, deviceCamera, lcdCamera, screenFace);
            var loop = context.AddComponent<GameLoopController>();

            SetSerialized(titleProps.bubble, so => so.FindProperty("target").objectReferenceValue = barista.transform);

            SetSerialized(spawner, so =>
            {
                so.FindProperty("cupPrefab").objectReferenceValue = cupPrefab;
                so.FindProperty("cupRoot").objectReferenceValue = cupRoot;
                so.FindProperty("poolWarmCount").intValue = 4;
            });

            SetSerialized(loop, so =>
            {
                SerializedProperty modes = so.FindProperty("modeConfigs");
                modes.arraySize = modeConfigs.Length;
                for (int i = 0; i < modeConfigs.Length; i++)
                    modes.GetArrayElementAtIndex(i).objectReferenceValue = modeConfigs[i];

                so.FindProperty("laneConfig").objectReferenceValue = laneConfig;
                so.FindProperty("deviceConfig").objectReferenceValue = deviceConfig;
                so.FindProperty("audioConfig").objectReferenceValue = audioConfig;
                so.FindProperty("spawner").objectReferenceValue = spawner;
                so.FindProperty("laneInput").objectReferenceValue = laneInput;
                so.FindProperty("barista").objectReferenceValue = barista;
                so.FindProperty("hud").objectReferenceValue = hud;
                so.FindProperty("clock").objectReferenceValue = clock;
                so.FindProperty("deviceShell").objectReferenceValue = deviceShell;
                so.FindProperty("stainStrip").objectReferenceValue = stains;
                so.FindProperty("cat").objectReferenceValue = cat;
                so.FindProperty("orderPanel").objectReferenceValue = orderPanel;
                so.FindProperty("styleApplier").objectReferenceValue = styleApplier;
                so.FindProperty("artStyle").objectReferenceValue = artStyle;
                so.FindProperty("menu").objectReferenceValue = titleProps.menu;
                so.FindProperty("bubble").objectReferenceValue = titleProps.bubble;
                so.FindProperty("blackCat").objectReferenceValue = blackCat;
                so.FindProperty("steam").objectReferenceValue = steam;
                SerializedProperty ladderArray = so.FindProperty("ladderViews");
                ladderArray.arraySize = ladders.Length;
                for (int i = 0; i < ladders.Length; i++)
                    ladderArray.GetArrayElementAtIndex(i).objectReferenceValue = ladders[i];
                so.FindProperty("neonFlash").objectReferenceValue = neon;
                so.FindProperty("screenDim").objectReferenceValue = dim;
                so.FindProperty("neonCat").objectReferenceValue = neonCat;
                so.FindProperty("windowLife").objectReferenceValue = windowLife;
                so.FindProperty("tipCoin").objectReferenceValue = tipCoin;
                so.FindProperty("titleToggles").objectReferenceValue = toggles;
                so.FindProperty("audioService").objectReferenceValue = audioService;
                so.FindProperty("pointer").objectReferenceValue = pointer;

                SerializedProperty fxArray = so.FindProperty("brokenCupFx");
                fxArray.arraySize = brokenFx.Length;
                for (int i = 0; i < brokenFx.Length; i++)
                    fxArray.GetArrayElementAtIndex(i).objectReferenceValue = brokenFx[i];
            });

            EditorSceneManager.SaveScene(scene, GameScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GameScenePath, true) };

            string sampleScene = SceneDir + "/SampleScene.unity";
            if (File.Exists(sampleScene))
                AssetDatabase.DeleteAsset(sampleScene);
        }

        static void BuildScreenArt(Transform screenRoot, LaneConfig laneConfig)
        {
            var background = Child("ScreenBG", screenRoot);
            var backgroundRenderer = background.AddComponent<SpriteRenderer>();
            backgroundRenderer.sprite = LoadSprite("Assets/Art/screen/screen_bg.png");
            SetSorting(backgroundRenderer, Core.SortingLayers.ScreenGlass, 0);

            Transform heads = Child("MachineHeads", screenRoot).transform;
            Sprite machineHead = LoadSprite("Assets/Art/sprites/machine_head.png");
            foreach (LanePosition lane in Enum.GetValues(typeof(LanePosition)))
            {
                var head = Child($"MachineHead_{lane}", heads, laneConfig.GetStart(lane));
                head.transform.localScale = new Vector3(
                    laneConfig.machineHeadScale * (lane.IsLeft() ? 1f : -1f),
                    laneConfig.machineHeadScale,
                    1f);

                var renderer = head.AddComponent<SpriteRenderer>();
                renderer.sprite = machineHead;
                renderer.color = InactiveAmber;
                SetSorting(renderer, Core.SortingLayers.Segments, 0);
            }
        }

        /// <summary>
        /// 1.1.0: a LadderView per footstool (left, right) that poses the stool for the ladder
        /// events, with a slot for Sablé napping on top (the style supplies her sleeping frame).
        /// </summary>
        static LadderView[] BuildLadderViews(Transform screenRoot, LaneConfig laneConfig, SpriteRenderer[] steps)
        {
            Transform props = screenRoot.Find("Props");
            var views = new LadderView[steps.Length];
            for (int i = 0; i < steps.Length; i++)
            {
                var go = Child($"Ladder_{i}", props);
                var catGo = Child("LadderCat", go.transform);
                var cat = catGo.AddComponent<SpriteRenderer>();
                cat.enabled = false;
                SetSorting(cat, Core.SortingLayers.Segments, 31); // over the stool (29) and Miro (30)

                var view = go.AddComponent<LadderView>();
                SetSerialized(view, so =>
                {
                    so.FindProperty("stool").objectReferenceValue = steps[i];
                    so.FindProperty("cat").objectReferenceValue = cat;
                    so.FindProperty("floorY").floatValue = laneConfig.barLineY;
                    so.FindProperty("outward").floatValue = i == 0 ? -1f : 1f; // steps[] is LeftUp, RightUp
                });
                views[i] = view;
            }

            return views;
        }

        /// <summary>Noir, who bumps the stools (1.1.0): on the floor, in front of the stools and Miro.</summary>
        static BlackCatView BuildBlackCat(Transform screenRoot, LaneConfig laneConfig)
        {
            var go = Child("BlackCat", screenRoot.Find("Props"));
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.enabled = false;
            SetSorting(renderer, Core.SortingLayers.Segments, 31);

            var view = go.AddComponent<BlackCatView>();
            SetSerialized(view, so =>
            {
                so.FindProperty("spriteRenderer").objectReferenceValue = renderer;
                so.FindProperty("floorY").floatValue = laneConfig.barLineY;
            });
            return view;
        }

        /// <summary>
        /// The terrible ten seconds (1.1.0): a pool of steam puffs over the machine heads, which the
        /// component also shakes. Above the cups, under the HUD.
        /// </summary>
        static SteamFx BuildSteam(Transform screenRoot)
        {
            var go = Child("Steam", screenRoot);
            Sprite puffSprite = LoadSprite(ScreenV3Dir + "/steam_puff.png");
            var puffs = new SpriteRenderer[16];
            for (int i = 0; i < puffs.Length; i++)
            {
                var renderer = Child($"Puff_{i}", go.transform).AddComponent<SpriteRenderer>();
                renderer.sprite = puffSprite;
                renderer.enabled = false;
                SetSorting(renderer, Core.SortingLayers.Segments, 35);
                puffs[i] = renderer;
            }

            var machines = new Transform[LanePositionExtensions.Count];
            Transform heads = screenRoot.Find("MachineHeads");
            foreach (LanePosition lane in Enum.GetValues(typeof(LanePosition)))
                machines[(int)lane] = heads.Find($"MachineHead_{lane}");

            var fx = go.AddComponent<SteamFx>();
            SetSerialized(fx, so =>
            {
                Fill(so.FindProperty("machines"), machines);
                Fill(so.FindProperty("puffs"), puffs);
            });
            return fx;
        }

        static TimedSpriteFx[] BuildBrokenCupFx(Transform screenRoot, LaneConfig laneConfig)
        {
            Transform fxRoot = Child("FX", screenRoot).transform;
            Sprite brokenCup = LoadSprite("Assets/Art/sprites/cup_broken.png");

            var result = new TimedSpriteFx[3];
            for (int i = 0; i < result.Length; i++)
            {
                var go = Child($"BrokenCup_{i}", fxRoot, Vector2.zero, laneConfig.brokenCupScale);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = brokenCup;
                renderer.color = ActiveAmber;
                renderer.enabled = false;
                SetSorting(renderer, Core.SortingLayers.Segments, 25);

                var fx = go.AddComponent<TimedSpriteFx>();
                SetSerialized(fx, so => so.FindProperty("spriteRenderer").objectReferenceValue = renderer);
                result[i] = fx;
            }

            return result;
        }

        static PlayerPositionController BuildBarista(Transform screenRoot, LaneConfig laneConfig)
        {
            var go = Child("Barista", screenRoot, Vector2.zero, laneConfig.baristaScale);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite("Assets/Art/sprites/barista_up.png");
            renderer.color = ActiveAmber;
            SetSorting(renderer, Core.SortingLayers.Segments, 30);

            var barista = go.AddComponent<PlayerPositionController>();
            SetSerialized(barista, so =>
            {
                so.FindProperty("spriteRenderer").objectReferenceValue = renderer;
                so.FindProperty("trayUp").objectReferenceValue = LoadSprite("Assets/Art/sprites/barista_up.png");
                so.FindProperty("trayDown").objectReferenceValue = LoadSprite("Assets/Art/sprites/barista_down.png");
                so.FindProperty("catchPose").objectReferenceValue = LoadSprite("Assets/Art/sprites/barista_catch.png");
                so.FindProperty("missPose").objectReferenceValue = LoadSprite("Assets/Art/sprites/barista_miss.png");
                so.FindProperty("wipePose").objectReferenceValue = LoadSprite("Assets/Art/sprites/barista_wipe.png");
            });

            return barista;
        }

        static CatCrossingView BuildCat(Transform screenRoot, LaneConfig laneConfig, ModeConfig modeConfig)
        {
            var go = Child("Cat", screenRoot, new Vector2(-6.6f, laneConfig.barLineY), laneConfig.catScale);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite("Assets/Art/sprites/cat_a.png");
            renderer.color = ActiveAmber;
            renderer.enabled = false;
            SetSorting(renderer, Core.SortingLayers.Segments, 10);

            var cat = go.AddComponent<CatCrossingView>();
            SetSerialized(cat, so =>
            {
                so.FindProperty("spriteRenderer").objectReferenceValue = renderer;
                so.FindProperty("frameA").objectReferenceValue = LoadSprite("Assets/Art/sprites/cat_a.png");
                so.FindProperty("frameB").objectReferenceValue = LoadSprite("Assets/Art/sprites/cat_b.png");
                so.FindProperty("duration").floatValue = modeConfig.catCrossingDuration;
                so.FindProperty("y").floatValue = laneConfig.barLineY;
                so.FindProperty("startX").floatValue = -6.8f;
                so.FindProperty("endX").floatValue = 6.8f;
            });

            return cat;
        }

        static StainStripView BuildStains(Transform screenRoot, LaneConfig laneConfig, int maxStains)
        {
            Transform root = Child("Stains", screenRoot).transform;
            Sprite stainSprite = LoadSprite("Assets/Art/sprites/stain.png");

            var renderers = new SpriteRenderer[maxStains];
            for (int i = 0; i < renderers.Length; i++)
            {
                var go = Child($"Stain_{i}", root,
                    new Vector2(-5.0f + i * 0.95f, laneConfig.barLineY), laneConfig.stainScale);

                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = stainSprite;
                renderer.color = InactiveAmber;
                SetSorting(renderer, Core.SortingLayers.Segments, 5);
                renderers[i] = renderer;
            }

            var view = root.gameObject.AddComponent<StainStripView>();
            SetSerialized(view, so =>
            {
                so.FindProperty("activeColor").colorValue = ActiveAmber;
                so.FindProperty("inactiveColor").colorValue = InactiveAmber;

                SerializedProperty array = so.FindProperty("stains");
                array.arraySize = renderers.Length;
                for (int i = 0; i < renderers.Length; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            });

            return view;
        }

        static (FlashFx neon, FlashFx dim) BuildScreenFx(Transform screenRoot)
        {
            Transform root = Child("ScreenFx", screenRoot).transform;

            var neonGo = Child("NeonFlash", root, new Vector2(0f, -3.68f));
            neonGo.transform.localScale = new Vector3(6.40f, 0.16f, 1f);
            var neonRenderer = neonGo.AddComponent<SpriteRenderer>();
            neonRenderer.sprite = WhitePixelSprite();
            neonRenderer.color = new Color(BrightAmber.r, BrightAmber.g, BrightAmber.b, 0f);
            neonRenderer.enabled = false;
            SetSorting(neonRenderer, Core.SortingLayers.ScreenFx, 0);
            var neon = neonGo.AddComponent<FlashFx>();
            SetSerialized(neon, so => so.FindProperty("spriteRenderer").objectReferenceValue = neonRenderer);

            // Glass sits above the flashes and below the game-over dim.
            var glassGo = Child("Glass", root);
            glassGo.transform.localScale = new Vector3(12.72f, 8.92f, 1f);
            var glassRenderer = glassGo.AddComponent<SpriteRenderer>();
            glassRenderer.sprite = WhitePixelSprite();
            glassRenderer.sharedMaterial = CreateGlassMaterial();
            SetSorting(glassRenderer, Core.SortingLayers.ScreenFx, 5);

            var dimGo = Child("Dim", root);
            dimGo.transform.localScale = new Vector3(12.72f, 8.92f, 1f);
            var dimRenderer = dimGo.AddComponent<SpriteRenderer>();
            dimRenderer.sprite = WhitePixelSprite();
            dimRenderer.color = new Color(GlassBlack.r, GlassBlack.g, GlassBlack.b, 0f);
            dimRenderer.enabled = false;
            SetSorting(dimRenderer, Core.SortingLayers.ScreenFx, 10);
            var dim = dimGo.AddComponent<FlashFx>();
            SetSerialized(dim, so => so.FindProperty("spriteRenderer").objectReferenceValue = dimRenderer);

            return (neon, dim);
        }

        /// <summary>
        /// 1.3.0: weather on the window glass, passing headlights, lamp flicker and the night's
        /// wash (WindowLifeView). The lamp positions are the pendant lamps painted into bg.png.
        /// </summary>
        static WindowLifeView BuildWindowLife(Transform screenRoot)
        {
            Transform root = Child("WindowLife", screenRoot.Find("ScreenFx")).transform;
            Sprite pixel = WhitePixelSprite();
            Sprite glow = SoftGlowSprite();

            SpriteRenderer Quad(string name, Sprite sprite, int order, Color color, Vector3 scale, Vector2 at = default)
            {
                var go = Child(name, root, at);
                go.transform.localScale = scale;
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = color;
                SetSorting(renderer, Core.SortingLayers.ScreenFx, order);
                return renderer;
            }

            var full = new Vector3(12.72f, 8.92f, 1f);
            SpriteRenderer tint = Quad("NightTint", pixel, 4, Color.clear, full);
            SpriteRenderer flash = Quad("Lightning", pixel, 7, Color.clear, full);
            flash.enabled = false;
            SpriteRenderer sweep = Quad("Headlights", glow, 6, new Color(1f, 0.9f, 0.7f, 0.08f), new Vector3(3f, 16f, 1f));
            sweep.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            sweep.enabled = false;

            var lamps = new[]
            {
                Quad("LampGlowLeft", glow, 1, new Color(1f, 0.85f, 0.6f, 0.1f), new Vector3(2.6f, 2.6f, 1f), new Vector2(-5.44f, 1.75f)),
                Quad("LampGlowRight", glow, 1, new Color(1f, 0.85f, 0.6f, 0.1f), new Vector3(2.6f, 2.6f, 1f), new Vector2(5.64f, 1.95f))
            };

            var drops = new SpriteRenderer[40];
            for (int i = 0; i < drops.Length; i++)
                drops[i] = Quad($"Drop_{i}", pixel, 6, Color.white, Vector3.one);

            var view = root.gameObject.AddComponent<WindowLifeView>();
            SetSerialized(view, so =>
            {
                so.FindProperty("tint").objectReferenceValue = tint;
                so.FindProperty("flash").objectReferenceValue = flash;
                so.FindProperty("sweep").objectReferenceValue = sweep;
                SetArray(so.FindProperty("lampGlows"), lamps);
                SetArray(so.FindProperty("drops"), drops);
            });
            return view;
        }

        /// <summary>1.3.0: the tip a guest leaves at one of Miro's spots; the game loop places and shows it.</summary>
        static SpriteRenderer BuildTipCoin(Transform screenRoot)
        {
            var go = Child("TipCoin", screenRoot);
            go.transform.localScale = Vector3.one * 0.5f;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = CoinSprite();
            renderer.enabled = false;
            SetSorting(renderer, Core.SortingLayers.Segments, 40);
            return renderer;
        }

        /// <summary>A gold disc with an inked rim and a highlight, one unit across.</summary>
        static Sprite CoinSprite()
        {
            const string path = SettingsDir + "/TipCoin.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
                return existing;

            const int size = 64;
            var ink = new Color(0.16f, 0.10f, 0.06f);
            var gold = new Color(1f, 0.80f, 0.22f);
            var shine = new Color(1f, 0.95f, 0.65f);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f);
                float d = p.magnitude / (size / 2f);
                Color c = d > 1f ? Color.clear
                    : d > 0.86f ? ink
                    : d > 0.62f && d < 0.70f ? Color.Lerp(gold, ink, 0.45f)
                    : Vector2.Distance(p, new Vector2(-8f, 9f)) < 7f ? shine
                    : gold;
                texture.SetPixel(x, y, c);
            }

            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = size;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void SetArray(SerializedProperty array, UnityEngine.Object[] items)
        {
            array.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        /// <summary>A 64 px radial falloff, one unit across: lamp glows and the headlight sweep.</summary>
        static Sprite SoftGlowSprite()
        {
            const string path = SettingsDir + "/SoftGlow.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
                return existing;

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                float a = Mathf.Clamp01(1f - d);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }

            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = size;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Rollover 999 (GDD 2.7): six neon_cat frames on the ScreenFX layer.</summary>
        static SpriteSequenceFx BuildNeonCat(Transform screenRoot, LaneConfig laneConfig)
        {
            var go = Child("NeonCat", screenRoot.Find("ScreenFx"), laneConfig.neonCatPosition, laneConfig.neonCatScale);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite("Assets/Art/sprites/neon_cat_6.png");
            renderer.color = BrightAmber;
            renderer.enabled = false;
            SetSorting(renderer, Core.SortingLayers.ScreenFx, 2);

            var fx = go.AddComponent<SpriteSequenceFx>();
            SetSerialized(fx, so =>
            {
                so.FindProperty("spriteRenderer").objectReferenceValue = renderer;
                SerializedProperty frames = so.FindProperty("frames");
                frames.arraySize = 6;
                for (int i = 0; i < 6; i++)
                    frames.GetArrayElementAtIndex(i).objectReferenceValue = LoadSprite($"Assets/Art/sprites/neon_cat_{i + 1}.png");
            });
            return fx;
        }

        const string GlassMaterialPath = SettingsDir + "/LcdGlass.mat";

        /// <summary>
        /// The glass material is an asset so the scene can reference it; its numbers come from
        /// PaletteConfig and are pushed in on every run like every other config value.
        /// </summary>
        static Material CreateGlassMaterial()
        {
            Shader shader = Shader.Find("NightCafe/LcdGlass");
            if (shader == null)
            {
                Debug.LogError("[NightCafe] Shader NightCafe/LcdGlass not found.");
                return null;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(GlassMaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, GlassMaterialPath);
            }

            material.shader = shader;
            material.SetColor("_VignetteColor", GlassBlack);
            material.SetFloat("_VignetteStrength", Palette.glassVignette);
            material.SetFloat("_VignettePower", Palette.glassVignetteFalloff);
            material.SetColor("_GlareColor", new Color(1f, 0.92f, 0.75f));
            material.SetFloat("_GlareStrength", Palette.glassGlare);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Mode B order light (GDD 3), above the bar on the right - the stains take the left.
        /// The white cup in order_panel.png is at px 56..199 x 48..159 of the 520x208 canvas;
        /// the swatch quad sits over it, slightly inset so the white keeps a thin rim.
        /// </summary>
        static OrderPanelView BuildOrderPanel(Transform screenRoot, LaneConfig laneConfig, TMP_FontAsset monoFont)
        {
            var panel = Child("OrderPanel", screenRoot, laneConfig.orderPanelPosition, laneConfig.orderPanelScale);
            var frame = panel.AddComponent<SpriteRenderer>();
            frame.sprite = LoadSprite("Assets/Art/sprites/order_panel.png");
            frame.enabled = false;
            SetSorting(frame, Core.SortingLayers.Segments, 8);

            var swatchGo = Child("Swatch", panel.transform, new Vector2(-1.325f, 0f));
            swatchGo.transform.localScale = new Vector3(1.30f, 0.98f, 1f);
            var swatch = swatchGo.AddComponent<SpriteRenderer>();
            swatch.sprite = WhitePixelSprite();
            swatch.enabled = false;
            SetSorting(swatch, Core.SortingLayers.Segments, 9);

            Vector2 labelPosition = laneConfig.orderPanelPosition + new Vector2(0.975f * laneConfig.orderPanelScale, 0f);
            TMP_Text label = WorldText("OrderLabel", screenRoot, labelPosition, "ESPRESSO", 3.2f, monoFont,
                ActiveAmber, 0, new Vector2(2.9f * laneConfig.orderPanelScale, 0.8f));
            label.textWrappingMode = TextWrappingModes.NoWrap; // ESPRESSO is wider than the box
            label.overflowMode = TextOverflowModes.Overflow;
            label.gameObject.SetActive(false);

            var view = panel.AddComponent<OrderPanelView>();
            SetSerialized(view, so =>
            {
                so.FindProperty("frame").objectReferenceValue = frame;
                so.FindProperty("swatch").objectReferenceValue = swatch;
                so.FindProperty("label").objectReferenceValue = label;
            });

            return view;
        }

        static AudioService BuildAudio(GameObject context, AudioConfig config)
        {
            var sfxGo = Child("SfxSource", context.transform);
            var sfxSource = sfxGo.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            var musicGo = Child("MusicSource", context.transform);
            var musicSource = musicGo.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;

            var ambienceGo = Child("AmbienceSource", context.transform);
            var ambienceSource = ambienceGo.AddComponent<AudioSource>();
            ambienceSource.playOnAwake = false;
            ambienceSource.loop = true;
            ambienceSource.spatialBlend = 0f;

            var service = context.AddComponent<AudioService>();
            SetSerialized(service, so =>
            {
                so.FindProperty("config").objectReferenceValue = config;
                so.FindProperty("sfxSource").objectReferenceValue = sfxSource;
                so.FindProperty("musicSource").objectReferenceValue = musicSource;
                so.FindProperty("ambienceSource").objectReferenceValue = ambienceSource;
            });

            return service;
        }

        /// <summary>A 1x1 white sprite for the flash and dim quads; scaled to size by the transform.</summary>
        static Sprite WhitePixelSprite()
        {
            const string path = SettingsDir + "/WhitePixel.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
                return existing;

            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 1f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
