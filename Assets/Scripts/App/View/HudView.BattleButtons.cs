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
        // =====================================================================
        private void EnsureBattleHudActionButtonsBound()
        {
            if (_battleHudPanel == null)
            {
                return;
            }

            Transform topBar = _battleHudPanel.transform.Find("TopBar");
            if (topBar != null && _battleSquadPrepButton == null)
            {
                Transform existing = topBar.Find("BtnBattleSquadPrep");
                if (existing != null)
                {
                    _battleSquadPrepButton = existing.GetComponent<Button>();
                }
                else
                {
                    Transform btnLoad = topBar.Find("BtnLoad");
                    int squadIdx = btnLoad != null ? btnLoad.GetSiblingIndex() + 1 : Mathf.Max(1, topBar.childCount - 3);
                    _battleSquadPrepButton = CreateRuntimeActionButton(
                        topBar,
                        "BtnBattleSquadPrep",
                        "Đổi đội hình",
                        new Color(0.72f, 0.48f, 0.21f, 1.0f),
                        fontSize: 18,
                        preferredWidth: 148f,
                        preferredHeight: 0f,
                        siblingIndex: squadIdx);
                    _battleSquadPrepButton.onClick.AddListener(TriggerReturnToSquadPrep);
                }
            }

            Transform bottomBar = _battleHudPanel.transform.Find("BottomBar");
            if (bottomBar == null)
            {
                return;
            }

            if (_endTurnButton == null)
            {
                Transform endTurnTf = bottomBar.Find("BtnEndTurn");
                if (endTurnTf != null)
                {
                    _endTurnButton = endTurnTf.GetComponent<Button>();
                }
            }

            int insertIndex = _skill2Button != null
                ? _skill2Button.transform.GetSiblingIndex() + 1
                : bottomBar.childCount;

            if (_tacticalSkill1Button == null)
            {
                Transform existing = bottomBar.Find("BtnTacticalSkill1");
                if (existing != null)
                {
                    _tacticalSkill1Button = existing.GetComponent<Button>();
                }
                else
                {
                    _tacticalSkill1Button = CreateRuntimeTacticalButton(
                        bottomBar,
                        "BtnTacticalSkill1",
                        "[3] Pháo Bắn Đá\n(Sẵn sàng)",
                        new Color(0.18f, 0.29f, 0.44f, 1.0f),
                        insertIndex);
                    _tacticalSkill1Button.onClick.AddListener(() => TriggerTacticalSkillSlot(0));
                }
            }

            if (_tacticalSkill2Button == null)
            {
                Transform existing = bottomBar.Find("BtnTacticalSkill2");
                if (existing != null)
                {
                    _tacticalSkill2Button = existing.GetComponent<Button>();
                }
                else
                {
                    int idx2 = _tacticalSkill1Button != null
                        ? _tacticalSkill1Button.transform.GetSiblingIndex() + 1
                        : insertIndex + 1;
                    _tacticalSkill2Button = CreateRuntimeTacticalButton(
                        bottomBar,
                        "BtnTacticalSkill2",
                        "[4] Mưa Tên Lửa\n(Sẵn sàng)",
                        new Color(0.58f, 0.18f, 0.20f, 1.0f),
                        idx2);
                    _tacticalSkill2Button.onClick.AddListener(() => TriggerTacticalSkillSlot(1));
                }
            }
        }

        private void EnsurePauseOverlaySquadPrepButtonBound()
        {
            if (_pauseOverlayPanel == null || _pauseSquadPrepButton != null)
            {
                return;
            }

            Transform card = _pauseOverlayPanel.transform.Find("PauseCard");
            if (card == null)
            {
                return;
            }

            Transform existing = card.Find("BtnPauseSquadPrep");
            if (existing != null)
            {
                _pauseSquadPrepButton = existing.GetComponent<Button>();
                return;
            }

            RectTransform cardRt = card.GetComponent<RectTransform>();
            if (cardRt != null && cardRt.sizeDelta.y < 748f)
            {
                cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, 748f);
            }

            VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.spacing = 12f;
            }

            Transform restartTf = card.Find("BtnPauseRestart");
            int insertIdx = restartTf != null ? restartTf.GetSiblingIndex() + 1 : Mathf.Max(0, card.childCount - 3);
            _pauseSquadPrepButton = CreateRuntimeActionButton(
                card,
                "BtnPauseSquadPrep",
                "Chọn lại đội hình màn này",
                new Color(0.72f, 0.48f, 0.21f, 1.0f),
                fontSize: 21,
                preferredWidth: 0f,
                preferredHeight: 52f,
                siblingIndex: insertIdx);
            _pauseSquadPrepButton.onClick.AddListener(TriggerReturnToSquadPrep);
        }

        private Button CreateRuntimeActionButton(
            Transform parent,
            string name,
            string labelText,
            Color bgColor,
            int fontSize,
            float preferredWidth,
            float preferredHeight,
            int siblingIndex)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, worldPositionStays: false);
            btnGo.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));

            Image img = btnGo.GetComponent<Image>();
            ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.ButtonStandard));
            img.color = bgColor;

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            if (preferredWidth > 0f)
            {
                le.preferredWidth = preferredWidth;
                le.minWidth = preferredWidth;
                le.flexibleWidth = 0f;
            }

            if (preferredHeight > 0f)
            {
                le.preferredHeight = preferredHeight;
                le.minHeight = preferredHeight;
            }

            Button btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock colors = btn.colors;
            colors.normalColor = new Color(0.88f, 0.90f, 0.93f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.72f, 0.74f, 0.78f, 1f);
            colors.disabledColor = new Color(0.45f, 0.47f, 0.52f, 0.62f);
            btn.colors = colors;

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(btnGo.transform, worldPositionStays: false);
            RectTransform trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 4f);
            trt.offsetMax = new Vector2(-10f, -4f);

            Text txt = textGo.GetComponent<Text>();
            txt.font = ResolveUiFont();
            txt.text = labelText;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = new Color(0.96f, 0.93f, 0.86f, 1.0f);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            return btn;
        }

        private void EnsureSkillButtonIconsBound()
        {
            EnsureSingleSkillButtonIcon(_skill1Button, ref _skill1Icon);
            EnsureSingleSkillButtonIcon(_skill2Button, ref _skill2Icon);
            EnsureSingleSkillButtonIcon(_tacticalSkill1Button, ref _tacticalSkill1Icon);
            EnsureSingleSkillButtonIcon(_tacticalSkill2Button, ref _tacticalSkill2Icon);
        }

        private static void EnsureSingleSkillButtonIcon(Button button, ref Image iconRef)
        {
            if (button == null)
            {
                return;
            }

            if (iconRef == null)
            {
                Transform existing = button.transform.Find("SkillIcon");
                if (existing != null)
                {
                    iconRef = existing.GetComponent<Image>();
                }
                else
                {
                    var iconGo = new GameObject("SkillIcon", typeof(RectTransform), typeof(Image));
                    iconGo.transform.SetParent(button.transform, worldPositionStays: false);
                    RectTransform irt = iconGo.GetComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0f, 0.5f);
                    irt.anchorMax = new Vector2(0f, 0.5f);
                    irt.pivot = new Vector2(0f, 0.5f);
                    irt.anchoredPosition = new Vector2(8f, 0f);
                    irt.sizeDelta = new Vector2(44f, 44f);
                    iconRef = iconGo.GetComponent<Image>();
                    iconRef.preserveAspect = true;
                    iconRef.raycastTarget = false;

                    Text label = button.GetComponentInChildren<Text>();
                    if (label != null)
                    {
                        RectTransform lrt = label.rectTransform;
                        lrt.anchorMin = Vector2.zero;
                        lrt.anchorMax = Vector2.one;
                        lrt.offsetMin = new Vector2(56f, 4f);
                        lrt.offsetMax = new Vector2(-6f, -4f);
                        label.alignment = TextAnchor.MiddleLeft;
                    }
                }
            }
        }

        private Button CreateRuntimeTacticalButton(
            Transform parent,
            string name,
            string labelText,
            Color bgColor,
            int siblingIndex)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, worldPositionStays: false);
            btnGo.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));

            Image img = btnGo.GetComponent<Image>();
            ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.ButtonStandard));
            img.color = bgColor;

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.preferredWidth = 178f;
            le.minWidth = 160f;
            le.flexibleWidth = 0f;

            Button btn = btnGo.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.disabledColor = new Color(0.48f, 0.48f, 0.48f, 0.72f);
            btn.colors = colors;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(btnGo.transform, worldPositionStays: false);
            RectTransform trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 6f);
            trt.offsetMax = new Vector2(-8f, -6f);

            Text txt = textGo.GetComponent<Text>();
            txt.font = ResolveUiFont();
            txt.text = labelText;
            txt.fontSize = 15;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            return btn;
        }

        private void UpdateTacticalButton(
            Button button,
            Image icon,
            IReadOnlyList<ISkill> tacticalSkills,
            int index,
            string displayTitle,
            SkillType fallbackType,
            bool canCast,
            string activeTacticalSkillId)
        {
            if (button == null)
            {
                return;
            }

            Text label = button.GetComponentInChildren<Text>();
            if (tacticalSkills != null && index < tacticalSkills.Count)
            {
                ISkill skill = tacticalSkills[index];
                bool readyNow = canCast && skill.IsReady;
                button.interactable = readyNow;
                bool isArmed = !string.IsNullOrEmpty(activeTacticalSkillId) &&
                               string.Equals(activeTacticalSkillId, skill.SkillId, StringComparison.Ordinal);
                if (label != null)
                {
                    string statusText = isArmed ? "Đang chọn..." : FormatSkillStatus(skill);
                    label.text = $"{displayTitle}\n({statusText})";
                }

                if (icon != null)
                {
                    icon.enabled = true;
                    icon.sprite = ResolveSkillIconSprite(skill.SkillType);
                    icon.color = readyNow ? Color.white : new Color(0.60f, 0.60f, 0.64f, 0.72f);
                }
            }
            else
            {
                button.interactable = false;
                if (label != null)
                {
                    label.text = $"{displayTitle}\n(Trống)";
                }

                if (icon != null)
                {
                    icon.enabled = true;
                    icon.sprite = ResolveSkillIconSprite(fallbackType);
                    icon.color = new Color(0.50f, 0.50f, 0.55f, 0.50f);
                }
            }
        }
    }
}
