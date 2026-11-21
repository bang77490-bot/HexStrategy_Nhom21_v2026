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
        public readonly struct HelpSectionSpec
        {
            public readonly string CardName;
            public readonly string Title;
            public readonly string BodyRichText;
            public readonly Color AccentColor;
            public readonly Color HeaderBgColor;

            public HelpSectionSpec(string cardName, string title, string bodyRichText, Color accentColor, Color headerBgColor)
            {
                CardName = cardName;
                Title = title;
                BodyRichText = bodyRichText;
                AccentColor = accentColor;
                HeaderBgColor = headerBgColor;
            }
        }

        public static HelpSectionSpec[] GetHelpSectionSpecs()
        {
            return new[]
            {
                new HelpSectionSpec(
                    "Card_CombatTerrain",
                    "I. CHIẾN ĐẤU, KHẮC CHẾ & ĐỊA HÌNH",
                    "<color=#F6C756><b>• Tam giác Vũ khí:</b></color> Kiếm (Sword) > Rìu (Axe) > Thương (Lance) > Kiếm\n" +
                    "  Khắc chế: <b>+25%</b> sát thương  |  Bị khắc: <b>-20%</b> sát thương.\n" +
                    "<color=#F6C756><b>• Đánh sườn / Kẹp đôi (Flanking):</b></color> Khi đánh cận chiến chủ động có đồng minh đứng cạnh mục tiêu ở góc sườn 120° hoặc đối diện 180° được <b>+20% ATK</b>.\n" +
                    "<color=#F6C756><b>• Cung thủ (Archer):</b></color> Tầm bắn <b>2 ô</b> (<b>2–3 ô</b> trên Đồi), bắn tầm xa <b>không bị cận chiến phản công</b>; không phản công cận chiến.\n" +
                    "<color=#F6C756><b>• Địa hình chiến thuật:</b></color>\n" +
                    "  - <b>Đồng bằng (Plain):</b> 1 MP, +0 DEF.\n" +
                    "  - <b>Rừng (Forest):</b> 2 MP, <b>+3 DEF</b> — lý tưởng để phòng thủ giữ tuyến.\n" +
                    "  - <b>Đồi (Hill):</b> 2 MP, <b>+2 DEF</b>, <b>+10% ATK</b>, <b>+1 tầm bắn</b> cho Cung thủ.\n" +
                    "  - <b>Chướng ngại (Obstacle):</b> Chặn di chuyển & đâm xuyên; Cung thủ bắn qua được.\n" +
                    "  - <b>Chốt Phòng thủ (DefensePoint):</b> Ô cờ vàng cần bảo vệ trong màn Thủ thành.",
                    new Color(0.95f, 0.80f, 0.44f, 1.0f),
                    new Color(0.22f, 0.17f, 0.12f, 0.98f)),
                new HelpSectionSpec(
                    "Card_UnitSkills",
                    "II. KỸ NĂNG ĐƠN VỊ (SKILL 1 & SKILL 2)",
                    "<color=#9AD4EB><b>• Skill 1 [1] — Hồi máu (Heal, mọi binh chủng):</b></color>\n" +
                    "  Hồi <b>+25 HP</b> cho bản thân hoặc đồng minh kề cận (tầm 0–1), <b>tối đa 1 lần/trận</b>.\n" +
                    "<color=#9AD4EB><b>• Skill 2 [2] — Kỹ năng riêng từng lớp:</b></color>\n" +
                    "  - <b>Kiếm (Sword, CD 3):</b> Tăng <b>+35% ATK</b> cho đòn kế tiếp và <b>đánh ngay trong lượt</b> (không mất lượt hành động).\n" +
                    "  - <b>Rìu (Axe, CD 4):</b> Chém quay gây sát thương lên toàn bộ địch trong <b>1 ô xung quanh (6 ô kề)</b>, không bị phản công.\n" +
                    "  - <b>Thương (Lance, CD 4):</b> Đâm xuyên thẳng <b>2 ô liên tiếp</b> theo hướng chọn, không phản công (dừng ngay khi gặp Obstacle).\n" +
                    "  - <b>Khiên (Shield, CD 5):</b> Cấp cho bản thân và mỗi đồng minh trong <b>1 ô lục giác xung quanh (6 ô kề)</b> khả năng <b>đỡ 1 lần sát thương (0 ST)</b>, hết hiệu lực sau khi đỡ 1 đòn.\n" +
                    "  - <b>Cung (Archer, CD 4):</b> Bắn mục tiêu (không phản công) rồi <b>nhảy lùi tối đa 2 ô</b> ngược hướng bắn (dừng khi gặp Obstacle, biên hoặc đơn vị khác).",
                    new Color(0.60f, 0.83f, 0.92f, 1.0f),
                    new Color(0.16f, 0.18f, 0.21f, 0.98f)),
                new HelpSectionSpec(
                    "Card_RulesObjectives",
                    "III. XẾP QUÂN, DI CHUYỂN & MỤC TIÊU",
                    "<color=#8AD89A><b>• Xếp đội hình đầu trận:</b></color> Nhấp quân phe ta rồi chọn ô sáng xanh ngọc để di chuyển hoặc hoán đổi vị trí trong <b>2 hàng đầu</b>, sau đó nhấn <b>BẮT ĐẦU TRẬN [Enter]</b>.\n" +
                    "<color=#8AD89A><b>• Di chuyển & Đường vòng:</b></color> Mỗi đơn vị có <b>2 MP/lượt</b>; hệ thống tự tính <b>đường vòng</b> qua ô trống khi bị Obstacle, địch hoặc đồng minh chắn lối.\n" +
                    "<color=#8AD89A><b>• 2 Kỹ năng Chiến thuật của Người chơi:</b></color>\n" +
                    "  - <b>[3] Pháo Bắn Đá (CD 5, tầm 6):</b> Oanh tạc sát thương mạnh diện rộng 1 vòng.\n" +
                    "  - <b>[4] Mưa Tên Lửa (CD 4, tầm 7):</b> Mưa tên tầm xa diện rộng 1 vòng lên cụm địch.\n" +
                    "<color=#8AD89A><b>• Mục tiêu Chiến dịch 7 Màn:</b></color>\n" +
                    "  - <b>Tiêu diệt:</b> Hạ hết quân địch trong giới hạn lượt.\n" +
                    "  - <b>Thủ thành:</b> Giữ chốt cờ vàng đủ số lượt (hoặc diệt hết địch sớm).\n" +
                    "  - <b>Hạ Thủ lĩnh (Màn 7):</b> Hạ Boss (chuyển Pha 2 mạnh hơn khi HP ≤ 50%).",
                    new Color(0.54f, 0.85f, 0.60f, 1.0f),
                    new Color(0.14f, 0.20f, 0.14f, 0.98f)),
                new HelpSectionSpec(
                    "Card_ControlsHotkeys",
                    "IV. ĐIỀU KHIỂN & PHÍM TẮT WINDOWS",
                    "<color=#F2A66B><b>• Chuột trái (LMB):</b></color> Chọn quân / Di chuyển (ô xanh) / Tấn công (ô đỏ hoặc cam Flank) / Dùng kỹ năng (ô tím).\n" +
                    "<color=#F2A66B><b>• Chuột phải (RMB):</b></color> Hủy chọn đơn vị hoặc hủy chế độ chọn mục tiêu kỹ năng.\n" +
                    "<color=#F2A66B><b>• WASD / Mũi tên:</b></color> Di chuyển Camera  |  <color=#F2A66B><b>Cuộn chuột (Scroll):</b></color> Phóng to / thu nhỏ.\n" +
                    "<color=#F2A66B><b>• Tab:</b></color> Đổi nhanh sang đơn vị đồng minh tiếp theo chưa hành động.\n" +
                    "<color=#F2A66B><b>• Phím 1 / 2:</b></color> Bật Skill 1 (Heal) / Skill 2 riêng của đơn vị đang chọn.\n" +
                    "<color=#F2A66B><b>• Phím 3 / 4:</b></color> Bật Kỹ năng Chiến thuật (Pháo Bắn Đá / Mưa Tên Lửa).\n" +
                    "<color=#F2A66B><b>• Space / E:</b></color> Chờ kết thúc lượt đơn vị đang chọn (tự qua lượt khi cả đội xong).\n" +
                    "<color=#F2A66B><b>• Enter:</b></color> Bắt đầu trận (lúc xếp quân) / Kết thúc lượt Người chơi ngay.\n" +
                    "<color=#F2A66B><b>• F5 / F9:</b></color> Mở bảng Lưu (5 ô lưu, đặt tên tệp) / Mở bảng Nạp 5 ô lưu.\n" +
                    "<color=#F2A66B><b>• H:</b></color> Mở / Đóng bảng Hướng dẫn này  |  <color=#F2A66B><b>Esc:</b></color> Tạm dừng (Pause).",
                    new Color(0.95f, 0.65f, 0.42f, 1.0f),
                    new Color(0.24f, 0.14f, 0.12f, 0.98f))
            };
        }

        public void ToggleHelpReference()
        {
            _isHelpVisible = !_isHelpVisible;
            OnUiFeedbackClicked?.Invoke();
            if (_helpReferencePanel != null)
            {
                if (_isHelpVisible)
                {
                    SyncHelpReferenceCopy();
                }

                _helpReferencePanel.SetActive(_isHelpVisible);
            }
        }

        private void SyncHelpReferenceCopy()
        {
            if (_helpReferencePanel == null)
            {
                return;
            }

            Transform helpCard = _helpReferencePanel.transform.Find("HelpCard");
            if (helpCard == null)
            {
                return;
            }

            HelpSectionSpec[] specs = GetHelpSectionSpecs();
            Transform gridContainer = helpCard.Find("HelpGridContainer");

            // Upgrade older single-box HelpReferencePanel at runtime to the 4-card structured layout
            if (gridContainer == null)
            {
                Transform legacyBodyBox = helpCard.Find("HelpBodyBox");
                if (legacyBodyBox != null)
                {
                    RectTransform cardRt = helpCard.GetComponent<RectTransform>();
                    if (cardRt != null)
                    {
                        cardRt.sizeDelta = new Vector2(1560f, 980f);
                    }

                    VerticalLayoutGroup cardVlg = helpCard.GetComponent<VerticalLayoutGroup>();
                    if (cardVlg != null)
                    {
                        cardVlg.spacing = 12f;
                        cardVlg.padding = new RectOffset(32, 32, 22, 22);
                    }

                    int insertIdx = legacyBodyBox.GetSiblingIndex();
                    Destroy(legacyBodyBox.gameObject);
                    gridContainer = BuildRuntimeHelpGrid(helpCard, insertIdx, specs);
                }
            }

            if (gridContainer == null)
            {
                return;
            }

            for (int i = 0; i < specs.Length; i++)
            {
                HelpSectionSpec spec = specs[i];
                Transform row = i < 2 ? gridContainer.Find("HelpRowTop") : gridContainer.Find("HelpRowBottom");
                Transform sectionCard = row != null ? row.Find(spec.CardName) : null;
                if (sectionCard == null)
                {
                    continue;
                }

                Transform titleTf = sectionCard.Find("CardHeader/CardTitle");
                if (titleTf != null)
                {
                    Text titleTxt = titleTf.GetComponent<Text>();
                    if (titleTxt != null)
                    {
                        titleTxt.text = spec.Title;
                    }
                }

                Transform bodyTf = sectionCard.Find("CardBody/CardBodyText");
                if (bodyTf != null)
                {
                    Text bodyTxt = bodyTf.GetComponent<Text>();
                    if (bodyTxt != null)
                    {
                        bodyTxt.supportRichText = true;
                        bodyTxt.text = spec.BodyRichText;
                    }
                }
            }
        }

        private Transform BuildRuntimeHelpGrid(Transform helpCard, int siblingIndex, HelpSectionSpec[] specs)
        {
            var gridGo = new GameObject("HelpGridContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            gridGo.transform.SetParent(helpCard, worldPositionStays: false);
            gridGo.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, helpCard.childCount - 1));

            LayoutElement gridLe = gridGo.GetComponent<LayoutElement>();
            gridLe.preferredHeight = 790f;
            gridLe.flexibleHeight = 1f;

            VerticalLayoutGroup gridVlg = gridGo.GetComponent<VerticalLayoutGroup>();
            gridVlg.spacing = 14f;
            gridVlg.childAlignment = TextAnchor.UpperCenter;
            gridVlg.childControlWidth = true;
            gridVlg.childControlHeight = true;
            gridVlg.childForceExpandWidth = true;
            gridVlg.childForceExpandHeight = false;

            Transform topRow = CreateRuntimeHelpRow("HelpRowTop", gridGo.transform, preferredHeight: 416f);
            Transform bottomRow = CreateRuntimeHelpRow("HelpRowBottom", gridGo.transform, preferredHeight: 358f);

            for (int i = 0; i < specs.Length; i++)
            {
                Transform targetRow = i < 2 ? topRow : bottomRow;
                CreateRuntimeHelpSectionCard(targetRow, specs[i]);
            }

            return gridGo.transform;
        }

        private static Transform CreateRuntimeHelpRow(string name, Transform parent, float preferredHeight)
        {
            var rowGo = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowGo.transform.SetParent(parent, worldPositionStays: false);

            LayoutElement le = rowGo.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            le.flexibleHeight = 1f;

            HorizontalLayoutGroup hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            return rowGo.transform;
        }

        private void CreateRuntimeHelpSectionCard(Transform rowParent, HelpSectionSpec spec)
        {
            var cardGo = new GameObject(spec.CardName, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            cardGo.transform.SetParent(rowParent, worldPositionStays: false);
            cardGo.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.18f, 0.96f);

            VerticalLayoutGroup vlg = cardGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 0f;
            vlg.padding = new RectOffset(0, 0, 0, 0);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var accentGo = new GameObject("TopAccentBar", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            accentGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            accentGo.GetComponent<Image>().color = spec.AccentColor;
            LayoutElement accentLe = accentGo.GetComponent<LayoutElement>();
            accentLe.preferredHeight = 4f;
            accentLe.minHeight = 4f;

            var headerGo = new GameObject("CardHeader", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            headerGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            headerGo.GetComponent<Image>().color = spec.HeaderBgColor;
            LayoutElement headerLe = headerGo.GetComponent<LayoutElement>();
            headerLe.preferredHeight = 38f;
            headerLe.minHeight = 38f;

            var titleGo = new GameObject("CardTitle", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(headerGo.transform, worldPositionStays: false);
            RectTransform trt = titleGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16f, 4f);
            trt.offsetMax = new Vector2(-16f, -4f);
            Text titleTxt = titleGo.GetComponent<Text>();
            titleTxt.font = ResolveUiFont();
            titleTxt.text = spec.Title;
            titleTxt.fontSize = 18;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.color = spec.AccentColor;
            titleTxt.alignment = TextAnchor.MiddleLeft;
            titleTxt.raycastTarget = false;

            var bodyGo = new GameObject("CardBody", typeof(RectTransform), typeof(LayoutElement));
            bodyGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            LayoutElement bodyLe = bodyGo.GetComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f;

            var bodyTxtGo = new GameObject("CardBodyText", typeof(RectTransform), typeof(Text));
            bodyTxtGo.transform.SetParent(bodyGo.transform, worldPositionStays: false);
            RectTransform brt = bodyTxtGo.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(18f, 12f);
            brt.offsetMax = new Vector2(-18f, -12f);
            Text bodyTxt = bodyTxtGo.GetComponent<Text>();
            bodyTxt.font = ResolveUiFont();
            bodyTxt.text = spec.BodyRichText;
            bodyTxt.fontSize = 15;
            bodyTxt.fontStyle = FontStyle.Normal;
            bodyTxt.lineSpacing = 1.16f;
            bodyTxt.supportRichText = true;
            bodyTxt.color = new Color(0.94f, 0.96f, 0.99f, 1.0f);
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyTxt.verticalOverflow = VerticalWrapMode.Overflow;
            bodyTxt.raycastTarget = false;
        }
    }
}
