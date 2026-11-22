using System;
using System.Collections.Generic;
using System.Text;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using UnityEngine;
using UnityEngine.UI;

namespace HexStrategy.App.View
{
    public sealed partial class HudView
    {
        private static readonly Color ColLevelLockedBg = new Color(0.20f, 0.18f, 0.17f, 0.92f);
        private static readonly Color ColLevelLockedText = new Color(0.62f, 0.57f, 0.52f, 0.92f);
        private readonly Dictionary<Button, string> _levelButtonDefaultLabels = new Dictionary<Button, string>();

        // =====================================================================
        // SQUAD PREP ENHANCEMENTS (RED LEVEL FRAME, ROSTER QUEUE, ENEMY PREVIEW)
        // =====================================================================
        private void EnsureSquadPrepEnhancements()
        {
            if (_squadPrepPanel == null)
            {
                return;
            }

            Transform card = _squadPrepPanel.transform.Find("SquadPrepCard");
            if (card == null)
            {
                return;
            }

            // 1. Auto-discover level buttons if not wired on Inspector
            if (_levelButtons == null || _levelButtons.Length == 0)
            {
                Transform levelRow = card.Find("LevelButtonsRow");
                if (levelRow != null)
                {
                    var found = new List<Button>(7);
                    for (int i = 0; i < levelRow.childCount; i++)
                    {
                        Button b = levelRow.GetChild(i).GetComponent<Button>();
                        if (b != null)
                        {
                            found.Add(b);
                        }
                    }

                    _levelButtons = found.ToArray();
                }
            }

            if (_startBattleButton == null)
            {
                Transform startBtnTf = card.Find("SquadFooterRow/BtnStartBattle");
                if (startBtnTf != null)
                {
                    _startBattleButton = startBtnTf.GetComponent<Button>();
                }
            }

            EnsureLevelButtonFrames();

            // 2. Auto-discover or build Enemy Preview Container alongside SummaryBox (backward-compatible with existing scenes)
            if (_enemyPreviewContainer == null)
            {
                Transform infoRow = card.Find("InfoAndEnemyRow");
                if (infoRow != null)
                {
                    Transform previewBox = infoRow.Find("EnemyPreviewBox");
                    if (previewBox != null)
                    {
                        Transform headerTf = previewBox.Find("EnemyPreviewHeader");
                        if (headerTf != null) _enemyPreviewHeaderText = headerTf.GetComponent<Text>();
                        _enemyPreviewContainer = previewBox.Find("EnemyPreviewList");
                    }
                }
                else
                {
                    Transform existingSummary = card.Find("SummaryBox");
                    if (existingSummary != null)
                    {
                        CreateRuntimeEnemyPreviewAlongsideSummary(card, existingSummary);
                    }
                }
            }

            // 3. Auto-discover or build Squad Roster Queue Bar
            if (_squadQueueContainer == null)
            {
                Transform queueBox = card.Find("SquadQueueBox");
                if (queueBox != null)
                {
                    Transform titleTf = queueBox.Find("SquadQueueTitle");
                    if (titleTf != null) _squadQueueTitleText = titleTf.GetComponent<Text>();
                    _squadQueueContainer = queueBox.Find("SquadQueueSlots");
                }
                else
                {
                    CreateRuntimeSquadQueueBar(card);
                }
            }

            // 4. Enforce non-overlapping SquadPrep layout & clean copy even on older saved scenes
            EnforceSquadPrepLayoutAndCopy(card, _balanceConfig);
        }

        private void HideLegacyMainMenuSubtitle()
        {
            if (_mainMenuPanel == null)
            {
                return;
            }

            Transform subtitle = _mainMenuPanel.transform.Find("MenuCard/SubtitleText");
            if (subtitle != null && subtitle.gameObject.activeSelf)
            {
                subtitle.gameObject.SetActive(false);
            }
        }

