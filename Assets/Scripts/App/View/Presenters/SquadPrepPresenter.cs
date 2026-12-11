using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace HexStrategy.App.View.Presenters
{
    /// <summary>
    /// Presents the Squad Preparation screen: 7-level selector with unlock/selection state,
    /// class picker cards with dynamic BalanceConfig stat copy, 5-unit roster queue, and enemy preview chips.
    /// </summary>
    public sealed class SquadPrepPresenter
    {
        private static readonly Color ColLevelSelectedBorder = new Color(0.92f, 0.22f, 0.20f, 1.0f);
        private static readonly Color ColLevelSelectedBg = Color.white;
        private static readonly Color ColLevelNormalBg = Color.white;
        private static readonly Color ColLevelLockedBg = new Color(0.54f, 0.50f, 0.46f, 0.90f);
        private static readonly Color ColLevelLockedText = new Color(0.76f, 0.71f, 0.64f, 0.88f);

        private readonly HudView _view;
        private readonly List<UnitClass> _prepDraftClasses = new List<UnitClass>();
        private readonly Dictionary<Button, Image> _levelSelectionBorders = new Dictionary<Button, Image>();
        private readonly Dictionary<Button, string> _levelButtonDefaultLabels = new Dictionary<Button, string>();

        private LevelDefinition _prepLevel;
        private int _prepUnlockedLevelIndex = 1;

        public SquadPrepPresenter(HudView view)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public LevelDefinition PrepLevel => _prepLevel;
        public int UnlockedLevelIndex => _prepUnlockedLevelIndex;
        public IReadOnlyList<UnitClass> PrepDraftClasses => _prepDraftClasses;

        public void SyncUnlockedLevelIndex(int unlockedLevelIndex)
        {
            _prepUnlockedLevelIndex = Mathf.Clamp(unlockedLevelIndex, CampaignProfile.MinLevelIndex, CampaignProfile.MaxLevelIndex);
        }

        public void ShowSquadPrep(LevelDefinition level, int unlockedLevelIndex, IReadOnlyList<SquadSlotSelection> currentSelections)
        {
            _view.HideDifficultyModal();
            _view.HideSkillDetailTooltip();
            _view.ShowAiActionBanner(null);
            _view.SetScreen(AppScreenState.SquadPrep);
            _prepLevel = level;
            _prepUnlockedLevelIndex = unlockedLevelIndex;
            _prepDraftClasses.Clear();

            if (currentSelections != null)
            {
                for (int i = 0; i < currentSelections.Count; i++)
                {
                    _prepDraftClasses.Add(currentSelections[i].UnitClass);
                }
            }

            EnsureSquadPrepEnhancements();
            if (_view.ReplaySquadTutorialButton != null)
            {
                _view.ReplaySquadTutorialButton.gameObject.SetActive(level != null && level.LevelIndex == 1);
            }

            RefreshSelectedLevelHighlight(level != null ? level.LevelIndex : 1);
            RefreshClassCardIcons();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
            RefreshEnemyPreviewVisuals();
        }

        public void RefreshSquadPrepSummary()
        {
            if (_view.SquadPrepSummaryText == null || _prepLevel == null)
            {
                return;
            }

            _view.SquadPrepSummaryText.text = FormatSquadPrepSummary(_prepLevel, _prepUnlockedLevelIndex);
        }

        public static string FormatSquadPrepSummary(LevelDefinition level, int unlockedLevelIndex)
        {
            if (level == null)
            {
                return string.Empty;
            }

            bool isLocked = level.LevelIndex > unlockedLevelIndex;
            string lockNote = isLocked ? " [ĐÃ KHÓA]" : string.Empty;

            string objectiveText;
            if (!string.IsNullOrWhiteSpace(level.ObjectiveDescription))
            {
                objectiveText = level.ObjectiveDescription;
            }
            else if (level.ObjectiveType == ObjectiveType.Defense && level.DefenseObjective != null)
            {
                DefenseObjectiveDefinition defObj = level.DefenseObjective;
                objectiveText = $"Bảo vệ {defObj.Name} ({defObj.MaxHp} HP, {defObj.Def} DEF) & diệt hết địch";
            }
            else
            {
                objectiveText = HudView.FormatObjective(level.ObjectiveType);
            }

            return
                $"Màn {level.LevelIndex}/7: {level.Title}{lockNote}\n" +
                $"Mục tiêu: {objectiveText}\n" +
                $"Bản đồ: {level.GridWidth}x{level.GridHeight} | Lượt chuẩn: {level.ParTurns}";
        }

        public void TriggerStartBattleCurrentSquad()
        {
            var selections = new List<SquadSlotSelection>();
            if (_prepLevel != null)
            {
                int count = Math.Min(_prepDraftClasses.Count, _prepLevel.PlayerSpawnTiles.Count);
                for (int i = 0; i < count; i++)
                {
                    selections.Add(new SquadSlotSelection(_prepDraftClasses[i], _prepLevel.PlayerSpawnTiles[i]));
                }
            }

            _view.TriggerStartBattle(selections);
        }

        public void TriggerAddSquadUnit(string unitClassName)
        {
            if (_prepLevel == null || string.IsNullOrWhiteSpace(unitClassName))
            {
                return;
            }

            if (!Enum.TryParse(unitClassName.Trim(), ignoreCase: true, out UnitClass parsed) || parsed == UnitClass.Boss)
            {
                _view.ShowNotification($"Binh chủng '{unitClassName}' không hợp lệ cho đội hình người chơi.", isError: true);
                return;
            }

            if (_prepDraftClasses.Count >= _prepLevel.MaxSquadSlots)
            {
                _view.ShowNotification($"Đã đạt giới hạn {_prepLevel.MaxSquadSlots} slot của Màn {_prepLevel.LevelIndex}!", isError: true);
                return;
            }

            _prepDraftClasses.Add(parsed);
            _view.RaiseUiFeedbackClicked();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
        }

        public void TriggerRemoveSquadUnit(string unitClassName)
        {
            if (_prepLevel == null || string.IsNullOrWhiteSpace(unitClassName))
            {
                return;
            }

            if (!Enum.TryParse(unitClassName.Trim(), ignoreCase: true, out UnitClass parsed) || parsed == UnitClass.Boss)
            {
                return;
            }

            int lastIndex = _prepDraftClasses.LastIndexOf(parsed);
            if (lastIndex < 0)
            {
                _view.ShowNotification($"Chưa có {HudView.FormatUnitClassLabel(parsed)} trong đội hình để xóa.");
                return;
            }

            _prepDraftClasses.RemoveAt(lastIndex);
            _view.RaiseUiFeedbackClicked();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
        }

        public void TriggerRemoveSquadSlotAt(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _prepDraftClasses.Count)
            {
                return;
            }

            _prepDraftClasses.RemoveAt(slotIndex);
            _view.RaiseUiFeedbackClicked();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
        }

        public void TriggerRemoveLastSquadUnit()
        {
            if (_prepDraftClasses.Count == 0)
            {
                return;
            }

            _prepDraftClasses.RemoveAt(_prepDraftClasses.Count - 1);
            _view.RaiseUiFeedbackClicked();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
        }

        public void TriggerClearSquad()
        {
            _prepDraftClasses.Clear();
            _view.RaiseUiFeedbackClicked();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
        }

        public void RefreshSelectedLevelHighlight(int selectedLevelIndex)
        {
            int unlockedMax = Mathf.Clamp(_prepUnlockedLevelIndex, CampaignProfile.MinLevelIndex, CampaignProfile.MaxLevelIndex);
            Button[] levelButtons = _view.LevelButtonsArray;
            if (levelButtons != null)
            {
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    Button btn = levelButtons[i];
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
                            label.color = HudView.ColMedievalCreamText;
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
                        UiSpriteKind levelBtnKind = !isUnlocked
                            ? UiSpriteKind.ButtonStandard
                            : (isSelected ? UiSpriteKind.ButtonBronze : UiSpriteKind.ButtonIron);
                        HudView.ApplySlicedUiSprite(bg, _view.ResolveUiSprite(levelBtnKind));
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

            if (_view.StartBattleButton != null)
            {
                bool canStart = _prepLevel != null && _prepLevel.LevelIndex <= unlockedMax;
                _view.StartBattleButton.interactable = canStart;
            }
        }

        private void EnsureSquadPrepEnhancements()
        {
            if (_view.SquadPrepPanel == null)
            {
                return;
            }

            Transform card = _view.SquadPrepPanel.transform.Find("SquadPrepCard");
            if (card == null)
            {
                return;
            }

            if (_view.LevelButtonsArray == null || _view.LevelButtonsArray.Length == 0)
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

                    _view.LevelButtonsArray = found.ToArray();
                }
            }

            if (_view.StartBattleButton == null)
            {
                Transform startBtnTf = card.Find("SquadFooterRow/BtnStartBattle");
                if (startBtnTf != null)
                {
                    _view.StartBattleButton = startBtnTf.GetComponent<Button>();
                }
            }

            EnsureLevelButtonFrames();

            if (_view.EnemyPreviewContainer == null)
            {
                Transform infoRow = card.Find("InfoAndEnemyRow");
                if (infoRow != null)
                {
                    Transform previewBox = infoRow.Find("EnemyPreviewBox");
                    if (previewBox != null)
                    {
                        Transform headerTf = previewBox.Find("EnemyPreviewHeader");
                        if (headerTf != null) _view.EnemyPreviewHeaderText = headerTf.GetComponent<Text>();
                        _view.EnemyPreviewContainer = previewBox.Find("EnemyPreviewList");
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

            if (_view.SquadQueueContainer == null)
            {
                Transform queueBox = card.Find("SquadQueueBox");
                if (queueBox != null)
                {
                    Transform titleTf = queueBox.Find("SquadQueueTitle");
                    if (titleTf != null) _view.SquadQueueTitleText = titleTf.GetComponent<Text>();
                    _view.SquadQueueContainer = queueBox.Find("SquadQueueSlots");
                }
                else
                {
                    CreateRuntimeSquadQueueBar(card);
                }
            }

            EnsureSquadPrepHeaderAndReplayButtonBound(card);
            EnforceSquadPrepLayoutAndCopy(card, _view.BoundBalanceConfig);
        }

        private void EnsureSquadPrepHeaderAndReplayButtonBound(Transform card)
        {
            if (card == null)
            {
                return;
            }

            Transform headerRow = card.Find("SquadPrepHeaderRow");
            if (headerRow != null)
            {
                Transform crestTf = headerRow.Find("SquadPrepLogoCrest");
                if (crestTf != null)
                {
                    Image crestImg = crestTf.GetComponent<Image>();
                    if (crestImg != null && crestImg.sprite == null)
                    {
                        crestImg.sprite = _view.ResolveGameLogoSprite();
                        crestImg.preserveAspect = true;
                        crestImg.color = Color.white;
                    }
                }

                if (_view.ReplaySquadTutorialButton == null)
                {
                    Transform btnTf = headerRow.Find("BtnReplaySquadTutorial");
                    if (btnTf != null)
                    {
                        _view.ReplaySquadTutorialButton = btnTf.GetComponent<Button>();
                    }
                }

                return;
            }

            Transform legacyHeader = card.Find("HeaderText");
            if (legacyHeader == null)
            {
                return;
            }

            int insertIdx = legacyHeader.GetSiblingIndex();
            var rowGo = new GameObject("SquadPrepHeaderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowGo.transform.SetParent(card, worldPositionStays: false);
            rowGo.transform.SetSiblingIndex(insertIdx);
            LayoutElement rowLe = rowGo.GetComponent<LayoutElement>();
            rowLe.preferredHeight = 44f;
            rowLe.minHeight = 44f;
            HorizontalLayoutGroup hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var crestGo = new GameObject("SquadPrepLogoCrest", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            crestGo.transform.SetParent(rowGo.transform, worldPositionStays: false);
            LayoutElement crestLe = crestGo.GetComponent<LayoutElement>();
            crestLe.preferredWidth = 42f;
            crestLe.minWidth = 42f;
            Image crest = crestGo.GetComponent<Image>();
            crest.sprite = _view.ResolveGameLogoSprite();
            crest.preserveAspect = true;
            crest.raycastTarget = false;

            legacyHeader.SetParent(rowGo.transform, worldPositionStays: false);
            LayoutElement headerLe = HudView.GetOrAddComponent<LayoutElement>(legacyHeader);
            headerLe.flexibleWidth = 1f;
            headerLe.preferredHeight = 42f;

            Button replayBtn = _view.CreateRuntimeActionButton(
                rowGo.transform,
                "BtnReplaySquadTutorial",
                "? Hướng dẫn",
                UiSpriteKind.ButtonBronze,
                fontSize: 15,
                preferredWidth: 136f,
                preferredHeight: 38f,
                siblingIndex: 2);
            replayBtn.onClick.AddListener(_view.TriggerReplaySquadTutorial);
            _view.ReplaySquadTutorialButton = replayBtn;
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

            Transform infoAndEnemyRow = card.Find("InfoAndEnemyRow");
            if (infoAndEnemyRow != null)
            {
                LayoutElement rowLe = HudView.GetOrAddComponent<LayoutElement>(infoAndEnemyRow);
                rowLe.minHeight = 136f;
                rowLe.preferredHeight = 140f;
                rowLe.flexibleHeight = 0f;

                Transform summaryBox = infoAndEnemyRow.Find("SummaryBox");
                if (summaryBox != null)
                {
                    LayoutElement boxLe = HudView.GetOrAddComponent<LayoutElement>(summaryBox);
                    boxLe.minHeight = 132f;
                    boxLe.preferredHeight = 138f;
                    boxLe.flexibleHeight = 0f;
                    HudView.GetOrAddComponent<RectMask2D>(summaryBox);

                    Transform summaryTextTf = summaryBox.Find("SquadPrepSummaryText");
                    if (summaryTextTf != null)
                    {
                        RectTransform srt = summaryTextTf.GetComponent<RectTransform>();
                        if (srt != null)
                        {
                            srt.anchorMin = Vector2.zero;
                            srt.anchorMax = Vector2.one;
                            srt.offsetMin = new Vector2(12f, 10f);
                            srt.offsetMax = new Vector2(-12f, -10f);
                        }

                        Text summaryTxt = summaryTextTf.GetComponent<Text>();
                        if (summaryTxt != null)
                        {
                            summaryTxt.alignment = TextAnchor.MiddleLeft;
                            summaryTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                            summaryTxt.verticalOverflow = VerticalWrapMode.Truncate;
                            summaryTxt.resizeTextForBestFit = true;
                            summaryTxt.resizeTextMinSize = 12;
                            summaryTxt.resizeTextMaxSize = 15;
                            summaryTxt.fontSize = 15;
                            summaryTxt.lineSpacing = 1.15f;
                        }
                    }
                }
            }

            Transform classRow = card.Find("ClassPickerRow");
            if (classRow != null)
            {
                LayoutElement classRowLe = HudView.GetOrAddComponent<LayoutElement>(classRow);
                classRowLe.minHeight = 344f;
                classRowLe.preferredHeight = 344f;
                classRowLe.flexibleHeight = 0f;

                for (int i = 0; i < classRow.childCount; i++)
                {
                    Transform col = classRow.GetChild(i);
                    LayoutElement colLe = HudView.GetOrAddComponent<LayoutElement>(col);
                    colLe.minHeight = 340f;
                    colLe.preferredHeight = 340f;

                    Transform roleTf = col.Find("ClassRole");
                    if (roleTf != null)
                    {
                        Text roleTxt = roleTf.GetComponent<Text>();
                        if (roleTxt != null)
                        {
                            roleTxt.fontSize = 14;
                            roleTxt.lineSpacing = 1.0f;
                            LayoutElement roleLe = roleTf.GetComponent<LayoutElement>();
                            if (roleLe != null)
                            {
                                roleLe.preferredHeight = 72f;
                                roleLe.minHeight = 68f;
                            }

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
                LayoutElement footerLe = HudView.GetOrAddComponent<LayoutElement>(footerRow);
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

                LayoutElement spacerLe = HudView.GetOrAddComponent<LayoutElement>(spacer);
                spacerLe.minHeight = 16f;
                spacerLe.preferredHeight = 20f;
                spacerLe.flexibleHeight = 1f;

                footerRow.SetAsLastSibling();
                spacer.SetSiblingIndex(Mathf.Max(0, footerRow.GetSiblingIndex() - 1));
            }
        }

        private static bool TryGetSkillConfig(BalanceConfig balanceConfig, string skillId, out SkillConfig skillConfig)
        {
            if (balanceConfig != null &&
                !string.IsNullOrEmpty(skillId) &&
                balanceConfig.Skills != null &&
                balanceConfig.Skills.TryGetValue(skillId, out skillConfig))
            {
                return skillConfig != null;
            }

            skillConfig = null;
            return false;
        }

        private static string BuildSquadPrepClassRoleCopy(string cardObjectName, BalanceConfig balanceConfig)
        {
            int triPct = balanceConfig != null
                ? Mathf.RoundToInt((balanceConfig.Combat.TriangleAdvantageMultiplier - 1.0f) * 100f)
                : 25;
            int healHp = TryGetSkillConfig(balanceConfig, "HealSkill", out SkillConfig healCfg)
                ? healCfg.HealAmount
                : 25;

            switch (cardObjectName)
            {
                case "ClassCard_Sword":
                {
                    UnitClassConfig cfg = balanceConfig != null ? balanceConfig.GetUnitClassConfig(UnitClass.Sword) : null;
                    int hp = cfg != null ? cfg.MaxHp : 105;
                    int atk = cfg != null ? cfg.Atk : 23;
                    int def = cfg != null ? cfg.Def : 8;
                    int mp = cfg != null ? cfg.MovePoints : 3;
                    int buffPct = TryGetSkillConfig(balanceConfig, "BladeFocusSkill", out SkillConfig s2)
                        ? Mathf.RoundToInt(s2.AttackBonusMultiplier * 100f)
                        : 35;
                    int cd = s2 != null ? s2.CooldownTurns : 3;
                    return $"{hp} HP • {atk} ATK • {def} DEF • {mp} MP\n" +
                           $"Khắc Rìu (+{triPct}%) • S1: +{healHp} HP (1 lần)\n" +
                           $"S2: +{buffPct}% ATK đánh ngay (CD {cd})";
                }
                case "ClassCard_Axe":
                {
                    UnitClassConfig cfg = balanceConfig != null ? balanceConfig.GetUnitClassConfig(UnitClass.Axe) : null;
                    int hp = cfg != null ? cfg.MaxHp : 115;
                    int atk = cfg != null ? cfg.Atk : 28;
                    int def = cfg != null ? cfg.Def : 6;
                    int mp = cfg != null ? cfg.MovePoints : 2;
                    int healHit = TryGetSkillConfig(balanceConfig, "WhirlwindSkill", out SkillConfig s2)
                        ? s2.HealPerTargetHit
                        : 2;
                    int cd = s2 != null ? s2.CooldownTurns : 4;
                    return $"{hp} HP • {atk} ATK • {def} DEF • {mp} MP\n" +
                           $"Khắc Thương (+{triPct}%) • S1: +{healHp} HP (1 lần)\n" +
                           $"S2: Chém 6 ô +{healHit} HP/địch (CD {cd})";
                }
                case "ClassCard_Lance":
                {
                    UnitClassConfig cfg = balanceConfig != null ? balanceConfig.GetUnitClassConfig(UnitClass.Lance) : null;
                    int hp = cfg != null ? cfg.MaxHp : 110;
                    int atk = cfg != null ? cfg.Atk : 24;
                    int def = cfg != null ? cfg.Def : 9;
                    int mp = cfg != null ? cfg.MovePoints : 3;
                    int lineLen = TryGetSkillConfig(balanceConfig, "PiercingThrustSkill", out SkillConfig s2)
                        ? s2.LineLength
                        : 2;
                    int mpPen = s2 != null ? s2.MovePointsPenalty : 1;
                    int cd = s2 != null ? s2.CooldownTurns : 4;
                    return $"{hp} HP • {atk} ATK • {def} DEF • {mp} MP\n" +
                           $"Khắc Kiếm (+{triPct}%) • S1: +{healHp} HP (1 lần)\n" +
                           $"S2: Đâm {lineLen} ô, -{mpPen} MP 1 lượt sau (CD {cd})";
                }
                case "ClassCard_Archer":
                {
                    UnitClassConfig cfg = balanceConfig != null ? balanceConfig.GetUnitClassConfig(UnitClass.Archer) : null;
                    int hp = cfg != null ? cfg.MaxHp : 80;
                    int atk = cfg != null ? cfg.Atk : 22;
                    int def = cfg != null ? cfg.Def : 4;
                    int mp = cfg != null ? cfg.MovePoints : 3;
                    int maxR = cfg != null ? cfg.MaxRange : 2;
                    int hillBonus = balanceConfig != null ? balanceConfig.GetTerrainConfig(TerrainType.Hill).ArcherRangeBonus : 1;
                    int retreat = TryGetSkillConfig(balanceConfig, "RetreatShotSkill", out SkillConfig s2)
                        ? s2.RetreatDistance
                        : 2;
                    int cd = s2 != null ? s2.CooldownTurns : 4;
                    return $"{hp} HP • {atk} ATK • {def} DEF • {mp} MP\n" +
                           $"Tầm {maxR} (Đồi: {maxR + hillBonus}), miễn phản • S1: +{healHp} HP\n" +
                           $"S2: Bắn & lùi tối đa {retreat} ô (CD {cd})";
                }
                case "ClassCard_Shield":
                {
                    UnitClassConfig cfg = balanceConfig != null ? balanceConfig.GetUnitClassConfig(UnitClass.Shield) : null;
                    int hp = cfg != null ? cfg.MaxHp : 135;
                    int atk = cfg != null ? cfg.Atk : 17;
                    int def = cfg != null ? cfg.Def : 14;
                    int mp = cfg != null ? cfg.MovePoints : 2;
                    int blocks = TryGetSkillConfig(balanceConfig, "GuardSkill", out SkillConfig s2)
                        ? s2.BlockHits
                        : 1;
                    int radius = s2 != null ? s2.AoeRadius : 1;
                    int cd = s2 != null ? s2.CooldownTurns : 5;
                    return $"{hp} HP • {atk} ATK • {def} DEF • {mp} MP\n" +
                           $"Giữ tuyến DEF cao • S1: +{healHp} HP (1 lần)\n" +
                           $"S2: Khiên đỡ {blocks} đòn quanh {radius} ô (CD {cd})";
                }
                default:
                    return null;
            }
        }

        private void EnsureLevelButtonFrames()
        {
            Button[] levelButtons = _view.LevelButtonsArray;
            if (levelButtons == null)
            {
                return;
            }

            Sprite borderSprite = _view.ResolveBorderFrameSprite();
            for (int i = 0; i < levelButtons.Length; i++)
            {
                Button btn = levelButtons[i];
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
            LayoutElement sumLe = HudView.GetOrAddComponent<LayoutElement>(existingSummary);
            sumLe.preferredHeight = 148f;
            sumLe.minHeight = 136f;
            sumLe.flexibleWidth = 1.25f;

            var enemyBox = new GameObject("EnemyPreviewBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            enemyBox.transform.SetParent(rowGo.transform, worldPositionStays: false);
            Image enemyBoxImg = enemyBox.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(enemyBoxImg, _view.ResolveUiSprite(UiSpriteKind.SubPanel));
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

            _view.EnemyPreviewHeaderText = _view.CreateRuntimeText(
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

            _view.EnemyPreviewContainer = listGo.transform;
        }

        private void CreateRuntimeSquadQueueBar(Transform card)
        {
            Transform classSectionTitle = card.Find("ClassSectionTitle");
            int insertIndex = classSectionTitle != null ? classSectionTitle.GetSiblingIndex() : card.childCount - 2;

            var queueBox = new GameObject("SquadQueueBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            queueBox.transform.SetParent(card, worldPositionStays: false);
            queueBox.transform.SetSiblingIndex(Mathf.Clamp(insertIndex, 0, card.childCount - 1));
            Image queueBoxImg = queueBox.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(queueBoxImg, _view.ResolveUiSprite(UiSpriteKind.SubPanel));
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

            _view.SquadQueueTitleText = _view.CreateRuntimeText(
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

            _view.SquadQueueContainer = slotsGo.transform;
        }

        private void RefreshClassCardIcons()
        {
            if (_view.SquadPrepPanel == null)
            {
                return;
            }

            Transform card = _view.SquadPrepPanel.transform.Find("SquadPrepCard");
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
                            bdImg.sprite = _view.ResolveUnitDiscSprite();
                            bdImg.color = new Color(0.11f, 0.18f, 0.34f, 0.92f);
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
                    discImg.sprite = _view.ResolveUnitDiscSprite();
                    discImg.color = new Color(0.11f, 0.18f, 0.34f, 0.92f);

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
                    iconImg.sprite = _view.ResolveUnitSprite(uc, Faction.Player);
                    iconImg.color = Color.white;
                    iconImg.preserveAspect = true;
                }
            }
        }

        private void RefreshSquadQueueVisuals()
        {
            if (_view.SquadQueueContainer == null || _prepLevel == null)
            {
                return;
            }

            if (_view.SquadQueueTitleText != null)
            {
                _view.SquadQueueTitleText.text =
                    $"HÀNG CHỜ ĐỘI HÌNH ĐÃ CHỌN ({_prepDraftClasses.Count}/{_prepLevel.MaxSquadSlots} slot) — Nhấp logo để bỏ khỏi đội hình:";
            }

            HudView.ClearChildren(_view.SquadQueueContainer);

            int maxSlots = Math.Max(1, _prepLevel.MaxSquadSlots);
            Sprite subPanelSprite = _view.ResolveUiSprite(UiSpriteKind.SubPanel);
            Sprite frameSprite = _view.ResolveBorderFrameSprite();
            Sprite discSprite = _view.ResolveUnitDiscSprite();

            for (int i = 0; i < maxSlots; i++)
            {
                bool isFilled = i < _prepDraftClasses.Count;
                var slotGo = new GameObject($"QueueSlot_{i + 1}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                slotGo.transform.SetParent(_view.SquadQueueContainer, worldPositionStays: false);

                LayoutElement le = slotGo.GetComponent<LayoutElement>();
                le.preferredWidth = 134f;
                le.minWidth = 108f;
                le.flexibleWidth = 0f;

                Image bg = slotGo.GetComponent<Image>();
                HudView.ApplySlicedUiSprite(bg, subPanelSprite);
                bg.color = isFilled
                    ? new Color(0.42f, 0.33f, 0.23f, 0.98f)
                    : new Color(0.24f, 0.20f, 0.16f, 0.80f);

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
                    btn.onClick.AddListener(() => _view.TriggerRemoveSquadSlotAt(capturedIndex));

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
                    badgeImg.color = new Color(0.11f, 0.18f, 0.34f, 0.92f);
                    badgeImg.raycastTarget = false;

                    var logoGo = new GameObject("UnitLogo", typeof(RectTransform), typeof(Image));
                    logoGo.transform.SetParent(badgeGo.transform, worldPositionStays: false);
                    RectTransform logoRt = logoGo.GetComponent<RectTransform>();
                    logoRt.anchorMin = new Vector2(0.08f, 0.08f);
                    logoRt.anchorMax = new Vector2(0.92f, 0.92f);
                    logoRt.offsetMin = Vector2.zero;
                    logoRt.offsetMax = Vector2.zero;
                    Image logoImg = logoGo.GetComponent<Image>();
                    logoImg.sprite = _view.ResolveUnitSprite(uc, Faction.Player);
                    logoImg.color = Color.white;
                    logoImg.preserveAspect = true;
                    logoImg.raycastTarget = false;

                    var labelGo = new GameObject("SlotText", typeof(RectTransform), typeof(Text));
                    labelGo.transform.SetParent(slotGo.transform, worldPositionStays: false);
                    RectTransform lrt = labelGo.GetComponent<RectTransform>();
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.offsetMin = new Vector2(56f, 4f);
                    lrt.offsetMax = new Vector2(-6f, -4f);
                    Text txt = labelGo.GetComponent<Text>();
                    txt.font = _view.ResolveUiFont();
                    txt.text = $"#{i + 1}\n{HudView.FormatShortVietnameseClass(uc)}";
                    txt.fontSize = 15;
                    txt.fontStyle = FontStyle.Bold;
                    txt.color = HudView.ColMedievalCreamText;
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
                    txt.font = _view.ResolveUiFont();
                    txt.text = $"Slot #{i + 1}\n(Trống)";
                    txt.fontSize = 14;
                    txt.fontStyle = FontStyle.Italic;
                    txt.color = new Color(0.76f, 0.70f, 0.60f, 0.85f);
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.raycastTarget = false;
                }
            }
        }

        private void RefreshEnemyPreviewVisuals()
        {
            if (_view.EnemyPreviewContainer == null || _prepLevel == null)
            {
                return;
            }

            HudView.ClearChildren(_view.EnemyPreviewContainer);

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

            if (_view.EnemyPreviewHeaderText != null)
            {
                _view.EnemyPreviewHeaderText.text = hasBoss
                    ? $"ĐỘI HÌNH ĐỐI THỦ ({enemies.Count} quân — CÓ THỦ LĨNH BOSS!)"
                    : $"ĐỘI HÌNH ĐỐI THỦ ({enemies.Count} quân địch)";
                _view.EnemyPreviewHeaderText.color = hasBoss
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

            Sprite subPanelSprite = _view.ResolveUiSprite(UiSpriteKind.SubPanel);
            Sprite frameSprite = _view.ResolveBorderFrameSprite();
            Sprite discSprite = _view.ResolveUnitDiscSprite();

            for (int i = 0; i < displayOrder.Length; i++)
            {
                UnitClass uc = displayOrder[i];
                if (!counts.TryGetValue(uc, out int count) || count <= 0)
                {
                    continue;
                }

                bool isBoss = uc == UnitClass.Boss;
                var chipGo = new GameObject($"EnemyChip_{uc}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                chipGo.transform.SetParent(_view.EnemyPreviewContainer, worldPositionStays: false);

                LayoutElement le = chipGo.GetComponent<LayoutElement>();
                le.preferredWidth = isBoss ? 104f : 86f;
                le.minWidth = 72f;
                le.flexibleWidth = 0f;

                Image bg = chipGo.GetComponent<Image>();
                HudView.ApplySlicedUiSprite(bg, subPanelSprite);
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
                    ? new Color(0.24f, 0.08f, 0.14f, 0.94f)
                    : new Color(0.28f, 0.11f, 0.12f, 0.94f);
                discImg.raycastTarget = false;

                var logoGo = new GameObject("EnemyLogo", typeof(RectTransform), typeof(Image));
                logoGo.transform.SetParent(discGo.transform, worldPositionStays: false);
                RectTransform lrt = logoGo.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.08f, 0.08f);
                lrt.anchorMax = new Vector2(0.92f, 0.92f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
                Image logoImg = logoGo.GetComponent<Image>();
                logoImg.sprite = _view.ResolveUnitSprite(uc, Faction.Enemy);
                logoImg.color = Color.white;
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
                txt.font = _view.ResolveUiFont();
                txt.text = $"{HudView.FormatShortVietnameseClass(uc)}\n×{count}";
                txt.fontSize = 14;
                txt.fontStyle = FontStyle.Bold;
                txt.color = isBoss ? new Color(1.0f, 0.88f, 0.42f, 1f) : HudView.ColMedievalCreamText;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.raycastTarget = false;
            }
        }
    }
}
