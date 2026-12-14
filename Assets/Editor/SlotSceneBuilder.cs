using System.IO;
using SlotGame.Audio;
using SlotGame.Core;
using SlotGame.Game;
using SlotGame.Views;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Creates the config asset, reel prefab and game scene from the art files,
    /// so the scene can be rebuilt at any time. Also makes the WebGL build.
    /// </summary>
    public static class SlotSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SlotMachine.unity";
        private const string ConfigPath = "Assets/Data/SlotConfig.asset";
        private const string ReelPrefabPath = "Assets/Prefabs/Reel.prefab";

        // Sizes measured from the 816x624 machine art.
        private static readonly Vector2 MachineSize = new Vector2(816f, 624f);
        private static readonly Vector2 ReelWindowSize = new Vector2(108f, 210f);
        private static readonly float[] ReelCentresX = { 283f, 413f, 543f };
        private const float ReelCentreY = 351f;

        private static Font font;

        [MenuItem("Slot Game/1. Build Scene")]
        public static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            foreach (string folder in new[] { "Assets/Data", "Assets/Prefabs", "Assets/Scenes" })
            {
                Directory.CreateDirectory(folder);
            }
            AssetDatabase.Refresh();

            ImportSprites();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SlotConfig config = CreateConfig();
            CreateCameraAndEventSystem();
            Transform canvas = CreateCanvas();

            Image background = CreateImage(canvas, "Background", Load("UI/Background"), Vector2.zero, Vector2.zero);
            Stretch(background.rectTransform);

            // Layers, back to front: reel background, reels, machine frame, lever.
            RectTransform machine = CreateRect(canvas, "Machine", Vector2.zero, MachineSize);
            machine.localScale = Vector3.one * 1.1f;
            CreateImage(machine, "ReelBackground", Load("Art/Machine/ReelBackground"), Vector2.zero, MachineSize);
            ReelView[] reels = CreateReels(machine, config);
            CreateImage(machine, "Frame", Load("Art/Machine/MachineFrame"), Vector2.zero, MachineSize);

            Image leverImage = CreateImage(machine, "Lever", Load("Art/Machine/LeverUp"), Vector2.zero, MachineSize);
            var lever = leverImage.gameObject.AddComponent<LeverView>();
            Set(lever, "image", leverImage);
            Set(lever, "upSprite", Load("Art/Machine/LeverUp"));
            Set(lever, "downSprite", Load("Art/Machine/LeverDown"));

            // Invisible click area over the lever knob and rod.
            Image leverArea = CreateImage(machine, "LeverClickArea", null, FromPixels(719f, 360f), new Vector2(90f, 130f));
            leverArea.color = Color.clear;
            leverArea.raycastTarget = true;
            Button leverButton = leverArea.gameObject.AddComponent<Button>();

            // Left side: credits, bet, jackpot.
            Text balance = CreatePanel(canvas, "Credits", new Vector2(-465f, 220f));
            Text bet = CreatePanel(canvas, "Bet", new Vector2(-465f, 60f));
            Button lowerBet = CreateSpriteButton(canvas, "LowerBet", "Left", new Vector2(-590f, 60f), new Vector2(56f, 56f));
            Button raiseBet = CreateSpriteButton(canvas, "RaiseBet", "Right", new Vector2(-340f, 60f), new Vector2(56f, 56f));
            Text jackpot = CreatePanel(canvas, "Jackpot", new Vector2(-465f, -100f));

            // Right side: free spins, paytable, spin.
            Text freeSpins = CreatePanel(canvas, "FreeSpins", new Vector2(515f, 220f));
            Button openPaytable = CreatePanelButton(canvas, "PaytableButton", "PAYTABLE", new Vector2(515f, -130f));
            Button spin = CreatePanelButton(canvas, "SpinButton", "SPIN", new Vector2(515f, -260f));

            Text message = CreateText(canvas, "Message", new Vector2(0f, -300f), new Vector2(620f, 80f), 28);
            message.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2f, -2f);

            GameObject restartPopup = CreatePopup(canvas, "RestartPopup", out Transform restartBox);
            CreateText(restartBox, "Question", new Vector2(0f, 70f), new Vector2(600f, 120f), 36).text =
                "Out of credits!\nPlay again?";
            Button yes = CreateChoiceButton(restartBox, "Yes", new Vector2(-140f, -90f));
            Button no = CreateChoiceButton(restartBox, "No", new Vector2(140f, -90f));

            GameObject paytablePopup = CreatePopup(canvas, "PaytablePopup", out Transform paytableBox);
            FillPaytable(paytableBox, config);
            Button closePaytable = CreateSpriteButton(paytableBox, "Close", "Close", new Vector2(350f, 165f), new Vector2(60f, 60f));

            var game = new GameObject("Game");
            var slotAudio = game.AddComponent<SlotAudio>();
            var hud = game.AddComponent<HudView>();
            var controller = game.AddComponent<SlotMachineController>();

            Set(hud, "balanceText", balance);
            Set(hud, "betText", bet);
            Set(hud, "jackpotText", jackpot);
            Set(hud, "freeSpinsText", freeSpins);
            Set(hud, "messageText", message);
            Set(hud, "spinButton", spin);
            Set(hud, "lowerBetButton", lowerBet);
            Set(hud, "raiseBetButton", raiseBet);

            Set(controller, "config", config);
            SetArray(controller, "reels", reels);
            Set(controller, "lever", lever);
            Set(controller, "hud", hud);
            Set(controller, "slotAudio", slotAudio);
            Set(controller, "spinButton", spin);
            Set(controller, "leverButton", leverButton);
            Set(controller, "lowerBetButton", lowerBet);
            Set(controller, "raiseBetButton", raiseBet);
            Set(controller, "restartPopup", restartPopup);
            Set(controller, "yesButton", yes);
            Set(controller, "noButton", no);
            Set(controller, "paytablePopup", paytablePopup);
            Set(controller, "openPaytableButton", openPaytable);
            Set(controller, "closePaytableButton", closePaytable);

            EditorSceneManager.SaveScene(game.scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Slot scene built. Press Play to test.");
        }

        [MenuItem("Slot Game/2. Build WebGL")]
        public static void BuildWebGL()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("Run 'Slot Game/1. Build Scene' first.");
                return;
            }

            // Fallback lets compressed builds run on simple web servers.
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Build/WebGL", BuildTarget.WebGL, BuildOptions.None);
            Debug.Log($"WebGL build result: {report.summary.result}");
        }

        private static void ImportSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art", "Assets/UI" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                // Pixel art stays sharp with Point filtering.
                importer.filterMode = path.StartsWith("Assets/Art") ? FilterMode.Point : FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        // Keeps an existing config, so values tuned in the Inspector are not lost.
        private static SlotConfig CreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<SlotConfig>(ConfigPath);
            if (config != null)
            {
                return config;
            }

            config = ScriptableObject.CreateInstance<SlotConfig>();
            config.symbols = new[]
            {
                Symbol("Seven", weight: 1, payout: 50, freeSpins: 5, jackpot: true),
                Symbol("Cherry", weight: 4, payout: 5),
                Symbol("Bell", weight: 3, payout: 8, freeSpins: 2),
                Symbol("Bar", weight: 2, payout: 20)
            };
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }

        private static SymbolData Symbol(string name, int weight, int payout, int freeSpins = 0, bool jackpot = false)
        {
            return new SymbolData
            {
                name = name,
                sprite = Load("Art/Symbols/" + name),
                weight = weight,
                payoutMultiplier = payout,
                freeSpins = freeSpins,
                triggersJackpot = jackpot
            };
        }

        private static ReelView[] CreateReels(Transform machine, SlotConfig config)
        {
            // Build one reel, save it as a prefab, then place three copies.
            RectTransform template = CreateRect(null, "Reel", Vector2.zero, ReelWindowSize);
            template.gameObject.AddComponent<RectMask2D>(); // Hides symbols outside the window.
            var cells = new Image[5];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = CreateImage(template, "Cell" + i, config.symbols[0].sprite,
                    new Vector2(0f, (i - 2) * 100f), new Vector2(96f, 96f));
            }
            SetArray(template.gameObject.AddComponent<ReelView>(), "cells", cells);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(template.gameObject, ReelPrefabPath);
            Object.DestroyImmediate(template.gameObject);

            var reels = new ReelView[ReelCentresX.Length];
            for (int i = 0; i < reels.Length; i++)
            {
                var reel = (GameObject)PrefabUtility.InstantiatePrefab(prefab, machine);
                reel.name = "Reel" + (i + 1);
                reel.GetComponent<RectTransform>().anchoredPosition = FromPixels(ReelCentresX[i], ReelCentreY);
                reels[i] = reel.GetComponent<ReelView>();
            }
            return reels;
        }

        private static void FillPaytable(Transform box, SlotConfig config)
        {
            CreateText(box, "Title", new Vector2(0f, 165f), new Vector2(500f, 50f), 36).text = "PAYTABLE (3 in a row)";

            for (int row = 0; row < config.symbols.Length; row++)
            {
                SymbolData symbol = config.symbols[row];
                float y = 95f - row * 65f;
                for (int i = 0; i < 3; i++)
                {
                    CreateImage(box, symbol.name + "Icon", symbol.sprite, new Vector2(-300f + i * 60f, y), new Vector2(56f, 56f));
                }

                string reward = $"Bet x {symbol.payoutMultiplier}";
                if (symbol.freeSpins > 0) reward += $"  + {symbol.freeSpins} free spins";
                if (symbol.triggersJackpot) reward += "\n+ JACKPOT at max bet";

                Text label = CreateText(box, symbol.name + "Reward", new Vector2(150f, y), new Vector2(440f, 64f), 26);
                label.text = reward;
            }
        }

        private static void CreateCameraAndEventSystem()
        {
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = Color.black;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static Transform CreateCanvas()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return canvas.transform;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
        {
            var image = CreateRect(parent, name, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateText(Transform parent, string name, Vector2 position, Vector2 size, int fontSize)
        {
            var text = CreateRect(parent, name, position, size).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static Text CreatePanel(Transform parent, string name, Vector2 position)
        {
            Image panel = CreateImage(parent, name + "Panel", Load("UI/Panel"), position, new Vector2(190f, 110f));
            return CreateText(panel.transform, name + "Text", Vector2.zero, panel.rectTransform.sizeDelta, 28);
        }

        private static Button CreatePanelButton(Transform parent, string name, string label, Vector2 position)
        {
            Image image = CreateImage(parent, name, Load("UI/Panel"), position, new Vector2(200f, 100f));
            image.raycastTarget = true;
            CreateText(image.transform, "Label", Vector2.zero, image.rectTransform.sizeDelta, 32).text = label;
            return image.gameObject.AddComponent<Button>();
        }

        // Button with separate art for normal, hover, pressed and disabled.
        private static Button CreateSpriteButton(Transform parent, string name, string art, Vector2 position, Vector2 size)
        {
            Image image = CreateImage(parent, name, Load($"UI/{art}Normal"), position, size);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = Load($"UI/{art}Hover"),
                pressedSprite = Load($"UI/{art}Pressed"),
                disabledSprite = Load($"UI/{art}Disabled") // Null for Yes/No, which have no disabled art.
            };
            return button;
        }

        private static Button CreateChoiceButton(Transform parent, string art, Vector2 position)
        {
            return CreateSpriteButton(parent, art + "Button", art, position, new Vector2(220f, 84f));
        }

        // A dark full-screen layer (blocks clicks behind it) with the popup box on top.
        private static GameObject CreatePopup(Transform canvas, string name, out Transform box)
        {
            Image shade = CreateImage(canvas, name, null, Vector2.zero, Vector2.zero);
            Stretch(shade.rectTransform);
            shade.color = new Color(0f, 0f, 0f, 0.7f);
            shade.raycastTarget = true;
            box = CreateImage(shade.transform, "Box", Load("UI/Popup"), Vector2.zero, new Vector2(800f, 420f)).transform;
            return shade.gameObject;
        }

        // Converts a pixel position on the machine art (top-left origin) to a UI position (centre origin).
        private static Vector2 FromPixels(float x, float y)
        {
            return new Vector2(x - MachineSize.x / 2f, MachineSize.y / 2f - y);
        }

        private static Sprite Load(string pathInAssets)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/{pathInAssets}.png");
        }

        // Assigns a private [SerializeField] the same way the Inspector does.
        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty array = serialized.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