        private static void EnforceSquadPrepLayoutAndCopy(Transform card, BalanceConfig balanceConfig)
        {
            if (card == null)
            {
                return;
            }

            RectTransform cardRt = card.GetComponent<RectTransform>();
            if (cardRt != null)
            {
                Vector2 size = cardRt.sizeDelta;
                cardRt.sizeDelta = new Vector2(Mathf.Max(size.x, 1560f), Mathf.Max(size.y, 1000f));
            }

            VerticalLayoutGroup cardVlg = card.GetComponent<VerticalLayoutGroup>();
            if (cardVlg != null)
            {
                cardVlg.spacing = 10f;
                cardVlg.padding = new RectOffset(32, 32, 20, 22);
                cardVlg.childControlHeight = true;
                cardVlg.childForceExpandHeight = false;
            }

            Transform ruleNoteTf = card.Find("RuleNoteText");
            if (ruleNoteTf != null)
            {
                Text ruleNoteText = ruleNoteTf.GetComponent<Text>();
                if (ruleNoteText != null)
                {
                    ruleNoteText.text = "Chọn màn chơi (1–7), xem trước đội hình đối thủ và sắp xếp binh chủng vào các slot đội hình.";
                }
            }

            Transform classRow = card.Find("ClassPickerRow");
            if (classRow != null)
            {
                LayoutElement classRowLe = classRow.GetComponent<LayoutElement>() ?? classRow.gameObject.AddComponent<LayoutElement>();
                classRowLe.minHeight = 344f;
                classRowLe.preferredHeight = 344f;
                classRowLe.flexibleHeight = 0f;

                for (int i = 0; i < classRow.childCount; i++)
                {
                    Transform col = classRow.GetChild(i);
                    LayoutElement colLe = col.GetComponent<LayoutElement>() ?? col.gameObject.AddComponent<LayoutElement>();
                    colLe.minHeight = 340f;
                    colLe.preferredHeight = 340f;

                    Transform roleTf = col.Find("ClassRole");
                    if (roleTf != null)
                    {
                        Text roleTxt = roleTf.GetComponent<Text>();
                        if (roleTxt != null)
                        {
                            string dynamicRole = BuildSquadPrepClassRoleCopy(col.name, balanceConfig);
                            if (!string.IsNullOrEmpty(dynamicRole))
                            {
                                roleTxt.text = dynamicRole;
                            }
                        }
                    }
                }
            }

            Transform footerRow = card.Find("SquadFooterRow");
            if (footerRow != null)
            {
                LayoutElement footerLe = footerRow.GetComponent<LayoutElement>() ?? footerRow.gameObject.AddComponent<LayoutElement>();
                footerLe.minHeight = 62f;
                footerLe.preferredHeight = 62f;
                footerLe.flexibleHeight = 0f;

                Transform spacer = card.Find("FooterSpacer");
                if (spacer == null)
                {
                    var spacerGo = new GameObject("FooterSpacer", typeof(RectTransform), typeof(LayoutElement));
                    spacerGo.transform.SetParent(card, worldPositionStays: false);
                    spacer = spacerGo.transform;
                }

                LayoutElement spacerLe = spacer.GetComponent<LayoutElement>() ?? spacer.gameObject.AddComponent<LayoutElement>();
                spacerLe.minHeight = 16f;
                spacerLe.preferredHeight = 20f;
                spacerLe.flexibleHeight = 1f;

                footerRow.SetAsLastSibling();
                spacer.SetSiblingIndex(Mathf.Max(0, footerRow.GetSiblingIndex() - 1));
            }
        }

        private static string BuildSquadPrepClassRoleCopy(string cardObjectName, BalanceConfig balanceConfig)
        {
            switch (cardObjectName)
            {
                case "ClassCard_Sword":
                {
                    int mp = balanceConfig != null ? balanceConfig.GetUnitClassConfig(UnitClass.Sword).MovePoints : 3;
                    return $"Khắc Rìu (+25%) | {mp} MP\nS1: Hồi máu | S2: +35% ATK đánh ngay";
                }
                case "ClassCard_Axe":
                {
                    int mp = balanceConfig != null ? balanceConfig.GetUnitClassConfig(UnitClass.Axe).MovePoints : 2;
                    return $"Khắc Thương (+25%) | {mp} MP\nS1: Hồi máu | S2: Chém quay (+2 HP/địch)";
                }
                case "ClassCard_Lance":
                {
                    int mp = balanceConfig != null ? balanceConfig.GetUnitClassConfig(UnitClass.Lance).MovePoints : 3;
                    return $"Khắc Kiếm (+25%) | {mp} MP\nS1: Hồi máu | S2: Đâm xuyên 2 ô (-1 MP địch)";
                }
                case "ClassCard_Archer":
                {
                    int mp = balanceConfig != null ? balanceConfig.GetUnitClassConfig(UnitClass.Archer).MovePoints : 3;
                    return $"Tầm 2–3 ô (miễn phản) | {mp} MP\nS1: Hồi máu | S2: Bắn & nhảy lùi 2 ô";
                }
                case "ClassCard_Shield":
                {
                    int mp = balanceConfig != null ? balanceConfig.GetUnitClassConfig(UnitClass.Shield).MovePoints : 2;
                    return $"Giữ tuyến DEF cao | {mp} MP\nS1: Hồi máu | S2: Khiên đỡ 1 đòn (6 ô kề)";
                }
                default:
                    return null;
            }
        }

