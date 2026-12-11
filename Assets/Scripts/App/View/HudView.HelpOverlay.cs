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
                    "I. CHIẾN ĐẤU, KHẮC CHẾ, MP & ĐỊA HÌNH",
                    "<color=#F6C756><b>• Tam giác Vũ khí:</b></color> Kiếm (Sword) > Rìu (Axe) > Thương (Lance) > Kiếm\n" +
                    "  Khắc chế: <b>+25%</b> sát thương  |  Bị khắc: <b>-20%</b> sát thương.\n" +
                    "<color=#F6C756><b>• MP tỉ lệ thuận sức tấn công:</b></color> Mỗi điểm <b>MP còn lại</b> khi ra đòn chủ động cộng <b>+8% sức tấn công</b> (đứng yên 3 MP: <b>+24%</b>, 2 MP: <b>+16%</b>; chạy hết 0 MP: <b>+0%</b>; phản công giữ mức 75% và không nhận thưởng MP).\n" +
                    "<color=#F6C756><b>• Đánh sườn (Flanking) & Cung thủ:</b></color> Cận chiến chủ động có đồng minh kề địch ở góc 120°/180° được <b>+20% ATK</b>. Cung thủ tầm <b>2 ô</b> (<b>2–3 ô</b> trên Đồi) bắn xa <b>không bị cận chiến phản công</b>.\n" +
                    "<color=#F6C756><b>• Địa hình:</b></color> <b>Đồng bằng</b> (1 MP, +0 DEF)  |  <b>Rừng</b> (2 MP, +3 DEF)  |  <b>Đồi</b> (2 MP, +2 DEF, +10% ATK, +1 tầm Cung)  |  <b>Chướng ngại</b> (chặn đi/đâm xuyên)  |  <b>Thành trì Thủ thành</b> (công trình cố định có HP/DEF riêng ở Màn 5–6).",
                    new Color(0.95f, 0.80f, 0.44f, 1.0f),
                    new Color(0.22f, 0.17f, 0.12f, 0.98f)),
                new HelpSectionSpec(
                    "Card_UnitSkills",
                    "II. KỸ NĂNG ĐƠN VỊ (SKILL 1 & SKILL 2)",
                    "<color=#F0D9A0><b>• Skill 1 [1] — Hồi máu (Heal, mọi binh chủng):</b></color>\n" +
                    "  Hồi <b>+25 HP</b> cho bản thân hoặc đồng minh kề cận (tầm 0–1), <b>tối đa 1 lần/trận</b>.\n" +
                    "<color=#F0D9A0><b>• Skill 2 [2] — Kỹ năng riêng từng lớp:</b></color>\n" +
                    "  - <b>Kiếm (Sword, CD 3):</b> Tăng <b>+35% ATK</b> cho đòn kế tiếp và <b>đánh ngay trong lượt</b> (không mất lượt hành động).\n" +
                    "  - <b>Rìu (Axe, CD 4):</b> Chém quay <b>6 ô xung quanh</b> (không phản công), đồng thời <b>hồi +2 HP cho mỗi địch trúng chiêu</b> (không vượt MaxHP).\n" +
                    "  - <b>Thương (Lance, CD 4):</b> Đâm xuyên thẳng <b>2 ô liên tiếp</b> (không phản công, dừng khi gặp Chướng ngại) và làm địch trúng chiêu <b>giảm -1 MP trong đúng 1 lượt kế tiếp</b>.\n" +
                    "  - <b>Khiên (Shield, CD 5):</b> Cấp cho bản thân và đồng minh <b>quanh 1 ô</b> khiên <b>đỡ 1 lần sát thương (0 ST)</b>.\n" +
                    "  - <b>Cung (Archer, CD 4):</b> Bắn mục tiêu tầm <b>1–2 ô</b> (<b>1–3 ô trên Đồi</b>, không phản công) rồi <b>nhảy lùi tối đa 2 ô</b> ngược hướng bắn.",
                    new Color(0.94f, 0.85f, 0.63f, 1.0f),
                    new Color(0.22f, 0.19f, 0.17f, 0.98f)),
                new HelpSectionSpec(
                    "Card_RulesObjectives",
                    "III. XẾP QUÂN, DI CHUYỂN & TIẾN TRÌNH CHIẾN DỊCH",
                    "<color=#8AD89A><b>• Xếp đội hình đầu trận:</b></color> Nhấp quân phe ta rồi chọn ô sáng xanh ngọc để di chuyển hoặc hoán đổi vị trí trong <b>2 hàng đầu</b>, sau đó nhấn <b>BẮT ĐẦU TRẬN [Enter]</b>.\n" +
                    "<color=#8AD89A><b>• Điểm Di chuyển (MP) & Đường vòng:</b></color> <b>Kiếm / Thương / Cung: 3 MP</b> — <b>Rìu / Khiên / Boss: 2 MP</b> mỗi lượt. Đi nhiều bước khi còn MP; càng giữ lại nhiều MP thì đòn tấn công càng mạnh.\n" +
                    "<color=#8AD89A><b>• 2 Kỹ năng Chiến thuật:</b></color> <b>[3] Pháo Bắn Đá</b> (CD 5, tầm 6, 1 vòng)  |  <b>[4] Mưa Tên Lửa</b> (CD 4, tầm 7, 1 vòng).\n" +
                    "<color=#8AD89A><b>• Tiến trình 7 Màn & Độ khó:</b></color> Khởi đầu mở <b>Màn 1</b>; thắng Màn N mở Màn N+1 (Tiêu diệt hết địch / Bảo vệ Thành trì HP > 0 & diệt hết địch / Hạ Boss Màn 7 — không giới hạn lượt đi). Hỗ trợ đặt tên Chỉ huy (<b>1–20 ký tự</b>), <b>5 ô lưu</b>, chọn <b>Dễ / Trung bình / Khó</b>, chỉnh BGM/SFX hoặc nhập mã mở khóa trong <b>Cài đặt</b>; BXH lưu Top 10 riêng cho từng màn.",
                    new Color(0.54f, 0.85f, 0.60f, 1.0f),
                    new Color(0.14f, 0.20f, 0.14f, 0.98f)),
                new HelpSectionSpec(
                    "Card_ControlsHotkeys",
                    "IV. ĐIỀU KHIỂN & PHÍM TẮT WINDOWS",
                    "<color=#F2A66B><b>• Chuột trái (LMB):</b></color> Chọn quân / Di chuyển (ô xanh) / Tấn công (ô đỏ hoặc cam Flank) / Dùng kỹ năng (ô tím).\n" +
                    "<color=#F2A66B><b>• Chuột phải (RMB):</b></color> Bấm vào ô Skill 2 / [3] / [4] để xem chi tiết thông số kỹ năng; bấm ngoài bản đồ để hủy chọn đơn vị hoặc hủy chế độ chọn mục tiêu.\n" +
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
            if (_isHelpVisible)
            {
                HideSkillDetailTooltip();
            }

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
            Image cardImg = cardGo.GetComponent<Image>();
            ApplySlicedUiSprite(cardImg, ResolveUiSprite(UiSpriteKind.SubPanel));
            cardImg.color = new Color(0.28f, 0.22f, 0.17f, 0.96f);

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
            bodyTxt.color = ColMedievalCreamText;
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyTxt.verticalOverflow = VerticalWrapMode.Overflow;
            bodyTxt.raycastTarget = false;
        }
    }
}
