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
        public void ShowHighScores(IReadOnlyList<HighScoreEntry> entries)
        {
            ShowAiActionBanner(null);
            SetScreen(AppScreenState.HighScores);
            if (_highScoresText == null)
            {
                return;
            }

            if (entries == null || entries.Count == 0)
            {
                _highScoresText.text = "Chưa có kỷ lục nào — Hãy hoàn thành màn đầu tiên!";
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("BẢNG XẾP HẠNG TOP 10");
            for (int i = 0; i < entries.Count; i++)
            {
                HighScoreEntry e = entries[i];
                sb.AppendLine(
                    $"#{i + 1}  {e.PlayerName} | {e.LevelId} | {e.Score} điểm | {e.TurnsUsed} lượt | Sống: {e.SurvivingUnits}");
            }

            _highScoresText.text = sb.ToString();
        }

        public void ShowBattleResult(
            BattleOutcome outcome,
            ScoreBreakdown breakdown,
            int levelIndex,
            bool hasNextLevel)
        {
            ShowAiActionBanner(null);
            SetScreen(AppScreenState.Result);
            EnsureResultHeaderElementsBound();

            bool isVictory = outcome == BattleOutcome.Victory;
            if (_nextLevelButton != null)
            {
                _nextLevelButton.gameObject.SetActive(isVictory && hasNextLevel);
            }

            ApplyResultBannerTheme(isVictory, levelIndex, hasNextLevel);

            if (_resultSummaryText != null)
            {
                _resultSummaryText.supportRichText = true;
                _resultSummaryText.color = isVictory ? ColVictorySummaryText : ColDefeatSummaryText;

                string commanderLine = $"Chỉ huy: <b>{_currentPlayerName}</b>\n";
                if (isVictory)
                {
                    _resultSummaryText.text = commanderLine + FormatVictorySummary(breakdown);
                }
                else
                {
                    _resultSummaryText.text =
                        commanderLine +
                        "<color=#D96A66><b>Tổng điểm màn: 0</b></color>\n\n" +
                        "Phòng tuyến đã thất thủ trước quân địch.\n" +
                        "Hãy điều chỉnh đội hình hoặc vị trí chiến thuật rồi thử lại!";
                }
            }
        }

        public static string FormatVictorySummary(ScoreBreakdown breakdown)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Điểm hoàn thành: +{breakdown.BaseClearScore}");
            sb.AppendLine($"Tiêu diệt địch: +{breakdown.KillScore}");
            sb.AppendLine($"Quân sống sót: +{breakdown.SurvivalScore}");
            sb.AppendLine($"Thưởng vượt lượt chuẩn: +{breakdown.ParTurnScore}");
            sb.AppendLine($"Đánh kẹp đôi (Flank): +{breakdown.FlankScore}");

            sb.AppendLine();
            sb.Append($"<color=#FFE066><b>TỔNG ĐIỂM: {breakdown.TotalScore}</b></color>");
            return sb.ToString();
        }

        private void ApplyResultBannerTheme(bool isVictory, int levelIndex, bool hasNextLevel)
        {
            if (_resultTitleText != null)
            {
                _resultTitleText.text = isVictory ? "VICTORY" : "DEFEAT";
                _resultTitleText.fontSize = 64;
                _resultTitleText.fontStyle = FontStyle.Bold;
                _resultTitleText.color = isVictory ? ColVictoryTitle : ColDefeatTitle;

                Outline outline = _resultTitleText.GetComponent<Outline>();
                if (outline == null)
                {
                    outline = _resultTitleText.gameObject.AddComponent<Outline>();
                    outline.effectDistance = new Vector2(2.5f, -2.5f);
                }
                outline.effectColor = isVictory ? ColVictoryTitleOutline : ColDefeatTitleOutline;

                Shadow shadow = _resultTitleText.GetComponent<Shadow>();
                if (shadow == null || ReferenceEquals(shadow, outline))
                {
                    Shadow[] shadows = _resultTitleText.GetComponents<Shadow>();
                    shadow = null;
                    for (int i = 0; i < shadows.Length; i++)
                    {
                        if (!(shadows[i] is Outline))
                        {
                            shadow = shadows[i];
                            break;
                        }
                    }

                    if (shadow == null)
                    {
                        shadow = _resultTitleText.gameObject.AddComponent<Shadow>();
                        shadow.effectDistance = new Vector2(0f, -5f);
                    }
                }
                shadow.effectColor = isVictory ? ColVictoryTitleShadow : ColDefeatTitleShadow;
            }

            if (_resultSubtitleText != null)
            {
                _resultSubtitleText.text = isVictory
                    ? (!hasNextLevel ? "CHIẾN THẮNG CHIẾN DỊCH — TOÀN THẮNG 7 MÀN!" : $"CHIẾN THẮNG MÀN {levelIndex}")
                    : $"THẤT BẠI Ở MÀN {levelIndex}";
                _resultSubtitleText.color = isVictory ? ColVictorySubtitle : ColDefeatSubtitle;
            }

            if (_resultBannerBackground != null)
            {
                _resultBannerBackground.color = isVictory ? ColVictoryBannerBg : ColDefeatBannerBg;
            }

            if (_resultBannerBorder != null)
            {
                _resultBannerBorder.color = isVictory ? ColVictoryBannerBorder : ColDefeatBannerBorder;
            }

            if (_resultDividerImage != null)
            {
                _resultDividerImage.color = isVictory ? ColVictoryDivider : ColDefeatDivider;
            }

            if (_resultOverlayPanel != null)
            {
                Transform cardTf = _resultOverlayPanel.transform.Find("ResultCard");
                if (cardTf != null)
                {
                    Image cardImg = cardTf.GetComponent<Image>();
                    if (cardImg != null)
                    {
                        cardImg.color = isVictory ? ColVictoryCardBg : ColDefeatCardBg;
                    }
                }
            }
        }

        private void EnsureResultHeaderElementsBound()
        {
            if (_resultOverlayPanel == null)
            {
                return;
            }

            Transform card = _resultOverlayPanel.transform.Find("ResultCard");
            if (card == null)
            {
                return;
            }

            if (_resultDividerImage == null)
            {
                Transform divTf = card.Find("ResultTitleDivider");
                if (divTf != null)
                {
                    _resultDividerImage = divTf.GetComponent<Image>();
                }
            }

            Transform bannerBox = card.Find("ResultBannerBox");
            if (bannerBox != null)
            {
                if (_resultBannerBackground == null) _resultBannerBackground = bannerBox.GetComponent<Image>();
                if (_resultBannerBorder == null)
                {
                    Transform borderTf = bannerBox.Find("ResultBannerBorder");
                    if (borderTf != null) _resultBannerBorder = borderTf.GetComponent<Image>();
                }

                Transform contentTf = bannerBox.Find("ResultBannerContent");
                if (contentTf != null)
                {
                    if (_resultTitleText == null)
                    {
                        Transform titleTf = contentTf.Find("ResultTitle");
                        if (titleTf != null) _resultTitleText = titleTf.GetComponent<Text>();
                    }

                    if (_resultSubtitleText == null)
                    {
                        Transform subTf = contentTf.Find("ResultSubtitle");
                        if (subTf != null) _resultSubtitleText = subTf.GetComponent<Text>();
                    }
                }

                return;
            }

            // Runtime upgrade for older saved scenes that still have a plain single-line ResultTitle
            Transform legacyTitle = card.Find("ResultTitle");
            if (legacyTitle == null)
            {
                return;
            }

            RectTransform cardRt = card.GetComponent<RectTransform>();
            if (cardRt != null && cardRt.sizeDelta.y < 756f)
            {
                cardRt.sizeDelta = new Vector2(Mathf.Max(cardRt.sizeDelta.x, 780f), 756f);
            }

            int insertIdx = legacyTitle.GetSiblingIndex();
            var bannerGo = new GameObject("ResultBannerBox", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            bannerGo.transform.SetParent(card, worldPositionStays: false);
            bannerGo.transform.SetSiblingIndex(insertIdx);
            Image bannerImg = bannerGo.GetComponent<Image>();
            ApplySlicedUiSprite(bannerImg, ResolveUiSprite(UiSpriteKind.SubPanel));
            bannerImg.color = ColVictoryBannerBg;
            bannerImg.raycastTarget = false;
            LayoutElement bannerLe = bannerGo.GetComponent<LayoutElement>();
            bannerLe.preferredHeight = 128f;
            bannerLe.minHeight = 128f;
            _resultBannerBackground = bannerImg;

            var borderGo = new GameObject("ResultBannerBorder", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(bannerGo.transform, worldPositionStays: false);
            RectTransform brt = borderGo.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            Image borderImg = borderGo.GetComponent<Image>();
            ApplySlicedUiSprite(borderImg, ResolveBorderFrameSprite());
            borderImg.color = ColVictoryBannerBorder;
            borderImg.raycastTarget = false;
            _resultBannerBorder = borderImg;

            var contentGo = new GameObject("ResultBannerContent", typeof(RectTransform), typeof(VerticalLayoutGroup));
            contentGo.transform.SetParent(bannerGo.transform, worldPositionStays: false);
            RectTransform crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;
            VerticalLayoutGroup cvlg = contentGo.GetComponent<VerticalLayoutGroup>();
            cvlg.spacing = 2f;
            cvlg.padding = new RectOffset(16, 16, 10, 10);
            cvlg.childAlignment = TextAnchor.MiddleCenter;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = true;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;

            legacyTitle.SetParent(contentGo.transform, worldPositionStays: false);
            _resultTitleText = legacyTitle.GetComponent<Text>();
            if (_resultTitleText != null)
            {
                _resultTitleText.fontSize = 64;
                _resultTitleText.fontStyle = FontStyle.Bold;
                _resultTitleText.alignment = TextAnchor.MiddleCenter;
                _resultTitleText.raycastTarget = false;
            }
            LayoutElement titleLe = legacyTitle.GetComponent<LayoutElement>() ?? legacyTitle.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = 74f;
            titleLe.minHeight = 74f;

            _resultSubtitleText = CreateRuntimeText(
                "ResultSubtitle",
                contentGo.transform,
                string.Empty,
                20,
                FontStyle.Bold,
                ColVictorySubtitle,
                TextAnchor.MiddleCenter,
                preferredHeight: 28f);
        }

        public void ShowNotification(string message, bool isError = false, float? durationOverride = null)
        {
            _isAiActionBannerActive = false;
            _lastNotification = message ?? string.Empty;
            float duration = durationOverride ?? _notificationDuration;
            _lastNotificationDuration = duration;
            _notificationTimer = duration;

            if (_notificationPanel != null)
            {
                _notificationPanel.SetActive(!string.IsNullOrEmpty(_lastNotification));
            }

            if (_notificationText != null)
            {
                _notificationText.text = _lastNotification;
                _notificationText.color = isError
                    ? new Color(1.0f, 0.35f, 0.35f, 1f)
                    : ColMedievalCreamText;
            }
        }


        public void ShowStartupError(string message)
        {
            _lastStartupErrorMessage = string.IsNullOrWhiteSpace(message)
                ? "Không thể nạp dữ liệu khởi động trò chơi. Vui lòng kiểm tra lại tệp cấu hình và thử lại."
                : message;

            ShowAiActionBanner(null);
            HideCombatPreview();
            _isHelpVisible = false;
            SetActiveSafe(_helpReferencePanel, false);
            _notificationTimer = 0f;
            SetActiveSafe(_notificationPanel, false);

            EnsureStartupErrorOverlayCreated();
            if (_startupErrorBodyText != null)
            {
                _startupErrorBodyText.text = _lastStartupErrorMessage;
            }

            SetScreen(AppScreenState.StartupError);
        }

        public void HideStartupError()
        {
            _lastStartupErrorMessage = string.Empty;
            SetActiveSafe(_startupErrorPanel, false);
        }

        private void EnsureStartupErrorOverlayCreated()
        {
            if (_startupErrorPanel != null)
            {
                return;
            }

            Transform canvasParent = BattleHudCanvasRoot;
            if (canvasParent == null && _mainMenuPanel != null)
            {
                canvasParent = _mainMenuPanel.transform.parent;
            }

            if (canvasParent == null)
            {
                Canvas anyCanvas = FindAnyObjectByType<Canvas>();
                if (anyCanvas != null)
                {
                    canvasParent = anyCanvas.transform;
                }
            }

            if (canvasParent == null)
            {
                return;
            }

            var overlay = new GameObject("StartupErrorPanel", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvasParent, worldPositionStays: false);
            overlay.transform.SetAsLastSibling();
            RectTransform overlayRt = overlay.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;
            Image backdrop = overlay.GetComponent<Image>();
            backdrop.color = new Color(0.54f, 0.44f, 0.38f, 0.94f);
            backdrop.raycastTarget = true;
            ApplyBackdropTheme(overlay, isOverlay: true);

            var card = new GameObject("StartupErrorCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(760f, 340f);
            Image cardBg = card.GetComponent<Image>();
            cardBg.color = new Color(0.86f, 0.62f, 0.58f, 0.98f);
            ApplySlicedUiSprite(cardBg, ResolveUiSprite(UiSpriteKind.PanelCard));

            VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 28, 28);
            vlg.spacing = 18f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateRuntimeText(
                "Title",
                card.transform,
                "LỖI DỮ LIỆU KHỞI ĐỘNG",
                30,
                FontStyle.Bold,
                new Color(1.0f, 0.78f, 0.42f, 1.0f),
                TextAnchor.MiddleCenter,
                preferredHeight: 44f);

            _startupErrorBodyText = CreateRuntimeText(
                "Message",
                card.transform,
                _lastStartupErrorMessage,
                21,
                FontStyle.Normal,
                new Color(0.97f, 0.94f, 0.88f, 1.0f),
                TextAnchor.MiddleCenter,
                preferredHeight: 132f);

            var btnRow = new GameObject("ButtonRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            btnRow.transform.SetParent(card.transform, worldPositionStays: false);
            btnRow.GetComponent<LayoutElement>().preferredHeight = 56f;
            HorizontalLayoutGroup hlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Button retryBtn = CreateRuntimeActionButton(
                btnRow.transform,
                "BtnRetryBootstrap",
                "THỬ NẠP LẠI",
                UiSpriteKind.ButtonPrimary,
                fontSize: 20,
                preferredWidth: 0f,
                preferredHeight: 54f,
                siblingIndex: 0);
            retryBtn.onClick.AddListener(TriggerRetryBootstrap);

            Button exitBtn = CreateRuntimeActionButton(
                btnRow.transform,
                "BtnExitOnStartupError",
                "THOÁT GAME",
                UiSpriteKind.ButtonCrimson,
                fontSize: 20,
                preferredWidth: 0f,
                preferredHeight: 54f,
                siblingIndex: 1);
            exitBtn.onClick.AddListener(TriggerExitGame);

            _startupErrorPanel = overlay;
        }
    }
}