        private void EnsureLevelButtonFrames()
        {
            if (_levelButtons == null)
            {
                return;
            }

            Sprite borderSprite = ResolveBorderFrameSprite();
            for (int i = 0; i < _levelButtons.Length; i++)
            {
                Button btn = _levelButtons[i];
                if (btn == null)
                {
                    continue;
                }

                if (_levelSelectionBorders.TryGetValue(btn, out Image cached) && cached != null)
                {
                    if (cached.sprite == null)
                    {
                        cached.sprite = borderSprite;
                        cached.type = Image.Type.Sliced;
                    }

                    continue;
                }

                Transform existing = btn.transform.Find("SelectedBorder");
                Image borderImg;
                if (existing != null)
                {
                    borderImg = existing.GetComponent<Image>();
                }
                else
                {
                    var borderGo = new GameObject("SelectedBorder", typeof(RectTransform), typeof(Image));
                    borderGo.transform.SetParent(btn.transform, worldPositionStays: false);
                    RectTransform brt = borderGo.GetComponent<RectTransform>();
                    brt.anchorMin = Vector2.zero;
                    brt.anchorMax = Vector2.one;
                    brt.offsetMin = Vector2.zero;
                    brt.offsetMax = Vector2.zero;
                    borderImg = borderGo.GetComponent<Image>();
                }

                if (borderImg != null)
                {
                    borderImg.transform.SetAsLastSibling();
                    borderImg.sprite = borderSprite;
                    borderImg.type = Image.Type.Sliced;
                    borderImg.color = ColLevelSelectedBorder;
                    borderImg.raycastTarget = false;
                    borderImg.enabled = false;
                    _levelSelectionBorders[btn] = borderImg;
                }
            }
        }

        private void RefreshSelectedLevelHighlight(int selectedLevelIndex)
        {
            int unlockedMax = Mathf.Clamp(_prepUnlockedLevelIndex, CampaignProfile.MinLevelIndex, CampaignProfile.MaxLevelIndex);
            if (_levelButtons != null)
            {
                for (int i = 0; i < _levelButtons.Length; i++)
                {
                    Button btn = _levelButtons[i];
                    if (btn == null)
                    {
                        continue;
                    }

                    int levelNumber = i + 1;
                    bool isUnlocked = levelNumber <= unlockedMax;
                    bool isSelected = isUnlocked && levelNumber == selectedLevelIndex;

                    Text label = btn.GetComponentInChildren<Text>();
                    if (label != null)
                    {
                        if (!_levelButtonDefaultLabels.ContainsKey(btn))
                        {
                            _levelButtonDefaultLabels[btn] = label.text;
                        }

                        if (isUnlocked)
                        {
                            label.text = _levelButtonDefaultLabels[btn];
                            label.color = Color.white;
                        }
                        else
                        {
                            label.text = $"Màn {levelNumber}\n(Đã khóa)";
                            label.color = ColLevelLockedText;
                        }
                    }

                    btn.interactable = isUnlocked;

                    Image bg = btn.GetComponent<Image>();
                    if (bg != null)
                    {
                        bg.color = !isUnlocked
                            ? ColLevelLockedBg
                            : (isSelected ? ColLevelSelectedBg : ColLevelNormalBg);
                    }

                    if (_levelSelectionBorders.TryGetValue(btn, out Image border) && border != null)
                    {
                        border.enabled = isSelected;
                        border.color = ColLevelSelectedBorder;
                    }
                }
            }

            if (_startBattleButton != null)
            {
                bool canStart = _prepLevel != null && _prepLevel.LevelIndex <= unlockedMax;
                _startBattleButton.interactable = canStart;
            }
        }

