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
        private static T GetOrAddComponent<T>(Component target) where T : Component
        {
            T existing = target.GetComponent<T>();
            return existing != null ? existing : target.gameObject.AddComponent<T>();
        }

        private Sprite ResolveUnitSprite(UnitClass unitClass, Faction faction = Faction.Player)
        {
            if (_visualSource != null)
            {
                return _visualSource.GetUnitDisplaySprite(unitClass, faction);
            }

            return EnsureFallbackSprites().GetWarriorSprite(unitClass, faction);
        }

        private bool HasCustomUnitSprite(UnitClass unitClass)
        {
            return _visualSource != null && _visualSource.HasCustomUnitSprite(unitClass);
        }

        private Sprite ResolveSkillIconSprite(SkillType skillType)
        {
            if (_visualSource != null)
            {
                return _visualSource.GetSkillIconSprite(skillType);
            }

            return EnsureFallbackSprites().GetSkillIconSprite(skillType);
        }

        private Sprite ResolveBorderFrameSprite()
        {
            return ResolveUiSprite(UiSpriteKind.SelectionFrame);
        }

        private Sprite ResolveUnitDiscSprite()
        {
            return EnsureFallbackSprites().GetUnitDiscSprite();
        }

        private Sprite ResolveGameLogoSprite()
        {
            if (_gameLogoSprite != null)
            {
                return _gameLogoSprite;
            }

            if (_visualSource != null)
            {
                return _visualSource.GetGameLogoSprite();
            }

            return EnsureFallbackSprites().GetGameLogoSprite();
        }

        private ProceduralHexSpriteFactory EnsureFallbackSprites()
        {
            if (_fallbackSprites == null)
            {
                _fallbackSprites = new ProceduralHexSpriteFactory();
            }

            return _fallbackSprites;
        }

        private ProceduralUiSpriteFactory EnsureUiSprites()
        {
            if (_uiSprites == null)
            {
                _uiSprites = new ProceduralUiSpriteFactory();
            }

            return _uiSprites;
        }

        public static readonly Color ColMedievalCreamText = new Color(0.98f, 0.953f, 0.878f, 1.0f);
        public static readonly Color ColMedievalTextShadow = new Color(0.09f, 0.06f, 0.04f, 0.85f);

        public static ColorBlock CreateMedievalButtonColorBlock()
        {
            return new ColorBlock
            {
                colorMultiplier = 1.12f,
                fadeDuration = 0.1f,
                normalColor = new Color(0.89f, 0.89f, 0.89f, 1.0f),
                highlightedColor = new Color(1.00f, 0.98f, 0.92f, 1.0f),
                pressedColor = new Color(0.72f, 0.69f, 0.65f, 1.0f),
                selectedColor = new Color(0.94f, 0.92f, 0.88f, 1.0f),
                disabledColor = new Color(0.52f, 0.48f, 0.44f, 0.68f)
            };
        }

        public static void ApplyMedievalButtonTextStyle(Button button)
        {
            if (button == null)
            {
                return;
            }

            Text txt = button.GetComponentInChildren<Text>(includeInactive: true);
            if (txt == null)
            {
                return;
            }

            txt.color = ColMedievalCreamText;
            Shadow shadow = txt.GetComponent<Shadow>();
            if (shadow == null)
            {
                shadow = txt.gameObject.AddComponent<Shadow>();
            }

            shadow.effectColor = ColMedievalTextShadow;
            shadow.effectDistance = new Vector2(1.0f, -1.5f);
        }

        public static UiSpriteKind ResolveMedievalButtonKind(string buttonName)
        {
            if (string.IsNullOrEmpty(buttonName))
            {
                return UiSpriteKind.ButtonStandard;
            }

            if (buttonName == "BtnNewCampaign" ||
                buttonName == "BtnContinueCampaign" ||
                buttonName == "BtnStartBattle" ||
                buttonName == "BtnEndTurn" ||
                buttonName == "BtnResume" ||
                buttonName == "BtnNextLevel" ||
                buttonName == "BtnConfirmSave" ||
                buttonName == "BtnConfirmPlayerName" ||
                buttonName == "BtnRetryBootstrap" ||
                buttonName == "BtnNextStep")
            {
                return UiSpriteKind.ButtonPrimary;
            }

            if (buttonName == "BtnExitGame" ||
                buttonName == "BtnClearSquad" ||
                buttonName == "BtnPause" ||
                buttonName == "BtnTacticalSkill2" ||
                buttonName == "BtnPauseMainMenu" ||
                buttonName == "BtnResetHighScores" ||
                buttonName == "BtnSlotSecondary" ||
                buttonName == "BtnExitOnStartupError" ||
                buttonName.StartsWith("BtnRemove_", StringComparison.Ordinal))
            {
                return UiSpriteKind.ButtonCrimson;
            }

            if (buttonName == "BtnMainMenuSettings" ||
                buttonName == "BtnMainMenuDifficulty" ||
                buttonName == "BtnBattleSquadPrep" ||
                buttonName == "BtnReplaySquadTutorial" ||
                buttonName == "BtnReplayBattleTutorial" ||
                buttonName == "BtnSkill1" ||
                buttonName == "BtnSkill2" ||
                buttonName == "BtnPauseRestart" ||
                buttonName == "BtnPauseSquadPrep" ||
                buttonName == "BtnReplay" ||
                buttonName == "BtnConfirmUnlockCode" ||
                buttonName == "BtnDifficultyModalUnlockCode" ||
                buttonName == "BtnHighScoresBack" ||
                buttonName.StartsWith("BtnAdd_", StringComparison.Ordinal))
            {
                return UiSpriteKind.ButtonBronze;
            }

            if (buttonName == "BtnContinue" ||
                buttonName == "BtnMainMenuAudio" ||
                buttonName == "BtnRemoveLastSlot" ||
                buttonName == "BtnSave" ||
                buttonName == "BtnLoad" ||
                buttonName == "BtnMuteAudio" ||
                buttonName == "BtnTacticalSkill1" ||
                buttonName == "BtnWait" ||
                buttonName == "BtnToggleBgmMute" ||
                buttonName == "BtnToggleSfxMute" ||
                buttonName == "BtnPauseSave" ||
                buttonName == "BtnPauseLoad" ||
                buttonName == "BtnResultHighScores" ||
                buttonName.StartsWith("BtnLevel", StringComparison.Ordinal))
            {
                return UiSpriteKind.ButtonIron;
            }

            return UiSpriteKind.ButtonStandard;
        }

        private Sprite GetCustomUiSpriteOverride(UiSpriteKind kind)
        {
            switch (kind)
            {
                case UiSpriteKind.MedievalBackdropPattern: return _customBackdropPatternSprite;
                case UiSpriteKind.BackdropVignette: return _customBackdropVignetteSprite;
                case UiSpriteKind.BackdropFrame: return _customBackdropFrameSprite;
                case UiSpriteKind.PanelCard: return _customPanelCardSprite;
                case UiSpriteKind.SubPanel: return _customSubPanelSprite;
                case UiSpriteKind.HudBar: return _customHudBarSprite;
                case UiSpriteKind.ButtonStandard: return _customButtonStandardSprite;
                case UiSpriteKind.ButtonPrimary: return _customButtonPrimarySprite;
                case UiSpriteKind.ButtonIron: return _customButtonIronSprite;
                case UiSpriteKind.ButtonCrimson: return _customButtonCrimsonSprite;
                case UiSpriteKind.ButtonBronze: return _customButtonBronzeSprite;
                case UiSpriteKind.SelectionFrame: return _customSelectionFrameSprite;
                case UiSpriteKind.DividerLine: return _customDividerLineSprite;
                case UiSpriteKind.ChromeTab: return _customChromeTabSprite;
                default: return null;
            }
        }

        internal Sprite ResolveSharedUiSprite(UiSpriteKind kind)
        {
            return ResolveUiSprite(kind);
        }

        internal Font ResolveSharedUiFont()
        {
            return ResolveUiFont();
        }

        private Sprite ResolveUiSprite(UiSpriteKind kind)
        {
            Sprite custom = GetCustomUiSpriteOverride(kind);
            return custom != null ? custom : EnsureUiSprites().GetSprite(kind);
        }

        private static void ApplySlicedUiSprite(Image img, Sprite sprite)
        {
            if (img == null || sprite == null)
            {
                return;
            }

            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }

        private void ApplyMinimalistUiThemeFallback()
        {
            ApplyBackdropTheme(_mainMenuPanel, isOverlay: false);
            ApplyBackdropTheme(_squadPrepPanel, isOverlay: false);
            ApplyBackdropTheme(_highScoresPanel, isOverlay: false);
            ApplyBackdropTheme(_pauseOverlayPanel, isOverlay: true);
            ApplyBackdropTheme(_resultOverlayPanel, isOverlay: true);
            ApplyBackdropTheme(_helpReferencePanel, isOverlay: true);
            ApplyBackdropTheme(_saveLoadModalPanel, isOverlay: true);
            ApplyBackdropTheme(_settingsModalPanel, isOverlay: true);
            ApplyBackdropTheme(_difficultyModalPanel, isOverlay: true);
            ApplyBackdropTheme(_playerNameModalPanel, isOverlay: true);

            ApplyPanelCardTheme(_mainMenuPanel, "MenuCard");
            ApplyPanelCardTheme(_squadPrepPanel, "SquadPrepCard");
            ApplyPanelCardTheme(_pauseOverlayPanel, "PauseCard");
            ApplyPanelCardTheme(_resultOverlayPanel, "ResultCard");
            ApplyPanelCardTheme(_highScoresPanel, "HighScoresCard");
            ApplyPanelCardTheme(_helpReferencePanel, "HelpCard");
            ApplyPanelCardTheme(_saveLoadModalPanel, "SaveLoadCard");
            ApplyPanelCardTheme(_settingsModalPanel, "SettingsCard");
            ApplyPanelCardTheme(_difficultyModalPanel, "DifficultyModalCard");
            ApplyPanelCardTheme(_playerNameModalPanel, "PlayerNameCard");

            ApplySubPanelTheme(_combatPreviewPanel);
            ApplySubPanelTheme(_notificationPanel);

            if (_battleHudPanel != null)
            {
                Sprite customHudBar = GetCustomUiSpriteOverride(UiSpriteKind.HudBar);
                Transform topBar = _battleHudPanel.transform.Find("TopBar");
                if (topBar != null)
                {
                    Image img = topBar.GetComponent<Image>();
                    if (img != null && (customHudBar != null || img.sprite == null || img.color.r < 0.55f))
                    {
                        ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.HudBar));
                        if (customHudBar == null)
                        {
                            img.color = new Color(1.0f, 1.0f, 1.0f, 0.96f);
                        }
                    }
                }

                Transform bottomBar = _battleHudPanel.transform.Find("BottomBar");
                if (bottomBar != null)
                {
                    Image img = bottomBar.GetComponent<Image>();
                    if (img != null && (customHudBar != null || img.sprite == null || img.color.r < 0.55f))
                    {
                        ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.HudBar));
                        if (customHudBar == null)
                        {
                            img.color = new Color(1.0f, 1.0f, 1.0f, 0.96f);
                        }
                    }

                    Transform selectedBox = bottomBar.Find("SelectedUnitBox");
                    if (selectedBox != null)
                    {
                        ApplySubPanelTheme(selectedBox.gameObject);
                    }
                }
            }

            ApplyButtonsTheme(_mainMenuPanel);
            ApplyButtonsTheme(_squadPrepPanel);
            ApplyButtonsTheme(_battleHudPanel);
            ApplyButtonsTheme(_pauseOverlayPanel);
            ApplyButtonsTheme(_resultOverlayPanel);
            ApplyButtonsTheme(_highScoresPanel);
            ApplyButtonsTheme(_helpReferencePanel);
            ApplyButtonsTheme(_saveLoadModalPanel);
            ApplyButtonsTheme(_settingsModalPanel);
            ApplyButtonsTheme(_difficultyModalPanel);
            ApplyButtonsTheme(_playerNameModalPanel);
        }

        private void ApplyBackdropTheme(GameObject panel, bool isOverlay)
        {
            if (panel == null)
            {
                return;
            }

            Sprite customBackdrop = GetCustomUiSpriteOverride(UiSpriteKind.BackdropVignette);
            Image bg = panel.GetComponent<Image>();
            if (bg != null && (customBackdrop != null || bg.sprite == null || (!isOverlay && bg.color.r < 0.5f) || (isOverlay && bg.color.r < 0.3f)))
            {
                bg.sprite = ResolveUiSprite(UiSpriteKind.BackdropVignette);
                bg.type = Image.Type.Simple;
                if (customBackdrop == null)
                {
                    bg.color = isOverlay
                        ? new Color(0.62f, 0.54f, 0.46f, 0.88f)
                        : Color.white;
                }
            }

            // Disable any legacy sci-fi hex pattern overlay from older scene snapshots
            Transform legacyHexPattern = panel.transform.Find("HexPatternOverlay");
            if (legacyHexPattern != null)
            {
                legacyHexPattern.gameObject.SetActive(false);
            }

            Sprite customPattern = GetCustomUiSpriteOverride(UiSpriteKind.MedievalBackdropPattern);
            Transform existingPattern = panel.transform.Find("MedievalPatternOverlay");
            if (existingPattern != null)
            {
                Image patternImg = existingPattern.GetComponent<Image>();
                if (patternImg != null && (customPattern != null || patternImg.sprite == null))
                {
                    patternImg.sprite = ResolveUiSprite(UiSpriteKind.MedievalBackdropPattern);
                    patternImg.type = Image.Type.Tiled;
                }
            }
            else
            {
                var patternGo = new GameObject("MedievalPatternOverlay", typeof(RectTransform), typeof(Image));
                patternGo.transform.SetParent(panel.transform, worldPositionStays: false);
                patternGo.transform.SetSiblingIndex(0);
                RectTransform rt = patternGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                Image patternImg = patternGo.GetComponent<Image>();
                patternImg.sprite = ResolveUiSprite(UiSpriteKind.MedievalBackdropPattern);
                patternImg.type = Image.Type.Tiled;
                patternImg.pixelsPerUnitMultiplier = 1.0f;
                patternImg.color = isOverlay
                    ? new Color(0.90f, 0.76f, 0.58f, 0.08f)
                    : new Color(0.95f, 0.82f, 0.62f, 0.18f);
                patternImg.raycastTarget = false;
            }

            Sprite customFrame = GetCustomUiSpriteOverride(UiSpriteKind.BackdropFrame);
            Transform existingFrame = panel.transform.Find("MedievalBackdropFrame");
            if (existingFrame != null)
            {
                Image frameImg = existingFrame.GetComponent<Image>();
                if (frameImg != null && (customFrame != null || frameImg.sprite == null))
                {
                    ApplySlicedUiSprite(frameImg, ResolveUiSprite(UiSpriteKind.BackdropFrame));
                }
            }
            else
            {
                var frameGo = new GameObject("MedievalBackdropFrame", typeof(RectTransform), typeof(Image));
                frameGo.transform.SetParent(panel.transform, worldPositionStays: false);
                frameGo.transform.SetSiblingIndex(Mathf.Min(1, panel.transform.childCount - 1));
                RectTransform frt = frameGo.GetComponent<RectTransform>();
                frt.anchorMin = Vector2.zero;
                frt.anchorMax = Vector2.one;
                frt.offsetMin = Vector2.zero;
                frt.offsetMax = Vector2.zero;
                Image frameImg = frameGo.GetComponent<Image>();
                ApplySlicedUiSprite(frameImg, ResolveUiSprite(UiSpriteKind.BackdropFrame));
                frameImg.color = isOverlay
                    ? new Color(0.90f, 0.82f, 0.70f, 0.55f)
                    : Color.white;
                frameImg.raycastTarget = false;
            }
        }

        private void ApplyPanelCardTheme(GameObject panel, string cardName)
        {
            if (panel == null)
            {
                return;
            }

            Transform card = panel.transform.Find(cardName);
            if (card == null)
            {
                return;
            }

            Sprite customCard = GetCustomUiSpriteOverride(UiSpriteKind.PanelCard);
            Image img = card.GetComponent<Image>();
            if (img != null && (customCard != null || img.sprite == null || img.color.r < 0.55f))
            {
                ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.PanelCard));
                if (customCard == null)
                {
                    img.color = new Color(1.0f, 1.0f, 1.0f, 0.98f);
                }
            }

            Sprite customDivider = GetCustomUiSpriteOverride(UiSpriteKind.DividerLine);
            if (customDivider != null)
            {
                for (int i = 0; i < card.childCount; i++)
                {
                    Transform child = card.GetChild(i);
                    if (child.name.EndsWith("Divider", StringComparison.Ordinal) ||
                        child.name == "HelpAccentRule")
                    {
                        ApplySlicedUiSprite(child.GetComponent<Image>(), customDivider);
                    }
                }
            }
        }

        private void ApplySubPanelTheme(GameObject box)
        {
            if (box == null)
            {
                return;
            }

            Sprite customSub = GetCustomUiSpriteOverride(UiSpriteKind.SubPanel);
            Image img = box.GetComponent<Image>();
            if (img != null && (customSub != null || img.sprite == null))
            {
                ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.SubPanel));
                if (customSub == null)
                {
                    img.color = new Color(0.28f, 0.22f, 0.17f, 0.96f);
                }
            }
        }

        private void ApplyButtonsTheme(GameObject panel)
        {
            if (panel == null)
            {
                return;
            }

            Button[] buttons = panel.GetComponentsInChildren<Button>(includeInactive: true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].name.StartsWith("BtnHighScoreTab_", StringComparison.Ordinal) ||
                    buttons[i].name.StartsWith("BtnDifficulty", StringComparison.Ordinal))
                {
                    continue;
                }

                Image img = buttons[i].GetComponent<Image>();
                if (img == null)
                {
                    continue;
                }

                UiSpriteKind kind = ResolveMedievalButtonKind(buttons[i].name);
                Sprite custom = GetCustomUiSpriteOverride(kind);
                bool needsMedievalUpgrade =
                    custom != null ||
                    img.sprite == null ||
                    img.color.r < 0.95f ||
                    img.color.g < 0.95f ||
                    img.color.b < 0.95f;

                if (needsMedievalUpgrade)
                {
                    ApplySlicedUiSprite(img, ResolveUiSprite(kind));
                    if (custom == null)
                    {
                        img.color = Color.white;
                    }

                    buttons[i].colors = CreateMedievalButtonColorBlock();
                    ApplyMedievalButtonTextStyle(buttons[i]);
                }
            }
        }

        private Font ResolveUiFont()
        {
            if (_squadPrepSummaryText != null && _squadPrepSummaryText.font != null)
            {
                return _squadPrepSummaryText.font;
            }

            if (_selectedUnitText != null && _selectedUnitText.font != null)
            {
                return _selectedUnitText.font;
            }

            Font builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return builtin != null ? builtin : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private Text CreateRuntimeText(
            string name,
            Transform parent,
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
            txt.font = ResolveUiFont();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            return txt;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Destroy(parent.GetChild(i).gameObject);
            }
        }

        private static string FormatShortSkillTitle(SkillType skillType, string fallbackId)
        {
            switch (skillType)
            {
                case SkillType.Heal: return "Hồi máu";
                case SkillType.AttackBuff: return "Tăng Công";
                case SkillType.Whirlwind: return "Chém Quay";
                case SkillType.PiercingThrust: return "Đâm Xuyên";
                case SkillType.Guard: return "Khiên Đỡ 1Đ";
                case SkillType.RetreatShot: return "Bắn & Lùi";
                case SkillType.SiegeQuake: return "Địa Chấn";
                case SkillType.StoneBarrage: return "Pháo Bắn Đá";
                case SkillType.FireArrowVolley: return "Mưa Tên Lửa";
                default: return fallbackId;
            }
        }

        private static string FormatSkillStatus(ISkill skill)
        {
            if (skill.IsExhausted)
            {
                return $"Hết 0/{skill.MaxUsesPerBattle}";
            }

            if (skill.CurrentCooldown > 0)
            {
                return $"CD {skill.CurrentCooldown}";
            }

            return skill.HasUsageLimit
                ? $"Sẵn sàng {skill.RemainingUses}/{skill.MaxUsesPerBattle}"
                : "Sẵn sàng";
        }

        private static string FormatShortVietnameseClass(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Sword: return "Kiếm";
                case UnitClass.Axe: return "Rìu";
                case UnitClass.Lance: return "Thương";
                case UnitClass.Archer: return "Cung";
                case UnitClass.Shield: return "Khiên";
                case UnitClass.Boss: return "Boss";
                default: return unitClass.ToString();
            }
        }

        private static string FormatUnitClassLabel(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Sword: return "Kiếm (Sword)";
                case UnitClass.Axe: return "Rìu (Axe)";
                case UnitClass.Lance: return "Thương (Lance)";
                case UnitClass.Archer: return "Cung (Archer)";
                case UnitClass.Shield: return "Khiên (Shield)";
                case UnitClass.Boss: return "Thủ lĩnh (Boss)";
                default: return unitClass.ToString();
            }
        }

        public static string FormatObjective(ObjectiveType objectiveType)
        {
            switch (objectiveType)
            {
                case ObjectiveType.Elimination:
                    return "Tiêu diệt toàn bộ quân địch";
                case ObjectiveType.Defense:
                    return "Bảo vệ Thành trì & diệt hết địch";
                case ObjectiveType.BossKill:
                    return "Hạ gục Thủ lĩnh Công thành (Boss)";
                default:
                    return objectiveType.ToString();
            }
        }
    }
}
