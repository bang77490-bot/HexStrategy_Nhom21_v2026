using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HexStrategy.App.View
{
    public sealed partial class Level1TutorialView
    {
        /// <summary>
        /// Pure geometric layout solver that picks a non-overlapping position for the Tutorial Card
        /// inside safePlayArea while avoiding the pointed target, the pointing hand, and any extra HUD rects.
        /// </summary>
        public static Rect ResolveBestCardRect(
            Rect safePlayArea,
            Vector2 cardSize,
            Rect targetAvoidRect,
            Rect handAvoidRect,
            IReadOnlyList<Rect> extraAvoidRects,
            bool preferAboveTarget)
        {
            float w = Mathf.Min(cardSize.x, safePlayArea.width);
            float h = Mathf.Min(cardSize.y, safePlayArea.height);
            Vector2 targetCenter = targetAvoidRect.center;
            const float gap = 22f;

            float unionMinX = Mathf.Min(targetAvoidRect.xMin, handAvoidRect.xMin);
            float unionMaxX = Mathf.Max(targetAvoidRect.xMax, handAvoidRect.xMax);
            float unionMinY = Mathf.Min(targetAvoidRect.yMin, handAvoidRect.yMin);
            float unionMaxY = Mathf.Max(targetAvoidRect.yMax, handAvoidRect.yMax);

            var candidates = new Vector2[]
            {
                // Directly above target+hand (ideal for bottom-bar skill buttons)
                new Vector2(targetCenter.x - w * 0.5f, unionMaxY + gap),
                // Directly to the right of target+hand
                new Vector2(unionMaxX + gap, targetCenter.y - h * 0.5f),
                // Directly to the left of target+hand
                new Vector2(unionMinX - gap - w, targetCenter.y - h * 0.5f),
                // Directly below target+hand
                new Vector2(targetCenter.x - w * 0.5f, unionMinY - gap - h),
                // Upper-right & upper-left of target+hand
                new Vector2(unionMaxX + gap, unionMaxY + gap * 0.5f),
                new Vector2(unionMinX - gap - w, unionMaxY + gap * 0.5f),
                // Lower-right & lower-left of target+hand
                new Vector2(unionMaxX + gap, unionMinY - gap * 0.5f - h),
                new Vector2(unionMinX - gap - w, unionMinY - gap * 0.5f - h),
                // Guaranteed safe viewport corners (Top-Right, Top-Left, Bottom-Right, Bottom-Left)
                new Vector2(safePlayArea.xMax - w, safePlayArea.yMax - h),
                new Vector2(safePlayArea.xMin, safePlayArea.yMax - h),
                new Vector2(safePlayArea.xMax - w, safePlayArea.yMin),
                new Vector2(safePlayArea.xMin, safePlayArea.yMin),
                // Mid-right & mid-left anchors
                new Vector2(safePlayArea.xMax - w, safePlayArea.center.y - h * 0.5f),
                new Vector2(safePlayArea.xMin, safePlayArea.center.y - h * 0.5f)
            };

            Rect bestRect = ClampRectInside(new Rect(candidates[0].x, candidates[0].y, w, h), safePlayArea);
            float bestScore = float.NegativeInfinity;

            for (int i = 0; i < candidates.Length; i++)
            {
                Rect cand = ClampRectInside(new Rect(candidates[i].x, candidates[i].y, w, h), safePlayArea);
                float score = 0f;

                float targetOverlap = ComputeOverlapArea(cand, targetAvoidRect);
                if (targetOverlap > 0.01f)
                {
                    score -= 60000f + targetOverlap * 100f;
                }

                float handOverlap = ComputeOverlapArea(cand, handAvoidRect);
                if (handOverlap > 0.01f)
                {
                    score -= 40000f + handOverlap * 80f;
                }

                if (extraAvoidRects != null)
                {
                    for (int e = 0; e < extraAvoidRects.Count; e++)
                    {
                        float extraOverlap = ComputeOverlapArea(cand, extraAvoidRects[e]);
                        if (extraOverlap > 0.01f)
                        {
                            score -= 12000f + extraOverlap * 25f;
                        }
                    }
                }

                float dist = Vector2.Distance(cand.center, targetCenter);
                score -= dist * 0.22f;

                if (preferAboveTarget && cand.yMin >= unionMaxY - 4f)
                {
                    score += 180f;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestRect = cand;
                }
            }

            return bestRect;
        }

        private void UpdateVisualPlacement()
        {
            if (_overlayRoot == null || _tutorialCardRect == null || _currentStepIndex >= _steps.Count)
            {
                return;
            }

            var overlayRect = _overlayRoot.GetComponent<RectTransform>();
            if (overlayRect == null)
            {
                return;
            }

            Rect canvasBounds = overlayRect.rect;
            if (canvasBounds.width < 100f || canvasBounds.height < 100f)
            {
                return;
            }

            Rect safePlayArea = ComputeSafePlayArea(overlayRect, canvasBounds);
            TutorialStepSpec step = _steps[_currentStepIndex];
            Vector2 cardSize = new Vector2(CardWidth, step.CardHeight);

            _scratchExtraAvoidRects.Clear();
            AppendExtraHudAvoidRects(overlayRect, _scratchExtraAvoidRects);

            if (step.TargetKind == TutorialTargetKind.PlayerUnit || step.TargetKind == TutorialTargetKind.TerrainHex)
            {
                PositionForWorldTarget(overlayRect, safePlayArea, step, cardSize);
            }
            else
            {
                PositionForSkillButtonsTarget(overlayRect, safePlayArea, step, cardSize);
            }
        }

        private void PositionForWorldTarget(
            RectTransform overlayRect,
            Rect safePlayArea,
            TutorialStepSpec step,
            Vector2 cardSize)
        {
            if (!TryResolveWorldTarget(step, out Vector3 targetWorldPos))
            {
                SetVisualTargetActive(showRing: false, showBox: false, showHand: false);
                _tutorialCardRect.anchoredPosition = safePlayArea.center;
                return;
            }

            Camera cam = _battleCamera != null ? _battleCamera : Camera.main;
            if (cam == null)
            {
                SetVisualTargetActive(showRing: false, showBox: false, showHand: false);
                return;
            }

            Vector2 targetLocal = WorldToOverlayLocal(overlayRect, cam, targetWorldPos);
            float hexSize = _battleView != null ? _battleView.Mapper.HexSize : 1.0f;
            Vector2 edgeLocal = WorldToOverlayLocal(overlayRect, cam, targetWorldPos + new Vector3(hexSize, 0f, 0f));
            float hexRadiusCanvas = Mathf.Clamp(Vector2.Distance(targetLocal, edgeLocal), 44f, 108f);

            // Show pulsing golden focus ring centered on the unit / terrain hex
            SetVisualTargetActive(showRing: true, showBox: false, showHand: true);

            float pulse = 1.0f + 0.06f * Mathf.Sin(Time.unscaledTime * 4.2f);
            if (_targetFocusRingRect != null)
            {
                float ringDiameter = hexRadiusCanvas * 2.15f * pulse;
                _targetFocusRingRect.anchoredPosition = targetLocal;
                _targetFocusRingRect.sizeDelta = new Vector2(ringDiameter, ringDiameter);
            }

            // Pick approach direction from outside the hex toward its center (so hand NEVER covers unit/terrain)
            Vector2 pointDir = ChooseWorldApproachDirection(targetLocal, safePlayArea);
            float tipReachFromHandCenter = HandSize * 0.44f;
            float baseDistanceFromHexCenter = hexRadiusCanvas * 0.90f + tipReachFromHandCenter + 8f;
            float bob = Mathf.Sin(Time.unscaledTime * HandBobSpeed) * HandBobAmplitude;

            Vector2 handBaseCenter = targetLocal - pointDir * baseDistanceFromHexCenter;
            Vector2 handAnimatedCenter = targetLocal - pointDir * (baseDistanceFromHexCenter - bob);

            if (_handPointerRect != null)
            {
                _handPointerRect.anchoredPosition = handAnimatedCenter;
                _handPointerRect.sizeDelta = new Vector2(HandSize, HandSize);
                float angleDeg = Mathf.Atan2(pointDir.y, pointDir.x) * Mathf.Rad2Deg - 90f;
                _handPointerRect.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            }

            // Build strict avoid rects around target hex, hand pointer, and (on Step 1) other friendly units
            float targetPad = hexRadiusCanvas * 1.28f;
            var targetAvoidRect = new Rect(
                targetLocal.x - targetPad,
                targetLocal.y - targetPad,
                targetPad * 2f,
                targetPad * 2f);

            float handPad = HandSize * 0.65f;
            var handAvoidRect = new Rect(
                handBaseCenter.x - handPad,
                handBaseCenter.y - handPad,
                handPad * 2f,
                handPad * 2f);

            if (step.TargetKind == TutorialTargetKind.PlayerUnit && _boundSession != null)
            {
                IReadOnlyList<Unit> allies = _boundSession.GetAliveUnits(Faction.Player);
                for (int i = 0; i < allies.Count; i++)
                {
                    Vector3 allyWorld = _battleView != null && _battleView.TryGetUnitWorldPosition(allies[i].Id, out Vector3 wPos)
                        ? wPos
                        : (_battleView != null ? _battleView.Mapper.HexToWorld(allies[i].Position, 0f) : Vector3.zero);
                    Vector2 allyLocal = WorldToOverlayLocal(overlayRect, cam, allyWorld);
                    float r = hexRadiusCanvas * 0.95f;
                    _scratchExtraAvoidRects.Add(new Rect(allyLocal.x - r, allyLocal.y - r, r * 2f, r * 2f));
                }
            }

            Rect cardRect = ResolveBestCardRect(
                safePlayArea,
                cardSize,
                targetAvoidRect,
                handAvoidRect,
                _scratchExtraAvoidRects,
                preferAboveTarget: false);

            _tutorialCardRect.anchoredPosition = cardRect.center;
        }

        private void PositionForSkillButtonsTarget(
            RectTransform overlayRect,
            Rect safePlayArea,
            TutorialStepSpec step,
            Vector2 cardSize)
        {
            RectTransform btnA = step.TargetKind == TutorialTargetKind.UnitSkillButtons
                ? _hudView?.Skill1ButtonRect
                : _hudView?.TacticalSkill1ButtonRect;
            RectTransform btnB = step.TargetKind == TutorialTargetKind.UnitSkillButtons
                ? _hudView?.Skill2ButtonRect
                : _hudView?.TacticalSkill2ButtonRect;

            if (!TryGetUnionLocalRect(overlayRect, btnA, btnB, out Rect buttonsRect))
            {
                SetVisualTargetActive(showRing: false, showBox: false, showHand: false);
                _tutorialCardRect.anchoredPosition = safePlayArea.center;
                return;
            }

            SetVisualTargetActive(showRing: false, showBox: true, showHand: true);

            // Pulsing golden selection frame wrapping the pair of skill buttons (non-blocking raycastTarget = false)
            float pad = 6f + 2f * Mathf.Sin(Time.unscaledTime * 4.2f);
            if (_targetFocusBoxRect != null)
            {
                _targetFocusBoxRect.anchoredPosition = buttonsRect.center;
                _targetFocusBoxRect.sizeDelta = new Vector2(buttonsRect.width + pad * 2f, buttonsRect.height + pad * 2f);
            }

            // Place hand pointer cleanly ABOVE the buttons, pointing straight DOWN (dir = (0, -1))
            float tipReach = HandSize * 0.44f;
            float baseY = buttonsRect.yMax + tipReach + 18f;
            float bob = Mathf.Sin(Time.unscaledTime * HandBobSpeed) * HandBobAmplitude;
            Vector2 handBaseCenter = new Vector2(buttonsRect.center.x, baseY);

            if (_handPointerRect != null)
            {
                _handPointerRect.anchoredPosition = new Vector2(buttonsRect.center.x, baseY - bob);
                _handPointerRect.sizeDelta = new Vector2(HandSize, HandSize);
                _handPointerRect.localRotation = Quaternion.Euler(0f, 0f, 180f);
            }

            var handAvoidRect = new Rect(
                handBaseCenter.x - HandSize * 0.65f,
                handBaseCenter.y - HandSize * 0.65f,
                HandSize * 1.30f,
                HandSize * 1.30f);

            Rect cardRect = ResolveBestCardRect(
                safePlayArea,
                cardSize,
                buttonsRect,
                handAvoidRect,
                _scratchExtraAvoidRects,
                preferAboveTarget: true);

            _tutorialCardRect.anchoredPosition = cardRect.center;
        }

        private bool TryResolveWorldTarget(TutorialStepSpec step, out Vector3 worldPos)
        {
            if (step.TargetKind == TutorialTargetKind.PlayerUnit && _boundSession != null)
            {
                IReadOnlyList<Unit> allies = _boundSession.GetAliveUnits(Faction.Player);
                if (allies.Count > 0)
                {
                    Unit focusUnit = allies[0];
                    if (_battleView != null && _battleView.TryGetUnitWorldPosition(focusUnit.Id, out worldPos))
                    {
                        return true;
                    }

                    if (_battleView != null)
                    {
                        worldPos = _battleView.Mapper.HexToWorld(focusUnit.Position, 0f);
                        return true;
                    }
                }
            }

            if (step.TargetHex.HasValue && _battleView != null)
            {
                worldPos = _battleView.Mapper.HexToWorld(step.TargetHex.Value, 0f);
                return true;
            }

            worldPos = Vector3.zero;
            return false;
        }

        private static Vector2 ChooseWorldApproachDirection(Vector2 targetLocal, Rect safePlayArea)
        {
            // Point diagonally inward toward the target from the side with the most open room
            float dx = targetLocal.x <= safePlayArea.center.x ? -0.74f : 0.74f;
            float dy = targetLocal.y <= safePlayArea.center.y ? -0.67f : 0.67f;
            return new Vector2(dx, dy).normalized;
        }

        private Rect ComputeSafePlayArea(RectTransform overlayRect, Rect canvasBounds)
        {
            float topCut = DefaultTopBarHeight;
            if (_hudView != null && _hudView.TopBarRect != null &&
                TryGetLocalRect(overlayRect, _hudView.TopBarRect, out Rect topBarRect))
            {
                topCut = Mathf.Max(topCut, canvasBounds.yMax - topBarRect.yMin + 14f);
            }

            float bottomCut = DefaultBottomBarHeight;
            if (_hudView != null && _hudView.BottomBarRect != null &&
                TryGetLocalRect(overlayRect, _hudView.BottomBarRect, out Rect bottomBarRect))
            {
                bottomCut = Mathf.Max(bottomCut, bottomBarRect.yMax - canvasBounds.yMin + 16f);
            }

            float minX = canvasBounds.xMin + SafeEdgePadding;
            float maxX = canvasBounds.xMax - SafeEdgePadding;
            float minY = canvasBounds.yMin + bottomCut;
            float maxY = canvasBounds.yMax - topCut;
            return Rect.MinMaxRect(minX, minY, Mathf.Max(minX + 320f, maxX), Mathf.Max(minY + 260f, maxY));
        }

        private void AppendExtraHudAvoidRects(RectTransform overlayRect, List<Rect> list)
        {
            if (_hudView == null)
            {
                return;
            }

            if (_hudView.NotificationPanelRect != null &&
                TryGetLocalRect(overlayRect, _hudView.NotificationPanelRect, out Rect notifRect))
            {
                list.Add(ExpandRect(notifRect, 12f));
            }

            if (_hudView.CombatPreviewPanelRect != null &&
                TryGetLocalRect(overlayRect, _hudView.CombatPreviewPanelRect, out Rect previewRect))
            {
                list.Add(ExpandRect(previewRect, 12f));
            }
        }

        private bool IsPointInsideTopBar(Vector2 screenPos)
        {
            if (_hudView != null && _hudView.TopBarRect != null)
            {
                Camera uiCam = ResolveUiCamera(_hudView.TopBarRect);
                return RectTransformUtility.RectangleContainsScreenPoint(_hudView.TopBarRect, screenPos, uiCam);
            }

            return screenPos.y >= Screen.height - 96f;
        }

        private void SetVisualTargetActive(bool showRing, bool showBox, bool showHand)
        {
            if (_targetFocusRingRect != null)
            {
                _targetFocusRingRect.gameObject.SetActive(showRing);
            }

            if (_targetFocusBoxRect != null)
            {
                _targetFocusBoxRect.gameObject.SetActive(showBox);
            }

            if (_handPointerRect != null)
            {
                _handPointerRect.gameObject.SetActive(showHand);
            }
        }

        private static Camera ResolveUiCamera(RectTransform rect)
        {
            Canvas canvas = rect != null ? rect.GetComponentInParent<Canvas>() : null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                return canvas.worldCamera;
            }

            return null;
        }

        private Vector2 WorldToOverlayLocal(RectTransform overlayRect, Camera cam, Vector3 worldPos)
        {
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            Camera uiCam = ResolveUiCamera(overlayRect);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRect, screenPos, uiCam, out Vector2 local);
            return local;
        }

        private bool TryGetLocalRect(RectTransform overlayRect, RectTransform target, out Rect result)
        {
            if (overlayRect == null || target == null)
            {
                result = default;
                return false;
            }

            Camera uiCam = ResolveUiCamera(overlayRect);
            target.GetWorldCorners(_worldCornersBuffer);
            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;

            for (int i = 0; i < 4; i++)
            {
                Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(uiCam, _worldCornersBuffer[i]);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRect, screenPt, uiCam, out Vector2 localPt);
                if (localPt.x < minX) minX = localPt.x;
                if (localPt.y < minY) minY = localPt.y;
                if (localPt.x > maxX) maxX = localPt.x;
                if (localPt.y > maxY) maxY = localPt.y;
            }

            result = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return result.width > 1f && result.height > 1f;
        }

        private bool TryGetUnionLocalRect(RectTransform overlayRect, RectTransform a, RectTransform b, out Rect union)
        {
            bool hasA = TryGetLocalRect(overlayRect, a, out Rect rectA);
            bool hasB = TryGetLocalRect(overlayRect, b, out Rect rectB);

            if (hasA && hasB)
            {
                union = Rect.MinMaxRect(
                    Mathf.Min(rectA.xMin, rectB.xMin),
                    Mathf.Min(rectA.yMin, rectB.yMin),
                    Mathf.Max(rectA.xMax, rectB.xMax),
                    Mathf.Max(rectA.yMax, rectB.yMax));
                return true;
            }

            if (hasA)
            {
                union = rectA;
                return true;
            }

            if (hasB)
            {
                union = rectB;
                return true;
            }

            union = default;
            return false;
        }
    }
}
