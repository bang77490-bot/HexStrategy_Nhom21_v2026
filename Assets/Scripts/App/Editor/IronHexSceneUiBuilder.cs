using HexStrategy.App.Audio;
using HexStrategy.App.Bootstrap;
using HexStrategy.App.Input;
using HexStrategy.App.View;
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
    /// wires all 9 panels, Texts, and Buttons to HudView on GameSystem, ensures EventSystem uses
    /// InputSystemUIInputModule, and verifies GameBootstrap & UnityInputAdapter references.
    /// Editor-only assembly (excluded from Windows Standalone .exe builds).
    /// </summary>
    public static class IronHexSceneUiBuilder
    {
        private const string CanvasName = "IronHexCanvas";
        private const string GameSystemName = "GameSystem";
        private const string EventSystemName = "EventSystem";

        // Medieval dark-slate visual palette
        private static readonly Color ColBackdropFull = new Color(0.06f, 0.09f, 0.14f, 0.94f);
        private static readonly Color ColBackdropDim = new Color(0.04f, 0.06f, 0.10f, 0.78f);
        private static readonly Color ColCard = new Color(0.12f, 0.16f, 0.24f, 0.96f);
        private static readonly Color ColHudBar = new Color(0.08f, 0.11f, 0.17f, 0.90f);
        private static readonly Color ColGold = new Color(0.96f, 0.78f, 0.34f, 1.0f);
        private static readonly Color ColTextPrimary = new Color(0.95f, 0.96f, 0.98f, 1.0f);
        private static readonly Color ColTextMuted = new Color(0.76f, 0.82f, 0.90f, 1.0f);
        private static readonly Color ColBtnPrimary = new Color(0.14f, 0.48f, 0.30f, 1.0f);
        private static readonly Color ColBtnSteel = new Color(0.18f, 0.29f, 0.44f, 1.0f);
        private static readonly Color ColBtnAmber = new Color(0.60f, 0.38f, 0.12f, 1.0f);
        private static readonly Color ColBtnDanger = new Color(0.58f, 0.18f, 0.20f, 1.0f);
        private static readonly Color ColBtnNeutral = new Color(0.24f, 0.27f, 0.34f, 1.0f);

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
            public Text CombatPreviewText;
            public Text ResultSummaryText;
            public Text HighScoresText;
            public Text SquadPrepSummaryText;
            public Text NotificationText;

            public Button ContinueButton;
            public Button NextLevelButton;
            public Button Skill1Button;
            public Button Skill2Button;
            public Button TacticalSkill1Button;
            public Button TacticalSkill2Button;
            public Button EndTurnButton;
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
                out AudioController audioController);

            Font uiFont = LoadBuiltInFont();
            GameObject canvasGo = RecreateCanvas();
            var refs = new WiredUiRefs();

            // Build all 9 panels in proper visual z-order (bottom -> top)
            BuildMainMenuPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildSquadPrepPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildBattleHudPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildCombatPreviewPanel(canvasGo.transform, uiFont, refs);
            BuildPauseOverlayPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildResultOverlayPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildHighScoresPanel(canvasGo.transform, uiFont, hudView, refs);
            BuildHelpReferencePanel(canvasGo.transform, uiFont, hudView, refs);
            BuildNotificationPanel(canvasGo.transform, uiFont, refs);

            // Wire all serialized references on HudView, GameBootstrap, and UnityInputAdapter
            WireHudView(hudView, refs);
            WireGameBootstrap(bootstrap, battleController, inputAdapter, battleView, hudView, audioController, mainCamera);
            WireUnityInputAdapter(inputAdapter, mainCamera);

            EditorUtility.SetDirty(gameSystem);
            EditorUtility.SetDirty(canvasGo);
            EditorSceneManager.MarkSceneDirty(activeScene);

            Debug.Log(
                "[IronHexSceneUiBuilder] Completed! Built 9 UI panels on IronHexCanvas, configured InputSystemUIInputModule, " +
                "and wired GameSystem (GameBootstrap, UnityInputAdapter, HudView). Press Ctrl+S to save the scene.");
        }

        private static Camera EnsureMainCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = Object.FindFirstObjectByType<Camera>();
            }

            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
                camGo.transform.position = new Vector3(0f, 0f, -10f);
            }

            cam.orthographic = true;
            if (cam.orthographicSize < 3.5f || cam.orthographicSize > 11.0f)
            {
                cam.orthographicSize = 6.5f;
            }

            cam.backgroundColor = new Color(0.08f, 0.11f, 0.16f, 1.0f);
            EditorUtility.SetDirty(cam);
            return cam;
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = Object.FindFirstObjectByType<EventSystem>();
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
            out AudioController audioController)
        {
            GameObject gameSystem = GameObject.Find(GameSystemName);
            if (gameSystem == null)
            {
                GameBootstrap existingBootstrap = Object.FindFirstObjectByType<GameBootstrap>();
                gameSystem = existingBootstrap != null ? existingBootstrap.gameObject : new GameObject(GameSystemName);
                gameSystem.name = GameSystemName;
            }

            bootstrap = GetOrAddComponent<GameBootstrap>(gameSystem);
            battleController = GetOrAddComponent<BattleController>(gameSystem);
            inputAdapter = GetOrAddComponent<UnityInputAdapter>(gameSystem);
            battleView = GetOrAddComponent<BattleView>(gameSystem);
            hudView = GetOrAddComponent<HudView>(gameSystem);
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
            GameObject panel = CreateFullScreenPanel("MainMenuPanel", canvasRoot, ColBackdropFull, raycastTarget: true);
            refs.MainMenuPanel = panel;

            GameObject card = CreateCenteredCard("MenuCard", panel.transform, new Vector2(640f, 670f), ColCard);
            AddVerticalLayout(card, spacing: 18f, padding: new RectOffset(48, 48, 44, 44));

            CreateText("TitleText", card.transform, font, "IRONHEX: TACTICAL SIEGE", 42, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 68f);
            CreateText("SubtitleText", card.transform, font, "Chiến thuật Lục giác Trung cổ — Chiến dịch 7 Màn chơi\nTam giác Vũ khí: Sword > Axe > Lance > Sword", 20, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleCenter, preferredHeight: 64f);

            Button btnNew = CreateButton("BtnNewCampaign", card.transform, font, "Chiến dịch mới (Chọn màn 1..7)", ColBtnPrimary, 24, preferredHeight: 66f);
            BindVoid(btnNew, hud.TriggerNewCampaign);

            Button btnContinue = CreateButton("BtnContinue", card.transform, font, "Tiếp tục trận đã lưu", ColBtnSteel, 24, preferredHeight: 66f);
            BindVoid(btnContinue, hud.TriggerContinue);
            refs.ContinueButton = btnContinue;

            Button btnScores = CreateButton("BtnHighScores", card.transform, font, "Bảng Xếp Hạng (Top 10)", ColBtnSteel, 24, preferredHeight: 62f);
            BindVoid(btnScores, hud.TriggerHighScores);

            Button btnHelp = CreateButton("BtnHelp", card.transform, font, "Hướng dẫn & Phím tắt [H]", ColBtnNeutral, 22, preferredHeight: 58f);
            BindVoid(btnHelp, hud.ToggleHelpReference);

            Button btnExit = CreateButton("BtnExitGame", card.transform, font, "Thoát trò chơi", ColBtnDanger, 22, preferredHeight: 58f);
            BindVoid(btnExit, hud.TriggerExitGame);

            panel.SetActive(true);
        }

        // =====================================================================
        // 2. SQUAD PREP PANEL (7 Levels + 5 Allowed Classes, Zero Currency/Berserker)
        // =====================================================================
        private static void BuildSquadPrepPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("SquadPrepPanel", canvasRoot, ColBackdropFull, raycastTarget: true);
            refs.SquadPrepPanel = panel;

            GameObject card = CreateCenteredCard("SquadPrepCard", panel.transform, new Vector2(1420f, 900f), ColCard);
            AddVerticalLayout(card, spacing: 18f, padding: new RectOffset(36, 36, 30, 30));

            CreateText("HeaderText", card.transform, font, "CHUẨN BỊ ĐỘI HÌNH TRƯỚC TRẬN", 36, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 54f);
            CreateText("RuleNoteText", card.transform, font, "Chọn màn chơi (1–7) và lắp quân theo giới hạn slot của màn (không tiền tệ, không Berserker).", 20, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleCenter, preferredHeight: 32f);

            // Row 1: 7 Level Selection Buttons
            GameObject levelRow = CreateContainer("LevelButtonsRow", card.transform, preferredHeight: 64f);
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
            for (int i = 0; i < 7; i++)
            {
                string levelId = $"level_{i + 1:D2}";
                Button lvlBtn = CreateButton($"BtnLevel{i + 1:D2}", levelRow.transform, font, levelTitles[i], ColBtnSteel, 18, preferredHeight: 62f);
                BindString(lvlBtn, hud.TriggerSelectLevel, levelId);
            }

            // Row 2: Squad Prep Summary Box
            GameObject summaryBox = CreatePanelBox("SummaryBox", card.transform, new Color(0.08f, 0.11f, 0.18f, 0.95f), preferredHeight: 170f);
            Text summaryText = CreateStretchedText(
                "SquadPrepSummaryText",
                summaryBox.transform,
                font,
                "Đang tải thông tin màn chơi...",
                22,
                FontStyle.Normal,
                ColTextPrimary,
                TextAnchor.MiddleLeft,
                paddingX: 24f,
                paddingY: 16f);
            refs.SquadPrepSummaryText = summaryText;

            // Row 3: 5 Class Cards (Sword, Axe, Lance, Archer, Shield)
            CreateText("ClassSectionTitle", card.transform, font, "CHỌN / XÓA BINH CHỦNG VÀO SLOT", 22, FontStyle.Bold, ColGold, TextAnchor.MiddleLeft, preferredHeight: 34f);

            GameObject classRow = CreateContainer("ClassPickerRow", card.transform, preferredHeight: 280f);
            AddHorizontalLayout(classRow, spacing: 14f);

            (string id, string title, string role)[] classes =
            {
                ("Sword", "KIẾM SĨ\n(Sword)", "Khắc Rìu (+25%)\nS1: Hồi máu | S2: +35% ATK đánh ngay"),
                ("Axe", "RÌU CHIẾN\n(Axe)", "Khắc Thương (+25%)\nS1: Hồi máu | S2: Chém quay 6 ô"),
                ("Lance", "THƯƠNG BINH\n(Lance)", "Khắc Kiếm (+25%)\nS1: Hồi máu | S2: Đâm xuyên 2 ô"),
                ("Archer", "CUNG THỦ\n(Archer)", "Tầm 2–3 ô (miễn phản)\nS1: Hồi máu | S2: Bắn & nhảy lùi 2 ô"),
                ("Shield", "HIỆP SĨ KHIÊN\n(Shield)", "Giữ tuyến DEF cao\nS1: Hồi máu | S2: Miễn 0 ST 1 ô (1 lượt)")
            };

            for (int i = 0; i < classes.Length; i++)
            {
                (string classId, string title, string role) info = classes[i];
                GameObject col = CreatePanelBox($"ClassCard_{info.classId}", classRow.transform, new Color(0.15f, 0.20f, 0.30f, 0.96f), preferredHeight: 264f);
                AddVerticalLayout(col, spacing: 10f, padding: new RectOffset(14, 14, 16, 16));

                CreateText("ClassTitle", col.transform, font, info.title, 22, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 58f);
                CreateText("ClassRole", col.transform, font, info.role, 17, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleCenter, preferredHeight: 54f);

                Button btnAdd = CreateButton($"BtnAdd_{info.classId}", col.transform, font, $"+ Thêm {info.classId}", ColBtnPrimary, 19, preferredHeight: 48f);
                BindString(btnAdd, hud.TriggerAddSquadUnit, info.classId);

                Button btnRemove = CreateButton($"BtnRemove_{info.classId}", col.transform, font, $"- Bỏ {info.classId}", ColBtnDanger, 18, preferredHeight: 44f);
                BindString(btnRemove, hud.TriggerRemoveSquadUnit, info.classId);
            }

            // Row 4: Footer Actions
            GameObject footerRow = CreateContainer("SquadFooterRow", card.transform, preferredHeight: 72f);
            AddHorizontalLayout(footerRow, spacing: 14f);

            Button btnBack = CreateButton("BtnBackToMenu", footerRow.transform, font, "Về Menu Chính", ColBtnNeutral, 21, preferredHeight: 64f);
            BindVoid(btnBack, hud.TriggerBackToMenu);

            Button btnRemoveLast = CreateButton("BtnRemoveLastSlot", footerRow.transform, font, "Xóa slot cuối", ColBtnAmber, 21, preferredHeight: 64f);
            BindVoid(btnRemoveLast, hud.TriggerRemoveLastSquadUnit);

            Button btnClear = CreateButton("BtnClearSquad", footerRow.transform, font, "Xóa tất cả slot", ColBtnDanger, 21, preferredHeight: 64f);
            BindVoid(btnClear, hud.TriggerClearSquad);

            Button btnStart = CreateButton("BtnStartBattle", footerRow.transform, font, "BẮT ĐẦU TRẬN ĐẤU", ColBtnPrimary, 24, preferredHeight: 64f);
            BindVoid(btnStart, hud.TriggerStartBattleCurrentSquad);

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
            topBar.GetComponent<Image>().color = ColHudBar;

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

            refs.TurnHeaderText = CreateText("TurnHeaderText", infoCol.transform, font, "Vòng 1 — Lượt Người chơi", 26, FontStyle.Bold, ColGold, TextAnchor.MiddleLeft, preferredHeight: 36f);
            refs.ObjectiveText = CreateText("ObjectiveText", infoCol.transform, font, "Mục tiêu: Tiêu diệt toàn bộ địch", 19, FontStyle.Normal, ColTextPrimary, TextAnchor.MiddleLeft, preferredHeight: 28f);

            Button btnSave = CreateFixedWidthButton("BtnSave", topBar.transform, font, "Lưu [F5]", ColBtnSteel, 18, width: 124f);
            BindVoid(btnSave, hud.TriggerSave);

            Button btnLoad = CreateFixedWidthButton("BtnLoad", topBar.transform, font, "Nạp [F9]", ColBtnSteel, 18, width: 124f);
            BindVoid(btnLoad, hud.TriggerLoad);

            Button btnMute = CreateFixedWidthButton("BtnMuteAudio", topBar.transform, font, "Tắt/Bật Loa", ColBtnNeutral, 18, width: 148f);
            BindVoid(btnMute, hud.TriggerToggleAllAudioMute);

            Button btnHelp = CreateFixedWidthButton("BtnHelp", topBar.transform, font, "Trợ giúp [H]", ColBtnNeutral, 18, width: 152f);
            BindVoid(btnHelp, hud.ToggleHelpReference);

            Button btnPause = CreateFixedWidthButton("BtnPause", topBar.transform, font, "Tạm dừng [Esc]", ColBtnDanger, 18, width: 176f);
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
            bottomBar.GetComponent<Image>().color = ColHudBar;

            HorizontalLayoutGroup botLayout = bottomBar.AddComponent<HorizontalLayoutGroup>();
            botLayout.spacing = 12f;
            botLayout.padding = new RectOffset(24, 24, 14, 14);
            botLayout.childAlignment = TextAnchor.MiddleLeft;
            botLayout.childControlWidth = true;
            botLayout.childControlHeight = true;
            botLayout.childForceExpandWidth = false;
            botLayout.childForceExpandHeight = true;

            GameObject unitInfoBox = CreatePanelBox("SelectedUnitBox", bottomBar.transform, new Color(0.12f, 0.16f, 0.24f, 0.94f), preferredHeight: 104f);
            unitInfoBox.GetComponent<LayoutElement>().flexibleWidth = 1f;
            refs.SelectedUnitText = CreateStretchedText(
                "SelectedUnitText",
                unitInfoBox.transform,
                font,
                "Chưa chọn đơn vị (Nhấp quân đồng minh hoặc nhấn Tab)",
                20,
                FontStyle.Normal,
                ColTextPrimary,
                TextAnchor.MiddleLeft,
                paddingX: 18f,
                paddingY: 8f);

            Button btnCycle = CreateFixedWidthButton("BtnCycleUnit", bottomBar.transform, font, "Đổi quân\n[Tab]", ColBtnNeutral, 18, width: 132f);
            BindVoid(btnCycle, hud.TriggerCycleNextUnit);

            Button btnSkill1 = CreateFixedWidthButton("BtnSkill1", bottomBar.transform, font, "Kỹ năng 1 [1]\n(Trống)", ColBtnAmber, 17, width: 158f);
            BindInt(btnSkill1, hud.TriggerSkillSlot, 0);
            refs.Skill1Button = btnSkill1;

            Button btnSkill2 = CreateFixedWidthButton("BtnSkill2", bottomBar.transform, font, "Kỹ năng 2 [2]\n(Trống)", ColBtnAmber, 17, width: 158f);
            BindInt(btnSkill2, hud.TriggerSkillSlot, 1);
            refs.Skill2Button = btnSkill2;

            Button btnTactical1 = CreateFixedWidthButton("BtnTacticalSkill1", bottomBar.transform, font, "[3] Pháo Bắn Đá\n(Sẵn sàng)", ColBtnSteel, 16, width: 162f);
            BindInt(btnTactical1, hud.TriggerTacticalSkillSlot, 0);
            refs.TacticalSkill1Button = btnTactical1;

            Button btnTactical2 = CreateFixedWidthButton("BtnTacticalSkill2", bottomBar.transform, font, "[4] Mưa Tên Lửa\n(Sẵn sàng)", ColBtnDanger, 16, width: 162f);
            BindInt(btnTactical2, hud.TriggerTacticalSkillSlot, 1);
            refs.TacticalSkill2Button = btnTactical2;

            Button btnWait = CreateFixedWidthButton("BtnWait", bottomBar.transform, font, "Chờ lượt\n[Space]", ColBtnSteel, 17, width: 120f);
            BindVoid(btnWait, hud.TriggerWait);

            Button btnEndTurn = CreateFixedWidthButton("BtnEndTurn", bottomBar.transform, font, "KẾT THÚC LƯỢT\n[Enter]", ColBtnPrimary, 18, width: 186f);
            BindVoid(btnEndTurn, hud.TriggerEndTurn);
            refs.EndTurnButton = btnEndTurn;

            panel.SetActive(false);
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
            rt.sizeDelta = new Vector2(460f, 138f);

            Image bg = panel.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.12f, 0.20f, 0.94f);
            bg.raycastTarget = false;

            Text txt = CreateStretchedText(
                "CombatPreviewText",
                panel.transform,
                font,
                "Dự báo giao tranh...",
                20,
                FontStyle.Bold,
                ColGold,
                TextAnchor.MiddleLeft,
                paddingX: 18f,
                paddingY: 12f);
            txt.raycastTarget = false;

            refs.CombatPreviewPanel = panel;
            refs.CombatPreviewText = txt;
            panel.SetActive(false);
        }

        // =====================================================================
        // 5. PAUSE OVERLAY PANEL
        // =====================================================================
        private static void BuildPauseOverlayPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("PauseOverlayPanel", canvasRoot, ColBackdropDim, raycastTarget: true);
            refs.PauseOverlayPanel = panel;

            GameObject card = CreateCenteredCard("PauseCard", panel.transform, new Vector2(560f, 680f), ColCard);
            AddVerticalLayout(card, spacing: 14f, padding: new RectOffset(44, 44, 34, 34));

            CreateText("PauseTitle", card.transform, font, "TẠM DỪNG TRẬN ĐẤU", 34, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 54f);

            Button btnResume = CreateButton("BtnResume", card.transform, font, "Tiếp tục trận đấu", ColBtnPrimary, 22, preferredHeight: 58f);
            BindVoid(btnResume, hud.TriggerResume);

            Button btnSave = CreateButton("BtnPauseSave", card.transform, font, "Lưu trận đấu", ColBtnSteel, 21, preferredHeight: 54f);
            BindVoid(btnSave, hud.TriggerSave);

            Button btnLoad = CreateButton("BtnPauseLoad", card.transform, font, "Nạp trận đã lưu", ColBtnSteel, 21, preferredHeight: 54f);
            BindVoid(btnLoad, hud.TriggerLoad);

            Button btnRestart = CreateButton("BtnPauseRestart", card.transform, font, "Chơi lại màn này (Clean Replay)", ColBtnAmber, 21, preferredHeight: 54f);
            BindVoid(btnRestart, hud.TriggerRestart);

            GameObject audioRow = CreateContainer("AudioMuteRow", card.transform, preferredHeight: 54f);
            AddHorizontalLayout(audioRow, spacing: 12f);
            Button btnBgm = CreateButton("BtnToggleBgmMute", audioRow.transform, font, "Tắt/Bật BGM", ColBtnNeutral, 19, preferredHeight: 52f);
            BindVoid(btnBgm, hud.TriggerToggleBgmMute);
            Button btnSfx = CreateButton("BtnToggleSfxMute", audioRow.transform, font, "Tắt/Bật SFX", ColBtnNeutral, 19, preferredHeight: 52f);
            BindVoid(btnSfx, hud.TriggerToggleSfxMute);

            Button btnHelp = CreateButton("BtnPauseHelp", card.transform, font, "Hướng dẫn & Phím tắt [H]", ColBtnNeutral, 20, preferredHeight: 52f);
            BindVoid(btnHelp, hud.ToggleHelpReference);

            Button btnMenu = CreateButton("BtnPauseMainMenu", card.transform, font, "Về Menu Chính", ColBtnDanger, 21, preferredHeight: 54f);
            BindVoid(btnMenu, hud.TriggerBackToMenu);

            panel.SetActive(false);
        }

        // =====================================================================
        // 6. RESULT OVERLAY PANEL
        // =====================================================================
        private static void BuildResultOverlayPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("ResultOverlayPanel", canvasRoot, ColBackdropDim, raycastTarget: true);
            refs.ResultOverlayPanel = panel;

            GameObject card = CreateCenteredCard("ResultCard", panel.transform, new Vector2(760f, 680f), ColCard);
            AddVerticalLayout(card, spacing: 18f, padding: new RectOffset(44, 44, 36, 36));

            CreateText("ResultTitle", card.transform, font, "KẾT QUẢ TRẬN ĐẤU", 36, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 54f);

            GameObject summaryBox = CreatePanelBox("ResultSummaryBox", card.transform, new Color(0.08f, 0.11f, 0.18f, 0.95f), preferredHeight: 330f);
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

            Button btnNext = CreateButton("BtnNextLevel", card.transform, font, "Màn tiếp theo", ColBtnPrimary, 23, preferredHeight: 58f);
            BindVoid(btnNext, hud.TriggerNextLevel);
            refs.NextLevelButton = btnNext;

            GameObject row = CreateContainer("ResultFooterRow", card.transform, preferredHeight: 60f);
            AddHorizontalLayout(row, spacing: 12f);

            Button btnReplay = CreateButton("BtnReplay", row.transform, font, "Chơi lại màn này", ColBtnAmber, 20, preferredHeight: 58f);
            BindVoid(btnReplay, hud.TriggerRestart);

            Button btnHighScores = CreateButton("BtnResultHighScores", row.transform, font, "Bảng Xếp Hạng", ColBtnSteel, 20, preferredHeight: 58f);
            BindVoid(btnHighScores, hud.TriggerHighScores);

            Button btnMenu = CreateButton("BtnResultMainMenu", row.transform, font, "Về Menu Chính", ColBtnNeutral, 20, preferredHeight: 58f);
            BindVoid(btnMenu, hud.TriggerBackToMenu);

            panel.SetActive(false);
        }

        // =====================================================================
        // 7. HIGH SCORES PANEL
        // =====================================================================
        private static void BuildHighScoresPanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("HighScoresPanel", canvasRoot, ColBackdropFull, raycastTarget: true);
            refs.HighScoresPanel = panel;

            GameObject card = CreateCenteredCard("HighScoresCard", panel.transform, new Vector2(960f, 760f), ColCard);
            AddVerticalLayout(card, spacing: 18f, padding: new RectOffset(44, 44, 36, 36));

            CreateText("HighScoresTitle", card.transform, font, "BẢNG XẾP HẠNG CHIẾN DỊCH (TOP 10)", 34, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 54f);

            GameObject listBox = CreatePanelBox("HighScoresListBox", card.transform, new Color(0.08f, 0.11f, 0.18f, 0.95f), preferredHeight: 500f);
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

            Button btnReset = CreateButton("BtnResetHighScores", footer.transform, font, "Đặt lại Bảng Xếp Hạng", ColBtnDanger, 21, preferredHeight: 60f);
            BindVoid(btnReset, hud.TriggerResetHighScores);

            Button btnBack = CreateButton("BtnHighScoresBack", footer.transform, font, "Về Menu Chính", ColBtnPrimary, 21, preferredHeight: 60f);
            BindVoid(btnBack, hud.TriggerBackToMenu);

            panel.SetActive(false);
        }

        // =====================================================================
        // 8. HELP REFERENCE PANEL (Topmost Modal)
        // =====================================================================
        private static void BuildHelpReferencePanel(Transform canvasRoot, Font font, HudView hud, WiredUiRefs refs)
        {
            GameObject panel = CreateFullScreenPanel("HelpReferencePanel", canvasRoot, ColBackdropDim, raycastTarget: true);
            refs.HelpReferencePanel = panel;

            GameObject card = CreateCenteredCard("HelpCard", panel.transform, new Vector2(1040f, 760f), ColCard);
            AddVerticalLayout(card, spacing: 16f, padding: new RectOffset(40, 40, 32, 32));

            CreateText("HelpTitle", card.transform, font, "HƯỚNG DẪN CHIẾN THUẬT & PHÍM TẮT", 32, FontStyle.Bold, ColGold, TextAnchor.MiddleCenter, preferredHeight: 50f);

            string helpContent =
                "1. TAM GIÁC VŨ KHÍ & XẾP ĐỘI HÌNH ĐẦU TRẬN (2 HÀNG ĐẦU):\n" +
                "   • Kiếm (Sword) > Rìu (Axe) > Thương (Lance) > Kiếm (+25% khắc / -20% bị khắc).\n" +
                "   • Đầu trận: Tự do xếp quân phe ta trong 2 hàng đầu (vùng sáng xanh ngọc) rồi nhấn BẮT ĐẦU TRẬN [Enter].\n\n" +
                "2. KỸ NĂNG ĐƠN VỊ (S1 CHUNG + S2 RIÊNG — KHÔNG BERSERKER, KHÔNG TIỀN TỆ):\n" +
                "   • Skill 1 [1] (Mọi lớp): Hồi máu (Heal), CHỈ DÙNG TỐI ĐA 1 LẦN MỖI TRẬN.\n" +
                "   • Skill 2 [2]: Kiếm (+35% ATK đánh ngay trong lượt, không mất lượt hành động) | Rìu (Chém quay 6 ô)\n" +
                "     Thương (Đâm xuyên 2 ô, bị Obstacle chặn) | Khiên (Miễn 100% sát thương 1 ô xung quanh trong 1 lượt)\n" +
                "     Cung (Bắn mục tiêu & nhảy lùi tối đa 2 ô ngược hướng, dừng trước Obstacle/biên/quân khác).\n\n" +
                "3. 2 KỸ NĂNG CHIẾN THUẬT CỦA NGƯỜI CHƠI (KHÔNG THAY ĐỔI ĐỊA HÌNH):\n" +
                "   • [3] Pháo Bắn Đá (CD 5, tầm 6): Oanh tạc sát thương diện rộng 1 vòng mạnh lên cụm địch.\n" +
                "   • [4] Mưa Tên Lửa (CD 4, tầm 7): Mưa tên tầm xa gây sát thương diện rộng 1 vòng lên quân địch.\n\n" +
                "4. ĐIỀU KHIỂN & PHÍM TẮT WINDOWS:\n" +
                "   • Chuột trái: Chọn quân / Di chuyển / Tấn công / Dùng kỹ năng | Chuột phải: Hủy chọn.\n" +
                "   • Tab: Đổi quân | 1/2: Kỹ năng đơn vị | 3/4: Kỹ năng chiến thuật | Space/E: Chờ | Enter: Bắt đầu / Hết lượt.\n" +
                "   • WASD/Mũi tên: Camera | Cuộn chuột: Zoom | F5/F9: Lưu/Nạp | Esc: Tạm dừng.";

            GameObject bodyBox = CreatePanelBox("HelpBodyBox", card.transform, new Color(0.08f, 0.11f, 0.18f, 0.95f), preferredHeight: 530f);
            CreateStretchedText(
                "HelpBodyText",
                bodyBox.transform,
                font,
                helpContent,
                20,
                FontStyle.Normal,
                ColTextPrimary,
                TextAnchor.UpperLeft,
                paddingX: 26f,
                paddingY: 20f);

            Button btnClose = CreateButton("BtnCloseHelp", card.transform, font, "Đóng hướng dẫn [H]", ColBtnPrimary, 22, preferredHeight: 58f);
            BindVoid(btnClose, hud.ToggleHelpReference);

            panel.SetActive(false);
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
            rt.sizeDelta = new Vector2(820f, 64f);

            Image bg = panel.GetComponent<Image>();
            bg.color = new Color(0.07f, 0.10f, 0.16f, 0.94f);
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
            SetObjectProperty(so, "_combatPreviewText", refs.CombatPreviewText);
            SetObjectProperty(so, "_resultSummaryText", refs.ResultSummaryText);
            SetObjectProperty(so, "_highScoresText", refs.HighScoresText);
            SetObjectProperty(so, "_squadPrepSummaryText", refs.SquadPrepSummaryText);
            SetObjectProperty(so, "_notificationText", refs.NotificationText);

            SetObjectProperty(so, "_continueButton", refs.ContinueButton);
            SetObjectProperty(so, "_nextLevelButton", refs.NextLevelButton);
            SetObjectProperty(so, "_skill1Button", refs.Skill1Button);
            SetObjectProperty(so, "_skill2Button", refs.Skill2Button);
            SetObjectProperty(so, "_tacticalSkill1Button", refs.TacticalSkill1Button);
            SetObjectProperty(so, "_tacticalSkill2Button", refs.TacticalSkill2Button);
            SetObjectProperty(so, "_endTurnButton", refs.EndTurnButton);

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hudView);
        }

        private static void WireGameBootstrap(
            GameBootstrap bootstrap,
            BattleController battleController,
            UnityInputAdapter inputAdapter,
            BattleView battleView,
            HudView hudView,
            AudioController audioController,
            Camera mainCamera)
        {
            var so = new SerializedObject(bootstrap);
            SetObjectProperty(so, "_battleController", battleController);
            SetObjectProperty(so, "_inputAdapter", inputAdapter);
            SetObjectProperty(so, "_battleView", battleView);
            SetObjectProperty(so, "_hudView", hudView);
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

        private static GameObject CreateFullScreenPanel(string name, Transform parent, Color bgColor, bool raycastTarget)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, worldPositionStays: false);
            StretchFull(go.GetComponent<RectTransform>());
            Image img = go.GetComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = raycastTarget;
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
            go.GetComponent<Image>().color = bgColor;
            return go;
        }

        private static GameObject CreatePanelBox(string name, Transform parent, Color bgColor, float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);
            go.GetComponent<Image>().color = bgColor;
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
            Color bgColor,
            int fontSize,
            float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);

            ConfigureButtonVisuals(go, font, label, bgColor, fontSize);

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
            Color bgColor,
            int fontSize,
            float width)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);

            ConfigureButtonVisuals(go, font, label, bgColor, fontSize);

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;

            return go.GetComponent<Button>();
        }

        private static void ConfigureButtonVisuals(GameObject go, Font font, string label, Color bgColor, int fontSize)
        {
            Image img = go.GetComponent<Image>();
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            cb.disabledColor = new Color(0.45f, 0.45f, 0.48f, 0.65f);
            btn.colors = cb;

            Text txt = CreateStretchedText(
                "Label",
                go.transform,
                font,
                label,
                fontSize,
                FontStyle.Bold,
                ColTextPrimary,
                TextAnchor.MiddleCenter,
                paddingX: 8f,
                paddingY: 4f);
            txt.raycastTarget = false;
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
