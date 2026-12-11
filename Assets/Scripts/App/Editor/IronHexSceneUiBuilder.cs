using System.IO;
using HexStrategy.App.Audio;
using HexStrategy.App.Bootstrap;
using HexStrategy.App.Input;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Data;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HexStrategy.App.Editor
{
    /// <summary>
    /// Unity Editor utility that constructs the complete IronHex UI hierarchy in the active scene,
    /// bakes minimalist 9-slice procedural tactical hex UI sprites to Assets/Art/UI/Generated,
    /// wires all 9 panels, Texts, and Buttons to HudView on GameSystem, ensures EventSystem uses
    /// InputSystemUIInputModule, and verifies GameBootstrap & UnityInputAdapter references.
    /// Editor-only assembly (excluded from Windows Standalone .exe builds).
    /// </summary>
    public static class IronHexSceneUiBuilder
    {
        private const string CanvasName = "IronHexCanvas";
        private const string GameSystemName = "GameSystem";
        private const string EventSystemName = "EventSystem";
        private const string GeneratedUiAssetFolder = "Assets/Art/UI/Generated";

        // Medieval Warrior palette (torchlit fortress stone, dark smoked oak, wrought iron, burnished antique bronze, wine crimson)
        // Baked full-color 9-slice sprites stay untinted (Color.white) so beveled borders, rivets, and wood/iron textures shine cleanly
        private static readonly Color ColBackdropFull = Color.white;
        private static readonly Color ColBackdropDim = new Color(0.62f, 0.54f, 0.46f, 0.88f);
        private static readonly Color ColStonePatternFull = new Color(0.95f, 0.82f, 0.62f, 0.18f);
        private static readonly Color ColStonePatternOverlay = new Color(0.90f, 0.76f, 0.58f, 0.08f);
        private static readonly Color ColFrameFull = Color.white;
        private static readonly Color ColFrameOverlay = new Color(0.90f, 0.82f, 0.70f, 0.55f);
        private static readonly Color ColCard = new Color(1.0f, 1.0f, 1.0f, 0.98f);
        private static readonly Color ColSubPanel = new Color(0.28f, 0.22f, 0.17f, 0.96f);
        private static readonly Color ColSubPanelEnemy = new Color(0.42f, 0.20f, 0.18f, 0.96f);
        private static readonly Color ColSubPanelQueue = new Color(0.31f, 0.25f, 0.19f, 0.96f);
        private static readonly Color ColSubPanelClass = new Color(0.34f, 0.27f, 0.20f, 0.97f);
        private static readonly Color ColHudBar = new Color(1.0f, 1.0f, 1.0f, 0.96f);
        private static readonly Color ColGold = new Color(0.95f, 0.80f, 0.44f, 1.0f);
        private static readonly Color ColDividerGold = new Color(0.88f, 0.70f, 0.36f, 0.78f);
        private static readonly Color ColTextPrimary = new Color(0.98f, 0.953f, 0.878f, 1.0f);
        private static readonly Color ColTextMuted = new Color(0.86f, 0.79f, 0.68f, 1.0f);

        private sealed class UiThemeAssets
        {
            public Sprite MedievalBackdropPattern;
            public Sprite BackdropVignette;
            public Sprite BackdropFrame;
            public Sprite PanelCard;
            public Sprite SubPanel;
            public Sprite HudBar;
            public Sprite ButtonStandard;
            public Sprite ButtonPrimary;
            public Sprite ButtonIron;
            public Sprite ButtonCrimson;
            public Sprite ButtonBronze;
            public Sprite SelectionFrame;
            public Sprite DividerLine;
            public Sprite ChromeTab;
            public Sprite GameLogo;
            public Sprite DefenseStructure;

            public Sprite GetButtonSprite(UiSpriteKind kind)
            {
                switch (kind)
                {
                    case UiSpriteKind.ButtonPrimary: return ButtonPrimary;
                    case UiSpriteKind.ButtonIron: return ButtonIron;
                    case UiSpriteKind.ButtonCrimson: return ButtonCrimson;
                    case UiSpriteKind.ButtonBronze: return ButtonBronze;
                    case UiSpriteKind.ButtonStandard:
                    default:
                        return ButtonStandard;
                }
            }
        }

        private static UiThemeAssets _activeTheme;

        private sealed class WiredUiRefs
        {
            public GameObject MainMenuPanel;
            public GameObject SquadPrepPanel;
            public GameObject BattleHudPanel;
            public GameObject PauseOverlayPanel;
            public GameObject ResultOverlayPanel;
            public GameObject HighScoresPanel;
            public GameObject HelpReferencePanel;
            public GameObject CombatPreviewPanel;
            public GameObject NotificationPanel;

            public Text TurnHeaderText;
            public Text ObjectiveText;
            public Text SelectedUnitText;
            public GameObject SelectedUnitMpBadgeRoot;
            public Text SelectedUnitMpText;
            public Image SelectedUnitMpFill;
            public Text CombatPreviewText;
            public Text ResultTitleText;
            public Text ResultSubtitleText;
            public Image ResultBannerBackground;
            public Image ResultBannerBorder;
            public Image ResultDividerImage;
            public Text ResultSummaryText;
            public Text HighScoresText;
            public Button[] HighScoreTabButtons;
            public Text SquadPrepSummaryText;
            public Text NotificationText;

            public Image MainMenuLogoImage;
            public Button ContinueCampaignButton;
            public Button ContinueButton;
            public Button ReplaySquadTutorialButton;
            public Button ReplayBattleTutorialButton;
            public Button NextLevelButton;
            public Button Skill1Button;
            public Button Skill2Button;
            public Button TacticalSkill1Button;
            public Button TacticalSkill2Button;
            public Image Skill2ReadyGlow;
            public Image TacticalSkill1ReadyGlow;
            public Image TacticalSkill2ReadyGlow;
            public Button EndTurnButton;
            public Button BattleSquadPrepButton;
            public Button PauseSquadPrepButton;
            public Button BattleMuteAllButton;
            public Button PauseToggleBgmButton;
            public Button PauseToggleSfxButton;
            public Button MainMenuMuteButton;
            public Button MainMenuSettingsButton;
            public Button MainMenuDifficultyButton;
            public GameObject DifficultyModalPanel;
            public Button[] DifficultyModalButtons;
            public InputField DifficultyModalUnlockCodeInputField;
            public Button DifficultyModalUnlockCodeButton;
            public Text DifficultyModalUnlockCodeFeedbackText;
            public Button StartBattleButton;

            // Settings & Player Name Modal refs
            public GameObject SettingsModalPanel;
            public Slider SettingsBgmSlider;
            public Text SettingsBgmValueText;
            public Slider SettingsSfxSlider;
            public Text SettingsSfxValueText;
            public Button[] DifficultyButtons;
            public Text DifficultyDescriptionText;
            public Text SettingsUnlockStatusText;
            public InputField UnlockCodeInputField;
            public Button UnlockCodeConfirmButton;
            public Text UnlockCodeFeedbackText;
            public GameObject PlayerNameModalPanel;
            public InputField PlayerNameInputField;
            public Text PlayerNameValidationText;
            public Button PlayerNameConfirmButton;

            public Button[] LevelButtons;
            public Text SquadQueueTitleText;
            public Transform SquadQueueContainer;
            public Text EnemyPreviewHeaderText;
            public Transform EnemyPreviewContainer;
            public Image Skill1Icon;
            public Image Skill2Icon;
            public Image TacticalSkill1Icon;
            public Image TacticalSkill2Icon;
            public Text Skill1HealInfoText;
            public Text Skill2HintText;
            public GameObject SkillDetailTooltipPanel;
            public RectTransform SkillDetailTooltipRect;
            public Image SkillDetailTooltipIcon;
            public Text SkillDetailTooltipTitleText;
            public Text SkillDetailTooltipBodyText;
            public Text SkillDetailTooltipStatusText;

            // Level 1 Interactive Tutorial Overlay refs
            public GameObject TutorialOverlayRoot;
            public Image TutorialDimScrimImage;
            public RectTransform TutorialCardRect;
            public Button TutorialCardButton;
            public Text TutorialStepBadgeText;
            public Text TutorialTitleText;
            public Text TutorialBodyText;
            public Text TutorialHintText;
            public Button TutorialNextButton;
            public Text TutorialNextButtonText;
            public Button TutorialSkipButton;
            public RectTransform TutorialHandPointerRect;
            public Image TutorialHandPointerImage;
            public RectTransform TutorialFocusRingRect;
            public Image TutorialFocusRingImage;
            public RectTransform TutorialFocusBoxRect;
            public Image TutorialFocusBoxImage;

            // 5-Slot Save/Load Modal refs
            public GameObject SaveLoadModalPanel;
            public Text SaveLoadTitleText;
            public Text SaveLoadSubtitleText;
            public GameObject SaveNameInputBox;
            public InputField SaveNameInputField;
            public Transform SaveSlotListContainer;
            public Button SaveLoadConfirmButton;
            public Text SaveLoadConfirmButtonText;
            public Button SaveLoadCancelButton;
            public Text SaveLoadCancelButtonText;
        }

        [MenuItem("Tools/IronHex/Build Complete UI & Wire Scene")]
        public static void BuildCompleteUiAndWireScene()
        {
            Scene activeScene = EditorSceneManager.GetActiveScene();
            if (!activeScene.IsValid())
            {
                Debug.LogError("[IronHexSceneUiBuilder] No valid active scene open.");
                return;
            }

            Camera mainCamera = EnsureMainCamera();
            EnsureEventSystem();
            GameObject gameSystem = EnsureGameSystemAndAdapters(
                mainCamera,
                out GameBootstrap bootstrap,
                out BattleController battleController,
                out UnityInputAdapter inputAdapter,
                out BattleView battleView,
                out HudView hudView,
                out Level1TutorialView level1TutorialView,
                out AudioController audioController);

            Font uiFont = LoadBuiltInFont();
            _activeTheme = EnsureGeneratedUiSprites();
            Sprite tutorialHandSprite = BakeOrLoadTutorialHandSprite();
            GameObject canvasGo = RecreateCanvas();
            var refs = new WiredUiRefs();

            // Build all panels in proper visual z-order (bottom -> top)
            BuildMainMenuPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildSquadPrepPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildBattleHudPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildCombatPreviewPanel(canvasGo.transform, uiFont, refs);
            BuildLevel1TutorialOverlay(canvasGo.transform, uiFont, tutorialHandSprite, refs);
            BuildPauseOverlayPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildResultOverlayPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildHighScoresPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildSaveLoadModalPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildSettingsModalPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildDifficultyModalPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildPlayerNameModalPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildHelpReferencePanel(canvasGo.transform, uiFont, hudView, refs);
            BuildNotificationPanel(canvasGo.transform, uiFont, refs);

            // Wire all serialized references on HudView, Level1TutorialView, BattleView, GameBootstrap, and UnityInputAdapter
            WireHudView(hudView, refs);
            WireLevel1TutorialView(level1TutorialView, refs);
            WireBattleView(battleView, mainCamera);
            WireGameBootstrap(bootstrap, battleController, inputAdapter, battleView, hudView, level1TutorialView, audioController, mainCamera);
            WireUnityInputAdapter(inputAdapter, mainCamera);

            EditorUtility.SetDirty(gameSystem);
            EditorUtility.SetDirty(canvasGo);
            EditorSceneManager.MarkSceneDirty(activeScene);

            Debug.Log(
                "[IronHexSceneUiBuilder] Completed! Baked minimalist Medieval Warfare 9-slice UI sprites & Level 1 Tutorial Hand Pointer into " +
                GeneratedUiAssetFolder + ", built all themed UI panels (including 5-Slot SaveLoadModalPanel & Level1TutorialOverlay) on IronHexCanvas, and wired GameSystem. Press Ctrl+S to save the scene.");
        }

        private static UiThemeAssets EnsureGeneratedUiSprites()
        {
            string absoluteFolder = Path.Combine(Directory.GetCurrentDirectory(), GeneratedUiAssetFolder);
            if (!Directory.Exists(absoluteFolder))
            {
                Directory.CreateDirectory(absoluteFolder);
            }

            string legacyHexPatternPath = $"{GeneratedUiAssetFolder}/ui_medieval_map_pattern.png";
            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), legacyHexPatternPath)))
            {
                AssetDatabase.DeleteAsset(legacyHexPatternPath);
            }

            return new UiThemeAssets
            {
                MedievalBackdropPattern = BakeOrLoadUiSprite(UiSpriteKind.MedievalBackdropPattern),
                BackdropVignette = BakeOrLoadUiSprite(UiSpriteKind.BackdropVignette),
                BackdropFrame = BakeOrLoadUiSprite(UiSpriteKind.BackdropFrame),
                PanelCard = BakeOrLoadUiSprite(UiSpriteKind.PanelCard),
                SubPanel = BakeOrLoadUiSprite(UiSpriteKind.SubPanel),
                HudBar = BakeOrLoadUiSprite(UiSpriteKind.HudBar),
                ButtonStandard = BakeOrLoadUiSprite(UiSpriteKind.ButtonStandard),
                ButtonPrimary = BakeOrLoadUiSprite(UiSpriteKind.ButtonPrimary),
                ButtonIron = BakeOrLoadUiSprite(UiSpriteKind.ButtonIron),
                ButtonCrimson = BakeOrLoadUiSprite(UiSpriteKind.ButtonCrimson),
                ButtonBronze = BakeOrLoadUiSprite(UiSpriteKind.ButtonBronze),
                SelectionFrame = BakeOrLoadUiSprite(UiSpriteKind.SelectionFrame),
                DividerLine = BakeOrLoadUiSprite(UiSpriteKind.DividerLine),
                ChromeTab = BakeOrLoadUiSprite(UiSpriteKind.ChromeTab),
                GameLogo = BakeOrLoadProceduralSprite("ui_ironhex_game_logo.png", ProceduralHexSpriteFactory.GenerateGameLogoPixels(256), 256),
                DefenseStructure = BakeOrLoadProceduralSprite("ui_defense_keep_structure.png", ProceduralHexSpriteFactory.GenerateDefenseStructurePixels(192), 192)
            };
        }

        private static Sprite BakeOrLoadUiSprite(UiSpriteKind kind)
        {
            UiSpriteSpec spec = ProceduralUiSpriteFactory.GetSpec(kind);
            string assetPath = $"{GeneratedUiAssetFolder}/{spec.AssetFileName}";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);

            Color[] pixels = ProceduralUiSpriteFactory.GeneratePixels(kind);
            var tex = new Texture2D(spec.Width, spec.Height, TextureFormat.RGBA32, mipChain: false);
            tex.SetPixels(pixels);
            tex.Apply();
            byte[] pngBytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            File.WriteAllBytes(fullPath, pngBytes);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = spec.PixelsPerUnit;
                importer.spriteBorder = spec.Border;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = spec.WrapMode;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteBorder = spec.Border;
                settings.spritePixelsPerUnit = spec.PixelsPerUnit;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite BakeOrLoadTutorialHandSprite()
        {
            return BakeOrLoadProceduralSprite(
                "ui_medieval_tutorial_hand.png",
                Level1TutorialView.GenerateHandPointerPixels(128),
                128);
        }

        private static Sprite BakeOrLoadProceduralSprite(string fileName, Color[] pixels, int size)
        {
            string assetPath = $"{GeneratedUiAssetFolder}/{fileName}";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
            tex.SetPixels(pixels);
            tex.Apply();
            byte[] pngBytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            File.WriteAllBytes(fullPath, pngBytes);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = size;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Camera EnsureMainCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = Object.FindAnyObjectByType<Camera>();
            }

            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.transform.position = new Vector3(0f, 0f, -10f);
            }

            if (cam.GetComponent<AudioListener>() == null)
            {
                cam.gameObject.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            if (cam.orthographicSize < 3.5f || cam.orthographicSize > 11.0f)
            {
                cam.orthographicSize = 6.5f;
            }

            cam.backgroundColor = new Color(0.11f, 0.08f, 0.055f, 1.0f);
            EditorUtility.SetDirty(cam);
            return cam;
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = Object.FindAnyObjectByType<EventSystem>();
            GameObject esGo;
            if (existing != null)
            {
                esGo = existing.gameObject;
            }
            else
            {
                esGo = new GameObject(EventSystemName);
                esGo.AddComponent<EventSystem>();
            }

            StandaloneInputModule legacyModule = esGo.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                Object.DestroyImmediate(legacyModule);
            }

            if (esGo.GetComponent<InputSystemUIInputModule>() == null)
            {
                esGo.AddComponent<InputSystemUIInputModule>();
            }

            EditorUtility.SetDirty(esGo);
        }

        private static GameObject EnsureGameSystemAndAdapters(
            Camera mainCamera,
            out GameBootstrap bootstrap,
            out BattleController battleController,
            out UnityInputAdapter inputAdapter,
            out BattleView battleView,
            out HudView hudView,
            out Level1TutorialView level1TutorialView,
            out AudioController audioController)
        {
            GameObject gameSystem = GameObject.Find(GameSystemName);
            if (gameSystem == null)
            {
                GameBootstrap existingBootstrap = Object.FindAnyObjectByType<GameBootstrap>();
                gameSystem = existingBootstrap != null ? existingBootstrap.gameObject : new GameObject(GameSystemName);
                gameSystem.name = GameSystemName;
            }

            bootstrap = GetOrAddComponent<GameBootstrap>(gameSystem);
            battleController = GetOrAddComponent<BattleController>(gameSystem);
            inputAdapter = GetOrAddComponent<UnityInputAdapter>(gameSystem);
            battleView = GetOrAddComponent<BattleView>(gameSystem);
            hudView = GetOrAddComponent<HudView>(gameSystem);
            level1TutorialView = GetOrAddComponent<Level1TutorialView>(gameSystem);
            audioController = GetOrAddComponent<AudioController>(gameSystem);

            return gameSystem;
        }

        private static GameObject RecreateCanvas()
        {
            GameObject existingCanvas = GameObject.Find(CanvasName);
            if (existingCanvas != null)
            {
                Object.DestroyImmediate(existingCanvas);
            }

            var canvasGo = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            return canvasGo;
        }

        // =====================================================================
        // 1. MAIN MENU PANEL
        // =====================================================================
        private static void BuildMainMenuPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("MainMenuPanel", canvasRoot, ColBackdropFull, raycastTarget: true, isOverlay: false);
            refs.MainMenuPanel = panel;

            GameObject card = CreateCenteredCard("MenuCard", panel.transform, new Vector2(700f, 780f), ColCard);
            AddVerticalLayout(card, spacing: 12f, padding: new RectOffset(46, 46, 26, 26));

            var logoGo = new GameObject("MainMenuLogo", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            logoGo.transform.SetParent(card.transform, worldPositionStays: false);
            LayoutElement logoLe = logoGo.GetComponent<LayoutElement>();
            logoLe.preferredHeight = 112f;
            logoLe.minHeight = 96f;
            Image logoImg = logoGo.GetComponent<Image>();
            logoImg.sprite = _activeTheme?.GameLogo;
            logoImg.color = Color.white;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;
            refs.MainMenuLogoImage = logoImg;

            CreateText("TitleText", card.transform, font, "IRONHEX: TACTICAL SIEGE", 40, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 50f);
            CreateDividerLine("MenuTitleDivider", card.transform, ColDividerGold, preferredHeight: 10f);

            Button btnNew = CreateButton("BtnNewCampaign", card.transform, font, "Chiến dịch mới (Chọn màn 1..7)", UiSpriteKind.ButtonPrimary, 22, preferredHeight: 58f);
            BindVoid(btnNew, hud.TriggerNewCampaign);

            Button btnContinueCampaign = CreateButton("BtnContinueCampaign", card.transform, font, "Tiếp tục (Màn 1)", UiSpriteKind.ButtonBronze, 22, preferredHeight: 58f);
            BindVoid(btnContinueCampaign, hud.TriggerContinueCampaign);
            refs.ContinueCampaignButton = btnContinueCampaign;

            Button btnContinue = CreateButton("BtnContinue", card.transform, font, "Tải trận đã lưu (5 ô lưu)", UiSpriteKind.ButtonIron, 21, preferredHeight: 56f);
            BindVoid(btnContinue, hud.TriggerContinue);
            refs.ContinueButton = btnContinue;

            Button btnDifficulty = CreateButton("BtnMainMenuDifficulty", card.transform, font, "Độ khó: Trung bình", UiSpriteKind.ButtonBronze, 21, preferredHeight: 56f);
            BindVoid(btnDifficulty, hud.TriggerOpenDifficultyModal);
            refs.MainMenuDifficultyButton = btnDifficulty;

            Button btnScores = CreateButton("BtnHighScores", card.transform, font, "Bảng Xếp Hạng (Top 10)", UiSpriteKind.ButtonStandard, 21, preferredHeight: 54f);
            BindVoid(btnScores, hud.TriggerHighScores);

            GameObject utilityRow = CreateContainer("MainMenuUtilityRow", card.transform, preferredHeight: 54f);
            AddHorizontalLayout(utilityRow, spacing: 12f);

            Button btnSettings = CreateButton("BtnMainMenuSettings", utilityRow.transform, font, "Cài đặt", UiSpriteKind.ButtonBronze, 20, preferredHeight: 54f);
            BindVoid(btnSettings, hud.TriggerOpenSettings);
            refs.MainMenuSettingsButton = btnSettings;

            Button btnHelp = CreateButton("BtnHelp", utilityRow.transform, font, "Hướng dẫn [H]", UiSpriteKind.ButtonStandard, 20, preferredHeight: 54f);
            BindVoid(btnHelp, hud.ToggleHelpReference);

            Button btnMainMenuAudio = CreateButton("BtnMainMenuAudio", utilityRow.transform, font, "Âm thanh: BẬT", UiSpriteKind.ButtonIron, 20, preferredHeight: 54f);
            BindVoid(btnMainMenuAudio, hud.TriggerToggleAllAudioMute);
            refs.MainMenuMuteButton = btnMainMenuAudio;

            Button btnExit = CreateButton("BtnExitGame", card.transform, font, "Thoát trò chơi", UiSpriteKind.ButtonCrimson, 21, preferredHeight: 54f);
            BindVoid(btnExit, hud.TriggerExitGame);

            panel.SetActive(true);
        }

        // =====================================================================
        // 2. SQUAD PREP PANEL (7 Levels + Red Border + Enemy Preview + Roster Queue + 5 Classes)
        // =====================================================================
        private static void BuildSquadPrepPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("SquadPrepPanel", canvasRoot, ColBackdropFull, raycastTarget: true, isOverlay: false);
            refs.SquadPrepPanel = panel;

            GameObject card = CreateCenteredCard("SquadPrepCard", panel.transform, new Vector2(1580f, 1000f), ColCard);
            AddVerticalLayout(card, spacing: 10f, padding: new RectOffset(32, 32, 20, 22));

            GameObject headerRow = CreateContainer("SquadPrepHeaderRow", card.transform, preferredHeight: 44f);
            HorizontalLayoutGroup squadHeaderHlg = headerRow.AddComponent<HorizontalLayoutGroup>();
            squadHeaderHlg.spacing = 12f;
            squadHeaderHlg.childAlignment = TextAnchor.MiddleCenter;
            squadHeaderHlg.childControlWidth = true;
            squadHeaderHlg.childControlHeight = true;
            squadHeaderHlg.childForceExpandWidth = false;
            squadHeaderHlg.childForceExpandHeight = true;

            var crestGo = new GameObject("SquadPrepLogoCrest", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            crestGo.transform.SetParent(headerRow.transform, worldPositionStays: false);
            LayoutElement crestLe = crestGo.GetComponent<LayoutElement>();
            crestLe.preferredWidth = 44f;
            crestLe.minWidth = 44f;
            Image crestImg = crestGo.GetComponent<Image>();
            crestImg.sprite = _activeTheme?.GameLogo;
            crestImg.preserveAspect = true;
            crestImg.raycastTarget = false;

            Text prepHeaderTxt = CreateText("HeaderText", headerRow.transform, font, "CHUẨN BỊ ĐỘI HÌNH TRƯỚC TRẬN", 34, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 42f);
            prepHeaderTxt.GetComponent<LayoutElement>().flexibleWidth = 1f;

            Button btnReplaySquad = CreateFixedWidthButton("BtnReplaySquadTutorial", headerRow.transform, font, "? Hướng dẫn", UiSpriteKind.ButtonBronze, 15, width: 142f);
            BindVoid(btnReplaySquad, hud.TriggerReplaySquadTutorial);
            btnReplaySquad.gameObject.SetActive(false);
            refs.ReplaySquadTutorialButton = btnReplaySquad;

            CreateText("RuleNoteText", card.transform, font, "Chọn màn chơi (1–7), xem trước đội hình đối thủ và sắp xếp binh chủng vào các slot đội hình.", 18, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleCenter, preferredHeight: 24f);

            // Row 1: 7 Level Selection Buttons (each with a red selection border frame)
            GameObject levelRow = CreateContainer("LevelButtonsRow", card.transform, preferredHeight: 60f);
            AddHorizontalLayout(levelRow, spacing: 10f);
            string[] levelTitles =
            {
                "Màn 1\nTiền Đồn",
                "Màn 2\nRừng Phục Kích",
                "Màn 3\nĐỉnh Đồi",
                "Màn 4\nHẻm Núi",
                "Màn 5\nThủ Cổng (Def)",
                "Màn 6\nPháo Đài (Def)",
                "Màn 7\nBoss Siege"
            };
            refs.LevelButtons = new Button[7];
            for (int i = 0; i < 7; i++)
            {
                string levelId = $"level_{i + 1:D2}";
                Button lvlBtn = CreateButton($"BtnLevel{i + 1:D2}", levelRow.transform, font, levelTitles[i], UiSpriteKind.ButtonIron, 17, preferredHeight: 58f);
                BindString(lvlBtn, hud.TriggerSelectLevel, levelId);

                var borderGo = new GameObject("SelectedBorder", typeof(RectTransform), typeof(Image));
                borderGo.transform.SetParent(lvlBtn.transform, worldPositionStays: false);
                StretchFull(borderGo.GetComponent<RectTransform>());
                Image borderImg = borderGo.GetComponent<Image>();
                ApplySlicedSprite(borderImg, _activeTheme?.SelectionFrame);
                borderImg.color = new Color(0.92f, 0.22f, 0.20f, 1.0f);
                borderImg.raycastTarget = false;
                borderImg.enabled = false;

                refs.LevelButtons[i] = lvlBtn;
            }

            // Row 2: Level Summary (Left) + Enemy Formation Preview (Right)
            GameObject infoAndEnemyRow = CreateContainer("InfoAndEnemyRow", card.transform, preferredHeight: 140f);
            HorizontalLayoutGroup infoRowLayout = infoAndEnemyRow.AddComponent<HorizontalLayoutGroup>();
            infoRowLayout.spacing = 14f;
            infoRowLayout.childAlignment = TextAnchor.MiddleCenter;
            infoRowLayout.childControlWidth = true;
            infoRowLayout.childControlHeight = true;
            infoRowLayout.childForceExpandWidth = false;
            infoRowLayout.childForceExpandHeight = true;

            GameObject summaryBox = CreatePanelBox("SummaryBox", infoAndEnemyRow.transform, ColSubPanel, preferredHeight: 138f);
            summaryBox.GetComponent<LayoutElement>().flexibleWidth = 1.15f;
            summaryBox.AddComponent<RectMask2D>();
            Text summaryText = CreateStretchedText(
                "SquadPrepSummaryText",
                summaryBox.transform,
                font,
                "Đang tải thông tin màn chơi...",
                15,
                FontStyle.Normal,
                ColTextPrimary,
                TextAnchor.MiddleLeft,
                paddingX: 12f,
                paddingY: 10f);
            summaryText.horizontalOverflow = HorizontalWrapMode.Wrap;
            summaryText.verticalOverflow = VerticalWrapMode.Truncate;
            summaryText.resizeTextForBestFit = true;
            summaryText.resizeTextMinSize = 12;
            summaryText.resizeTextMaxSize = 15;
            summaryText.lineSpacing = 1.15f;
            refs.SquadPrepSummaryText = summaryText;

            GameObject enemyBox = CreatePanelBox("EnemyPreviewBox", infoAndEnemyRow.transform, ColSubPanelEnemy, preferredHeight: 138f);
            enemyBox.GetComponent<LayoutElement>().flexibleWidth = 1.0f;
            AddVerticalLayout(enemyBox, spacing: 6f, padding: new RectOffset(16, 16, 10, 10));
            refs.EnemyPreviewHeaderText = CreateText(
                "EnemyPreviewHeader",
                enemyBox.transform,
                font,
                "ĐỘI HÌNH ĐỐI THỦ",
                17,
                FontStyle.Bold,
                new Color(1.0f, 0.68f, 0.42f, 1f),
                TextAnchor.MiddleLeft,
                preferredHeight: 22f);

            GameObject enemyListGo = CreateContainer("EnemyPreviewList", enemyBox.transform, preferredHeight: 90f);
            enemyListGo.GetComponent<LayoutElement>().flexibleHeight = 1f;
            HorizontalLayoutGroup enemyListLayout = enemyListGo.AddComponent<HorizontalLayoutGroup>();
            enemyListLayout.spacing = 8f;
            enemyListLayout.childAlignment = TextAnchor.MiddleLeft;
            enemyListLayout.childControlWidth = true;
            enemyListLayout.childControlHeight = true;
            enemyListLayout.childForceExpandWidth = false;
            enemyListLayout.childForceExpandHeight = true;
            refs.EnemyPreviewContainer = enemyListGo.transform;

            // Row 3: Visual Squad Roster Queue Bar (displays logos of selected units)
            GameObject queueBox = CreatePanelBox("SquadQueueBox", card.transform, ColSubPanelQueue, preferredHeight: 100f);
            AddVerticalLayout(queueBox, spacing: 6f, padding: new RectOffset(16, 16, 8, 8));
            refs.SquadQueueTitleText = CreateText(
                "SquadQueueTitle",
                queueBox.transform,
                font,
                "HÀNG CHỜ ĐỘI HÌNH ĐÃ CHỌN:",
                17,
                FontStyle.Bold,
                ColGold,
                TextAnchor.MiddleLeft,
                preferredHeight: 20f);

            GameObject queueSlotsGo = CreateContainer("SquadQueueSlots", queueBox.transform, preferredHeight: 60f);
            queueSlotsGo.GetComponent<LayoutElement>().flexibleHeight = 1f;
            HorizontalLayoutGroup queueLayout = queueSlotsGo.AddComponent<HorizontalLayoutGroup>();
            queueLayout.spacing = 10f;
            queueLayout.childAlignment = TextAnchor.MiddleLeft;
            queueLayout.childControlWidth = true;
            queueLayout.childControlHeight = true;
            queueLayout.childForceExpandWidth = false;
            queueLayout.childForceExpandHeight = true;
            refs.SquadQueueContainer = queueSlotsGo.transform;

            // Row 4: 5 Class Cards (Sword, Axe, Lance, Archer, Shield)
            CreateText("ClassSectionTitle", card.transform, font, "CHỌN / XÓA BINH CHỦNG VÀO HÀNG CHỜ ĐỘI HÌNH", 19, FontStyle.Bold, ColGold, TextAnchor.MiddleLeft, preferredHeight: 24f);

            GameObject classRow = CreateContainer("ClassPickerRow", card.transform, preferredHeight: 344f);
            AddHorizontalLayout(classRow, spacing: 14f);

            (string id, string title, string role)[] classes =
            {
                ("Sword", "KIẾM SĨ\n(Sword)", "105 HP • 23 ATK • 8 DEF • 3 MP\nKhắc Rìu (+25%) • S1: +25 HP (1 lần)\nS2: +35% ATK đánh ngay (CD 3)"),
                ("Axe", "RÌU CHIẾN\n(Axe)", "115 HP • 28 ATK • 6 DEF • 2 MP\nKhắc Thương (+25%) • S1: +25 HP (1 lần)\nS2: Chém 6 ô +2 HP/địch (CD 4)"),
                ("Lance", "THƯƠNG BINH\n(Lance)", "110 HP • 24 ATK • 9 DEF • 3 MP\nKhắc Kiếm (+25%) • S1: +25 HP (1 lần)\nS2: Đâm 2 ô, -1 MP 1 lượt sau (CD 4)"),
                ("Archer", "CUNG THỦ\n(Archer)", "80 HP • 22 ATK • 4 DEF • 3 MP\nTầm 2 (Đồi: 3), miễn phản • S1: +25 HP\nS2: Bắn & lùi tối đa 2 ô (CD 4)"),
                ("Shield", "HIỆP SĨ KHIÊN\n(Shield)", "135 HP • 17 ATK • 14 DEF • 2 MP\nGiữ tuyến DEF cao • S1: +25 HP (1 lần)\nS2: Khiên đỡ 1 đòn quanh 1 ô (CD 5)")
            };

            for (int i = 0; i < classes.Length; i++)
            {
                (string classId, string title, string role) info = classes[i];
                GameObject col = CreatePanelBox($"ClassCard_{info.classId}", classRow.transform, ColSubPanelClass, preferredHeight: 340f);
                AddVerticalLayout(col, spacing: 8f, padding: new RectOffset(14, 14, 12, 12));

                // Unit Emblem Icon Holder (populated cleanly by HudView at runtime)
                GameObject iconHolder = CreateContainer("ClassIconContainer", col.transform, preferredHeight: 52f);
                var iconBackdropGo = new GameObject("IconBackdrop", typeof(RectTransform), typeof(Image));
                iconBackdropGo.transform.SetParent(iconHolder.transform, worldPositionStays: false);
                RectTransform bdrt = iconBackdropGo.GetComponent<RectTransform>();
                bdrt.anchorMin = new Vector2(0.5f, 0.5f);
                bdrt.anchorMax = new Vector2(0.5f, 0.5f);
                bdrt.sizeDelta = new Vector2(48f, 48f);
                Image bdImg = iconBackdropGo.GetComponent<Image>();
                bdImg.color = new Color(0.18f, 0.44f, 0.84f, 0.92f);

                var iconImgGo = new GameObject("ClassIcon", typeof(RectTransform), typeof(Image));
                iconImgGo.transform.SetParent(iconBackdropGo.transform, worldPositionStays: false);
                RectTransform icrt = iconImgGo.GetComponent<RectTransform>();
                icrt.anchorMin = new Vector2(0.12f, 0.12f);
                icrt.anchorMax = new Vector2(0.88f, 0.88f);
                icrt.offsetMin = Vector2.zero;
                icrt.offsetMax = Vector2.zero;
                Image icImg = iconImgGo.GetComponent<Image>();
                icImg.preserveAspect = true;

                CreateText("ClassTitle", col.transform, font, info.title, 20, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 46f);
                Text roleText = CreateText("ClassRole", col.transform, font, info.role, 14, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleCenter, preferredHeight: 72f);
                roleText.lineSpacing = 1.0f;

                // Push Add/Remove buttons cleanly to the bottom of each card without overflowing
                GameObject cardSpacer = CreateContainer("CardButtonSpacer", col.transform, preferredHeight: 4f);
                cardSpacer.GetComponent<LayoutElement>().minHeight = 4f;
                cardSpacer.GetComponent<LayoutElement>().flexibleHeight = 1f;

                Button btnAdd = CreateButton($"BtnAdd_{info.classId}", col.transform, font, $"+ Thêm {info.classId}", UiSpriteKind.ButtonBronze, 18, preferredHeight: 42f);
                BindString(btnAdd, hud.TriggerAddSquadUnit, info.classId);

                Button btnRemove = CreateButton($"BtnRemove_{info.classId}", col.transform, font, $"- Bỏ {info.classId}", UiSpriteKind.ButtonCrimson, 17, preferredHeight: 40f);
                BindString(btnRemove, hud.TriggerRemoveSquadUnit, info.classId);
            }

            // Flexible separator guarantees Footer Actions stay cleanly anchored at the bottom with zero overlap
            GameObject footerSpacer = CreateContainer("FooterSpacer", card.transform, preferredHeight: 20f);
            LayoutElement footerSpacerLe = footerSpacer.GetComponent<LayoutElement>();
            footerSpacerLe.minHeight = 16f;
            footerSpacerLe.flexibleHeight = 1f;

            // Row 5: Footer Actions
            GameObject footerRow = CreateContainer("SquadFooterRow", card.transform, preferredHeight: 62f);
            AddHorizontalLayout(footerRow, spacing: 14f);

            Button btnBack = CreateButton("BtnBackToMenu", footerRow.transform, font, "Về Menu Chính", UiSpriteKind.ButtonStandard, 20, preferredHeight: 58f);
            BindVoid(btnBack, hud.TriggerBackToMenu);

            Button btnRemoveLast = CreateButton("BtnRemoveLastSlot", footerRow.transform, font, "Xóa slot cuối", UiSpriteKind.ButtonIron, 20, preferredHeight: 58f);
            BindVoid(btnRemoveLast, hud.TriggerRemoveLastSquadUnit);

            Button btnClear = CreateButton("BtnClearSquad", footerRow.transform, font, "Xóa tất cả slot", UiSpriteKind.ButtonCrimson, 20, preferredHeight: 58f);
            BindVoid(btnClear, hud.TriggerClearSquad);

            Button btnStart = CreateButton("BtnStartBattle", footerRow.transform, font, "BẮT ĐẦU TRẬN ĐẤU", UiSpriteKind.ButtonPrimary, 23, preferredHeight: 58f);
            BindVoid(btnStart, hud.TriggerStartBattleCurrentSquad);
            refs.StartBattleButton = btnStart;

            panel.SetActive(false);
        }

        // =====================================================================
        // 3. BATTLE HUD PANEL (Transparent center so hex map stays clickable!)
        // =====================================================================
        private static void BuildBattleHudPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            // IMPORTANT: No Image on root so EventSystem.IsPointerOverGameObject() does NOT block battlefield clicks!
            var panel = new GameObject("BattleHudPanel", typeof(RectTransform));
            panel.transform.SetParent(canvasRoot, worldPositionStays: false);
            StretchFull(panel.GetComponent<RectTransform>());
            refs.BattleHudPanel = panel;

            // --- TOP BAR ---
            GameObject topBar = new GameObject("TopBar", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(panel.transform, worldPositionStays: false);
            RectTransform topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = Vector2.zero;
            topRt.sizeDelta = new Vector2(0f, 88f);
            Image topBg = topBar.GetComponent<Image>();
            ApplySlicedSprite(topBg, _activeTheme?.HudBar);
            topBg.color = ColHudBar;

            HorizontalLayoutGroup topLayout = topBar.AddComponent<HorizontalLayoutGroup>();
            topLayout.spacing = 12f;
            topLayout.padding = new RectOffset(24, 24, 10, 10);
            topLayout.childAlignment = TextAnchor.MiddleLeft;
            topLayout.childControlWidth = true;
            topLayout.childControlHeight = true;
            topLayout.childForceExpandWidth = false;
            topLayout.childForceExpandHeight = true;

            GameObject infoCol = CreateContainer("TopInfoColumn", topBar.transform, preferredHeight: 68f);
            LayoutElement infoFlex = infoCol.GetComponent<LayoutElement>();
            infoFlex.flexibleWidth = 1f;
            AddVerticalLayout(infoCol, spacing: 2f, padding: new RectOffset(0, 0, 0, 0));

            refs.TurnHeaderText = CreateText("TurnHeaderText", infoCol.transform, font, "Lượt 1 — Lượt Người chơi", 26, FontStyle.Bold, ColGold, TextAnchor.MiddleLeft, preferredHeight: 36f);
            refs.ObjectiveText = CreateText("ObjectiveText", infoCol.transform, font, "Mục tiêu: Tiêu diệt toàn bộ địch", 19, FontStyle.Normal, ColTextPrimary, TextAnchor.MiddleLeft, preferredHeight: 28f);

            Button btnSave = CreateFixedWidthButton("BtnSave", topBar.transform, font, "Lưu [F5]", UiSpriteKind.ButtonIron, 18, width: 120f);
            BindVoid(btnSave, hud.TriggerSave);

            Button btnLoad = CreateFixedWidthButton("BtnLoad", topBar.transform, font, "Nạp [F9]", UiSpriteKind.ButtonIron, 18, width: 120f);
            BindVoid(btnLoad, hud.TriggerLoad);

            Button btnSquadPrep = CreateFixedWidthButton("BtnBattleSquadPrep", topBar.transform, font, "Đổi đội hình", UiSpriteKind.ButtonBronze, 18, width: 148f);
            BindVoid(btnSquadPrep, hud.TriggerReturnToSquadPrep);
            refs.BattleSquadPrepButton = btnSquadPrep;

            Button btnMute = CreateFixedWidthButton("BtnMuteAudio", topBar.transform, font, "Loa: BẬT", UiSpriteKind.ButtonIron, 18, width: 140f);
            BindVoid(btnMute, hud.TriggerToggleAllAudioMute);
            refs.BattleMuteAllButton = btnMute;

            Button btnReplayHd = CreateFixedWidthButton("BtnReplayBattleTutorial", topBar.transform, font, "? HD", UiSpriteKind.ButtonBronze, 16, width: 74f);
            BindVoid(btnReplayHd, hud.TriggerReplayBattleTutorial);
            btnReplayHd.gameObject.SetActive(false);
            refs.ReplayBattleTutorialButton = btnReplayHd;

            Button btnHelp = CreateFixedWidthButton("BtnHelp", topBar.transform, font, "Trợ giúp [H]", UiSpriteKind.ButtonStandard, 18, width: 144f);
            BindVoid(btnHelp, hud.ToggleHelpReference);

            Button btnPause = CreateFixedWidthButton("BtnPause", topBar.transform, font, "Tạm dừng [Esc]", UiSpriteKind.ButtonCrimson, 18, width: 172f);
            BindVoid(btnPause, hud.TriggerPause);

            // --- BOTTOM BAR ---
            GameObject bottomBar = new GameObject("BottomBar", typeof(RectTransform), typeof(Image));
            bottomBar.transform.SetParent(panel.transform, worldPositionStays: false);
            RectTransform botRt = bottomBar.GetComponent<RectTransform>();
            botRt.anchorMin = new Vector2(0f, 0f);
            botRt.anchorMax = new Vector2(1f, 0f);
            botRt.pivot = new Vector2(0.5f, 0f);
            botRt.anchoredPosition = Vector2.zero;
            botRt.sizeDelta = new Vector2(0f, 132f);
            Image botBg = bottomBar.GetComponent<Image>();
            ApplySlicedSprite(botBg, _activeTheme?.HudBar);
            botBg.color = ColHudBar;

            HorizontalLayoutGroup botLayout = bottomBar.AddComponent<HorizontalLayoutGroup>();
            botLayout.spacing = 12f;
            botLayout.padding = new RectOffset(24, 24, 14, 14);
            botLayout.childAlignment = TextAnchor.MiddleLeft;
            botLayout.childControlWidth = true;
            botLayout.childControlHeight = true;
            botLayout.childForceExpandWidth = false;
            botLayout.childForceExpandHeight = true;

            GameObject unitInfoBox = CreatePanelBox("SelectedUnitBox", bottomBar.transform, ColSubPanel, preferredHeight: 104f);
            unitInfoBox.GetComponent<LayoutElement>().flexibleWidth = 1f;
            refs.SelectedUnitText = CreateStretchedText(
                "SelectedUnitText",
                unitInfoBox.transform,
                font,
                "Chưa chọn đơn vị (Nhấp quân đồng minh hoặc nhấn Tab)\nChi phí MP: Đồng bằng 1 MP | Rừng 2 MP (+3 DEF) | Đồi 2 MP (+2 DEF, +10% ATK, +1 Tầm Cung)",
                18,
                FontStyle.Normal,
                ColTextPrimary,
                TextAnchor.MiddleLeft,
                paddingX: 16f,
                paddingY: 8f);
            refs.SelectedUnitText.supportRichText = true;
            refs.SelectedUnitText.rectTransform.offsetMax = new Vector2(-148f, -8f);

            // Dedicated MP Gauge Badge anchored cleanly on the right of SelectedUnitBox
            var mpBadgeGo = new GameObject("MpGaugeBadge", typeof(RectTransform), typeof(Image));
            mpBadgeGo.transform.SetParent(unitInfoBox.transform, worldPositionStays: false);
            RectTransform mpBadgeRt = mpBadgeGo.GetComponent<RectTransform>();
            mpBadgeRt.anchorMin = new Vector2(1f, 0.5f);
            mpBadgeRt.anchorMax = new Vector2(1f, 0.5f);
            mpBadgeRt.pivot = new Vector2(1f, 0.5f);
            mpBadgeRt.anchoredPosition = new Vector2(-12f, 0f);
            mpBadgeRt.sizeDelta = new Vector2(128f, 68f);
            Image mpBadgeBg = mpBadgeGo.GetComponent<Image>();
            ApplySlicedSprite(mpBadgeBg, _activeTheme?.SubPanel);
            mpBadgeBg.color = new Color(0.16f, 0.14f, 0.11f, 0.96f);
            mpBadgeBg.raycastTarget = false;

            var mpTxtGo = new GameObject("MpGaugeText", typeof(RectTransform), typeof(Text));
            mpTxtGo.transform.SetParent(mpBadgeGo.transform, worldPositionStays: false);
            RectTransform mpTxtRt = mpTxtGo.GetComponent<RectTransform>();
            mpTxtRt.anchorMin = new Vector2(0f, 0.42f);
            mpTxtRt.anchorMax = new Vector2(1f, 1f);
            mpTxtRt.offsetMin = new Vector2(6f, 0f);
            mpTxtRt.offsetMax = new Vector2(-6f, -4f);
            Text mpTxt = mpTxtGo.GetComponent<Text>();
            mpTxt.font = font;
            mpTxt.text = "MP 3/3";
            mpTxt.fontSize = 19;
            mpTxt.fontStyle = FontStyle.Bold;
            mpTxt.color = new Color(0.42f, 0.90f, 0.82f, 1.0f);
            mpTxt.alignment = TextAnchor.MiddleCenter;
            mpTxt.raycastTarget = false;

            var mpTrackGo = new GameObject("MpBarTrack", typeof(RectTransform), typeof(Image));
            mpTrackGo.transform.SetParent(mpBadgeGo.transform, worldPositionStays: false);
            RectTransform mpTrackRt = mpTrackGo.GetComponent<RectTransform>();
            mpTrackRt.anchorMin = new Vector2(0f, 0f);
            mpTrackRt.anchorMax = new Vector2(1f, 0f);
            mpTrackRt.pivot = new Vector2(0.5f, 0f);
            mpTrackRt.anchoredPosition = new Vector2(0f, 10f);
            mpTrackRt.sizeDelta = new Vector2(-20f, 12f);
            Image mpTrackImg = mpTrackGo.GetComponent<Image>();
            mpTrackImg.color = new Color(0.11f, 0.08f, 0.06f, 0.92f);
            mpTrackImg.raycastTarget = false;

            var mpFillGo = new GameObject("MpBarFill", typeof(RectTransform), typeof(Image));
            mpFillGo.transform.SetParent(mpTrackGo.transform, worldPositionStays: false);
            StretchFull(mpFillGo.GetComponent<RectTransform>());
            Image mpFillImg = mpFillGo.GetComponent<Image>();
            mpFillImg.color = new Color(0.36f, 0.88f, 0.79f, 1.0f);
            mpFillImg.raycastTarget = false;

            mpBadgeGo.SetActive(false);
            refs.SelectedUnitMpBadgeRoot = mpBadgeGo;
            refs.SelectedUnitMpText = mpTxt;
            refs.SelectedUnitMpFill = mpFillImg;

            Button btnCycle = CreateFixedWidthButton("BtnCycleUnit", bottomBar.transform, font, "Đổi quân\n[Tab]", UiSpriteKind.ButtonStandard, 17, width: 118f);
            BindVoid(btnCycle, hud.TriggerCycleNextUnit);

            BalanceConfig editorBalance = TryLoadEditorBalanceConfig();
            string healSubtitle = HudView.FormatHealSubtitle(editorBalance);

            Button btnSkill1 = CreateFixedWidthSkillButton("BtnSkill1", bottomBar.transform, font, "Kỹ năng 1 [1]\n(Trống)", UiSpriteKind.ButtonBronze, 15, width: 178f, out Image skill1Icon);
            BindInt(btnSkill1, hud.TriggerSkillSlot, 0);
            refs.Skill1Button = btnSkill1;
            refs.Skill1Icon = skill1Icon;
            refs.Skill1HealInfoText = AttachSkillSubLabel(
                btnSkill1,
                healSubtitle,
                font,
                fontSize: 13,
                FontStyle.Bold,
                new Color(0.56f, 0.95f, 0.66f, 1.0f));

            Button btnSkill2 = CreateFixedWidthSkillButton("BtnSkill2", bottomBar.transform, font, "Kỹ năng 2 [2]\n(Trống)", UiSpriteKind.ButtonBronze, 15, width: 178f, out Image skill2Icon);
            BindInt(btnSkill2, hud.TriggerSkillSlot, 1);
            refs.Skill2Button = btnSkill2;
            refs.Skill2Icon = skill2Icon;
            refs.Skill2HintText = AttachSkillSubLabel(
                btnSkill2,
                "Chuột phải: Xem chi tiết",
                font,
                fontSize: 11,
                FontStyle.Italic,
                new Color(0.95f, 0.85f, 0.58f, 0.94f));
            GetOrAddComponent<SkillButtonRightClickHandler>(btnSkill2.gameObject);
            refs.Skill2ReadyGlow = CreateSkillReadyGlowOverlay(btnSkill2);

            Button btnTactical1 = CreateFixedWidthSkillButton("BtnTacticalSkill1", bottomBar.transform, font, "[3] Pháo Bắn Đá\n(Sẵn sàng)", UiSpriteKind.ButtonIron, 15, width: 184f, out Image tac1Icon);
            BindInt(btnTactical1, hud.TriggerTacticalSkillSlot, 0);
            GetOrAddComponent<SkillButtonRightClickHandler>(btnTactical1.gameObject);
            refs.TacticalSkill1Button = btnTactical1;
            refs.TacticalSkill1Icon = tac1Icon;
            refs.TacticalSkill1ReadyGlow = CreateSkillReadyGlowOverlay(btnTactical1);

            Button btnTactical2 = CreateFixedWidthSkillButton("BtnTacticalSkill2", bottomBar.transform, font, "[4] Mưa Tên Lửa\n(Sẵn sàng)", UiSpriteKind.ButtonCrimson, 15, width: 184f, out Image tac2Icon);
            BindInt(btnTactical2, hud.TriggerTacticalSkillSlot, 1);
            GetOrAddComponent<SkillButtonRightClickHandler>(btnTactical2.gameObject);
            refs.TacticalSkill2Button = btnTactical2;
            refs.TacticalSkill2Icon = tac2Icon;
            refs.TacticalSkill2ReadyGlow = CreateSkillReadyGlowOverlay(btnTactical2);

            Button btnWait = CreateFixedWidthButton("BtnWait", bottomBar.transform, font, "Chờ lượt\n[Space]", UiSpriteKind.ButtonIron, 16, width: 112f);
            BindVoid(btnWait, hud.TriggerWait);

            Button btnEndTurn = CreateFixedWidthButton("BtnEndTurn", bottomBar.transform, font, "KẾT THÚC LƯỢT\n[Enter]", UiSpriteKind.ButtonPrimary, 17, width: 176f);
            BindVoid(btnEndTurn, hud.TriggerEndTurn);
            refs.EndTurnButton = btnEndTurn;

            BuildSkillDetailTooltipPanel(panel.transform, font, refs);

            panel.SetActive(false);
        }

        private static BalanceConfig TryLoadEditorBalanceConfig()
        {
            try
            {
                return new JsonBalanceLoader(Application.streamingAssetsPath).LoadBalanceConfig();
            }
            catch (InvalidLevelDataException ex)
            {
                Debug.LogWarning($"[IronHexSceneUiBuilder] Could not read balance.json while building UI: {ex.Message}");
                return null;
            }
        }

        private static Text AttachSkillSubLabel(
            Button skillButton,
            string text,
            Font font,
            int fontSize,
            FontStyle fontStyle,
            Color color)
        {
            if (skillButton == null)
            {
                return null;
            }

            Transform iconTf = skillButton.transform.Find("SkillIcon");
            if (iconTf is RectTransform irt)
            {
                irt.anchoredPosition = new Vector2(8f, 10f);
                irt.sizeDelta = new Vector2(42f, 42f);
            }

            Transform labelTf = skillButton.transform.Find("Label");
            if (labelTf is RectTransform lrt)
            {
                lrt.anchorMin = new Vector2(0f, 0.27f);
                lrt.anchorMax = new Vector2(1f, 1f);
                lrt.offsetMin = new Vector2(54f, 0f);
                lrt.offsetMax = new Vector2(-6f, -4f);
            }

            var subGo = new GameObject("SkillSubLabel", typeof(RectTransform), typeof(Text));
            subGo.transform.SetParent(skillButton.transform, worldPositionStays: false);

            RectTransform srt = subGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0.27f);
            srt.offsetMin = new Vector2(8f, 4f);
            srt.offsetMax = new Vector2(-8f, 0f);

            Text subTxt = subGo.GetComponent<Text>();
            subTxt.font = font;
            subTxt.text = text ?? string.Empty;
            subTxt.fontSize = fontSize;
            subTxt.fontStyle = fontStyle;
            subTxt.color = color;
            subTxt.alignment = TextAnchor.MiddleCenter;
            subTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            subTxt.verticalOverflow = VerticalWrapMode.Overflow;
            subTxt.raycastTarget = false;

            Shadow subShadow = subGo.AddComponent<Shadow>();
            subShadow.effectColor = HudView.ColMedievalTextShadow;
            subShadow.effectDistance = new Vector2(1.0f, -1.2f);

            return subTxt;
        }

        private static void BuildSkillDetailTooltipPanel(Transform battleHudTransform, Font font, WiredUiRefs refs)
        {
            var panelGo = new GameObject(
                "SkillDetailTooltipPanel",
                typeof(RectTransform),
                typeof(Image),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            panelGo.transform.SetParent(battleHudTransform, worldPositionStays: false);
            panelGo.transform.SetAsLastSibling();

            RectTransform rt = panelGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(436f, 180f);

            Image bg = panelGo.GetComponent<Image>();
            ApplySlicedSprite(bg, _activeTheme?.PanelCard);
            bg.color = Color.white;
            bg.raycastTarget = true;

            VerticalLayoutGroup vlg = panelGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 14, 12);
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = panelGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var backingGo = new GameObject("TooltipOpaqueBacking", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            backingGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            backingGo.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform backingRt = backingGo.GetComponent<RectTransform>();
            backingRt.anchorMin = Vector2.zero;
            backingRt.anchorMax = Vector2.one;
            backingRt.offsetMin = new Vector2(4f, 4f);
            backingRt.offsetMax = new Vector2(-4f, -4f);
            Image backingImg = backingGo.GetComponent<Image>();
            backingImg.color = new Color(0.11f, 0.085f, 0.065f, 0.99f);
            backingImg.raycastTarget = false;

            var borderGo = new GameObject("TooltipBronzeBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            borderGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            borderGo.GetComponent<LayoutElement>().ignoreLayout = true;
            StretchFull(borderGo.GetComponent<RectTransform>());
            Image borderImg = borderGo.GetComponent<Image>();
            ApplySlicedSprite(borderImg, _activeTheme?.SelectionFrame);
            borderImg.color = new Color(0.84f, 0.62f, 0.30f, 1.0f);
            borderImg.raycastTarget = false;

            var headerGo = new GameObject("TooltipHeaderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            headerGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            LayoutElement headerLe = headerGo.GetComponent<LayoutElement>();
            headerLe.minHeight = 30f;
            headerLe.preferredHeight = 30f;
            HorizontalLayoutGroup headerHlg = headerGo.GetComponent<HorizontalLayoutGroup>();
            headerHlg.spacing = 10f;
            headerHlg.childAlignment = TextAnchor.MiddleLeft;
            headerHlg.childControlWidth = true;
            headerHlg.childControlHeight = true;
            headerHlg.childForceExpandWidth = false;
            headerHlg.childForceExpandHeight = false;

            var iconGo = new GameObject("TooltipSkillIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconGo.transform.SetParent(headerGo.transform, worldPositionStays: false);
            LayoutElement iconLe = iconGo.GetComponent<LayoutElement>();
            iconLe.preferredWidth = 28f;
            iconLe.minWidth = 28f;
            iconLe.preferredHeight = 28f;
            iconLe.minHeight = 28f;
            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var titleGo = new GameObject("TooltipTitleText", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            titleGo.transform.SetParent(headerGo.transform, worldPositionStays: false);
            titleGo.GetComponent<LayoutElement>().flexibleWidth = 1f;
            Text titleTxt = titleGo.GetComponent<Text>();
            titleTxt.font = font;
            titleTxt.text = string.Empty;
            titleTxt.fontSize = 18;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.color = ColGold;
            titleTxt.alignment = TextAnchor.MiddleLeft;
            titleTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            titleTxt.verticalOverflow = VerticalWrapMode.Overflow;
            titleTxt.raycastTarget = false;
            Shadow titleShadow = titleGo.AddComponent<Shadow>();
            titleShadow.effectColor = HudView.ColMedievalTextShadow;
            titleShadow.effectDistance = new Vector2(1.0f, -1.2f);

            GameObject dividerGo = CreateDividerLine("TooltipDivider", panelGo.transform, ColDividerGold, preferredHeight: 4f);
            dividerGo.GetComponent<LayoutElement>().minHeight = 4f;

            var bodyGo = new GameObject("TooltipBodyText", typeof(RectTransform), typeof(Text));
            bodyGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            Text bodyTxt = bodyGo.GetComponent<Text>();
            bodyTxt.font = font;
            bodyTxt.text = string.Empty;
            bodyTxt.fontSize = 15;
            bodyTxt.fontStyle = FontStyle.Normal;
            bodyTxt.lineSpacing = 1.2f;
            bodyTxt.supportRichText = true;
            bodyTxt.color = ColTextPrimary;
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyTxt.verticalOverflow = VerticalWrapMode.Overflow;
            bodyTxt.raycastTarget = false;

            var statusGo = new GameObject("TooltipStatusText", typeof(RectTransform), typeof(Text));
            statusGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            Text statusTxt = statusGo.GetComponent<Text>();
            statusTxt.font = font;
            statusTxt.text = string.Empty;
            statusTxt.fontSize = 14;
            statusTxt.fontStyle = FontStyle.Bold;
            statusTxt.supportRichText = true;
            statusTxt.color = ColTextPrimary;
            statusTxt.alignment = TextAnchor.MiddleLeft;
            statusTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            statusTxt.verticalOverflow = VerticalWrapMode.Overflow;
            statusTxt.raycastTarget = false;

            var hintGo = new GameObject("TooltipFooterHintText", typeof(RectTransform), typeof(Text));
            hintGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            Text hintTxt = hintGo.GetComponent<Text>();
            hintTxt.font = font;
            hintTxt.text = "Chuột trái ra ngoài hoặc chuột phải để đóng";
            hintTxt.fontSize = 12;
            hintTxt.fontStyle = FontStyle.Italic;
            hintTxt.color = new Color(0.76f, 0.69f, 0.58f, 0.90f);
            hintTxt.alignment = TextAnchor.MiddleLeft;
            hintTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            hintTxt.verticalOverflow = VerticalWrapMode.Overflow;
            hintTxt.raycastTarget = false;

            panelGo.SetActive(false);

            refs.SkillDetailTooltipPanel = panelGo;
            refs.SkillDetailTooltipRect = rt;
            refs.SkillDetailTooltipIcon = iconImg;
            refs.SkillDetailTooltipTitleText = titleTxt;
            refs.SkillDetailTooltipBodyText = bodyTxt;
            refs.SkillDetailTooltipStatusText = statusTxt;
        }

        // =====================================================================
        // 4. COMBAT PREVIEW PANEL (Non-blocking hover card)
        // =====================================================================
        private static void BuildCombatPreviewPanel(Transform canvasRoot, Font font, WiredUiRefs refs)
        {
            var panel = new GameObject("CombatPreviewPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasRoot, worldPositionStays: false);

            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -104f);
            rt.sizeDelta = new Vector2(510f, 174f);

            Image bg = panel.GetComponent<Image>();
            ApplySlicedSprite(bg, _activeTheme?.SubPanel);
            bg.color = ColSubPanel;
            bg.raycastTarget = false;

            Text txt = CreateStretchedText(
                "CombatPreviewText",
                panel.transform,
                font,
                "Dự báo giao tranh & chi phí MP...",
                19,
                FontStyle.Normal,
                ColTextPrimary,
                TextAnchor.MiddleLeft,
                paddingX: 18f,
                paddingY: 12f);
            txt.supportRichText = true;
            txt.raycastTarget = false;

            refs.CombatPreviewPanel = panel;
            refs.CombatPreviewText = txt;
            panel.SetActive(false);
        }

        // =====================================================================
        // 4B. LEVEL 1 INTERACTIVE TUTORIAL OVERLAY (Non-blocking, Level 1 only)
        // =====================================================================
        private static void BuildLevel1TutorialOverlay(
            Transform canvasRoot,
            Font font,
            Sprite tutorialHandSprite,
            WiredUiRefs refs)
        {
            // IMPORTANT: No Image on root; dedicated nested Canvas (order 50) ensures tutorial sits crisply on top without blocking clicks!
            var overlay = new GameObject("Level1TutorialOverlay", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            overlay.transform.SetParent(canvasRoot, worldPositionStays: false);
            StretchFull(overlay.GetComponent<RectTransform>());
            Canvas tutCanvas = overlay.GetComponent<Canvas>();
            tutCanvas.overrideSorting = true;
            tutCanvas.sortingOrder = 50;
            refs.TutorialOverlayRoot = overlay;

            // 0. Strong non-blocking dim scrim behind tutorial card & targets
            var scrimGo = new GameObject("TutorialDimScrim", typeof(RectTransform), typeof(Image));
            scrimGo.transform.SetParent(overlay.transform, worldPositionStays: false);
            StretchFull(scrimGo.GetComponent<RectTransform>());
            Image scrimImg = scrimGo.GetComponent<Image>();
            scrimImg.color = new Color(0.05f, 0.04f, 0.03f, 0.56f);
            scrimImg.raycastTarget = false;
            refs.TutorialDimScrimImage = scrimImg;

            // 1. World Hex Focus Ring (non-blocking)
            var ringGo = new GameObject("TargetFocusRing", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform ringRt = ringGo.GetComponent<RectTransform>();
            ringRt.anchorMin = new Vector2(0.5f, 0.5f);
            ringRt.anchorMax = new Vector2(0.5f, 0.5f);
            ringRt.pivot = new Vector2(0.5f, 0.5f);
            ringRt.anchoredPosition = Vector2.zero;
            ringRt.sizeDelta = new Vector2(140f, 140f);
            Image ringImg = ringGo.GetComponent<Image>();
            ringImg.color = ColGold;
            ringImg.preserveAspect = true;
            ringImg.raycastTarget = false;
            refs.TutorialFocusRingRect = ringRt;
            refs.TutorialFocusRingImage = ringImg;

            // 2. UI Skill Button Group Focus Box (non-blocking)
            var boxGo = new GameObject("TargetFocusBox", typeof(RectTransform), typeof(Image));
            boxGo.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform boxRt = boxGo.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.anchoredPosition = Vector2.zero;
            boxRt.sizeDelta = new Vector2(360f, 110f);
            Image boxImg = boxGo.GetComponent<Image>();
            ApplySlicedSprite(boxImg, _activeTheme?.SelectionFrame);
            boxImg.color = ColGold;
            boxImg.raycastTarget = false;
            refs.TutorialFocusBoxRect = boxRt;
            refs.TutorialFocusBoxImage = boxImg;

            // 3. Medieval Tutorial Card (auto-positioned away from units/terrain/buttons, 100% opaque backing)
            var cardGo = new GameObject("TutorialCard", typeof(RectTransform), typeof(Image), typeof(Button));
            cardGo.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(590f, 256f);

            Image cardBg = cardGo.GetComponent<Image>();
            ApplySlicedSprite(cardBg, _activeTheme?.PanelCard);
            cardBg.color = Color.white;
            cardBg.raycastTarget = false;

            Button cardBtn = cardGo.GetComponent<Button>();
            cardBtn.transition = Selectable.Transition.None;
            cardBtn.interactable = false;
            AddVerticalLayout(cardGo, spacing: 6f, padding: new RectOffset(18, 18, 12, 12));

            refs.TutorialCardRect = cardRt;
            refs.TutorialCardButton = cardBtn;

            var cardOpaqueGo = new GameObject("CardOpaqueBacking", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            cardOpaqueGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            cardOpaqueGo.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform opaqueRt = cardOpaqueGo.GetComponent<RectTransform>();
            opaqueRt.anchorMin = Vector2.zero;
            opaqueRt.anchorMax = Vector2.one;
            opaqueRt.offsetMin = new Vector2(4f, 4f);
            opaqueRt.offsetMax = new Vector2(-4f, -4f);
            Image opaqueImg = cardOpaqueGo.GetComponent<Image>();
            opaqueImg.color = new Color(0.11f, 0.08f, 0.06f, 1.0f);
            opaqueImg.raycastTarget = false;

            // Outer golden antique-bronze frame overlay
            var cardBorderGo = new GameObject("CardGoldBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            cardBorderGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            cardBorderGo.GetComponent<LayoutElement>().ignoreLayout = true;
            StretchFull(cardBorderGo.GetComponent<RectTransform>());
            Image cardBorderImg = cardBorderGo.GetComponent<Image>();
            ApplySlicedSprite(cardBorderImg, _activeTheme?.SelectionFrame);
            cardBorderImg.color = ColGold;
            cardBorderImg.raycastTarget = false;

            // Header Row: Step Badge + Skip Button
            GameObject headerRow = CreateContainer("HeaderRow", cardGo.transform, preferredHeight: 28f);
            HorizontalLayoutGroup headerHlg = headerRow.AddComponent<HorizontalLayoutGroup>();
            headerHlg.spacing = 10f;
            headerHlg.childAlignment = TextAnchor.MiddleLeft;
            headerHlg.childControlWidth = true;
            headerHlg.childControlHeight = true;
            headerHlg.childForceExpandWidth = false;
            headerHlg.childForceExpandHeight = true;

            Text badgeTxt = CreateText(
                "StepBadgeText",
                headerRow.transform,
                font,
                "HƯỚNG DẪN MÀN 1  •  BƯỚC 1/8",
                14,
                FontStyle.Bold,
                new Color(0.92f, 0.74f, 0.38f, 1.0f),
                TextAnchor.MiddleLeft,
                preferredHeight: 26f);
            badgeTxt.verticalOverflow = VerticalWrapMode.Truncate;
            badgeTxt.raycastTarget = false;
            badgeTxt.GetComponent<LayoutElement>().flexibleWidth = 1f;
            refs.TutorialStepBadgeText = badgeTxt;

            Button btnSkip = CreateFixedWidthButton("BtnSkipTutorial", headerRow.transform, font, "Bỏ qua", UiSpriteKind.ButtonStandard, 14, width: 92f);
            refs.TutorialSkipButton = btnSkip;

            // Title + Divider + Body
            Text titleTxt = CreateText(
                "TitleText",
                cardGo.transform,
                font,
                "XẾP ĐỘI HÌNH ĐẦU TRẬN",
                22,
                FontStyle.Bold,
                ColGold,
                TextAnchor.MiddleLeft,
                preferredHeight: 30f);
            titleTxt.verticalOverflow = VerticalWrapMode.Truncate;
            titleTxt.raycastTarget = false;
            LayoutElement titleLe = titleTxt.GetComponent<LayoutElement>();
            if (titleLe != null)
            {
                titleLe.minHeight = 24f;
            }
            refs.TutorialTitleText = titleTxt;

            GameObject dividerGo = CreateDividerLine("HeaderDivider", cardGo.transform, ColDividerGold, preferredHeight: 8f);
            LayoutElement dividerLe = dividerGo.GetComponent<LayoutElement>();
            if (dividerLe != null)
            {
                dividerLe.minHeight = 6f;
            }

            Text bodyTxt = CreateText(
                "BodyText",
                cardGo.transform,
                font,
                "Nhấp vào quân cờ phe ta để sắp xếp vị trí trong 2 hàng đầu.",
                16,
                FontStyle.Normal,
                ColTextPrimary,
                TextAnchor.UpperLeft,
                preferredHeight: 68f);
            bodyTxt.lineSpacing = 1.22f;
            bodyTxt.supportRichText = true;
            bodyTxt.verticalOverflow = VerticalWrapMode.Truncate;
            bodyTxt.raycastTarget = false;
            LayoutElement bodyLe = bodyTxt.GetComponent<LayoutElement>();
            bodyLe.minHeight = 44f;
            bodyLe.preferredHeight = 92f;
            bodyLe.flexibleHeight = 1f;
            refs.TutorialBodyText = bodyTxt;

            // Footer Row: Click-to-continue Hint + Next Button
            GameObject footerRow = CreateContainer("FooterRow", cardGo.transform, preferredHeight: 36f);
            HorizontalLayoutGroup footerHlg = footerRow.AddComponent<HorizontalLayoutGroup>();
            footerHlg.spacing = 12f;
            footerHlg.childAlignment = TextAnchor.MiddleLeft;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = false;
            footerHlg.childForceExpandHeight = true;

            Text hintTxt = CreateText(
                "HintText",
                footerRow.transform,
                font,
                "Nhấp màn hình hoặc khung này để sang bước tiếp theo",
                14,
                FontStyle.Italic,
                ColTextMuted,
                TextAnchor.MiddleLeft,
                preferredHeight: 34f);
            hintTxt.verticalOverflow = VerticalWrapMode.Truncate;
            hintTxt.raycastTarget = false;
            hintTxt.GetComponent<LayoutElement>().flexibleWidth = 1f;
            refs.TutorialHintText = hintTxt;

            Button btnNext = CreateFixedWidthButton("BtnNextStep", footerRow.transform, font, "Tiếp theo ▸", UiSpriteKind.ButtonPrimary, 16, width: 148f);
            refs.TutorialNextButton = btnNext;
            refs.TutorialNextButtonText = btnNext.GetComponentInChildren<Text>();

            // 4. Procedural Medieval Pointing Hand (on top of ring/card, non-blocking)
            var handGo = new GameObject("HandPointer", typeof(RectTransform), typeof(Image));
            handGo.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform handRt = handGo.GetComponent<RectTransform>();
            handRt.anchorMin = new Vector2(0.5f, 0.5f);
            handRt.anchorMax = new Vector2(0.5f, 0.5f);
            handRt.pivot = new Vector2(0.5f, 0.5f);
            handRt.anchoredPosition = Vector2.zero;
            handRt.sizeDelta = new Vector2(76f, 76f);
            Image handImg = handGo.GetComponent<Image>();
            handImg.sprite = tutorialHandSprite;
            handImg.color = Color.white;
            handImg.preserveAspect = true;
            handImg.raycastTarget = false;
            refs.TutorialHandPointerRect = handRt;
            refs.TutorialHandPointerImage = handImg;

            overlay.SetActive(false);
        }

        // =====================================================================
        // 5. PAUSE OVERLAY PANEL
        // =====================================================================
        private static void BuildPauseOverlayPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("PauseOverlayPanel", canvasRoot, ColBackdropDim, raycastTarget: true, isOverlay: true);
            refs.PauseOverlayPanel = panel;

            GameObject card = CreateCenteredCard("PauseCard", panel.transform, new Vector2(560f, 748f), ColCard);
            AddVerticalLayout(card, spacing: 12f, padding: new RectOffset(44, 44, 30, 30));

            CreateText("PauseTitle", card.transform, font, "TẠM DỪNG TRẬN ĐẤU", 34, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 48f);
            CreateDividerLine("PauseTitleDivider", card.transform, ColDividerGold, preferredHeight: 10f);

            Button btnResume = CreateButton("BtnResume", card.transform, font, "Tiếp tục trận đấu", UiSpriteKind.ButtonPrimary, 22, preferredHeight: 56f);
            BindVoid(btnResume, hud.TriggerResume);

            Button btnSave = CreateButton("BtnPauseSave", card.transform, font, "Lưu trận đấu", UiSpriteKind.ButtonIron, 21, preferredHeight: 52f);
            BindVoid(btnSave, hud.TriggerSave);

            Button btnLoad = CreateButton("BtnPauseLoad", card.transform, font, "Nạp trận đã lưu", UiSpriteKind.ButtonIron, 21, preferredHeight: 52f);
            BindVoid(btnLoad, hud.TriggerLoad);

            Button btnRestart = CreateButton("BtnPauseRestart", card.transform, font, "Chơi lại màn này (Clean Replay)", UiSpriteKind.ButtonBronze, 21, preferredHeight: 52f);
            BindVoid(btnRestart, hud.TriggerRestart);

            Button btnSquadPrep = CreateButton("BtnPauseSquadPrep", card.transform, font, "Chọn lại đội hình màn này", UiSpriteKind.ButtonBronze, 21, preferredHeight: 52f);
            BindVoid(btnSquadPrep, hud.TriggerReturnToSquadPrep);
            refs.PauseSquadPrepButton = btnSquadPrep;

            GameObject audioRow = CreateContainer("AudioMuteRow", card.transform, preferredHeight: 52f);
            AddHorizontalLayout(audioRow, spacing: 12f);
            Button btnBgm = CreateButton("BtnToggleBgmMute", audioRow.transform, font, "BGM: BẬT", UiSpriteKind.ButtonIron, 19, preferredHeight: 50f);
            BindVoid(btnBgm, hud.TriggerToggleBgmMute);
            refs.PauseToggleBgmButton = btnBgm;
            Button btnSfx = CreateButton("BtnToggleSfxMute", audioRow.transform, font, "SFX: BẬT", UiSpriteKind.ButtonIron, 19, preferredHeight: 50f);
            BindVoid(btnSfx, hud.TriggerToggleSfxMute);
            refs.PauseToggleSfxButton = btnSfx;

            Button btnHelp = CreateButton("BtnPauseHelp", card.transform, font, "Hướng dẫn & Phím tắt [H]", UiSpriteKind.ButtonStandard, 20, preferredHeight: 50f);
            BindVoid(btnHelp, hud.ToggleHelpReference);

            Button btnMenu = CreateButton("BtnPauseMainMenu", card.transform, font, "Về Menu Chính", UiSpriteKind.ButtonCrimson, 21, preferredHeight: 52f);
            BindVoid(btnMenu, hud.TriggerBackToMenu);

            panel.SetActive(false);
        }

        // =====================================================================
        // 6. RESULT OVERLAY PANEL
        // =====================================================================
        private static void BuildResultOverlayPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("ResultOverlayPanel", canvasRoot, ColBackdropDim, raycastTarget: true, isOverlay: true);
            refs.ResultOverlayPanel = panel;

            GameObject card = CreateCenteredCard("ResultCard", panel.transform, new Vector2(780f, 756f), ColCard);
            AddVerticalLayout(card, spacing: 14f, padding: new RectOffset(44, 44, 30, 30));

            // Medieval Victory / Defeat Crest Banner (dynamically themed in HudView.ShowBattleResult)
            GameObject bannerBox = CreatePanelBox("ResultBannerBox", card.transform, new Color(0.13f, 0.30f, 0.23f, 0.96f), preferredHeight: 128f);
            Image bannerBg = bannerBox.GetComponent<Image>();
            bannerBg.raycastTarget = false;
            refs.ResultBannerBackground = bannerBg;

            var bannerBorderGo = new GameObject("ResultBannerBorder", typeof(RectTransform), typeof(Image));
            bannerBorderGo.transform.SetParent(bannerBox.transform, worldPositionStays: false);
            StretchFull(bannerBorderGo.GetComponent<RectTransform>());
            Image bannerBorderImg = bannerBorderGo.GetComponent<Image>();
            ApplySlicedSprite(bannerBorderImg, _activeTheme?.SelectionFrame);
            bannerBorderImg.color = new Color(0.98f, 0.82f, 0.34f, 0.96f);
            bannerBorderImg.raycastTarget = false;
            refs.ResultBannerBorder = bannerBorderImg;

            var bannerContent = new GameObject("ResultBannerContent", typeof(RectTransform));
            bannerContent.transform.SetParent(bannerBox.transform, worldPositionStays: false);
            StretchFull(bannerContent.GetComponent<RectTransform>());
            VerticalLayoutGroup bannerLayout = bannerContent.AddComponent<VerticalLayoutGroup>();
            bannerLayout.spacing = 2f;
            bannerLayout.padding = new RectOffset(16, 16, 10, 10);
            bannerLayout.childAlignment = TextAnchor.MiddleCenter;
            bannerLayout.childControlWidth = true;
            bannerLayout.childControlHeight = true;
            bannerLayout.childForceExpandWidth = true;
            bannerLayout.childForceExpandHeight = false;

            Text resultTitle = CreateText("ResultTitle", bannerContent.transform, font, "VICTORY", 64, FontStyle.Bold, new Color(1.0f, 0.87f, 0.34f, 1.0f), TextAnchor.MiddleCenter, preferredHeight: 74f);
            resultTitle.raycastTarget = false;
            Outline titleOutline = resultTitle.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0.24f, 0.15f, 0.03f, 0.96f);
            titleOutline.effectDistance = new Vector2(2.5f, -2.5f);
            Shadow titleShadow = resultTitle.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.04f, 0.10f, 0.07f, 0.86f);
            titleShadow.effectDistance = new Vector2(0f, -5f);
            refs.ResultTitleText = resultTitle;

            Text resultSubtitle = CreateText("ResultSubtitle", bannerContent.transform, font, "CHIẾN THẮNG MÀN 1", 20, FontStyle.Bold, new Color(0.62f, 0.94f, 0.76f, 1.0f), TextAnchor.MiddleCenter, preferredHeight: 28f);
            resultSubtitle.raycastTarget = false;
            refs.ResultSubtitleText = resultSubtitle;

            GameObject dividerGo = CreateDividerLine("ResultTitleDivider", card.transform, ColDividerGold, preferredHeight: 10f);
            refs.ResultDividerImage = dividerGo.GetComponent<Image>();

            GameObject summaryBox = CreatePanelBox("ResultSummaryBox", card.transform, ColSubPanel, preferredHeight: 318f);
            refs.ResultSummaryText = CreateStretchedText(
                "ResultSummaryText",
                summaryBox.transform,
                font,
                "Tổng kết điểm số...",
                24,
                FontStyle.Normal,
                ColTextPrimary,
                TextAnchor.MiddleCenter,
                paddingX: 24f,
                paddingY: 18f);
            refs.ResultSummaryText.supportRichText = true;

            Button btnNext = CreateButton("BtnNextLevel", card.transform, font, "Màn tiếp theo", UiSpriteKind.ButtonPrimary, 23, preferredHeight: 58f);
            BindVoid(btnNext, hud.TriggerNextLevel);
            refs.NextLevelButton = btnNext;

            GameObject row = CreateContainer("ResultFooterRow", card.transform, preferredHeight: 60f);
            AddHorizontalLayout(row, spacing: 12f);

            Button btnReplay = CreateButton("BtnReplay", row.transform, font, "Chơi lại màn này", UiSpriteKind.ButtonBronze, 20, preferredHeight: 58f);
            BindVoid(btnReplay, hud.TriggerRestart);

            Button btnHighScores = CreateButton("BtnResultHighScores", row.transform, font, "Bảng Xếp Hạng", UiSpriteKind.ButtonIron, 20, preferredHeight: 58f);
            BindVoid(btnHighScores, hud.TriggerHighScores);

            Button btnMenu = CreateButton("BtnResultMainMenu", row.transform, font, "Về Menu Chính", UiSpriteKind.ButtonStandard, 20, preferredHeight: 58f);
            BindVoid(btnMenu, hud.TriggerBackToMenu);

            panel.SetActive(false);
        }

        // =====================================================================
        // 7. HIGH SCORES PANEL
        // =====================================================================
        private static void BuildHighScoresPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("HighScoresPanel", canvasRoot, ColBackdropFull, raycastTarget: true, isOverlay: false);
            refs.HighScoresPanel = panel;

            GameObject card = CreateCenteredCard("HighScoresCard", panel.transform, new Vector2(980f, 804f), ColCard);
            AddVerticalLayout(card, spacing: 14f, padding: new RectOffset(44, 44, 30, 30));

            CreateText("HighScoresTitle", card.transform, font, "BẢNG XẾP HẠNG CHIẾN DỊCH (TOP 10)", 34, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 46f);
            CreateDividerLine("HighScoresDivider", card.transform, ColDividerGold, preferredHeight: 10f);

            // Browser-style folder container holding 7 Chrome-style top tabs directly connected to HighScoresListBox
            GameObject tabFolder = CreateContainer("HighScoresTabFolder", card.transform, preferredHeight: 536f);
            tabFolder.GetComponent<LayoutElement>().flexibleHeight = 1f;
            AddVerticalLayout(tabFolder, spacing: 0f, padding: new RectOffset(0, 0, 0, 0));

            GameObject tabStrip = CreateContainer("HighScoresTabStrip", tabFolder.transform, preferredHeight: 48f);
            HorizontalLayoutGroup tabHlg = tabStrip.AddComponent<HorizontalLayoutGroup>();
            tabHlg.spacing = 4f;
            tabHlg.padding = new RectOffset(8, 8, 0, 0);
            tabHlg.childAlignment = TextAnchor.LowerLeft;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;
            tabHlg.childForceExpandWidth = true;
            tabHlg.childForceExpandHeight = false;

            refs.HighScoreTabButtons = new Button[7];
            for (int i = 0; i < 7; i++)
            {
                int levelNumber = i + 1;
                bool isDefaultActive = levelNumber == 1;
                var tabGo = new GameObject($"BtnHighScoreTab_{levelNumber}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                tabGo.transform.SetParent(tabStrip.transform, worldPositionStays: false);

                LayoutElement tabLe = tabGo.GetComponent<LayoutElement>();
                tabLe.preferredHeight = isDefaultActive ? 48f : 42f;

                Image tabImg = tabGo.GetComponent<Image>();
                ApplySlicedSprite(tabImg, _activeTheme?.ChromeTab);
                tabImg.color = isDefaultActive
                    ? new Color(0.98f, 0.93f, 0.80f, 1.0f)
                    : new Color(0.42f, 0.34f, 0.27f, 0.92f);

                Button tabBtn = tabGo.GetComponent<Button>();
                tabBtn.targetGraphic = tabImg;
                tabBtn.colors = HudView.CreateMedievalButtonColorBlock();
                BindInt(tabBtn, hud.SelectHighScoreTab, levelNumber);

                Text tabLabel = CreateStretchedText(
                    "Label",
                    tabGo.transform,
                    font,
                    $"Màn {levelNumber}",
                    17,
                    isDefaultActive ? FontStyle.Bold : FontStyle.Normal,
                    isDefaultActive ? new Color(0.110f, 0.098f, 0.090f, 1.0f) : new Color(0.95f, 0.90f, 0.80f, 0.94f),
                    TextAnchor.MiddleCenter,
                    paddingX: 6f,
                    paddingY: 2f);
                tabLabel.raycastTarget = false;
                refs.HighScoreTabButtons[i] = tabBtn;
            }

            GameObject listBox = CreatePanelBox("HighScoresListBox", tabFolder.transform, ColSubPanel, preferredHeight: 488f);
            listBox.GetComponent<LayoutElement>().flexibleHeight = 1f;
            refs.HighScoresText = CreateStretchedText(
                "HighScoresText",
                listBox.transform,
                font,
                "Chưa có kỷ lục nào.",
                22,
                FontStyle.Normal,
                ColTextPrimary,
                TextAnchor.UpperLeft,
                paddingX: 28f,
                paddingY: 24f);

            GameObject footer = CreateContainer("HighScoresFooter", card.transform, preferredHeight: 62f);
            AddHorizontalLayout(footer, spacing: 16f);

            Button btnReset = CreateButton("BtnResetHighScores", footer.transform, font, "Đặt lại BXH Màn này", UiSpriteKind.ButtonCrimson, 21, preferredHeight: 60f);
            BindVoid(btnReset, hud.TriggerResetActiveLevelHighScores);

            Button btnBack = CreateButton("BtnHighScoresBack", footer.transform, font, "Về Menu Chính", UiSpriteKind.ButtonBronze, 21, preferredHeight: 60f);
            BindVoid(btnBack, hud.TriggerBackToMenu);

            panel.SetActive(false);
        }

        // =====================================================================
        // 7B. 5-SLOT SAVE / LOAD MODAL PANEL
        // =====================================================================
        private static void BuildSaveLoadModalPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("SaveLoadModalPanel", canvasRoot, ColBackdropDim, raycastTarget: true, isOverlay: true);
            refs.SaveLoadModalPanel = panel;

            GameObject card = CreateCenteredCard("SaveLoadCard", panel.transform, new Vector2(1060f, 820f), ColCard);
            AddVerticalLayout(card, spacing: 12f, padding: new RectOffset(36, 36, 26, 26));

            refs.SaveLoadTitleText = CreateText(
                "SaveLoadTitle",
                card.transform,
                font,
                "QUẢN LÝ 5 Ô LƯU TRẬN ĐẤU",
                30,
                FontStyle.Bold,
                ColGold,
                TextAnchor.MiddleCenter,
                preferredHeight: 42f);

            CreateDividerLine("SaveLoadDivider", card.transform, ColDividerGold, preferredHeight: 10f);

            refs.SaveLoadSubtitleText = CreateText(
                "SaveLoadSubtitle",
                card.transform,
                font,
                "Chọn một ô lưu bên dưới để nạp hoặc lưu trận đấu.",
                18,
                FontStyle.Normal,
                ColTextMuted,
                TextAnchor.MiddleCenter,
                preferredHeight: 46f);

            // Save name input row (shown during SaveNew & SaveFullReplace, hidden in Load)
            GameObject inputBox = CreateContainer("SaveNameInputBox", card.transform, preferredHeight: 58f);
            HorizontalLayoutGroup inputHlg = inputBox.AddComponent<HorizontalLayoutGroup>();
            inputHlg.spacing = 14f;
            inputHlg.childAlignment = TextAnchor.MiddleLeft;
            inputHlg.childControlWidth = true;
            inputHlg.childControlHeight = true;
            inputHlg.childForceExpandWidth = false;
            inputHlg.childForceExpandHeight = true;
            refs.SaveNameInputBox = inputBox;

            Text nameLabel = CreateText(
                "SaveNameLabel",
                inputBox.transform,
                font,
                "Tên tệp lưu:",
                20,
                FontStyle.Bold,
                ColGold,
                TextAnchor.MiddleLeft,
                preferredHeight: 50f);
            LayoutElement nameLabelLe = nameLabel.GetComponent<LayoutElement>();
            nameLabelLe.preferredWidth = 152f;
            nameLabelLe.minWidth = 152f;

            var inputFieldGo = new GameObject("SaveNameInputField", typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            inputFieldGo.transform.SetParent(inputBox.transform, worldPositionStays: false);
            Image inputBg = inputFieldGo.GetComponent<Image>();
            ApplySlicedSprite(inputBg, _activeTheme?.SubPanel);
            inputBg.color = new Color(0.20f, 0.16f, 0.12f, 0.98f);
            LayoutElement inputLe = inputFieldGo.GetComponent<LayoutElement>();
            inputLe.flexibleWidth = 1f;
            inputLe.preferredHeight = 52f;
            inputLe.minHeight = 52f;

            Text placeholderTxt = CreateStretchedText(
                "Placeholder",
                inputFieldGo.transform,
                font,
                "Nhập tên tệp lưu (để trống sẽ tự đặt theo màn/lượt)...",
                19,
                FontStyle.Italic,
                new Color(0.65f, 0.59f, 0.51f, 0.85f),
                TextAnchor.MiddleLeft,
                paddingX: 16f,
                paddingY: 6f);
            placeholderTxt.raycastTarget = false;

            Text inputText = CreateStretchedText(
                "Text",
                inputFieldGo.transform,
                font,
                string.Empty,
                20,
                FontStyle.Bold,
                ColTextPrimary,
                TextAnchor.MiddleLeft,
                paddingX: 16f,
                paddingY: 6f);
            inputText.supportRichText = false;
            inputText.raycastTarget = false;

            InputField inputField = inputFieldGo.GetComponent<InputField>();
            inputField.targetGraphic = inputBg;
            inputField.textComponent = inputText;
            inputField.placeholder = placeholderTxt;
            inputField.characterLimit = JsonSaveStorage.MaxSaveNameLength;
            inputField.lineType = InputField.LineType.SingleLine;
            refs.SaveNameInputField = inputField;

            // 5 Save slot rows container
            GameObject listContainer = CreateContainer("SaveSlotListContainer", card.transform, preferredHeight: 500f);
            listContainer.GetComponent<LayoutElement>().flexibleHeight = 1f;
            AddVerticalLayout(listContainer, spacing: 10f, padding: new RectOffset(0, 0, 0, 0));
            refs.SaveSlotListContainer = listContainer.transform;

            for (int slot = 1; slot <= JsonSaveStorage.DefaultMaxSaveSlots; slot++)
            {
                BuildSaveSlotRow(listContainer.transform, font, hud, slot);
            }

            // Footer actions
            GameObject footerRow = CreateContainer("SaveLoadFooterRow", card.transform, preferredHeight: 60f);
            AddHorizontalLayout(footerRow, spacing: 16f);

            Button btnConfirm = CreateButton("BtnConfirmSave", footerRow.transform, font, "LƯU TRẬN ĐẤU", UiSpriteKind.ButtonPrimary, 21, preferredHeight: 58f);
            BindVoid(btnConfirm, hud.TriggerConfirmSaveToFirstEmptySlot);
            refs.SaveLoadConfirmButton = btnConfirm;
            refs.SaveLoadConfirmButtonText = btnConfirm.GetComponentInChildren<Text>();

            Button btnCancel = CreateButton("BtnCancelSaveLoad", footerRow.transform, font, "Hủy", UiSpriteKind.ButtonStandard, 21, preferredHeight: 58f);
            BindVoid(btnCancel, hud.TriggerCancelSaveLoadModal);
            refs.SaveLoadCancelButton = btnCancel;
            refs.SaveLoadCancelButtonText = btnCancel.GetComponentInChildren<Text>();

            panel.SetActive(false);
        }

        private static void BuildSaveSlotRow(Transform parent, Font font, HudView hud, int slotIndex)
        {
            GameObject row = CreatePanelBox($"SaveSlotRow_{slotIndex}", parent, ColSubPanel, preferredHeight: 90f);
            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.padding = new RectOffset(16, 16, 10, 10);
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            GameObject badgeBox = CreatePanelBox("SlotBadgeBox", row.transform, new Color(0.38f, 0.31f, 0.24f, 1.0f), preferredHeight: 68f);
            LayoutElement badgeLe = badgeBox.GetComponent<LayoutElement>();
            badgeLe.preferredWidth = 78f;
            badgeLe.minWidth = 78f;
            Text badgeTxt = CreateStretchedText(
                "SlotBadgeText",
                badgeBox.transform,
                font,
                $"Ô {slotIndex}",
                20,
                FontStyle.Bold,
                ColTextPrimary,
                TextAnchor.MiddleCenter,
                paddingX: 4f,
                paddingY: 4f);
            badgeTxt.raycastTarget = false;

            GameObject infoCol = CreateContainer("SlotInfoColumn", row.transform, preferredHeight: 68f);
            infoCol.GetComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup infoVlg = infoCol.AddComponent<VerticalLayoutGroup>();
            infoVlg.spacing = 4f;
            infoVlg.childAlignment = TextAnchor.MiddleLeft;
            infoVlg.childControlWidth = true;
            infoVlg.childControlHeight = true;
            infoVlg.childForceExpandWidth = true;
            infoVlg.childForceExpandHeight = false;

            Text nameTxt = CreateText("SlotNameText", infoCol.transform, font, "Ô trống", 20, FontStyle.Bold, ColTextPrimary, TextAnchor.MiddleLeft, preferredHeight: 30f);
            nameTxt.raycastTarget = false;

            Text metaTxt = CreateText("SlotMetaText", infoCol.transform, font, "Trạng thái: Ô trống — Chưa có dữ liệu trận đấu", 15, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleLeft, preferredHeight: 24f);
            metaTxt.raycastTarget = false;

            Text statusTxt = CreateText("SlotStatusText", row.transform, font, "TRỐNG", 15, FontStyle.Bold, ColTextMuted, TextAnchor.MiddleCenter, preferredHeight: 40f);
            statusTxt.raycastTarget = false;
            LayoutElement statusLe = statusTxt.GetComponent<LayoutElement>();
            statusLe.preferredWidth = 96f;
            statusLe.minWidth = 96f;

            Button btnPrimary = CreateFixedWidthButton("BtnSlotPrimary", row.transform, font, "Nạp trận", UiSpriteKind.ButtonPrimary, 17, width: 168f);
            BindInt(btnPrimary, hud.TriggerSlotPrimaryAction, slotIndex);

            Button btnDelete = CreateFixedWidthButton("BtnSlotSecondary", row.transform, font, "Xóa", UiSpriteKind.ButtonCrimson, 17, width: 82f);
            BindInt(btnDelete, hud.TriggerSlotDeleteAction, slotIndex);
            btnDelete.gameObject.SetActive(false);
        }

        // =====================================================================
        // 7C. MAIN MENU SETTINGS MODAL (BGM, SFX & UNLOCK-ALL CODE)
        // =====================================================================
        private static void BuildSettingsModalPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("SettingsPanel", canvasRoot, ColBackdropDim, raycastTarget: true, isOverlay: true);
            refs.SettingsModalPanel = panel;

            GameObject card = CreateCenteredCard("SettingsCard", panel.transform, new Vector2(820f, 824f), ColCard);
            AddVerticalLayout(card, spacing: 14f, padding: new RectOffset(40, 40, 26, 26));

            CreateText("SettingsTitle", card.transform, font, "CÀI ĐẶT CHIẾN DỊCH & ÂM THANH", 32, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 42f);
            CreateDividerLine("SettingsDivider", card.transform, ColDividerGold, preferredHeight: 10f);

            // BGM Slider Box
            GameObject bgmBox = CreatePanelBox("BgmVolumeBox", card.transform, ColSubPanel, preferredHeight: 104f);
            AddVerticalLayout(bgmBox, spacing: 8f, padding: new RectOffset(20, 20, 12, 12));

            GameObject bgmHeader = CreateContainer("BgmHeaderRow", bgmBox.transform, preferredHeight: 30f);
            AddHorizontalLayout(bgmHeader, spacing: 12f);
            CreateText("BgmLabel", bgmHeader.transform, font, "Âm lượng Nhạc nền (BGM)", 20, FontStyle.Bold, ColTextPrimary, TextAnchor.MiddleLeft, preferredHeight: 28f);
            refs.SettingsBgmValueText = CreateText("BgmValueText", bgmHeader.transform, font, "55%", 20, FontStyle.Bold, ColGold, TextAnchor.MiddleRight, preferredHeight: 28f);
            refs.SettingsBgmSlider = CreateMedievalSlider("BgmSlider", bgmBox.transform, 0.55f);

            // SFX Slider Box
            GameObject sfxBox = CreatePanelBox("SfxVolumeBox", card.transform, ColSubPanel, preferredHeight: 104f);
            AddVerticalLayout(sfxBox, spacing: 8f, padding: new RectOffset(20, 20, 12, 12));

            GameObject sfxHeader = CreateContainer("SfxHeaderRow", sfxBox.transform, preferredHeight: 30f);
            AddHorizontalLayout(sfxHeader, spacing: 12f);
            CreateText("SfxLabel", sfxHeader.transform, font, "Âm lượng Hiệu ứng (SFX)", 20, FontStyle.Bold, ColTextPrimary, TextAnchor.MiddleLeft, preferredHeight: 28f);
            refs.SettingsSfxValueText = CreateText("SfxValueText", sfxHeader.transform, font, "80%", 20, FontStyle.Bold, ColGold, TextAnchor.MiddleRight, preferredHeight: 28f);
            refs.SettingsSfxSlider = CreateMedievalSlider("SfxSlider", sfxBox.transform, 0.80f);

            // Difficulty Selector Box (Easy / Normal / Hard)
            GameObject diffBox = CreatePanelBox("DifficultyBox", card.transform, ColSubPanel, preferredHeight: 138f);
            AddVerticalLayout(diffBox, spacing: 8f, padding: new RectOffset(20, 20, 12, 12));

            CreateText("DifficultyTitle", diffBox.transform, font, "MỨC ĐỘ KHÓ CHIẾN DỊCH", 20, FontStyle.Bold, ColGold, TextAnchor.MiddleLeft, preferredHeight: 26f);

            GameObject diffRow = CreateContainer("DifficultyButtonsRow", diffBox.transform, preferredHeight: 46f);
            AddHorizontalLayout(diffRow, spacing: 12f);

            (string objName, string label, int diffValue)[] diffSpecs =
            {
                ("BtnDifficultyEasy", "Dễ", (int)DifficultyLevel.Easy),
                ("BtnDifficultyNormal", "Trung bình", (int)DifficultyLevel.Normal),
                ("BtnDifficultyHard", "Khó", (int)DifficultyLevel.Hard)
            };
            refs.DifficultyButtons = new Button[diffSpecs.Length];
            for (int i = 0; i < diffSpecs.Length; i++)
            {
                bool isDefaultSelected = diffSpecs[i].diffValue == (int)DifficultyLevel.Normal;
                UiSpriteKind kind = isDefaultSelected ? UiSpriteKind.ButtonBronze : UiSpriteKind.ButtonStandard;
                Button dBtn = CreateButton(diffSpecs[i].objName, diffRow.transform, font, diffSpecs[i].label, kind, 18, preferredHeight: 44f);
                BindInt(dBtn, hud.TriggerSelectDifficulty, diffSpecs[i].diffValue);
                AttachDifficultySelectionFrame(dBtn, isDefaultSelected);
                refs.DifficultyButtons[i] = dBtn;
            }

            refs.DifficultyDescriptionText = CreateText(
                "DifficultyDescText",
                diffBox.transform,
                font,
                "Trung bình: Chỉ số quân địch 100% — Trải nghiệm cân bằng chuẩn mực theo thiết kế.",
                15,
                FontStyle.Normal,
                ColTextMuted,
                TextAnchor.MiddleLeft,
                preferredHeight: 24f);

            // Unlock-All Code Box
            GameObject codeBox = CreatePanelBox("UnlockCodeBox", card.transform, ColSubPanel, preferredHeight: 214f);
            AddVerticalLayout(codeBox, spacing: 10f, padding: new RectOffset(20, 20, 14, 14));

            CreateText("UnlockCodeTitle", codeBox.transform, font, "MÃ MỞ KHÓA TOÀN BỘ 7 MÀN CHƠI", 20, FontStyle.Bold, ColGold, TextAnchor.MiddleLeft, preferredHeight: 28f);
            refs.SettingsUnlockStatusText = CreateText(
                "UnlockStatusText",
                codeBox.transform,
                font,
                "Trạng thái tiến trình: Đang mở khóa Màn 1/7 (thắng màn trước để mở màn sau).",
                16,
                FontStyle.Normal,
                ColTextMuted,
                TextAnchor.MiddleLeft,
                preferredHeight: 26f);

            GameObject codeRow = CreateContainer("UnlockCodeInputRow", codeBox.transform, preferredHeight: 54f);
            HorizontalLayoutGroup codeHlg = codeRow.AddComponent<HorizontalLayoutGroup>();
            codeHlg.spacing = 12f;
            codeHlg.childAlignment = TextAnchor.MiddleLeft;
            codeHlg.childControlWidth = true;
            codeHlg.childControlHeight = true;
            codeHlg.childForceExpandWidth = false;
            codeHlg.childForceExpandHeight = true;

            refs.UnlockCodeInputField = CreateMedievalInputField(
                "UnlockCodeInputField",
                codeRow.transform,
                font,
                "Nhập mã mở khóa màn chơi...",
                characterLimit: 24,
                preferredHeight: 52f);
            refs.UnlockCodeInputField.GetComponent<LayoutElement>().flexibleWidth = 1f;

            Button btnConfirmCode = CreateFixedWidthButton("BtnConfirmUnlockCode", codeRow.transform, font, "Xác nhận mã", UiSpriteKind.ButtonBronze, 19, width: 196f);
            BindVoid(btnConfirmCode, hud.TriggerSubmitUnlockCode);
            refs.UnlockCodeConfirmButton = btnConfirmCode;

            refs.UnlockCodeFeedbackText = CreateText(
                "UnlockCodeFeedbackText",
                codeBox.transform,
                font,
                string.Empty,
                16,
                FontStyle.Bold,
                ColTextPrimary,
                TextAnchor.MiddleLeft,
                preferredHeight: 28f);

            // Footer
            GameObject footer = CreateContainer("SettingsFooterRow", card.transform, preferredHeight: 60f);
            HorizontalLayoutGroup footerHlg = footer.AddComponent<HorizontalLayoutGroup>();
            footerHlg.childAlignment = TextAnchor.MiddleCenter;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = false;
            footerHlg.childForceExpandHeight = true;

            Button btnClose = CreateFixedWidthButton("BtnCloseSettings", footer.transform, font, "Đóng Cài đặt", UiSpriteKind.ButtonStandard, 21, width: 320f);
            BindVoid(btnClose, hud.TriggerCloseSettings);

            panel.SetActive(false);
        }

        // =====================================================================
        // 7C2. MAIN MENU DIFFICULTY POPUP MODAL (Dễ / Trung bình / Khó)
        // =====================================================================
        private static void BuildDifficultyModalPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("DifficultyModalPanel", canvasRoot, ColBackdropDim, raycastTarget: true, isOverlay: true);
            refs.DifficultyModalPanel = panel;

            GameObject card = CreateCenteredCard("DifficultyModalCard", panel.transform, new Vector2(640f, 586f), ColCard);
            AddVerticalLayout(card, spacing: 10f, padding: new RectOffset(36, 36, 22, 22));

            var backingGo = new GameObject("CardOpaqueBacking", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            backingGo.transform.SetParent(card.transform, worldPositionStays: false);
            backingGo.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform backRt = backingGo.GetComponent<RectTransform>();
            backRt.anchorMin = Vector2.zero;
            backRt.anchorMax = Vector2.one;
            backRt.offsetMin = new Vector2(4f, 4f);
            backRt.offsetMax = new Vector2(-4f, -4f);
            Image backImg = backingGo.GetComponent<Image>();
            backImg.color = new Color(0.11f, 0.08f, 0.06f, 1.0f);
            backImg.raycastTarget = false;

            CreateText("DifficultyModalTitle", card.transform, font, "CHỌN ĐỘ KHÓ CHIẾN DỊCH", 28, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 36f);
            CreateDividerLine("DifficultyModalDivider", card.transform, ColDividerGold, preferredHeight: 8f);

            (string objName, string label, int diffValue)[] modalSpecs =
            {
                ("BtnDifficultyModalEasy", "Dễ  —  Nhẹ nhàng (x0.8 điểm)", (int)DifficultyLevel.Easy),
                ("BtnDifficultyModalNormal", "Trung bình  —  Cân bằng chuẩn mực (x1.0 điểm)", (int)DifficultyLevel.Normal),
                ("BtnDifficultyModalHard", "Khó  —  Địch mạnh, AI sắc bén (x1.5 điểm)", (int)DifficultyLevel.Hard)
            };

            refs.DifficultyModalButtons = new Button[modalSpecs.Length];
            for (int i = 0; i < modalSpecs.Length; i++)
            {
                bool isDefaultSelected = modalSpecs[i].diffValue == (int)DifficultyLevel.Normal;
                UiSpriteKind kind = isDefaultSelected ? UiSpriteKind.ButtonBronze : UiSpriteKind.ButtonStandard;
                Button btn = CreateButton(modalSpecs[i].objName, card.transform, font, modalSpecs[i].label, kind, 18, preferredHeight: 58f);
                BindInt(btn, hud.TriggerSelectDifficultyFromModal, modalSpecs[i].diffValue);
                AttachDifficultySelectionFrame(btn, isDefaultSelected);
                refs.DifficultyModalButtons[i] = btn;
            }

            CreateDividerLine("DifficultyModalUnlockDivider", card.transform, ColDividerGold, preferredHeight: 8f);

            GameObject unlockSection = CreatePanelBox("DifficultyModalUnlockSection", card.transform, new Color(0.18f, 0.14f, 0.11f, 0.62f), preferredHeight: 132f);
            unlockSection.GetComponent<LayoutElement>().minHeight = 128f;
            AddVerticalLayout(unlockSection, spacing: 8f, padding: new RectOffset(14, 14, 10, 10));
            unlockSection.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;

            CreateText(
                "DifficultyUnlockCodeHeader",
                unlockSection.transform,
                font,
                "MÃ MỞ KHÓA TOÀN BỘ MÀN CHƠI",
                15,
                FontStyle.Bold,
                ColGold,
                TextAnchor.MiddleLeft,
                preferredHeight: 22f);

            GameObject unlockRow = CreateContainer("DifficultyUnlockCodeRow", unlockSection.transform, preferredHeight: 46f);
            HorizontalLayoutGroup unlockHlg = unlockRow.AddComponent<HorizontalLayoutGroup>();
            unlockHlg.spacing = 10f;
            unlockHlg.childAlignment = TextAnchor.MiddleCenter;
            unlockHlg.childControlWidth = true;
            unlockHlg.childControlHeight = true;
            unlockHlg.childForceExpandWidth = false;
            unlockHlg.childForceExpandHeight = true;

            InputField unlockInput = CreateMedievalInputField(
                "DifficultyUnlockCodeInputField",
                unlockRow.transform,
                font,
                "Nhập mã mở khóa...",
                characterLimit: 24,
                preferredHeight: 46f);
            unlockInput.GetComponent<LayoutElement>().flexibleWidth = 1f;
            Image unlockInputBg = unlockInput.GetComponent<Image>();
            if (unlockInputBg != null)
            {
                unlockInputBg.color = new Color(0.14f, 0.11f, 0.08f, 0.98f);
            }

            Outline unlockInputBorder = GetOrAddComponent<Outline>(unlockInput.gameObject);
            unlockInputBorder.effectColor = new Color(0.76f, 0.57f, 0.27f, 0.90f);
            unlockInputBorder.effectDistance = new Vector2(1.5f, -1.5f);
            refs.DifficultyModalUnlockCodeInputField = unlockInput;

            Button btnUnlock = CreateFixedWidthButton("BtnDifficultyModalUnlockCode", unlockRow.transform, font, "Mở khóa", UiSpriteKind.ButtonBronze, 18, width: 136f);
            BindVoid(btnUnlock, hud.TriggerSubmitDifficultyModalUnlockCode);
            refs.DifficultyModalUnlockCodeButton = btnUnlock;

            Text unlockFeedback = CreateText(
                "DifficultyUnlockCodeFeedbackText",
                unlockSection.transform,
                font,
                string.Empty,
                15,
                FontStyle.Bold,
                new Color(0.58f, 0.94f, 0.66f, 1.0f),
                TextAnchor.MiddleLeft,
                preferredHeight: 22f);
            unlockFeedback.resizeTextForBestFit = true;
            unlockFeedback.resizeTextMinSize = 12;
            unlockFeedback.resizeTextMaxSize = 15;
            refs.DifficultyModalUnlockCodeFeedbackText = unlockFeedback;

            GameObject footer = CreateContainer("DifficultyModalFooterRow", card.transform, preferredHeight: 50f);
            HorizontalLayoutGroup footerHlg = footer.AddComponent<HorizontalLayoutGroup>();
            footerHlg.childAlignment = TextAnchor.MiddleCenter;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = false;
            footerHlg.childForceExpandHeight = true;

            Button btnClose = CreateFixedWidthButton("BtnCloseDifficultyModal", footer.transform, font, "Đóng", UiSpriteKind.ButtonStandard, 19, width: 220f);
            BindVoid(btnClose, hud.TriggerCloseDifficultyModal);

            panel.SetActive(false);
        }

        // =====================================================================
        // 7D. NEW CAMPAIGN PLAYER NAME MODAL ("Tên của ngài là:", 1..20 chars)
        // =====================================================================
        private static void BuildPlayerNameModalPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("PlayerNameModalPanel", canvasRoot, ColBackdropDim, raycastTarget: true, isOverlay: true);
            refs.PlayerNameModalPanel = panel;

            GameObject card = CreateCenteredCard("PlayerNameCard", panel.transform, new Vector2(680f, 386f), ColCard);
            AddVerticalLayout(card, spacing: 14f, padding: new RectOffset(40, 40, 28, 28));

            CreateText("PlayerNameTitle", card.transform, font, "CHIẾN DỊCH MỚI", 30, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 40f);
            CreateDividerLine("PlayerNameDivider", card.transform, ColDividerGold, preferredHeight: 10f);

            CreateText("PlayerNamePrompt", card.transform, font, "Tên của ngài là:", 24, FontStyle.Bold, ColTextPrimary, TextAnchor.MiddleLeft, preferredHeight: 34f);

            refs.PlayerNameInputField = CreateMedievalInputField(
                "PlayerNameInputField",
                card.transform,
                font,
                "Nhập tên chỉ huy (1–20 ký tự)...",
                characterLimit: CampaignProfile.MaxPlayerNameLength + 8,
                preferredHeight: 58f);

            refs.PlayerNameValidationText = CreateText(
                "PlayerNameValidationText",
                card.transform,
                font,
                "Nhập từ 1 đến 20 ký tự (tự động cắt khoảng trắng đầu/cuối).",
                16,
                FontStyle.Normal,
                ColTextMuted,
                TextAnchor.MiddleLeft,
                preferredHeight: 30f);

            GameObject footer = CreateContainer("PlayerNameFooterRow", card.transform, preferredHeight: 60f);
            AddHorizontalLayout(footer, spacing: 16f);

            Button btnCancel = CreateButton("BtnCancelPlayerName", footer.transform, font, "Hủy", UiSpriteKind.ButtonStandard, 21, preferredHeight: 58f);
            BindVoid(btnCancel, hud.TriggerCancelPlayerName);

            Button btnConfirm = CreateButton("BtnConfirmPlayerName", footer.transform, font, "Bắt đầu Chiến dịch", UiSpriteKind.ButtonPrimary, 21, preferredHeight: 58f);
            BindVoid(btnConfirm, hud.TriggerConfirmPlayerName);
            refs.PlayerNameConfirmButton = btnConfirm;

            panel.SetActive(false);
        }

        private static InputField CreateMedievalInputField(
            string name,
            Transform parent,
            Font font,
            string placeholderText,
            int characterLimit,
            float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);

            Image bg = go.GetComponent<Image>();
            ApplySlicedSprite(bg, _activeTheme?.SubPanel);
            bg.color = new Color(0.18f, 0.14f, 0.11f, 0.98f);

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;

            Text placeholder = CreateStretchedText(
                "Placeholder",
                go.transform,
                font,
                placeholderText,
                19,
                FontStyle.Italic,
                new Color(0.65f, 0.59f, 0.51f, 0.85f),
                TextAnchor.MiddleLeft,
                paddingX: 16f,
                paddingY: 6f);
            placeholder.raycastTarget = false;

            Text inputTxt = CreateStretchedText(
                "Text",
                go.transform,
                font,
                string.Empty,
                21,
                FontStyle.Bold,
                ColTextPrimary,
                TextAnchor.MiddleLeft,
                paddingX: 16f,
                paddingY: 6f);
            inputTxt.supportRichText = false;
            inputTxt.raycastTarget = false;

            InputField field = go.GetComponent<InputField>();
            field.targetGraphic = bg;
            field.textComponent = inputTxt;
            field.placeholder = placeholder;
            field.characterLimit = characterLimit;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }

        private static Slider CreateMedievalSlider(string name, Transform parent, float defaultValue)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);
            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = 36f;
            le.minHeight = 36f;

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(go.transform, worldPositionStays: false);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.30f);
            bgRt.anchorMax = new Vector2(1f, 0.70f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.GetComponent<Image>();
            ApplySlicedSprite(bgImg, _activeTheme?.SubPanel);
            bgImg.color = new Color(0.16f, 0.13f, 0.10f, 1.0f);

            var fillAreaGo = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaGo.transform.SetParent(go.transform, worldPositionStays: false);
            RectTransform faRt = fillAreaGo.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.30f);
            faRt.anchorMax = new Vector2(1f, 0.70f);
            faRt.offsetMin = new Vector2(6f, 0f);
            faRt.offsetMax = new Vector2(-6f, 0f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillAreaGo.transform, worldPositionStays: false);
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fillImg = fillGo.GetComponent<Image>();
            ApplySlicedSprite(fillImg, _activeTheme?.ButtonBronze);
            fillImg.color = new Color(1.0f, 0.84f, 0.44f, 1.0f);

            var handleAreaGo = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleAreaGo.transform.SetParent(go.transform, worldPositionStays: false);
            RectTransform haRt = handleAreaGo.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(12f, 0f);
            haRt.offsetMax = new Vector2(-12f, 0f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(handleAreaGo.transform, worldPositionStays: false);
            RectTransform handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(26f, 32f);
            Image handleImg = handleGo.GetComponent<Image>();
            ApplySlicedSprite(handleImg, _activeTheme?.ButtonBronze);
            handleImg.color = Color.white;

            Slider slider = go.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.SetValueWithoutNotify(Mathf.Clamp01(defaultValue));
            return slider;
        }

        // =====================================================================
        // 8. HELP REFERENCE PANEL (Topmost Multi-Card Modal)
        // =====================================================================
        private static void BuildHelpReferencePanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("HelpReferencePanel", canvasRoot, ColBackdropDim, raycastTarget: true, isOverlay: true);
            refs.HelpReferencePanel = panel;

            GameObject card = CreateCenteredCard("HelpCard", panel.transform, new Vector2(1560f, 980f), ColCard);
            AddVerticalLayout(card, spacing: 12f, padding: new RectOffset(32, 32, 22, 22));

            CreateText("HelpTitle", card.transform, font, "HƯỚNG DẪN CHIẾN THUẬT & PHÍM TẮT", 32, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 40f);
            CreateDividerLine("HelpAccentRule", card.transform, ColDividerGold, preferredHeight: 10f);

            // 2x2 Visual Card Grid for crisp, scannable tactical reference
            GameObject gridContainer = CreateContainer("HelpGridContainer", card.transform, preferredHeight: 784f);
            gridContainer.GetComponent<LayoutElement>().flexibleHeight = 1f;
            AddVerticalLayout(gridContainer, spacing: 14f, padding: new RectOffset(0, 0, 0, 0));

            GameObject topRow = CreateContainer("HelpRowTop", gridContainer.transform, preferredHeight: 412f);
            topRow.GetComponent<LayoutElement>().flexibleHeight = 1f;
            AddHorizontalLayout(topRow, spacing: 16f);

            GameObject bottomRow = CreateContainer("HelpRowBottom", gridContainer.transform, preferredHeight: 356f);
            bottomRow.GetComponent<LayoutElement>().flexibleHeight = 1f;
            AddHorizontalLayout(bottomRow, spacing: 16f);

            HudView.HelpSectionSpec[] specs = HudView.GetHelpSectionSpecs();
            for (int i = 0; i < specs.Length; i++)
            {
                Transform rowParent = i < 2 ? topRow.transform : bottomRow.transform;
                BuildHelpSectionCard(rowParent, font, specs[i]);
            }

            GameObject footerRow = CreateContainer("HelpFooterRow", card.transform, preferredHeight: 56f);
            HorizontalLayoutGroup footerLayout = footerRow.AddComponent<HorizontalLayoutGroup>();
            footerLayout.childAlignment = TextAnchor.MiddleCenter;
            footerLayout.childControlWidth = true;
            footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = false;
            footerLayout.childForceExpandHeight = true;

            Button btnClose = CreateFixedWidthButton("BtnCloseHelp", footerRow.transform, font, "Đóng hướng dẫn [H]", UiSpriteKind.ButtonStandard, 21, width: 360f);
            BindVoid(btnClose, hud.ToggleHelpReference);

            panel.SetActive(false);
        }

        private static void BuildHelpSectionCard(Transform rowParent, Font font, HudView.HelpSectionSpec spec)
        {
            GameObject sectionCard = CreatePanelBox(spec.CardName, rowParent, ColSubPanel, preferredHeight: 340f);
            sectionCard.GetComponent<LayoutElement>().minHeight = 300f;
            AddVerticalLayout(sectionCard, spacing: 0f, padding: new RectOffset(3, 3, 3, 3));

            GameObject topAccent = CreateSolidBox("TopAccentBar", sectionCard.transform, spec.AccentColor, preferredHeight: 4f);
            topAccent.GetComponent<Image>().raycastTarget = false;

            GameObject headerBox = CreateSolidBox("CardHeader", sectionCard.transform, spec.HeaderBgColor, preferredHeight: 38f);
            headerBox.GetComponent<Image>().raycastTarget = false;
            Text headerTxt = CreateStretchedText(
                "CardTitle",
                headerBox.transform,
                font,
                spec.Title,
                18,
                FontStyle.Bold,
                spec.AccentColor,
                TextAnchor.MiddleLeft,
                paddingX: 16f,
                paddingY: 4f);
            headerTxt.raycastTarget = false;

            GameObject bodyBox = CreateContainer("CardBody", sectionCard.transform, preferredHeight: 280f);
            LayoutElement bodyLe = bodyBox.GetComponent<LayoutElement>();
            bodyLe.minHeight = 220f;
            bodyLe.flexibleHeight = 1f;

            Text bodyTxt = CreateStretchedText(
                "CardBodyText",
                bodyBox.transform,
                font,
                spec.BodyRichText,
                15,
                FontStyle.Normal,
                ColTextPrimary,
                TextAnchor.UpperLeft,
                paddingX: 18f,
                paddingY: 12f);
            bodyTxt.lineSpacing = 1.16f;
            bodyTxt.supportRichText = true;
            bodyTxt.raycastTarget = false;
        }

        // =====================================================================
        // 9. NOTIFICATION PANEL (Topmost Non-Blocking Toast Banner)
        // =====================================================================
        private static void BuildNotificationPanel(Transform canvasRoot, Font font, WiredUiRefs refs)
        {
            var panel = new GameObject("NotificationPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasRoot, worldPositionStays: false);

            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -104f);
            rt.sizeDelta = new Vector2(960f, 68f);

            Image bg = panel.GetComponent<Image>();
            ApplySlicedSprite(bg, _activeTheme?.SubPanel);
            bg.color = ColSubPanel;
            bg.raycastTarget = false;

            Text txt = CreateStretchedText(
                "NotificationText",
                panel.transform,
                font,
                string.Empty,
                21,
                FontStyle.Bold,
                ColTextPrimary,
                TextAnchor.MiddleCenter,
                paddingX: 20f,
                paddingY: 8f);
            txt.raycastTarget = false;

            refs.NotificationPanel = panel;
            refs.NotificationText = txt;
            panel.SetActive(false);
        }

        // =====================================================================
        // SERIALIZED WIRING HELPERS
        // =====================================================================
        private static void WireHudView(HudView hudView, WiredUiRefs refs)
        {
            var so = new SerializedObject(hudView);
            SetObjectProperty(so, "_mainMenuPanel", refs.MainMenuPanel);
            SetObjectProperty(so, "_squadPrepPanel", refs.SquadPrepPanel);
            SetObjectProperty(so, "_battleHudPanel", refs.BattleHudPanel);
            SetObjectProperty(so, "_pauseOverlayPanel", refs.PauseOverlayPanel);
            SetObjectProperty(so, "_resultOverlayPanel", refs.ResultOverlayPanel);
            SetObjectProperty(so, "_highScoresPanel", refs.HighScoresPanel);
            SetObjectProperty(so, "_helpReferencePanel", refs.HelpReferencePanel);
            SetObjectProperty(so, "_combatPreviewPanel", refs.CombatPreviewPanel);
            SetObjectProperty(so, "_notificationPanel", refs.NotificationPanel);

            SetObjectProperty(so, "_turnHeaderText", refs.TurnHeaderText);
            SetObjectProperty(so, "_objectiveText", refs.ObjectiveText);
            SetObjectProperty(so, "_selectedUnitText", refs.SelectedUnitText);
            SetObjectProperty(so, "_selectedUnitMpBadgeRoot", refs.SelectedUnitMpBadgeRoot);
            SetObjectProperty(so, "_selectedUnitMpText", refs.SelectedUnitMpText);
            SetObjectProperty(so, "_selectedUnitMpFill", refs.SelectedUnitMpFill);
            SetObjectProperty(so, "_combatPreviewText", refs.CombatPreviewText);
            SetObjectProperty(so, "_resultTitleText", refs.ResultTitleText);
            SetObjectProperty(so, "_resultSubtitleText", refs.ResultSubtitleText);
            SetObjectProperty(so, "_resultBannerBackground", refs.ResultBannerBackground);
            SetObjectProperty(so, "_resultBannerBorder", refs.ResultBannerBorder);
            SetObjectProperty(so, "_resultDividerImage", refs.ResultDividerImage);
            SetObjectProperty(so, "_resultSummaryText", refs.ResultSummaryText);
            SetObjectProperty(so, "_highScoresText", refs.HighScoresText);
            SetObjectArrayProperty(so, "_highScoreTabButtons", refs.HighScoreTabButtons);
            SetObjectProperty(so, "_squadPrepSummaryText", refs.SquadPrepSummaryText);
            SetObjectProperty(so, "_notificationText", refs.NotificationText);

            SetObjectProperty(so, "_mainMenuLogoImage", refs.MainMenuLogoImage);
            SetObjectProperty(so, "_continueCampaignButton", refs.ContinueCampaignButton);
            SetObjectProperty(so, "_continueButton", refs.ContinueButton);
            SetObjectProperty(so, "_replaySquadTutorialButton", refs.ReplaySquadTutorialButton);
            SetObjectProperty(so, "_replayBattleTutorialButton", refs.ReplayBattleTutorialButton);
            SetObjectProperty(so, "_nextLevelButton", refs.NextLevelButton);
            SetObjectProperty(so, "_skill1Button", refs.Skill1Button);
            SetObjectProperty(so, "_skill2Button", refs.Skill2Button);
            SetObjectProperty(so, "_tacticalSkill1Button", refs.TacticalSkill1Button);
            SetObjectProperty(so, "_tacticalSkill2Button", refs.TacticalSkill2Button);
            SetObjectProperty(so, "_skill2ReadyGlow", refs.Skill2ReadyGlow);
            SetObjectProperty(so, "_tacticalSkill1ReadyGlow", refs.TacticalSkill1ReadyGlow);
            SetObjectProperty(so, "_tacticalSkill2ReadyGlow", refs.TacticalSkill2ReadyGlow);
            SetObjectProperty(so, "_endTurnButton", refs.EndTurnButton);
            SetObjectProperty(so, "_battleSquadPrepButton", refs.BattleSquadPrepButton);
            SetObjectProperty(so, "_pauseSquadPrepButton", refs.PauseSquadPrepButton);
            SetObjectProperty(so, "_battleMuteAllButton", refs.BattleMuteAllButton);
            SetObjectProperty(so, "_pauseToggleBgmButton", refs.PauseToggleBgmButton);
            SetObjectProperty(so, "_pauseToggleSfxButton", refs.PauseToggleSfxButton);
            SetObjectProperty(so, "_mainMenuMuteButton", refs.MainMenuMuteButton);
            SetObjectProperty(so, "_mainMenuSettingsButton", refs.MainMenuSettingsButton);
            SetObjectProperty(so, "_mainMenuDifficultyButton", refs.MainMenuDifficultyButton);
            SetObjectProperty(so, "_difficultyModalPanel", refs.DifficultyModalPanel);
            SetObjectArrayProperty(so, "_difficultyModalButtons", refs.DifficultyModalButtons);
            SetObjectProperty(so, "_difficultyModalUnlockCodeInputField", refs.DifficultyModalUnlockCodeInputField);
            SetObjectProperty(so, "_difficultyModalUnlockCodeButton", refs.DifficultyModalUnlockCodeButton);
            SetObjectProperty(so, "_difficultyModalUnlockCodeFeedbackText", refs.DifficultyModalUnlockCodeFeedbackText);
            SetObjectProperty(so, "_startBattleButton", refs.StartBattleButton);

            SetObjectProperty(so, "_settingsModalPanel", refs.SettingsModalPanel);
            SetObjectProperty(so, "_settingsBgmSlider", refs.SettingsBgmSlider);
            SetObjectProperty(so, "_settingsBgmValueText", refs.SettingsBgmValueText);
            SetObjectProperty(so, "_settingsSfxSlider", refs.SettingsSfxSlider);
            SetObjectProperty(so, "_settingsSfxValueText", refs.SettingsSfxValueText);
            SetObjectArrayProperty(so, "_difficultyButtons", refs.DifficultyButtons);
            SetObjectProperty(so, "_difficultyDescriptionText", refs.DifficultyDescriptionText);
            SetObjectProperty(so, "_settingsUnlockStatusText", refs.SettingsUnlockStatusText);
            SetObjectProperty(so, "_unlockCodeInputField", refs.UnlockCodeInputField);
            SetObjectProperty(so, "_unlockCodeConfirmButton", refs.UnlockCodeConfirmButton);
            SetObjectProperty(so, "_unlockCodeFeedbackText", refs.UnlockCodeFeedbackText);
            SetObjectProperty(so, "_playerNameModalPanel", refs.PlayerNameModalPanel);
            SetObjectProperty(so, "_playerNameInputField", refs.PlayerNameInputField);
            SetObjectProperty(so, "_playerNameValidationText", refs.PlayerNameValidationText);
            SetObjectProperty(so, "_playerNameConfirmButton", refs.PlayerNameConfirmButton);

            SetObjectArrayProperty(so, "_levelButtons", refs.LevelButtons);
            SetObjectProperty(so, "_squadQueueTitleText", refs.SquadQueueTitleText);
            SetObjectProperty(so, "_squadQueueContainer", refs.SquadQueueContainer);
            SetObjectProperty(so, "_enemyPreviewHeaderText", refs.EnemyPreviewHeaderText);
            SetObjectProperty(so, "_enemyPreviewContainer", refs.EnemyPreviewContainer);
            SetObjectProperty(so, "_skill1Icon", refs.Skill1Icon);
            SetObjectProperty(so, "_skill2Icon", refs.Skill2Icon);
            SetObjectProperty(so, "_tacticalSkill1Icon", refs.TacticalSkill1Icon);
            SetObjectProperty(so, "_tacticalSkill2Icon", refs.TacticalSkill2Icon);
            SetObjectProperty(so, "_skill1HealInfoText", refs.Skill1HealInfoText);
            SetObjectProperty(so, "_skill2HintText", refs.Skill2HintText);
            SetObjectProperty(so, "_skillDetailTooltipPanel", refs.SkillDetailTooltipPanel);
            SetObjectProperty(so, "_skillDetailTooltipRect", refs.SkillDetailTooltipRect);
            SetObjectProperty(so, "_skillDetailTooltipIcon", refs.SkillDetailTooltipIcon);
            SetObjectProperty(so, "_skillDetailTooltipTitleText", refs.SkillDetailTooltipTitleText);
            SetObjectProperty(so, "_skillDetailTooltipBodyText", refs.SkillDetailTooltipBodyText);
            SetObjectProperty(so, "_skillDetailTooltipStatusText", refs.SkillDetailTooltipStatusText);

            SetObjectProperty(so, "_saveLoadModalPanel", refs.SaveLoadModalPanel);
            SetObjectProperty(so, "_saveLoadTitleText", refs.SaveLoadTitleText);
            SetObjectProperty(so, "_saveLoadSubtitleText", refs.SaveLoadSubtitleText);
            SetObjectProperty(so, "_saveNameInputBox", refs.SaveNameInputBox);
            SetObjectProperty(so, "_saveNameInputField", refs.SaveNameInputField);
            SetObjectProperty(so, "_saveSlotListContainer", refs.SaveSlotListContainer);
            SetObjectProperty(so, "_saveLoadConfirmButton", refs.SaveLoadConfirmButton);
            SetObjectProperty(so, "_saveLoadConfirmButtonText", refs.SaveLoadConfirmButtonText);
            SetObjectProperty(so, "_saveLoadCancelButton", refs.SaveLoadCancelButton);
            SetObjectProperty(so, "_saveLoadCancelButtonText", refs.SaveLoadCancelButtonText);
            SetObjectProperty(so, "_customChromeTabSprite", _activeTheme?.ChromeTab);
            SetObjectProperty(so, "_gameLogoSprite", _activeTheme?.GameLogo);

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hudView);
        }

        private static void WireLevel1TutorialView(Level1TutorialView tutorialView, WiredUiRefs refs)
        {
            var so = new SerializedObject(tutorialView);
            SetObjectProperty(so, "_overlayRoot", refs.TutorialOverlayRoot);
            SetObjectProperty(so, "_dimScrimImage", refs.TutorialDimScrimImage);
            SetObjectProperty(so, "_tutorialCardRect", refs.TutorialCardRect);
            SetObjectProperty(so, "_tutorialCardButton", refs.TutorialCardButton);
            SetObjectProperty(so, "_stepBadgeText", refs.TutorialStepBadgeText);
            SetObjectProperty(so, "_titleText", refs.TutorialTitleText);
            SetObjectProperty(so, "_bodyText", refs.TutorialBodyText);
            SetObjectProperty(so, "_hintText", refs.TutorialHintText);
            SetObjectProperty(so, "_nextStepButton", refs.TutorialNextButton);
            SetObjectProperty(so, "_nextStepButtonText", refs.TutorialNextButtonText);
            SetObjectProperty(so, "_skipButton", refs.TutorialSkipButton);
            SetObjectProperty(so, "_handPointerRect", refs.TutorialHandPointerRect);
            SetObjectProperty(so, "_handPointerImage", refs.TutorialHandPointerImage);
            SetObjectProperty(so, "_targetFocusRingRect", refs.TutorialFocusRingRect);
            SetObjectProperty(so, "_targetFocusRingImage", refs.TutorialFocusRingImage);
            SetObjectProperty(so, "_targetFocusBoxRect", refs.TutorialFocusBoxRect);
            SetObjectProperty(so, "_targetFocusBoxImage", refs.TutorialFocusBoxImage);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tutorialView);
        }

        private static void WireBattleView(BattleView battleView, Camera mainCamera)
        {
            if (battleView == null || _activeTheme == null)
            {
                return;
            }

            var so = new SerializedObject(battleView);
            SerializedProperty defStructProp = so.FindProperty("_defenseStructureSprite");
            if (defStructProp != null && _activeTheme.DefenseStructure != null)
            {
                Object current = defStructProp.objectReferenceValue;
                string currentPath = current != null ? AssetDatabase.GetAssetPath(current) : string.Empty;
                if (current == null || currentPath.StartsWith(GeneratedUiAssetFolder, System.StringComparison.Ordinal))
                {
                    defStructProp.objectReferenceValue = _activeTheme.DefenseStructure;
                }
            }

            if (mainCamera != null)
            {
                SetObjectProperty(so, "_battleCamera", mainCamera);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(battleView);
        }

        private static void WireGameBootstrap(
            GameBootstrap bootstrap,
            BattleController battleController,
            UnityInputAdapter inputAdapter,
            BattleView battleView,
            HudView hudView,
            Level1TutorialView level1TutorialView,
            AudioController audioController,
            Camera mainCamera)
        {
            var so = new SerializedObject(bootstrap);
            SetObjectProperty(so, "_battleController", battleController);
            SetObjectProperty(so, "_inputAdapter", inputAdapter);
            SetObjectProperty(so, "_battleView", battleView);
            SetObjectProperty(so, "_hudView", hudView);
            SetObjectProperty(so, "_level1TutorialView", level1TutorialView);
            SetObjectProperty(so, "_audioController", audioController);
            SetObjectProperty(so, "_battleCamera", mainCamera);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bootstrap);
        }

        private static void WireUnityInputAdapter(UnityInputAdapter inputAdapter, Camera mainCamera)
        {
            var so = new SerializedObject(inputAdapter);
            SetObjectProperty(so, "_battleCamera", mainCamera);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(inputAdapter);
        }

        private static void SetObjectProperty(SerializedObject so, string fieldName, Object value)
        {
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
            }
            else
            {
                Debug.LogWarning($"[IronHexSceneUiBuilder] Serialized property '{fieldName}' not found on {so.targetObject.GetType().Name}.");
            }
        }

        private static void SetObjectArrayProperty<T>(SerializedObject so, string fieldName, T[] values) where T : Object
        {
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogWarning($"[IronHexSceneUiBuilder] Serialized array property '{fieldName}' not found on {so.targetObject.GetType().Name}.");
                return;
            }

            int len = values != null ? values.Length : 0;
            prop.arraySize = len;
            for (int i = 0; i < len; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        // =====================================================================
        // UI PRIMITIVE BUILDERS
        // =====================================================================
        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }

        private static Font LoadBuiltInFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            return font;
        }

        private static void ApplySlicedSprite(Image img, Sprite sprite)
        {
            if (img == null || sprite == null)
            {
                return;
            }

            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }

        private static GameObject CreateFullScreenPanel(
            string name,
            Transform parent,
            Color bgColor,
            bool raycastTarget,
            bool isOverlay = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, worldPositionStays: false);
            StretchFull(go.GetComponent<RectTransform>());
            Image img = go.GetComponent<Image>();
            if (_activeTheme?.BackdropVignette != null)
            {
                img.sprite = _activeTheme.BackdropVignette;
                img.type = Image.Type.Simple;
            }

            img.color = bgColor;
            img.raycastTarget = raycastTarget;

            // Subtle non-blocking tiled medieval stone/oak relief background pattern
            if (_activeTheme?.MedievalBackdropPattern != null)
            {
                var patternGo = new GameObject("MedievalPatternOverlay", typeof(RectTransform), typeof(Image));
                patternGo.transform.SetParent(go.transform, worldPositionStays: false);
                StretchFull(patternGo.GetComponent<RectTransform>());
                Image patternImg = patternGo.GetComponent<Image>();
                patternImg.sprite = _activeTheme.MedievalBackdropPattern;
                patternImg.type = Image.Type.Tiled;
                patternImg.pixelsPerUnitMultiplier = 1.0f;
                patternImg.color = isOverlay ? ColStonePatternOverlay : ColStonePatternFull;
                patternImg.raycastTarget = false;
            }

            // Perimeter medieval wood-iron frame with heraldic warrior shield corner crests
            if (_activeTheme?.BackdropFrame != null)
            {
                var frameGo = new GameObject("MedievalBackdropFrame", typeof(RectTransform), typeof(Image));
                frameGo.transform.SetParent(go.transform, worldPositionStays: false);
                StretchFull(frameGo.GetComponent<RectTransform>());
                Image frameImg = frameGo.GetComponent<Image>();
                ApplySlicedSprite(frameImg, _activeTheme.BackdropFrame);
                frameImg.color = isOverlay ? ColFrameOverlay : ColFrameFull;
                frameImg.raycastTarget = false;
            }

            return go;
        }

        private static GameObject CreateCenteredCard(string name, Transform parent, Vector2 size, Color bgColor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, worldPositionStays: false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            Image img = go.GetComponent<Image>();
            ApplySlicedSprite(img, _activeTheme?.PanelCard);
            img.color = bgColor;
            return go;
        }

        private static GameObject CreatePanelBox(string name, Transform parent, Color bgColor, float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);
            Image img = go.GetComponent<Image>();
            ApplySlicedSprite(img, _activeTheme?.SubPanel);
            img.color = bgColor;
            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            return go;
        }

        private static GameObject CreateSolidBox(string name, Transform parent, Color bgColor, float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);
            go.GetComponent<Image>().color = bgColor;
            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            return go;
        }

        private static GameObject CreateDividerLine(string name, Transform parent, Color tint, float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);
            Image img = go.GetComponent<Image>();
            ApplySlicedSprite(img, _activeTheme?.DividerLine);
            img.color = tint;
            img.raycastTarget = false;
            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            return go;
        }

        private static GameObject CreateContainer(string name, Transform parent, float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);
            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            return go;
        }

        private static void AddVerticalLayout(GameObject go, float spacing, RectOffset padding)
        {
            VerticalLayoutGroup layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private static void AddHorizontalLayout(GameObject go, float spacing)
        {
            HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
        }

        private static Text CreateText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);

            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;

            return txt;
        }

        private static Text CreateStretchedText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            float paddingX,
            float paddingY)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, worldPositionStays: false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(paddingX, paddingY);
            rt.offsetMax = new Vector2(-paddingX, -paddingY);

            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            return txt;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            Font font,
            string label,
            UiSpriteKind buttonKind,
            int fontSize,
            float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);

            ConfigureButtonVisuals(go, font, label, buttonKind, fontSize);

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;

            return go.GetComponent<Button>();
        }

        private static Button CreateFixedWidthButton(
            string name,
            Transform parent,
            Font font,
            string label,
            UiSpriteKind buttonKind,
            int fontSize,
            float width)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);

            ConfigureButtonVisuals(go, font, label, buttonKind, fontSize);

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;

            return go.GetComponent<Button>();
        }

        private static Button CreateFixedWidthSkillButton(
            string name,
            Transform parent,
            Font font,
            string label,
            UiSpriteKind buttonKind,
            int fontSize,
            float width,
            out Image skillIcon)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);

            Image img = go.GetComponent<Image>();
            ApplySlicedSprite(img, _activeTheme?.GetButtonSprite(buttonKind));
            img.color = Color.white;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = HudView.CreateMedievalButtonColorBlock();

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;

            var iconGo = new GameObject("SkillIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(go.transform, worldPositionStays: false);
            RectTransform irt = iconGo.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0f, 0.5f);
            irt.anchorMax = new Vector2(0f, 0.5f);
            irt.pivot = new Vector2(0f, 0.5f);
            irt.anchoredPosition = new Vector2(8f, 0f);
            irt.sizeDelta = new Vector2(44f, 44f);
            skillIcon = iconGo.GetComponent<Image>();
            skillIcon.preserveAspect = true;
            skillIcon.raycastTarget = false;
            skillIcon.enabled = false;

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(go.transform, worldPositionStays: false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(56f, 4f);
            trt.offsetMax = new Vector2(-6f, -4f);

            Text txt = txtGo.GetComponent<Text>();
            txt.font = font;
            txt.text = label;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = ColTextPrimary;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            Shadow txtShadow = txt.gameObject.AddComponent<Shadow>();
            txtShadow.effectColor = HudView.ColMedievalTextShadow;
            txtShadow.effectDistance = new Vector2(1.0f, -1.5f);

            return btn;
        }

        private static Image CreateSkillReadyGlowOverlay(Button skillButton)
        {
            if (skillButton == null)
            {
                return null;
            }

            var glowGo = new GameObject("SkillReadyGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(skillButton.transform, worldPositionStays: false);
            RectTransform grt = glowGo.GetComponent<RectTransform>();
            grt.anchorMin = Vector2.zero;
            grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(-3f, -3f);
            grt.offsetMax = new Vector2(3f, 3f);

            Image glowImg = glowGo.GetComponent<Image>();
            ApplySlicedSprite(glowImg, _activeTheme?.SelectionFrame);
            glowImg.color = new Color(1.0f, 0.84f, 0.24f, 0.92f);
            glowImg.raycastTarget = false;
            glowImg.enabled = false;
            return glowImg;
        }

        private static void AttachDifficultySelectionFrame(Button difficultyButton, bool initiallySelected)
        {
            if (difficultyButton == null)
            {
                return;
            }

            var frameGo = new GameObject("DifficultySelectedFrame", typeof(RectTransform), typeof(Image));
            frameGo.transform.SetParent(difficultyButton.transform, worldPositionStays: false);
            frameGo.transform.SetAsLastSibling();
            RectTransform frt = frameGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(-3f, -3f);
            frt.offsetMax = new Vector2(3f, 3f);

            Image frameImg = frameGo.GetComponent<Image>();
            ApplySlicedSprite(frameImg, _activeTheme?.SelectionFrame);
            frameImg.color = new Color(1.0f, 0.84f, 0.28f, 1.0f);
            frameImg.raycastTarget = false;
            frameImg.enabled = initiallySelected;

            Text label = difficultyButton.GetComponentInChildren<Text>(includeInactive: true);
            if (label != null)
            {
                label.color = initiallySelected ? new Color(1.0f, 0.94f, 0.56f, 1.0f) : ColTextPrimary;
                label.fontStyle = initiallySelected ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        private static void ConfigureButtonVisuals(
            GameObject go,
            Font font,
            string label,
            UiSpriteKind buttonKind,
            int fontSize)
        {
            Image img = go.GetComponent<Image>();
            ApplySlicedSprite(img, _activeTheme?.GetButtonSprite(buttonKind));
            img.color = Color.white;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = HudView.CreateMedievalButtonColorBlock();

            Text txt = CreateStretchedText(
                "Label",
                go.transform,
                font,
                label,
                fontSize,
                FontStyle.Bold,
                ColTextPrimary,
                TextAnchor.MiddleCenter,
                paddingX: 12f,
                paddingY: 4f);
            txt.raycastTarget = false;
            Shadow txtShadow = txt.gameObject.AddComponent<Shadow>();
            txtShadow.effectColor = HudView.ColMedievalTextShadow;
            txtShadow.effectDistance = new Vector2(1.0f, -1.5f);
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void BindVoid(Button button, UnityAction action)
        {
            UnityEventTools.AddVoidPersistentListener(button.onClick, action);
        }

        private static void BindString(Button button, UnityAction<string> action, string argument)
        {
            UnityEventTools.AddStringPersistentListener(button.onClick, action, argument);
        }

        private static void BindInt(Button button, UnityAction<int> action, int argument)
        {
            UnityEventTools.AddIntPersistentListener(button.onClick, action, argument);
        }
    }
}
