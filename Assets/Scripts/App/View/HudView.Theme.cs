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
        private Sprite ResolveUnitSprite(UnitClass unitClass)
        {
            if (_visualSource != null)
            {
                return _visualSource.GetUnitDisplaySprite(unitClass);
            }

            return EnsureFallbackSprites().GetUnitClassEmblemSprite(unitClass);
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

        private Sprite GetCustomUiSpriteOverride(UiSpriteKind kind)
        {
            switch (kind)
            {
                case UiSpriteKind.HexPatternTile: return _customBackdropPatternSprite;
                case UiSpriteKind.BackdropVignette: return _customBackdropVignetteSprite;
                case UiSpriteKind.PanelCard: return _customPanelCardSprite;
                case UiSpriteKind.SubPanel: return _customSubPanelSprite;
                case UiSpriteKind.HudBar: return _customHudBarSprite;
                case UiSpriteKind.ButtonStandard: return _customButtonStandardSprite;
                case UiSpriteKind.ButtonPrimary: return _customButtonPrimarySprite;
                case UiSpriteKind.SelectionFrame: return _customSelectionFrameSprite;
                case UiSpriteKind.DividerLine: return _customDividerLineSprite;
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
            ApplyBackdropTheme(_playerNameModalPanel, isOverlay: true);

            ApplyPanelCardTheme(_mainMenuPanel, "MenuCard");
            ApplyPanelCardTheme(_squadPrepPanel, "SquadPrepCard");
            ApplyPanelCardTheme(_pauseOverlayPanel, "PauseCard");
            ApplyPanelCardTheme(_resultOverlayPanel, "ResultCard");
            ApplyPanelCardTheme(_highScoresPanel, "HighScoresCard");
            ApplyPanelCardTheme(_helpReferencePanel, "HelpCard");
            ApplyPanelCardTheme(_saveLoadModalPanel, "SaveLoadCard");
            ApplyPanelCardTheme(_settingsModalPanel, "SettingsCard");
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
                    if (img != null && (customHudBar != null || img.sprite == null))
                    {
                        ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.HudBar));
                        if (customHudBar == null)
                        {
                            img.color = new Color(0.25f, 0.20f, 0.16f, 0.94f);
                        }
                    }
                }

                Transform bottomBar = _battleHudPanel.transform.Find("BottomBar");
                if (bottomBar != null)
                {
                    Image img = bottomBar.GetComponent<Image>();
                    if (img != null && (customHudBar != null || img.sprite == null))
                    {
                        ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.HudBar));
                        if (customHudBar == null)
                        {
                            img.color = new Color(0.25f, 0.20f, 0.16f, 0.94f);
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
            if (bg != null && (customBackdrop != null || bg.sprite == null))
            {
                bg.sprite = ResolveUiSprite(UiSpriteKind.BackdropVignette);
                bg.type = Image.Type.Simple;
                if (customBackdrop == null)
                {
                    bg.color = isOverlay
                        ? new Color(0.07f, 0.055f, 0.045f, 0.84f)
                        : new Color(0.11f, 0.085f, 0.065f, 0.96f);
                }
            }

            Sprite customPattern = GetCustomUiSpriteOverride(UiSpriteKind.HexPatternTile);
            Transform existingPattern = panel.transform.Find("HexPatternOverlay");
            if (existingPattern != null)
            {
                if (customPattern != null)
                {
                    Image patternImg = existingPattern.GetComponent<Image>();
                    if (patternImg != null)
                    {
                        patternImg.sprite = customPattern;
                        patternImg.type = Image.Type.Tiled;
                    }
                }
            }
            else
            {
                var patternGo = new GameObject("HexPatternOverlay", typeof(RectTransform), typeof(Image));
                patternGo.transform.SetParent(panel.transform, worldPositionStays: false);
                patternGo.transform.SetAsFirstSibling();
                RectTransform rt = patternGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                Image patternImg = patternGo.GetComponent<Image>();
                patternImg.sprite = ResolveUiSprite(UiSpriteKind.HexPatternTile);
                patternImg.type = Image.Type.Tiled;
                patternImg.pixelsPerUnitMultiplier = 1.0f;
                patternImg.color = isOverlay
                    ? new Color(0.72f, 0.57f, 0.38f, 0.09f)
                    : new Color(0.72f, 0.57f, 0.38f, 0.14f);
                patternImg.raycastTarget = false;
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
            if (img != null && (customCard != null || img.sprite == null))
            {
                ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.PanelCard));
                if (customCard == null)
                {
                    img.color = new Color(0.35f, 0.27f, 0.20f, 0.97f);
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

            Sprite customStd = GetCustomUiSpriteOverride(UiSpriteKind.ButtonStandard);
            Sprite customPri = GetCustomUiSpriteOverride(UiSpriteKind.ButtonPrimary);
            Button[] buttons = panel.GetComponentsInChildren<Button>(includeInactive: true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Image img = buttons[i].GetComponent<Image>();
                if (img == null)
                {
                    continue;
                }

                string n = buttons[i].name;
                bool isPrimary =
                    n == "BtnNewCampaign" ||
                    n == "BtnStartBattle" ||
                    n == "BtnEndTurn" ||
                    n == "BtnResume" ||
                    n == "BtnNextLevel" ||
                    n == "BtnHighScoresBack" ||
                    n == "BtnCloseHelp" ||
                    n == "BtnConfirmSave" ||
                    n == "BtnCloseSettings" ||
                    n == "BtnConfirmPlayerName";

                Sprite custom = isPrimary ? customPri : customStd;
                if (custom != null)
                {
                    ApplySlicedUiSprite(img, custom);
                }
                else if (img.sprite == null)
                {
                    ApplySlicedUiSprite(img, ResolveUiSprite(isPrimary ? UiSpriteKind.ButtonPrimary : UiSpriteKind.ButtonStandard));
                    Color c = img.color;
                    img.color = new Color(
                        Mathf.Min(1f, c.r * 1.32f),
                        Mathf.Min(1f, c.g * 1.32f),
                        Mathf.Min(1f, c.b * 1.32f),
                        c.a);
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

        private static string FormatObjective(ObjectiveType objectiveType, int targetTurns)
        {
            switch (objectiveType)
            {
                case ObjectiveType.Elimination:
                    return "Tiêu diệt toàn bộ địch";
                case ObjectiveType.Defense:
                    return $"Thủ thành giữ chốt {targetTurns} lượt";
                case ObjectiveType.BossKill:
                    return "Hạ gục Thủ lĩnh Công thành (Boss)";
                default:
                    return objectiveType.ToString();
            }
        }
    }
}
