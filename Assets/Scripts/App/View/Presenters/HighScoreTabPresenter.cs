using System;
using System.Collections.Generic;
using System.Text;
using HexStrategy.Core.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace HexStrategy.App.View.Presenters
{
    /// <summary>
    /// Presents the 7 Chrome-tabbed High Scores screen (independent Top 10 per level)
    /// while preserving fixed left-to-right tab ordering and high-contrast legibility.
    /// </summary>
    public sealed class HighScoreTabPresenter
    {
        private static readonly Color ColHighScoreTabActiveBg = new Color(0.98f, 0.93f, 0.80f, 1.0f);
        private static readonly Color ColHighScoreTabActiveText = new Color(0.110f, 0.098f, 0.090f, 1.0f);
        private static readonly Color ColHighScoreTabInactiveBg = new Color(0.42f, 0.34f, 0.27f, 0.92f);
        private static readonly Color ColHighScoreTabInactiveText = new Color(0.95f, 0.90f, 0.80f, 0.94f);

        private readonly HudView _view;
        private readonly Dictionary<string, IReadOnlyList<HighScoreEntry>> _highScoresByLevel =
            new Dictionary<string, IReadOnlyList<HighScoreEntry>>(StringComparer.OrdinalIgnoreCase);
        private int _activeHighScoreTabLevelIndex = 1;

        public HighScoreTabPresenter(HudView view)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public int ActiveHighScoreTabLevelIndex => _activeHighScoreTabLevelIndex;

        public void ShowHighScores(IReadOnlyList<HighScoreEntry> entries)
        {
            var bucketed = new Dictionary<string, IReadOnlyList<HighScoreEntry>>(StringComparer.OrdinalIgnoreCase);
            var lists = new Dictionary<string, List<HighScoreEntry>>(StringComparer.OrdinalIgnoreCase);
            int initialLevel = 1;

            if (entries != null && entries.Count > 0)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    HighScoreEntry e = entries[i];
                    if (string.IsNullOrWhiteSpace(e.LevelId))
                    {
                        continue;
                    }

                    if (!lists.TryGetValue(e.LevelId, out List<HighScoreEntry> list))
                    {
                        list = new List<HighScoreEntry>();
                        lists[e.LevelId] = list;
                    }

                    list.Add(e);
                }

                for (int lvl = 1; lvl <= CampaignProfile.MaxLevelIndex; lvl++)
                {
                    string key = $"level_{lvl:D2}";
                    if (lists.ContainsKey(key))
                    {
                        initialLevel = lvl;
                        break;
                    }
                }

                foreach (KeyValuePair<string, List<HighScoreEntry>> kv in lists)
                {
                    bucketed[kv.Key] = kv.Value;
                }
            }

            ShowHighScoresByLevel(bucketed, initialLevel);
        }

        public void ShowHighScoresByLevel(
            IReadOnlyDictionary<string, IReadOnlyList<HighScoreEntry>> scoresByLevel,
            int initialLevelIndex = 1)
        {
            _highScoresByLevel.Clear();
            if (scoresByLevel != null)
            {
                foreach (KeyValuePair<string, IReadOnlyList<HighScoreEntry>> kv in scoresByLevel)
                {
                    if (!string.IsNullOrWhiteSpace(kv.Key))
                    {
                        _highScoresByLevel[kv.Key] = kv.Value ?? Array.Empty<HighScoreEntry>();
                    }
                }
            }

            _view.HideDifficultyModal();
            _view.ShowAiActionBanner(null);
            _view.SetScreen(AppScreenState.HighScores);
            EnsureHighScoreTabsReady();
            SelectHighScoreTab(Mathf.Clamp(initialLevelIndex, CampaignProfile.MinLevelIndex, CampaignProfile.MaxLevelIndex));
        }

        public void SelectHighScoreTab(int levelIndex)
        {
            _activeHighScoreTabLevelIndex = Mathf.Clamp(levelIndex, CampaignProfile.MinLevelIndex, CampaignProfile.MaxLevelIndex);
            string levelId = $"level_{_activeHighScoreTabLevelIndex:D2}";

            Sprite chromeTabSprite = _view.ResolveUiSprite(UiSpriteKind.ChromeTab);
            Button[] tabButtons = _view.HighScoreTabButtonsArray;
            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    Button btn = tabButtons[i];
                    if (btn == null)
                    {
                        continue;
                    }

                    bool isActive = (i + 1) == _activeHighScoreTabLevelIndex;
                    Image bg = btn.GetComponent<Image>();
                    if (bg != null)
                    {
                        HudView.ApplySlicedUiSprite(bg, chromeTabSprite);
                        bg.color = isActive ? ColHighScoreTabActiveBg : ColHighScoreTabInactiveBg;
                    }

                    Text tabTxt = btn.GetComponentInChildren<Text>(includeInactive: true);
                    if (tabTxt != null)
                    {
                        tabTxt.color = isActive ? ColHighScoreTabActiveText : ColHighScoreTabInactiveText;
                        tabTxt.fontStyle = isActive ? FontStyle.Bold : FontStyle.Normal;
                    }

                    LayoutElement tabLe = btn.GetComponent<LayoutElement>();
                    if (tabLe != null)
                    {
                        tabLe.preferredHeight = isActive ? 48f : 42f;
                    }
                }
            }

            if (_view.HighScoresText == null)
            {
                return;
            }

            _highScoresByLevel.TryGetValue(levelId, out IReadOnlyList<HighScoreEntry> entries);
            if (entries == null || entries.Count == 0)
            {
                _view.HighScoresText.text = $"Chưa có kỷ lục cho Màn {_activeHighScoreTabLevelIndex} — Hãy chinh phục màn này!";
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"BẢNG XẾP HẠNG MÀN {_activeHighScoreTabLevelIndex} (TOP 10)");
            for (int i = 0; i < entries.Count; i++)
            {
                HighScoreEntry e = entries[i];
                string diffLabel = _view.SettingsPresenter.FormatDifficultyDisplayName(e.Difficulty);
                sb.AppendLine(
                    $"#{i + 1}  {e.PlayerName} [{diffLabel}] | {e.Score} điểm | {e.TurnsUsed} lượt | Sống: {e.SurvivingUnits}");
            }

            _view.HighScoresText.text = sb.ToString();
        }

        private void EnsureHighScoreTabsReady()
        {
            if (_view.HighScoresPanel == null)
            {
                return;
            }

            Transform card = _view.HighScoresPanel.transform.Find("HighScoresCard");
            if (card == null)
            {
                return;
            }

            Transform folder = card.Find("HighScoresTabFolder");
            if (folder != null)
            {
                Transform strip = folder.Find("HighScoresTabStrip");
                Button[] existingTabs = _view.HighScoreTabButtonsArray;
                if (strip != null && (existingTabs == null || existingTabs.Length != CampaignProfile.MaxLevelIndex))
                {
                    var bound = new Button[CampaignProfile.MaxLevelIndex];
                    for (int i = 0; i < CampaignProfile.MaxLevelIndex; i++)
                    {
                        bound[i] = strip.Find($"BtnHighScoreTab_{i + 1}")?.GetComponent<Button>();
                    }

                    _view.HighScoreTabButtonsArray = bound;
                }

                return;
            }

            Transform listBox = card.Find("HighScoresListBox");
            if (listBox == null)
            {
                return;
            }

            int listSibling = listBox.GetSiblingIndex();
            var folderGo = new GameObject("HighScoresTabFolder", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            folderGo.transform.SetParent(card, worldPositionStays: false);
            folderGo.transform.SetSiblingIndex(listSibling);
            LayoutElement folderLe = folderGo.GetComponent<LayoutElement>();
            folderLe.preferredHeight = 516f;
            folderLe.minHeight = 480f;
            folderLe.flexibleHeight = 1f;

            VerticalLayoutGroup folderVlg = folderGo.GetComponent<VerticalLayoutGroup>();
            folderVlg.spacing = 0f;
            folderVlg.padding = new RectOffset(0, 0, 0, 0);
            folderVlg.childAlignment = TextAnchor.UpperCenter;
            folderVlg.childControlWidth = true;
            folderVlg.childControlHeight = true;
            folderVlg.childForceExpandWidth = true;
            folderVlg.childForceExpandHeight = false;

            var stripGo = new GameObject("HighScoresTabStrip", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            stripGo.transform.SetParent(folderGo.transform, worldPositionStays: false);
            LayoutElement stripLe = stripGo.GetComponent<LayoutElement>();
            stripLe.preferredHeight = 48f;
            stripLe.minHeight = 48f;

            HorizontalLayoutGroup stripHlg = stripGo.GetComponent<HorizontalLayoutGroup>();
            stripHlg.spacing = 4f;
            stripHlg.padding = new RectOffset(8, 8, 0, 0);
            stripHlg.childAlignment = TextAnchor.LowerLeft;
            stripHlg.childControlWidth = true;
            stripHlg.childControlHeight = true;
            stripHlg.childForceExpandWidth = true;
            stripHlg.childForceExpandHeight = false;

            Sprite chromeTabSprite = _view.ResolveUiSprite(UiSpriteKind.ChromeTab);
            var tabButtons = new Button[CampaignProfile.MaxLevelIndex];
            for (int i = 0; i < CampaignProfile.MaxLevelIndex; i++)
            {
                int capturedLevel = i + 1;
                var tabGo = new GameObject($"BtnHighScoreTab_{capturedLevel}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                tabGo.transform.SetParent(stripGo.transform, worldPositionStays: false);

                LayoutElement tabLe = tabGo.GetComponent<LayoutElement>();
                tabLe.preferredHeight = 42f;
                tabLe.flexibleWidth = 1f;

                Image tabImg = tabGo.GetComponent<Image>();
                HudView.ApplySlicedUiSprite(tabImg, chromeTabSprite);
                tabImg.color = Color.white;

                Button tabBtn = tabGo.GetComponent<Button>();
                tabBtn.targetGraphic = tabImg;
                tabBtn.colors = HudView.CreateMedievalButtonColorBlock();
                tabBtn.onClick.AddListener(() => _view.SelectHighScoreTab(capturedLevel));

                _view.CreateRuntimeStretchedText(
                    "Label",
                    tabGo.transform,
                    $"Màn {capturedLevel}",
                    17,
                    FontStyle.Bold,
                    ColHighScoreTabInactiveText,
                    TextAnchor.MiddleCenter,
                    paddingX: 6f,
                    paddingY: 2f);

                tabButtons[i] = tabBtn;
            }

            _view.HighScoreTabButtonsArray = tabButtons;

            listBox.SetParent(folderGo.transform, worldPositionStays: false);
            LayoutElement lbLe = HudView.GetOrAddComponent<LayoutElement>(listBox);
            lbLe.preferredHeight = 468f;
            lbLe.minHeight = 430f;
            lbLe.flexibleHeight = 1f;

            Transform resetTf = card.Find("HighScoresFooter/BtnResetHighScores");
            if (resetTf != null)
            {
                Button resetBtn = resetTf.GetComponent<Button>();
                if (resetBtn != null)
                {
                    resetBtn.onClick.RemoveListener(_view.TriggerResetHighScores);
                    resetBtn.onClick.RemoveListener(_view.TriggerResetActiveLevelHighScores);
                    resetBtn.onClick.AddListener(_view.TriggerResetActiveLevelHighScores);
                }

                Text resetTxt = resetTf.GetComponentInChildren<Text>();
                if (resetTxt != null)
                {
                    resetTxt.text = "Đặt lại BXH Màn này";
                }
            }
        }
    }
}
