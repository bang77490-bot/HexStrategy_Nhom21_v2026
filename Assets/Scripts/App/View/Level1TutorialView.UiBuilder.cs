using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HexStrategy.App.View
{
    public sealed partial class Level1TutorialView
    {
        private void ApplyProceduralSprites()
        {
            if (_handPointerImage != null && _handPointerImage.sprite == null)
            {
                _handPointerImage.sprite = ResolveHandPointerSprite();
                _handPointerImage.preserveAspect = true;
                _handPointerImage.color = Color.white;
            }

            if (_targetFocusRingImage != null && _targetFocusRingImage.sprite == null)
            {
                _targetFocusRingImage.sprite = ResolveFocusRingSprite();
                _targetFocusRingImage.preserveAspect = true;
                _targetFocusRingImage.color = ColGoldAccent;
            }

            if (_targetFocusBoxImage != null && _targetFocusBoxImage.sprite == null)
            {
                _targetFocusBoxImage.sprite = ResolveUiSprite(UiSpriteKind.SelectionFrame);
                _targetFocusBoxImage.type = Image.Type.Sliced;
                _targetFocusBoxImage.color = ColGoldAccent;
            }
        }

        private void EnsureUiConstructedAndBound()
        {
            if (_overlayRoot == null)
            {
                Transform canvasRoot = _hudView != null ? _hudView.UiCanvasRoot : null;
                if (canvasRoot == null)
                {
                    Canvas canvas = FindAnyObjectByType<Canvas>();
                    canvasRoot = canvas != null ? canvas.transform : null;
                }

                if (canvasRoot != null)
                {
                    Transform existing = canvasRoot.Find("Level1TutorialOverlay");
                    if (existing != null)
                    {
                        BindFromExistingOverlay(existing.gameObject);
                    }
                    else
                    {
                        BuildRuntimeOverlay(canvasRoot);
                    }
                }
            }

            BindUiButtons();
        }

        private static void EnsureOverlayCanvasSorting(GameObject overlayRoot)
        {
            if (overlayRoot == null)
            {
                return;
            }

            Canvas overlayCanvas = overlayRoot.GetComponent<Canvas>();
            if (overlayCanvas == null)
            {
                overlayCanvas = overlayRoot.AddComponent<Canvas>();
            }
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = TutorialOverlaySortOrder;
            if (overlayRoot.GetComponent<GraphicRaycaster>() == null)
            {
                overlayRoot.AddComponent<GraphicRaycaster>();
            }
        }

        private Image EnsureDimScrimChild(Transform overlayTransform)
        {
            Transform existing = overlayTransform.Find("TutorialDimScrim");
            if (existing != null)
            {
                Image existingImg = existing.GetComponent<Image>();
                if (existingImg != null)
                {
                    existingImg.raycastTarget = false;
                    existing.SetSiblingIndex(0);
                    return existingImg;
                }
            }

            var scrimGo = new GameObject("TutorialDimScrim", typeof(RectTransform), typeof(Image));
            scrimGo.transform.SetParent(overlayTransform, worldPositionStays: false);
            scrimGo.transform.SetSiblingIndex(0);
            RectTransform srt = scrimGo.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            Image img = scrimGo.GetComponent<Image>();
            img.color = ColDimScrimInfo;
            img.raycastTarget = false;
            return img;
        }

        private static void EnsureOpaqueCardBacking(Transform cardTransform)
        {
            if (cardTransform == null)
            {
                return;
            }

            Image cardBg = cardTransform.GetComponent<Image>();
            if (cardBg != null)
            {
                cardBg.color = ColCardBg;
            }

            Transform existing = cardTransform.Find("CardOpaqueBacking");
            if (existing != null)
            {
                existing.SetSiblingIndex(0);
                Image backingImg = existing.GetComponent<Image>();
                if (backingImg != null)
                {
                    backingImg.color = ColCardOpaqueBacking;
                    backingImg.raycastTarget = false;
                }

                return;
            }

            var backingGo = new GameObject("CardOpaqueBacking", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            backingGo.transform.SetParent(cardTransform, worldPositionStays: false);
            backingGo.transform.SetSiblingIndex(0);
            backingGo.GetComponent<LayoutElement>().ignoreLayout = true;

            RectTransform brt = backingGo.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(4f, 4f);
            brt.offsetMax = new Vector2(-4f, -4f);

            Image img = backingGo.GetComponent<Image>();
            img.color = ColCardOpaqueBacking;
            img.raycastTarget = false;
        }

        private void BindFromExistingOverlay(GameObject root)
        {
            _overlayRoot = root;
            EnsureOverlayCanvasSorting(root);
            if (_dimScrimImage == null)
            {
                _dimScrimImage = EnsureDimScrimChild(root.transform);
            }

            Transform card = root.transform.Find("TutorialCard");
            if (card != null)
            {
                EnsureOpaqueCardBacking(card);
                _tutorialCardRect = card.GetComponent<RectTransform>();
                _tutorialCardButton = card.GetComponent<Button>();
                _stepBadgeText = FindText(card, "HeaderRow/StepBadgeText");
                _skipButton = FindButton(card, "HeaderRow/BtnSkipTutorial");
                _titleText = FindText(card, "TitleText");
                _bodyText = FindText(card, "BodyText");
                _hintText = FindText(card, "FooterRow/HintText");
                _nextStepButton = FindButton(card, "FooterRow/BtnNextStep");
                _nextStepButtonText = _nextStepButton != null ? _nextStepButton.GetComponentInChildren<Text>() : null;

                ApplySafeTextWrapping(_stepBadgeText);
                ApplySafeTextWrapping(_titleText);
                ApplySafeTextWrapping(_bodyText);
                ApplySafeTextWrapping(_hintText);
                if (_bodyText != null)
                {
                    LayoutElement bodyLe = _bodyText.GetComponent<LayoutElement>();
                    if (bodyLe != null)
                    {
                        bodyLe.minHeight = 44f;
                        bodyLe.flexibleHeight = 1f;
                    }
                }
            }

            Transform handTf = root.transform.Find("HandPointer");
            if (handTf != null)
            {
                _handPointerRect = handTf.GetComponent<RectTransform>();
                _handPointerImage = handTf.GetComponent<Image>();
            }

            Transform ringTf = root.transform.Find("TargetFocusRing");
            if (ringTf != null)
            {
                _targetFocusRingRect = ringTf.GetComponent<RectTransform>();
                _targetFocusRingImage = ringTf.GetComponent<Image>();
            }

            Transform boxTf = root.transform.Find("TargetFocusBox");
            if (boxTf != null)
            {
                _targetFocusBoxRect = boxTf.GetComponent<RectTransform>();
                _targetFocusBoxImage = boxTf.GetComponent<Image>();
            }
        }

        private static void ApplySafeTextWrapping(Text txt)
        {
            if (txt != null)
            {
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                txt.verticalOverflow = VerticalWrapMode.Truncate;
            }
        }

        private void BuildRuntimeOverlay(Transform canvasRoot)
        {
            Font font = _hudView != null
                ? _hudView.ResolveSharedUiFont()
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Non-blocking full-screen container rendered on top via nested Canvas (sortingOrder 50)
            var root = new GameObject("Level1TutorialOverlay", typeof(RectTransform));
            root.transform.SetParent(canvasRoot, worldPositionStays: false);
            Transform helpPanel = canvasRoot.Find("HelpReferencePanel");
            if (helpPanel != null)
            {
                root.transform.SetSiblingIndex(helpPanel.GetSiblingIndex());
            }

            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            _overlayRoot = root;
            EnsureOverlayCanvasSorting(root);

            // 0. Non-blocking Dim Scrim so tutorial targets and card stand out crisply
            _dimScrimImage = EnsureDimScrimChild(root.transform);

            // 1. World Hex Focus Ring (non-blocking)
            var ringGo = new GameObject("TargetFocusRing", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(root.transform, worldPositionStays: false);
            _targetFocusRingRect = ConfigureCenterAnchoredRect(ringGo, new Vector2(140f, 140f));
            _targetFocusRingImage = ringGo.GetComponent<Image>();
            _targetFocusRingImage.sprite = ResolveFocusRingSprite();
            _targetFocusRingImage.color = ColGoldAccent;
            _targetFocusRingImage.preserveAspect = true;
            _targetFocusRingImage.raycastTarget = false;

            // 2. UI Button Group Focus Box (non-blocking)
            var boxGo = new GameObject("TargetFocusBox", typeof(RectTransform), typeof(Image));
            boxGo.transform.SetParent(root.transform, worldPositionStays: false);
            _targetFocusBoxRect = ConfigureCenterAnchoredRect(boxGo, new Vector2(360f, 110f));
            _targetFocusBoxImage = boxGo.GetComponent<Image>();
            _targetFocusBoxImage.sprite = ResolveUiSprite(UiSpriteKind.SelectionFrame);
            _targetFocusBoxImage.type = Image.Type.Sliced;
            _targetFocusBoxImage.color = ColGoldAccent;
            _targetFocusBoxImage.raycastTarget = false;

            // 3. Medieval Tutorial Card (clickable to advance, solid opaque backing prevents background bleed-through)
            var cardGo = new GameObject("TutorialCard", typeof(RectTransform), typeof(Image), typeof(Button), typeof(VerticalLayoutGroup));
            cardGo.transform.SetParent(root.transform, worldPositionStays: false);
            _tutorialCardRect = ConfigureCenterAnchoredRect(cardGo, new Vector2(CardWidth, 256f));

            Image cardBg = cardGo.GetComponent<Image>();
            cardBg.sprite = ResolveUiSprite(UiSpriteKind.PanelCard);
            cardBg.type = Image.Type.Sliced;
            cardBg.color = ColCardBg;

            _tutorialCardButton = cardGo.GetComponent<Button>();
            _tutorialCardButton.transition = Selectable.Transition.None;

            VerticalLayoutGroup cardVlg = cardGo.GetComponent<VerticalLayoutGroup>();
            cardVlg.spacing = 8f;
            cardVlg.padding = new RectOffset(24, 24, 16, 16);
            cardVlg.childAlignment = TextAnchor.UpperLeft;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            EnsureOpaqueCardBacking(cardGo.transform);

            // Outer golden border overlay inside card
            var cardBorderGo = new GameObject("CardGoldBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            cardBorderGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            cardBorderGo.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform borderRt = cardBorderGo.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            Image borderImg = cardBorderGo.GetComponent<Image>();
            borderImg.sprite = ResolveUiSprite(UiSpriteKind.SelectionFrame);
            borderImg.type = Image.Type.Sliced;
            borderImg.color = ColGoldAccent;
            borderImg.raycastTarget = false;

            // Header Row (Badge + Skip)
            var headerRow = new GameObject("HeaderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            headerRow.transform.SetParent(cardGo.transform, worldPositionStays: false);
            LayoutElement headerLe = headerRow.GetComponent<LayoutElement>();
            headerLe.preferredHeight = 28f;
            headerLe.minHeight = 28f;
            HorizontalLayoutGroup headerHlg = headerRow.GetComponent<HorizontalLayoutGroup>();
            headerHlg.spacing = 10f;
            headerHlg.childAlignment = TextAnchor.MiddleLeft;
            headerHlg.childControlWidth = true;
            headerHlg.childControlHeight = true;
            headerHlg.childForceExpandWidth = false;
            headerHlg.childForceExpandHeight = true;

            _stepBadgeText = CreateCardText("StepBadgeText", headerRow.transform, font, "HƯỚNG DẪN MÀN 1", 14, FontStyle.Bold, ColBadgeText, TextAnchor.MiddleLeft, 26f);
            _stepBadgeText.GetComponent<LayoutElement>().flexibleWidth = 1f;

            _skipButton = CreateCompactButton("BtnSkipTutorial", headerRow.transform, font, "Bỏ qua", ColBtnSkip, 14, 92f, 28f, isPrimary: false, out _);

            // Title + Divider + Body
            _titleText = CreateCardText("TitleText", cardGo.transform, font, string.Empty, 22, FontStyle.Bold, ColGoldAccent, TextAnchor.MiddleLeft, 30f);

            LayoutElement titleLe = _titleText.GetComponent<LayoutElement>();
            if (titleLe != null)
            {
                titleLe.minHeight = 24f;
            }

            var dividerGo = new GameObject("HeaderDivider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            dividerGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            Image divImg = dividerGo.GetComponent<Image>();
            divImg.sprite = ResolveUiSprite(UiSpriteKind.DividerLine);
            divImg.type = Image.Type.Sliced;
            divImg.color = ColDivider;
            divImg.raycastTarget = false;
            LayoutElement divLe = dividerGo.GetComponent<LayoutElement>();
            divLe.preferredHeight = 8f;
            divLe.minHeight = 6f;

            _bodyText = CreateCardText("BodyText", cardGo.transform, font, string.Empty, 16, FontStyle.Normal, ColBodyText, TextAnchor.UpperLeft, 68f);
            _bodyText.lineSpacing = 1.22f;
            _bodyText.supportRichText = true;
            LayoutElement bodyLe = _bodyText.GetComponent<LayoutElement>();
            bodyLe.minHeight = 44f;
            bodyLe.preferredHeight = 92f;
            bodyLe.flexibleHeight = 1f;

            // Footer Row (Click Hint + Next Button)
            var footerRow = new GameObject("FooterRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            footerRow.transform.SetParent(cardGo.transform, worldPositionStays: false);
            LayoutElement footerLe = footerRow.GetComponent<LayoutElement>();
            footerLe.preferredHeight = 36f;
            footerLe.minHeight = 36f;
            HorizontalLayoutGroup footerHlg = footerRow.GetComponent<HorizontalLayoutGroup>();
            footerHlg.spacing = 12f;
            footerHlg.childAlignment = TextAnchor.MiddleLeft;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = false;
            footerHlg.childForceExpandHeight = true;

            _hintText = CreateCardText("HintText", footerRow.transform, font, "Nhấp màn hình để tiếp tục", 14, FontStyle.Italic, ColHintText, TextAnchor.MiddleLeft, 34f);
            _hintText.GetComponent<LayoutElement>().flexibleWidth = 1f;

            _nextStepButton = CreateCompactButton("BtnNextStep", footerRow.transform, font, "Tiếp theo ▸", ColBtnPrimary, 16, 148f, 36f, isPrimary: true, out _nextStepButtonText);

            // 4. Procedural Medieval Pointing Hand (always on top of card/rings, non-blocking)
            var handGo = new GameObject("HandPointer", typeof(RectTransform), typeof(Image));
            handGo.transform.SetParent(root.transform, worldPositionStays: false);
            _handPointerRect = ConfigureCenterAnchoredRect(handGo, new Vector2(HandSize, HandSize));
            _handPointerImage = handGo.GetComponent<Image>();
            _handPointerImage.sprite = ResolveHandPointerSprite();
            _handPointerImage.preserveAspect = true;
            _handPointerImage.color = Color.white;
            _handPointerImage.raycastTarget = false;

            root.SetActive(false);
        }

        private void BindUiButtons()
        {
            if (_uiListenersBound)
            {
                return;
            }

            if (_tutorialCardButton != null)
            {
                _tutorialCardButton.onClick.AddListener(HandleCardOrNextClicked);
            }

            if (_nextStepButton != null)
            {
                _nextStepButton.onClick.AddListener(HandleCardOrNextClicked);
            }

            if (_skipButton != null)
            {
                _skipButton.onClick.AddListener(HandleSkipClicked);
            }

            _uiListenersBound = true;
        }

        private void UnbindUiButtons()
        {
            if (!_uiListenersBound)
            {
                return;
            }

            if (_tutorialCardButton != null)
            {
                _tutorialCardButton.onClick.RemoveListener(HandleCardOrNextClicked);
            }

            if (_nextStepButton != null)
            {
                _nextStepButton.onClick.RemoveListener(HandleCardOrNextClicked);
            }

            if (_skipButton != null)
            {
                _skipButton.onClick.RemoveListener(HandleSkipClicked);
            }

            _uiListenersBound = false;
        }

        private Sprite ResolveHandPointerSprite()
        {
            if (_battleView != null)
            {
                return _battleView.GetTutorialHandPointerSprite();
            }

            if (_fallbackHexSprites == null)
            {
                _fallbackHexSprites = new ProceduralHexSpriteFactory();
            }

            return _fallbackHexSprites.GetTutorialHandPointerSprite();
        }

        private Sprite ResolveFocusRingSprite()
        {
            if (_battleView != null)
            {
                return _battleView.GetTutorialFocusRingSprite();
            }

            if (_fallbackHexSprites == null)
            {
                _fallbackHexSprites = new ProceduralHexSpriteFactory();
            }

            return _fallbackHexSprites.GetRingSprite();
        }

        private Sprite ResolveUiSprite(UiSpriteKind kind)
        {
            if (_hudView != null)
            {
                return _hudView.ResolveSharedUiSprite(kind);
            }

            if (_fallbackUiSprites == null)
            {
                _fallbackUiSprites = new ProceduralUiSpriteFactory();
            }

            return _fallbackUiSprites.GetSprite(kind);
        }

        private static HexCoord ComputePlayerUnitAnchor(BattleSession session)
        {
            IReadOnlyList<Unit> allies = session.GetAliveUnits(Faction.Player);
            if (allies.Count == 0)
            {
                return new HexCoord(0, 3);
            }

            int sumQ = 0;
            int sumR = 0;
            for (int i = 0; i < allies.Count; i++)
            {
                sumQ += allies[i].Position.Q;
                sumR += allies[i].Position.R;
            }

            return new HexCoord(
                Mathf.RoundToInt((float)sumQ / allies.Count),
                Mathf.RoundToInt((float)sumR / allies.Count));
        }

        private static Rect ClampRectInside(Rect rect, Rect container)
        {
            float x = Mathf.Clamp(rect.x, container.xMin, Mathf.Max(container.xMin, container.xMax - rect.width));
            float y = Mathf.Clamp(rect.y, container.yMin, Mathf.Max(container.yMin, container.yMax - rect.height));
            return new Rect(x, y, rect.width, rect.height);
        }

        private static Rect ExpandRect(Rect rect, float padding)
        {
            return Rect.MinMaxRect(
                rect.xMin - padding,
                rect.yMin - padding,
                rect.xMax + padding,
                rect.yMax + padding);
        }

        private static float ComputeOverlapArea(Rect a, Rect b)
        {
            float overlapX = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            if (overlapX <= 0f)
            {
                return 0f;
            }

            float overlapY = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return overlapY > 0f ? overlapX * overlapY : 0f;
        }

        private static RectTransform ConfigureCenterAnchoredRect(GameObject go, Vector2 size)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            return rt;
        }

        private static Text CreateCardText(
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
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            return txt;
        }

        private Button CreateCompactButton(
            string name,
            Transform parent,
            Font font,
            string label,
            Color bgColor,
            int fontSize,
            float width,
            float height,
            bool isPrimary,
            out Text labelText)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);

            Image img = go.GetComponent<Image>();
            img.sprite = ResolveUiSprite(isPrimary ? UiSpriteKind.ButtonPrimary : UiSpriteKind.ButtonStandard);
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = HudView.CreateMedievalButtonColorBlock();

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;
            le.preferredHeight = height;
            le.minHeight = height;

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(go.transform, worldPositionStays: false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(6f, 2f);
            trt.offsetMax = new Vector2(-6f, -2f);

            labelText = txtGo.GetComponent<Text>();
            labelText.font = font;
            labelText.text = label;
            labelText.fontSize = fontSize;
            labelText.fontStyle = FontStyle.Bold;
            labelText.color = ColBodyText;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.raycastTarget = false;
            HudView.ApplyMedievalButtonTextStyle(btn);

            return btn;
        }

        private static Text FindText(Transform parent, string path)
        {
            Transform tf = parent != null ? parent.Find(path) : null;
            return tf != null ? tf.GetComponent<Text>() : null;
        }

        private static Button FindButton(Transform parent, string path)
        {
            Transform tf = parent != null ? parent.Find(path) : null;
            return tf != null ? tf.GetComponent<Button>() : null;
        }

        private static bool WasLeftMousePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }

        private static bool TryGetPointerScreenPosition(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                screenPos = mouse.position.ReadValue();
                return true;
            }

            screenPos = Vector2.zero;
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            screenPos = UnityEngine.Input.mousePosition;
            return true;
#else
            screenPos = Vector2.zero;
            return false;
#endif
        }
    }
}