        private void CreateRuntimeEnemyPreviewAlongsideSummary(Transform card, Transform existingSummary)
        {
            int summarySibling = existingSummary.GetSiblingIndex();
            var rowGo = new GameObject("InfoAndEnemyRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowGo.transform.SetParent(card, worldPositionStays: false);
            rowGo.transform.SetSiblingIndex(summarySibling);

            LayoutElement rowLe = rowGo.GetComponent<LayoutElement>();
            rowLe.preferredHeight = 148f;
            rowLe.minHeight = 140f;

            HorizontalLayoutGroup hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            existingSummary.SetParent(rowGo.transform, worldPositionStays: false);
            LayoutElement sumLe = existingSummary.GetComponent<LayoutElement>() ?? existingSummary.gameObject.AddComponent<LayoutElement>();
            sumLe.preferredHeight = 148f;
            sumLe.minHeight = 136f;
            sumLe.flexibleWidth = 1.25f;

            var enemyBox = new GameObject("EnemyPreviewBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            enemyBox.transform.SetParent(rowGo.transform, worldPositionStays: false);
            Image enemyBoxImg = enemyBox.GetComponent<Image>();
            ApplySlicedUiSprite(enemyBoxImg, ResolveUiSprite(UiSpriteKind.SubPanel));
            enemyBoxImg.color = new Color(0.42f, 0.20f, 0.18f, 0.96f);

            LayoutElement enemyLe = enemyBox.GetComponent<LayoutElement>();
            enemyLe.preferredHeight = 148f;
            enemyLe.minHeight = 136f;
            enemyLe.flexibleWidth = 1.0f;

            VerticalLayoutGroup vlg = enemyBox.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(14, 14, 10, 10);
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _enemyPreviewHeaderText = CreateRuntimeText(
                "EnemyPreviewHeader",
                enemyBox.transform,
                "ĐỘI HÌNH ĐỐI THỦ",
                17,
                FontStyle.Bold,
                new Color(1.0f, 0.62f, 0.44f, 1f),
                TextAnchor.MiddleLeft,
                preferredHeight: 24f);

            var listGo = new GameObject("EnemyPreviewList", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            listGo.transform.SetParent(enemyBox.transform, worldPositionStays: false);
            LayoutElement listLe = listGo.GetComponent<LayoutElement>();
            listLe.preferredHeight = 96f;
            listLe.flexibleHeight = 1f;

            HorizontalLayoutGroup listLayout = listGo.GetComponent<HorizontalLayoutGroup>();
            listLayout.spacing = 8f;
            listLayout.childAlignment = TextAnchor.MiddleLeft;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = false;
            listLayout.childForceExpandHeight = true;

            _enemyPreviewContainer = listGo.transform;
        }

        private void CreateRuntimeSquadQueueBar(Transform card)
        {
            Transform classSectionTitle = card.Find("ClassSectionTitle");
            int insertIndex = classSectionTitle != null ? classSectionTitle.GetSiblingIndex() : card.childCount - 2;

            var queueBox = new GameObject("SquadQueueBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            queueBox.transform.SetParent(card, worldPositionStays: false);
            queueBox.transform.SetSiblingIndex(Mathf.Clamp(insertIndex, 0, card.childCount - 1));
            Image queueBoxImg = queueBox.GetComponent<Image>();
            ApplySlicedUiSprite(queueBoxImg, ResolveUiSprite(UiSpriteKind.SubPanel));
            queueBoxImg.color = new Color(0.31f, 0.25f, 0.19f, 0.96f);

            LayoutElement qLe = queueBox.GetComponent<LayoutElement>();
            qLe.preferredHeight = 104f;
            qLe.minHeight = 96f;

            VerticalLayoutGroup vlg = queueBox.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.padding = new RectOffset(16, 16, 8, 8);
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _squadQueueTitleText = CreateRuntimeText(
                "SquadQueueTitle",
                queueBox.transform,
                "HÀNG CHỜ ĐỘI HÌNH ĐÃ CHỌN:",
                17,
                FontStyle.Bold,
                new Color(0.96f, 0.78f, 0.34f, 1f),
                TextAnchor.MiddleLeft,
                preferredHeight: 22f);

            var slotsGo = new GameObject("SquadQueueSlots", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            slotsGo.transform.SetParent(queueBox.transform, worldPositionStays: false);
            LayoutElement slotsLe = slotsGo.GetComponent<LayoutElement>();
            slotsLe.preferredHeight = 64f;
            slotsLe.flexibleHeight = 1f;

            HorizontalLayoutGroup slotsLayout = slotsGo.GetComponent<HorizontalLayoutGroup>();
            slotsLayout.spacing = 10f;
            slotsLayout.childAlignment = TextAnchor.MiddleLeft;
            slotsLayout.childControlWidth = true;
            slotsLayout.childControlHeight = true;
            slotsLayout.childForceExpandWidth = false;
            slotsLayout.childForceExpandHeight = true;

            _squadQueueContainer = slotsGo.transform;
        }

        private void RefreshClassCardIcons()
        {
            if (_squadPrepPanel == null)
            {
                return;
            }

            Transform card = _squadPrepPanel.transform.Find("SquadPrepCard");
            Transform classRow = card != null ? card.Find("ClassPickerRow") : null;
            if (classRow == null)
            {
                return;
            }

            UnitClass[] playerClasses =
            {
                UnitClass.Sword,
                UnitClass.Axe,
                UnitClass.Lance,
                UnitClass.Archer,
                UnitClass.Shield
            };

            for (int i = 0; i < playerClasses.Length; i++)
            {
                UnitClass uc = playerClasses[i];
                Transform col = classRow.Find($"ClassCard_{uc}");
                if (col == null)
                {
                    continue;
                }

                Transform iconContainer = col.Find("ClassIconContainer");
                Image iconImg = null;
                if (iconContainer != null)
                {
                    Transform backdropTf = iconContainer.Find("IconBackdrop");
                    if (backdropTf != null)
                    {
                        Image bdImg = backdropTf.GetComponent<Image>();
                        if (bdImg != null)
                        {
                            bdImg.sprite = ResolveUnitDiscSprite();
                            bdImg.color = HasCustomUnitSprite(uc)
                                ? new Color(0.18f, 0.44f, 0.84f, 0.40f)
                                : new Color(0.20f, 0.54f, 0.96f, 0.94f);
                        }

                        Transform nestedIconTf = backdropTf.Find("ClassIcon");
                        if (nestedIconTf != null)
                        {
                            iconImg = nestedIconTf.GetComponent<Image>();
                        }
                    }

                    if (iconImg == null)
                    {
                        Transform directIconTf = iconContainer.Find("ClassIcon");
                        if (directIconTf != null)
                        {
                            iconImg = directIconTf.GetComponent<Image>();
                        }
                    }
                }
                else
                {
                    // Runtime fallback for older scene hierarchies
                    var holder = new GameObject("ClassIconContainer", typeof(RectTransform), typeof(LayoutElement));
                    holder.transform.SetParent(col, worldPositionStays: false);
                    holder.transform.SetSiblingIndex(0);
                    LayoutElement holderLe = holder.GetComponent<LayoutElement>();
                    holderLe.preferredHeight = 46f;
                    holderLe.minHeight = 42f;

                    var discGo = new GameObject("IconBackdrop", typeof(RectTransform), typeof(Image));
                    discGo.transform.SetParent(holder.transform, worldPositionStays: false);
                    RectTransform drt = discGo.GetComponent<RectTransform>();
                    drt.anchorMin = new Vector2(0.5f, 0.5f);
                    drt.anchorMax = new Vector2(0.5f, 0.5f);
                    drt.sizeDelta = new Vector2(44f, 44f);
                    Image discImg = discGo.GetComponent<Image>();
                    discImg.sprite = ResolveUnitDiscSprite();
                    discImg.color = new Color(0.20f, 0.52f, 0.94f, 0.92f);

                    var imgGo = new GameObject("ClassIcon", typeof(RectTransform), typeof(Image));
                    imgGo.transform.SetParent(discGo.transform, worldPositionStays: false);
                    RectTransform irt = imgGo.GetComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0.14f, 0.14f);
                    irt.anchorMax = new Vector2(0.86f, 0.86f);
                    irt.offsetMin = Vector2.zero;
                    irt.offsetMax = Vector2.zero;
                    iconImg = imgGo.GetComponent<Image>();
                    iconImg.preserveAspect = true;
                }

                if (iconImg != null)
                {
                    iconImg.sprite = ResolveUnitSprite(uc);
                    iconImg.color = Color.white;
                    iconImg.preserveAspect = true;
                }
            }
        }

        private void RefreshSquadQueueVisuals()
        {
            if (_squadQueueContainer == null || _prepLevel == null)
            {
                return;
            }

            if (_squadQueueTitleText != null)
            {
                _squadQueueTitleText.text =
                    $"HÀNG CHỜ ĐỘI HÌNH ĐÃ CHỌN ({_prepDraftClasses.Count}/{_prepLevel.MaxSquadSlots} slot) — Nhấp logo để bỏ khỏi đội hình:";
            }

            ClearChildren(_squadQueueContainer);

            int maxSlots = Math.Max(1, _prepLevel.MaxSquadSlots);
            Sprite subPanelSprite = ResolveUiSprite(UiSpriteKind.SubPanel);
            Sprite frameSprite = ResolveBorderFrameSprite();
            Sprite discSprite = ResolveUnitDiscSprite();

            for (int i = 0; i < maxSlots; i++)
            {
                bool isFilled = i < _prepDraftClasses.Count;
                var slotGo = new GameObject($"QueueSlot_{i + 1}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                slotGo.transform.SetParent(_squadQueueContainer, worldPositionStays: false);

                LayoutElement le = slotGo.GetComponent<LayoutElement>();
                le.preferredWidth = 134f;
                le.minWidth = 108f;
                le.flexibleWidth = 0f;

                Image bg = slotGo.GetComponent<Image>();
                ApplySlicedUiSprite(bg, subPanelSprite);
                bg.color = isFilled
                    ? new Color(0.42f, 0.33f, 0.23f, 0.98f)
                    : new Color(0.24f, 0.20f, 0.16f, 0.80f);

                // Crisp medieval iron/bronze slot border
                var borderGo = new GameObject("SlotBorder", typeof(RectTransform), typeof(Image));
                borderGo.transform.SetParent(slotGo.transform, worldPositionStays: false);
                RectTransform brt = borderGo.GetComponent<RectTransform>();
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                Image borderImg = borderGo.GetComponent<Image>();
                borderImg.sprite = frameSprite;
                borderImg.type = Image.Type.Sliced;
                borderImg.color = isFilled
                    ? new Color(0.90f, 0.72f, 0.36f, 0.92f)
                    : new Color(0.46f, 0.39f, 0.31f, 0.55f);
                borderImg.raycastTarget = false;

                if (isFilled)
                {
                    UnitClass uc = _prepDraftClasses[i];
                    int capturedIndex = i;
                    Button btn = slotGo.AddComponent<Button>();
                    btn.targetGraphic = bg;
                    btn.onClick.AddListener(() => TriggerRemoveSquadSlotAt(capturedIndex));

                    // Circular faction backdrop + class logo on left
                    var badgeGo = new GameObject("UnitBadge", typeof(RectTransform), typeof(Image));
                    badgeGo.transform.SetParent(slotGo.transform, worldPositionStays: false);
                    RectTransform badgeRt = badgeGo.GetComponent<RectTransform>();
                    badgeRt.anchorMin = new Vector2(0f, 0.5f);
                    badgeRt.anchorMax = new Vector2(0f, 0.5f);
                    badgeRt.pivot = new Vector2(0f, 0.5f);
                    badgeRt.anchoredPosition = new Vector2(8f, 0f);
                    badgeRt.sizeDelta = new Vector2(44f, 44f);
                    Image badgeImg = badgeGo.GetComponent<Image>();
                    badgeImg.sprite = discSprite;
                    badgeImg.color = HasCustomUnitSprite(uc)
                        ? new Color(0.18f, 0.46f, 0.88f, 0.40f)
                        : new Color(0.20f, 0.54f, 0.96f, 0.96f);
                    badgeImg.raycastTarget = false;

                    var logoGo = new GameObject("UnitLogo", typeof(RectTransform), typeof(Image));
                    logoGo.transform.SetParent(badgeGo.transform, worldPositionStays: false);
                    RectTransform logoRt = logoGo.GetComponent<RectTransform>();
                    logoRt.anchorMin = new Vector2(0.10f, 0.10f);
                    logoRt.anchorMax = new Vector2(0.90f, 0.90f);
                    logoRt.offsetMin = Vector2.zero;
                    logoRt.offsetMax = Vector2.zero;
                    Image logoImg = logoGo.GetComponent<Image>();
                    logoImg.sprite = ResolveUnitSprite(uc);
                    logoImg.color = Color.white;
                    logoImg.preserveAspect = true;
                    logoImg.raycastTarget = false;

                    // Slot label on right
                    var labelGo = new GameObject("SlotText", typeof(RectTransform), typeof(Text));
                    labelGo.transform.SetParent(slotGo.transform, worldPositionStays: false);
                    RectTransform lrt = labelGo.GetComponent<RectTransform>();
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.offsetMin = new Vector2(56f, 4f);
                    lrt.offsetMax = new Vector2(-6f, -4f);
                    Text txt = labelGo.GetComponent<Text>();
                    txt.font = ResolveUiFont();
                    txt.text = $"#{i + 1}\n{FormatShortVietnameseClass(uc)}";
                    txt.fontSize = 15;
                    txt.fontStyle = FontStyle.Bold;
                    txt.color = Color.white;
                    txt.alignment = TextAnchor.MiddleLeft;
                    txt.raycastTarget = false;
                }
                else
                {
                    var emptyGo = new GameObject("EmptyText", typeof(RectTransform), typeof(Text));
                    emptyGo.transform.SetParent(slotGo.transform, worldPositionStays: false);
                    RectTransform ert = emptyGo.GetComponent<RectTransform>();
                    ert.anchorMin = Vector2.zero;
                    ert.anchorMax = Vector2.one;
                    ert.offsetMin = new Vector2(6f, 4f);
                    ert.offsetMax = new Vector2(-6f, -4f);
                    Text txt = emptyGo.GetComponent<Text>();
                    txt.font = ResolveUiFont();
                    txt.text = $"Slot #{i + 1}\n(Trống)";
                    txt.fontSize = 14;
                    txt.fontStyle = FontStyle.Italic;
                    txt.color = new Color(0.55f, 0.62f, 0.72f, 0.85f);
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.raycastTarget = false;
                }
            }
        }

        private void RefreshEnemyPreviewVisuals()
        {
            if (_enemyPreviewContainer == null || _prepLevel == null)
            {
                return;
            }

            ClearChildren(_enemyPreviewContainer);

            var counts = new Dictionary<UnitClass, int>();
            bool hasBoss = false;
            IReadOnlyList<EnemySpawnDefinition> enemies = _prepLevel.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                UnitClass uc = enemies[i].UnitClass;
                if (uc == UnitClass.Boss)
                {
                    hasBoss = true;
                }

                counts.TryGetValue(uc, out int cur);
                counts[uc] = cur + 1;
            }

            if (_enemyPreviewHeaderText != null)
            {
                _enemyPreviewHeaderText.text = hasBoss
                    ? $"ĐỘI HÌNH ĐỐI THỦ ({enemies.Count} quân — CÓ THỦ LĨNH BOSS!)"
                    : $"ĐỘI HÌNH ĐỐI THỦ ({enemies.Count} quân địch)";
                _enemyPreviewHeaderText.color = hasBoss
                    ? new Color(1.0f, 0.42f, 0.36f, 1f)
                    : new Color(1.0f, 0.74f, 0.42f, 1f);
            }

            UnitClass[] displayOrder =
            {
                UnitClass.Boss,
                UnitClass.Sword,
                UnitClass.Axe,
                UnitClass.Lance,
                UnitClass.Archer,
                UnitClass.Shield
            };

            Sprite subPanelSprite = ResolveUiSprite(UiSpriteKind.SubPanel);
            Sprite frameSprite = ResolveBorderFrameSprite();
            Sprite discSprite = ResolveUnitDiscSprite();

            for (int i = 0; i < displayOrder.Length; i++)
            {
                UnitClass uc = displayOrder[i];
                if (!counts.TryGetValue(uc, out int count) || count <= 0)
                {
                    continue;
                }

                bool isBoss = uc == UnitClass.Boss;
                var chipGo = new GameObject($"EnemyChip_{uc}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                chipGo.transform.SetParent(_enemyPreviewContainer, worldPositionStays: false);

                LayoutElement le = chipGo.GetComponent<LayoutElement>();
                le.preferredWidth = isBoss ? 104f : 86f;
                le.minWidth = 72f;
                le.flexibleWidth = 0f;

                Image bg = chipGo.GetComponent<Image>();
                ApplySlicedUiSprite(bg, subPanelSprite);
                bg.color = isBoss
                    ? new Color(0.56f, 0.18f, 0.18f, 0.96f)
                    : new Color(0.45f, 0.21f, 0.19f, 0.95f);

                var borderGo = new GameObject("ChipBorder", typeof(RectTransform), typeof(Image));
                borderGo.transform.SetParent(chipGo.transform, worldPositionStays: false);
                RectTransform brt = borderGo.GetComponent<RectTransform>();
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                Image borderImg = borderGo.GetComponent<Image>();
                borderImg.sprite = frameSprite;
                borderImg.type = Image.Type.Sliced;
                borderImg.color = isBoss
                    ? new Color(1.0f, 0.78f, 0.24f, 0.95f)
                    : new Color(0.86f, 0.26f, 0.28f, 0.85f);
                borderImg.raycastTarget = false;

                var discGo = new GameObject("EnemyDisc", typeof(RectTransform), typeof(Image));
                discGo.transform.SetParent(chipGo.transform, worldPositionStays: false);
                RectTransform drt = discGo.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2(0.5f, 1f);
                drt.anchorMax = new Vector2(0.5f, 1f);
                drt.pivot = new Vector2(0.5f, 1f);
                drt.anchoredPosition = new Vector2(0f, -8f);
                drt.sizeDelta = isBoss ? new Vector2(44f, 44f) : new Vector2(38f, 38f);
                Image discImg = discGo.GetComponent<Image>();
                discImg.sprite = discSprite;
                discImg.color = isBoss
                    ? new Color(0.64f, 0.10f, 0.24f, 0.96f)
                    : new Color(0.84f, 0.22f, 0.24f, 0.94f);
                discImg.raycastTarget = false;

                var logoGo = new GameObject("EnemyLogo", typeof(RectTransform), typeof(Image));
                logoGo.transform.SetParent(discGo.transform, worldPositionStays: false);
                RectTransform lrt = logoGo.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.10f, 0.10f);
                lrt.anchorMax = new Vector2(0.90f, 0.90f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
                Image logoImg = logoGo.GetComponent<Image>();
                logoImg.sprite = ResolveUnitSprite(uc);
                logoImg.color = isBoss && !HasCustomUnitSprite(uc) ? new Color(1.0f, 0.90f, 0.48f, 1f) : Color.white;
                logoImg.preserveAspect = true;
                logoImg.raycastTarget = false;

                var txtGo = new GameObject("EnemyCountText", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(chipGo.transform, worldPositionStays: false);
                RectTransform trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 0f);
                trt.anchorMax = new Vector2(1f, 0f);
                trt.pivot = new Vector2(0.5f, 0f);
                trt.anchoredPosition = new Vector2(0f, 6f);
                trt.sizeDelta = new Vector2(0f, 34f);
                Text txt = txtGo.GetComponent<Text>();
                txt.font = ResolveUiFont();
                txt.text = $"{FormatShortVietnameseClass(uc)}\n×{count}";
                txt.fontSize = 14;
                txt.fontStyle = FontStyle.Bold;
                txt.color = isBoss ? new Color(1.0f, 0.88f, 0.42f, 1f) : Color.white;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.raycastTarget = false;
            }
        }

        // =====================================================================
        // BATTLE HUD ACTION & SKILL ICON BINDING
    }
}
