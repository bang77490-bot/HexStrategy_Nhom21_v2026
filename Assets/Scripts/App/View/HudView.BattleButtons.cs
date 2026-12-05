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
                        UiSpriteKind.ButtonBronze,
                        fontSize: 18,
                        preferredWidth: 148f,
                        preferredHeight: 0f,
                        siblingIndex: squadIdx);
                    _battleSquadPrepButton.onClick.AddListener(TriggerReturnToSquadPrep);
                }
            }

            if (topBar != null && _replayBattleTutorialButton == null)
            {
                Transform existingReplay = topBar.Find("BtnReplayBattleTutorial");
                if (existingReplay != null)
                {
                    _replayBattleTutorialButton = existingReplay.GetComponent<Button>();
                }
                else
                {
                    Transform btnHelp = topBar.Find("BtnHelp");
                    int hdIdx = btnHelp != null ? btnHelp.GetSiblingIndex() : Mathf.Max(1, topBar.childCount - 2);
                    _replayBattleTutorialButton = CreateRuntimeActionButton(
                        topBar,
                        "BtnReplayBattleTutorial",
                        "? HD",
                        UiSpriteKind.ButtonBronze,
                        fontSize: 16,
                        preferredWidth: 74f,
                        preferredHeight: 0f,
                        siblingIndex: hdIdx);
                    _replayBattleTutorialButton.onClick.AddListener(TriggerReplayBattleTutorial);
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
                        UiSpriteKind.ButtonIron,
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
                        UiSpriteKind.ButtonCrimson,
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
                UiSpriteKind.ButtonBronze,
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
            UiSpriteKind buttonKind,
            int fontSize,
            float preferredWidth,
            float preferredHeight,
            int siblingIndex)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, worldPositionStays: false);
            btnGo.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));

            Image img = btnGo.GetComponent<Image>();
            ApplySlicedUiSprite(img, ResolveUiSprite(buttonKind));
            img.color = Color.white;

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
            btn.colors = CreateMedievalButtonColorBlock();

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
            txt.color = ColMedievalCreamText;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            ApplyMedievalButtonTextStyle(btn);

            return btn;
        }

        private void EnsureSkillButtonIconsBound()
        {
            EnsureSingleSkillButtonIcon(_skill1Button, ref _skill1Icon);
            EnsureSingleSkillButtonIcon(_skill2Button, ref _skill2Icon);
            EnsureSingleSkillButtonIcon(_tacticalSkill1Button, ref _tacticalSkill1Icon);
            EnsureSingleSkillButtonIcon(_tacticalSkill2Button, ref _tacticalSkill2Icon);

            EnsureSingleSkillReadyGlow(_skill2Button, ref _skill2ReadyGlow);
            EnsureSingleSkillReadyGlow(_tacticalSkill1Button, ref _tacticalSkill1ReadyGlow);
            EnsureSingleSkillReadyGlow(_tacticalSkill2Button, ref _tacticalSkill2ReadyGlow);

            EnsureSkill1HealSubtitleBound();
            EnsureSkill2HintBound();
            EnsureSkillRightClickHandlersBound();
        }

        private void EnsureSingleSkillReadyGlow(Button button, ref Image glowRef)
        {
            if (button == null)
            {
                return;
            }

            if (glowRef == null)
            {
                Transform existing = button.transform.Find("SkillReadyGlow");
                if (existing != null)
                {
                    glowRef = existing.GetComponent<Image>();
                }
                else
                {
                    var glowGo = new GameObject("SkillReadyGlow", typeof(RectTransform), typeof(Image));
                    glowGo.transform.SetParent(button.transform, worldPositionStays: false);
                    glowGo.transform.SetAsLastSibling();
                    RectTransform grt = glowGo.GetComponent<RectTransform>();
                    grt.anchorMin = Vector2.zero;
                    grt.anchorMax = Vector2.one;
                    grt.offsetMin = new Vector2(-3f, -3f);
                    grt.offsetMax = new Vector2(3f, 3f);

                    glowRef = glowGo.GetComponent<Image>();
                    ApplySlicedUiSprite(glowRef, ResolveBorderFrameSprite());
                    glowRef.color = new Color(1.0f, 0.84f, 0.24f, 0.92f);
                    glowRef.raycastTarget = false;
                    glowRef.enabled = false;
                }
            }
        }

        public void TriggerSkillReadyFlash(float duration = 1.6f)
        {
            _skillReadyFlashTimer = Mathf.Max(_skillReadyFlashTimer, Mathf.Max(0.4f, duration));
            if (_activeSession != null)
            {
                RefreshTacticalSkillButtons(_activeSession);
            }
        }

        private void UpdateSkillReadyGlowVisuals()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.5f);
            float flashBoost = _skillReadyFlashTimer > 0f ? Mathf.Clamp01(_skillReadyFlashTimer / 0.8f) : 0f;
            Color glowColor = Color.Lerp(
                new Color(0.95f, 0.72f, 0.20f, 0.72f + 0.24f * pulse),
                new Color(1.0f, 0.97f, 0.68f, 1.0f),
                Mathf.Max(pulse * 0.55f, flashBoost));

            ApplyGlowState(_skill2ReadyGlow, _isSkill2RecentlyReady, glowColor);
            ApplyGlowState(_tacticalSkill1ReadyGlow, _isTactical1RecentlyReady, glowColor);
            ApplyGlowState(_tacticalSkill2ReadyGlow, _isTactical2RecentlyReady, glowColor);
        }

        private static void ApplyGlowState(Image glow, bool visible, Color glowColor)
        {
            if (glow == null)
            {
                return;
            }

            glow.enabled = visible;
            if (visible)
            {
                glow.color = glowColor;
            }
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

                    Text label = FindPrimaryButtonLabel(button);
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
            UiSpriteKind buttonKind,
            int siblingIndex)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, worldPositionStays: false);
            btnGo.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));

            Image img = btnGo.GetComponent<Image>();
            ApplySlicedUiSprite(img, ResolveUiSprite(buttonKind));
            img.color = Color.white;

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.preferredWidth = 178f;
            le.minWidth = 160f;
            le.flexibleWidth = 0f;

            Button btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = CreateMedievalButtonColorBlock();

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
            txt.color = ColMedievalCreamText;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            ApplyMedievalButtonTextStyle(btn);

            return btn;
        }

        private bool UpdateTacticalButton(
            Button button,
            Image icon,
            Image readyGlow,
            IReadOnlyList<ISkill> tacticalSkills,
            int index,
            string displayTitle,
            SkillType fallbackType,
            bool canCast,
            string activeTacticalSkillId)
        {
            if (button == null)
            {
                return false;
            }

            bool isRecentlyReady = false;
            Text label = FindPrimaryButtonLabel(button);
            if (tacticalSkills != null && index < tacticalSkills.Count)
            {
                ISkill skill = tacticalSkills[index];
                bool readyNow = canCast && skill.IsReady;
                button.interactable = readyNow;
                bool isArmed = !string.IsNullOrEmpty(activeTacticalSkillId) &&
                               string.Equals(activeTacticalSkillId, skill.SkillId, StringComparison.Ordinal);
                isRecentlyReady = readyNow &&
                                  !isArmed &&
                                  _activeSession != null &&
                                  _activeSession.IsTacticalSkillRecentlyReady(skill.SkillId);
                if (label != null)
                {
                    string statusText = isArmed
                        ? "Đang chọn..."
                        : (isRecentlyReady ? "Sẵn sàng ★" : FormatSkillStatus(skill));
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

            if (readyGlow != null)
            {
                readyGlow.enabled = isRecentlyReady;
            }

            return isRecentlyReady;
        }
    }
}
