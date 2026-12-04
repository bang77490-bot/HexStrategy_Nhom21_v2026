using System;
using System.Collections.Generic;
using HexStrategy.App.Input;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using UnityEngine;

namespace HexStrategy.App.View
{
    public sealed partial class BattleView
    {
        private void BuildTiles(HexGrid grid)
        {
            var tilesParent = new GameObject("Tiles").transform;
            tilesParent.SetParent(_boardRoot, worldPositionStays: false);

            var highlightsParent = new GameObject("Highlights").transform;
            highlightsParent.SetParent(_boardRoot, worldPositionStays: false);

            var flashesParent = new GameObject("VfxTileFlashes").transform;
            flashesParent.SetParent(_boardRoot, worldPositionStays: false);

            Sprite hexFillSprite = _spriteFactory.GetHexFillSprite();
            Sprite hexBorderSprite = _spriteFactory.GetHexBorderSprite();
            float featureRatio = Mathf.Clamp(_terrainFeatureHexRatio, 0.65f, 1.0f);

            foreach (KeyValuePair<HexCoord, HexTile> entry in grid.Tiles)
            {
                HexCoord coord = entry.Key;
                HexTile tile = entry.Value;
                Vector3 worldPos = _mapper.HexToWorld(coord, 0f);

                var tileGo = new GameObject($"Tile_{coord.Q}_{coord.R}_{tile.TerrainType}");
                tileGo.transform.SetParent(tilesParent, worldPositionStays: false);
                tileGo.transform.position = worldPos;
                tileGo.transform.localScale = Vector3.one * _hexSize;

                // Layer 0: Solid pointy-top hex base (guarantees visible terrain color & hex shape even under transparent custom sprites)
                SpriteRenderer baseSr = tileGo.AddComponent<SpriteRenderer>();
                baseSr.sprite = hexFillSprite;
                baseSr.color = GetTerrainBaseColor(tile.TerrainType);
                baseSr.sortingOrder = SortTileBase;

                // Layer 1: Crisp pointy-top hex outline ring (stays visible around 75% units)
                var borderGo = new GameObject("TileBorder");
                borderGo.transform.SetParent(tileGo.transform, worldPositionStays: false);
                borderGo.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                SpriteRenderer borderSr = borderGo.AddComponent<SpriteRenderer>();
                borderSr.sprite = hexBorderSprite;
                borderSr.color = tile.IsDefensePoint
                    ? new Color(1.0f, 0.84f, 0.22f, 0.96f)
                    : GetTerrainBorderColor(tile.TerrainType);
                borderSr.sortingOrder = SortTileBorder;

                // Layer 2: Custom terrain sprite (if assigned) OR crisp procedural terrain art (trees/hills/boulders)
                var featureGo = new GameObject("TerrainFeature");
                featureGo.transform.SetParent(tileGo.transform, worldPositionStays: false);
                featureGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
                SpriteRenderer featureSr = featureGo.AddComponent<SpriteRenderer>();
                Sprite customTerrainSprite = GetTerrainSprite(tile.TerrainType);
                if (customTerrainSprite != null)
                {
                    featureSr.sprite = customTerrainSprite;
                    featureSr.color = Color.white;
                    float ratio = tile.TerrainType == TerrainType.Plain ? Mathf.Max(featureRatio, 0.98f) : featureRatio;
                    float fitScale = ComputeUniformFitScale(customTerrainSprite, Sqrt3 * ratio, HexHeightUnit * ratio);
                    featureGo.transform.localScale = Vector3.one * fitScale;
                }
                else
                {
                    featureSr.sprite = _spriteFactory.GetTerrainFeatureSprite(tile.TerrainType);
                    featureSr.color = Color.white;
                    featureGo.transform.localScale = Vector3.one;
                }

                featureSr.sortingOrder = SortTerrainFeature;

                // Layer 3: Defense Point banner (only shown on open DefensePoint tiles without a stationary Keep structure)
                bool hasDefenseKeepHere = _boundSession != null &&
                                          _boundSession.DefenseStructure != null &&
                                          coord.Equals(_boundSession.DefenseStructure.Position);
                if (tile.IsDefensePoint && !hasDefenseKeepHere)
                {
                    var flagGo = new GameObject("DefensePointMarker");
                    flagGo.transform.SetParent(tileGo.transform, worldPositionStays: false);
                    flagGo.transform.localPosition = new Vector3(0.46f, -0.38f, -0.04f);
                    SpriteRenderer flagSr = flagGo.AddComponent<SpriteRenderer>();
                    Sprite flagSprite = _defenseFlagSprite != null ? _defenseFlagSprite : _spriteFactory.GetDefenseFlagSprite();
                    flagSr.sprite = flagSprite;
                    flagSr.color = Color.white;
                    float flagScale = ComputeUniformFitScale(flagSprite, 0.62f, 0.62f);
                    flagGo.transform.localScale = Vector3.one * flagScale;
                    flagSr.sortingOrder = SortDefenseFlag;
                }

                // Layer 4: Tactical selection / range highlight
                var hlGo = new GameObject($"HL_{coord.Q}_{coord.R}");
                hlGo.transform.SetParent(highlightsParent, worldPositionStays: false);
                hlGo.transform.position = new Vector3(worldPos.x, worldPos.y, -0.08f);
                hlGo.transform.localScale = Vector3.one * (_hexSize * 0.95f);
                SpriteRenderer hlSr = hlGo.AddComponent<SpriteRenderer>();
                hlSr.sprite = hexFillSprite;
                hlSr.sortingOrder = SortTileHighlight;
                hlSr.enabled = false;
                _highlightRenderers[coord] = hlSr;

                // Layer 5: Pooled per-tile VFX flash overlay (zero runtime allocation during combat/skills)
                var flashGo = new GameObject($"VfxFlash_{coord.Q}_{coord.R}");
                flashGo.transform.SetParent(flashesParent, worldPositionStays: false);
                flashGo.transform.position = new Vector3(worldPos.x, worldPos.y, -0.10f);
                flashGo.transform.localScale = Vector3.one * (_hexSize * 0.97f);
                SpriteRenderer flashSr = flashGo.AddComponent<SpriteRenderer>();
                flashSr.sprite = hexFillSprite;
                flashSr.sortingOrder = SortTileVfxFlash;
                flashSr.enabled = false;
                _vfxTileFlashRenderers[coord] = flashSr;

                // Pooled per-tile MP cost badge (shown cleanly on reachable tiles & hovered destinations)
                var costGo = new GameObject($"MpCost_{coord.Q}_{coord.R}");
                costGo.transform.SetParent(highlightsParent, worldPositionStays: false);
                costGo.transform.position = new Vector3(worldPos.x, worldPos.y - 0.44f * _hexSize, -0.12f);
                TextMesh costMesh = costGo.AddComponent<TextMesh>();
                costMesh.text = string.Empty;
                costMesh.fontSize = 32;
                costMesh.fontStyle = FontStyle.Bold;
                costMesh.characterSize = 0.056f * _hexSize;
                costMesh.anchor = TextAnchor.MiddleCenter;
                costMesh.alignment = TextAlignment.Center;
                costMesh.color = Color.white;
                MeshRenderer costMr = costGo.GetComponent<MeshRenderer>();
                if (costMr != null)
                {
                    costMr.sortingOrder = SortUnitBadge;
                    costMr.enabled = false;
                }

                _tileCostLabels[coord] = costMesh;
            }
        }

        private void BuildUnits(IReadOnlyList<Unit> units)
        {
            var unitsParent = new GameObject("Units").transform;
            unitsParent.SetParent(_boardRoot, worldPositionStays: false);

            Sprite discSprite = _spriteFactory.GetUnitDiscSprite();
            Sprite ringSprite = _spriteFactory.GetRingSprite();
            Sprite rectSprite = _spriteFactory.GetSolidRectSprite();

            float normalRatio = Mathf.Clamp(_normalUnitHexRatio, 0.50f, 0.90f);
            float bossRatio = Mathf.Clamp(_bossHexRatio, 0.85f, 1.15f);

            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                bool isBoss = unit.UnitClass == UnitClass.Boss;
                float hexRatio = isBoss ? bossRatio : normalRatio;
                float targetDiameter = Sqrt3 * hexRatio;

                var unitGo = new GameObject($"Unit_{unit.Id}_{unit.UnitClass}");
                unitGo.transform.SetParent(unitsParent, worldPositionStays: false);
                unitGo.transform.position = _mapper.HexToWorld(unit.Position, -0.2f);
                unitGo.transform.localScale = Vector3.one * _hexSize;

                // Separate child anchor for brief lunge / hit-shake / thump VFX so MoveAnimationState is never disturbed
                var visualAnchorGo = new GameObject("VisualAnchor");
                visualAnchorGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                Transform visualAnchor = visualAnchorGo.transform;

                // Boss enraged aura ring
                var enrageGo = new GameObject("EnrageAura");
                enrageGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                enrageGo.transform.localPosition = new Vector3(0f, 0f, 0.03f);
                float enrageScale = targetDiameter * 1.12f;
                enrageGo.transform.localScale = Vector3.one * enrageScale;
                SpriteRenderer enrageSr = enrageGo.AddComponent<SpriteRenderer>();
                enrageSr.sprite = ringSprite;
                enrageSr.color = new Color(1.0f, 0.16f, 0.18f, 0.88f);
                enrageSr.sortingOrder = SortUnitAura;
                enrageSr.enabled = false;

                // Active buff aura ring (Shield immunity / Sword AttackBuff / Guarding)
                var statusAuraGo = new GameObject("StatusAura");
                statusAuraGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                statusAuraGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
                float statusAuraScale = targetDiameter * 1.07f;
                statusAuraGo.transform.localScale = Vector3.one * statusAuraScale;
                SpriteRenderer statusAuraSr = statusAuraGo.AddComponent<SpriteRenderer>();
                statusAuraSr.sprite = ringSprite;
                statusAuraSr.color = new Color(0.32f, 0.96f, 1.0f, 0.90f);
                statusAuraSr.sortingOrder = SortUnitAura;
                statusAuraSr.enabled = false;

                Sprite customSprite = GetUnitSprite(unit.UnitClass);
                bool hasCustomSprite = customSprite != null;

                // Faction pedestal / ring beneath unit
                var pedestalGo = new GameObject("FactionPedestal");
                pedestalGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                pedestalGo.transform.localPosition = new Vector3(0f, 0f, 0.01f);
                pedestalGo.transform.localScale = Vector3.one * (targetDiameter * (hasCustomSprite ? 1.02f : 0.98f));
                SpriteRenderer pedestalSr = pedestalGo.AddComponent<SpriteRenderer>();
                pedestalSr.sprite = hasCustomSprite ? ringSprite : discSprite;
                pedestalSr.sortingOrder = SortUnitPedestal;

                // Unit body sprite (custom sprite normalized cleanly to 75% normal / 98% Boss, or procedural emblem)
                var bodyGo = new GameObject("Body");
                bodyGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                bodyGo.transform.localPosition = new Vector3(0f, hasCustomSprite ? 0f : 0.06f, 0f);
                SpriteRenderer bodySr = bodyGo.AddComponent<SpriteRenderer>();
                Sprite bodySprite = hasCustomSprite ? customSprite : _spriteFactory.GetUnitClassEmblemSprite(unit.UnitClass);
                bodySr.sprite = bodySprite;
                bodySr.sortingOrder = isBoss ? SortBossUnitBody : SortNormalUnitBody;

                float bodyScale;
                if (hasCustomSprite)
                {
                    float maxH = isBoss ? HexHeightUnit * hexRatio : targetDiameter;
                    bodyScale = ComputeUniformFitScale(bodySprite, targetDiameter, maxH);
                }
                else
                {
                    float emblemSpan = targetDiameter * (isBoss ? 0.78f : 0.68f);
                    bodyScale = ComputeUniformFitScale(bodySprite, emblemSpan, emblemSpan);
                }

                bodyGo.transform.localScale = Vector3.one * bodyScale;

                // HP bar (consistent size in hex-normalized space regardless of custom sprite resolution)
                float hpBarWidth = isBoss ? 1.24f : 0.94f;
                float hpBarHeight = isBoss ? 0.15f : 0.12f;
                float hpBarY = isBoss ? 0.88f : 0.72f;

                var hpBgGo = new GameObject("HpBarBg");
                hpBgGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                hpBgGo.transform.localPosition = new Vector3(0f, hpBarY, -0.02f);
                hpBgGo.transform.localScale = new Vector3(hpBarWidth, hpBarHeight, 1f);
                SpriteRenderer hpBgSr = hpBgGo.AddComponent<SpriteRenderer>();
                hpBgSr.sprite = rectSprite;
                hpBgSr.color = new Color(0.08f, 0.09f, 0.12f, 0.90f);
                hpBgSr.sortingOrder = SortHpBarBg;

                float hpFillFullWidth = hpBarWidth - 0.05f;
                float hpFillHeight = hpBarHeight - 0.04f;
                var hpFillGo = new GameObject("HpBarFill");
                hpFillGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                hpFillGo.transform.localPosition = new Vector3(0f, hpBarY, -0.03f);
                hpFillGo.transform.localScale = new Vector3(hpFillFullWidth, hpFillHeight, 1f);
                SpriteRenderer hpFillSr = hpFillGo.AddComponent<SpriteRenderer>();
                hpFillSr.sprite = rectSprite;
                hpFillSr.sortingOrder = SortHpBarFill;

                // Compact status badge in upper-right corner (shield / attack buff indicator)
                var guardGo = new GameObject("StatusBadge");
                guardGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                guardGo.transform.localPosition = new Vector3(targetDiameter * 0.38f, targetDiameter * 0.34f, -0.04f);
                guardGo.transform.localScale = Vector3.one * (isBoss ? 0.30f : 0.24f);
                SpriteRenderer guardSr = guardGo.AddComponent<SpriteRenderer>();
                guardSr.sprite = discSprite;
                guardSr.color = new Color(0.30f, 0.92f, 1.0f, 0.98f);
                guardSr.sortingOrder = SortUnitBadge;
                guardSr.enabled = false;

                // Compact golden star emblem in upper-left corner when a cooldown skill just finished cooling down
                float readyEmblemScale = isBoss ? 0.32f : 0.28f;
                var readyGo = new GameObject("ReadySkillEmblem");
                readyGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                readyGo.transform.localPosition = new Vector3(-targetDiameter * 0.38f, targetDiameter * 0.34f, -0.045f);
                readyGo.transform.localScale = Vector3.one * readyEmblemScale;
                SpriteRenderer readySr = readyGo.AddComponent<SpriteRenderer>();
                readySr.sprite = _spriteFactory.GetReadyStarSprite();
                readySr.color = new Color(1.0f, 0.88f, 0.28f, 0.98f);
                readySr.sortingOrder = SortUnitBadge + 1;
                readySr.enabled = false;

                // Compact class label near bottom of token (hidden on custom sprites unless enabled in Inspector)
                var labelGo = new GameObject("ClassLabel");
                labelGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                labelGo.transform.localPosition = new Vector3(0f, -targetDiameter * 0.35f, -0.05f);
                TextMesh labelMesh = labelGo.AddComponent<TextMesh>();
                labelMesh.text = GetShortClassCode(unit.UnitClass);
                labelMesh.fontSize = 36;
                labelMesh.characterSize = isBoss ? 0.062f : 0.052f;
                labelMesh.anchor = TextAnchor.MiddleCenter;
                labelMesh.alignment = TextAlignment.Center;
                labelMesh.color = new Color(0.98f, 0.98f, 0.98f, 0.95f);
                MeshRenderer labelRenderer = labelGo.GetComponent<MeshRenderer>();
                if (labelRenderer != null)
                {
                    labelRenderer.sortingOrder = SortUnitBadge;
                    labelRenderer.enabled = !hasCustomSprite || _showClassLabelOnCustomSprite;
                }

                var handle = new UnitVisualHandle(
                    unitGo.transform,
                    visualAnchor,
                    pedestalSr,
                    bodySr,
                    hasCustomSprite,
                    hpFillGo.transform,
                    hpFillSr,
                    hpFillFullWidth,
                    hpFillHeight,
                    hpBarY,
                    guardSr,
                    readySr,
                    readyEmblemScale,
                    statusAuraSr,
                    statusAuraScale,
                    enrageSr,
                    enrageScale);

                _unitVisuals[unit.Id] = handle;
                RefreshUnitVisual(unit);
            }
        }

        private void RefreshUnitVisual(Unit unit)
        {
            if (unit == null || !_unitVisuals.TryGetValue(unit.Id, out UnitVisualHandle handle) || handle.Root == null)
            {
                return;
            }

            if (!unit.IsAlive)
            {
                handle.Root.gameObject.SetActive(false);
                return;
            }

            handle.Root.gameObject.SetActive(true);

            bool hasActiveMove = false;
            for (int i = 0; i < _activeMoveAnimations.Count; i++)
            {
                if (_activeMoveAnimations[i].UnitId == unit.Id)
                {
                    hasActiveMove = true;
                    break;
                }
            }

            if (!hasActiveMove)
            {
                handle.Root.position = _mapper.HexToWorld(unit.Position, -0.2f);
            }

            Color factionColor = unit.Faction == Faction.Player
                ? new Color(0.20f, 0.54f, 0.96f, 1f)
                : (unit.UnitClass == UnitClass.Boss
                    ? new Color(0.64f, 0.10f, 0.24f, 1f)
                    : new Color(0.86f, 0.22f, 0.24f, 1f));

            if (unit.HasActed)
            {
                factionColor = Color.Lerp(factionColor, new Color(0.32f, 0.34f, 0.38f, 1f), 0.55f);
            }

            handle.PedestalRenderer.color = handle.HasCustomSprite
                ? new Color(factionColor.r, factionColor.g, factionColor.b, unit.HasActed ? 0.55f : 0.92f)
                : factionColor;

            if (handle.HasCustomSprite)
            {
                handle.BodyRenderer.color = unit.HasActed
                    ? new Color(0.56f, 0.58f, 0.62f, 1f)
                    : Color.white;
            }
            else
            {
                Color emblemColor = unit.UnitClass == UnitClass.Boss
                    ? new Color(1.0f, 0.90f, 0.48f, 1f)
                    : new Color(0.97f, 0.98f, 1.0f, 1f);
                handle.BodyRenderer.color = unit.HasActed
                    ? Color.Lerp(emblemColor, new Color(0.45f, 0.45f, 0.48f, 1f), 0.50f)
                    : emblemColor;
            }

            float hpRatio = Mathf.Clamp01((float)unit.CurrentHp / unit.MaxHp);
            handle.HpFillTransform.localScale = new Vector3(handle.HpFillFullWidth * hpRatio, handle.HpFillHeight, 1f);
            handle.HpFillTransform.localPosition = new Vector3(
                -handle.HpFillFullWidth * 0.5f * (1f - hpRatio),
                handle.HpBarY,
                -0.03f);
            handle.HpFillRenderer.color = hpRatio > 0.5f
                ? new Color(0.24f, 0.86f, 0.36f, 1f)
                : (hpRatio > 0.25f ? new Color(0.96f, 0.78f, 0.18f, 1f) : new Color(0.96f, 0.22f, 0.22f, 1f));

            bool isImmune = unit.IsDamageImmune();
            bool hasAttackBuff = unit.GetTotalAttackMultiplier() > 1.001f;
            bool hasGuardBuff = unit.GetTotalDamageReduction() > 0f || unit.GetTotalDefenseBonus() > 0;

            if (isImmune)
            {
                handle.StatusAuraRenderer.enabled = true;
                handle.StatusAuraRenderer.color = new Color(0.32f, 0.96f, 1.0f, 0.92f);
                handle.GuardBadgeRenderer.enabled = true;
                handle.GuardBadgeRenderer.color = new Color(1.0f, 0.92f, 0.30f, 0.98f);
            }
            else if (hasAttackBuff)
            {
                handle.StatusAuraRenderer.enabled = true;
                handle.StatusAuraRenderer.color = new Color(1.0f, 0.44f, 0.16f, 0.92f);
                handle.GuardBadgeRenderer.enabled = true;
                handle.GuardBadgeRenderer.color = new Color(1.0f, 0.42f, 0.16f, 0.98f);
            }
            else if (hasGuardBuff)
            {
                handle.StatusAuraRenderer.enabled = true;
                handle.StatusAuraRenderer.color = new Color(0.36f, 0.78f, 1.0f, 0.78f);
                handle.GuardBadgeRenderer.enabled = true;
                handle.GuardBadgeRenderer.color = new Color(0.34f, 0.84f, 1.0f, 0.95f);
            }
            else
            {
                handle.StatusAuraRenderer.enabled = false;
                handle.GuardBadgeRenderer.enabled = false;
            }

            handle.EnrageAuraRenderer.enabled = unit.IsEnragedPhase;
            if (handle.ReadySkillEmblemRenderer != null)
            {
                bool showReadyEmblem =
                    unit.Faction == Faction.Player &&
                    !unit.HasActed &&
                    _boundSession != null &&
                    _boundSession.HasAnyRecentlyReadySkillForUnit(unit.Id);
                handle.ReadySkillEmblemRenderer.enabled = showReadyEmblem;
            }
        }

        private void BuildDefenseStructure(DefenseStructure structure)
        {
            if (structure == null || _boardRoot == null)
            {
                _defenseStructureVisual = null;
                _defenseStructurePlaybackHp = 0;
                return;
            }

            _defenseStructurePlaybackHp = structure.CurrentHp;
            Sprite ringSprite = _spriteFactory.GetRingSprite();
            Sprite rectSprite = _spriteFactory.GetSolidRectSprite();
            Sprite structureSprite = GetDefenseStructureDisplaySprite();

            var rootGo = new GameObject($"DefenseStructure_{structure.Id}");
            rootGo.transform.SetParent(_boardRoot, worldPositionStays: false);
            rootGo.transform.position = _mapper.HexToWorld(structure.Position, -0.18f);
            rootGo.transform.localScale = Vector3.one * _hexSize;

            var anchorGo = new GameObject("VisualAnchor");
            anchorGo.transform.SetParent(rootGo.transform, worldPositionStays: false);
            Transform visualAnchor = anchorGo.transform;

            var pedestalGo = new GameObject("KeepPedestalRing");
            pedestalGo.transform.SetParent(visualAnchor, worldPositionStays: false);
            pedestalGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            pedestalGo.transform.localScale = Vector3.one * (Sqrt3 * 0.98f);
            SpriteRenderer pedestalSr = pedestalGo.AddComponent<SpriteRenderer>();
            pedestalSr.sprite = ringSprite;
            pedestalSr.color = new Color(0.96f, 0.78f, 0.30f, 0.94f);
            pedestalSr.sortingOrder = SortUnitPedestal;

            var bodyGo = new GameObject("KeepBody");
            bodyGo.transform.SetParent(visualAnchor, worldPositionStays: false);
            bodyGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            SpriteRenderer bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = structureSprite;
            bodySr.sortingOrder = SortBossUnitBody;
            float bodyScale = ComputeUniformFitScale(structureSprite, Sqrt3 * 0.94f, HexHeightUnit * 0.96f);
            bodyGo.transform.localScale = Vector3.one * bodyScale;

            const float hpBarWidth = 1.38f;
            const float hpBarHeight = 0.17f;
            const float hpBarY = 0.92f;

            var rimGo = new GameObject("KeepHpBarRim");
            rimGo.transform.SetParent(rootGo.transform, worldPositionStays: false);
            rimGo.transform.localPosition = new Vector3(0f, hpBarY, -0.015f);
            rimGo.transform.localScale = new Vector3(hpBarWidth + 0.06f, hpBarHeight + 0.05f, 1f);
            SpriteRenderer rimSr = rimGo.AddComponent<SpriteRenderer>();
            rimSr.sprite = rectSprite;
            rimSr.color = new Color(0.92f, 0.74f, 0.28f, 0.96f);
            rimSr.sortingOrder = SortHpBarBg;

            var hpBgGo = new GameObject("KeepHpBarBg");
            hpBgGo.transform.SetParent(rootGo.transform, worldPositionStays: false);
            hpBgGo.transform.localPosition = new Vector3(0f, hpBarY, -0.02f);
            hpBgGo.transform.localScale = new Vector3(hpBarWidth, hpBarHeight, 1f);
            SpriteRenderer hpBgSr = hpBgGo.AddComponent<SpriteRenderer>();
            hpBgSr.sprite = rectSprite;
            hpBgSr.color = new Color(0.08f, 0.09f, 0.12f, 0.94f);
            hpBgSr.sortingOrder = SortHpBarBg;

            float hpFillFullWidth = hpBarWidth - 0.05f;
            float hpFillHeight = hpBarHeight - 0.04f;
            var hpFillGo = new GameObject("KeepHpBarFill");
            hpFillGo.transform.SetParent(rootGo.transform, worldPositionStays: false);
            hpFillGo.transform.localPosition = new Vector3(0f, hpBarY, -0.03f);
            hpFillGo.transform.localScale = new Vector3(hpFillFullWidth, hpFillHeight, 1f);
            SpriteRenderer hpFillSr = hpFillGo.AddComponent<SpriteRenderer>();
            hpFillSr.sprite = rectSprite;
            hpFillSr.sortingOrder = SortHpBarFill;

            var labelGo = new GameObject("KeepHpLabel");
            labelGo.transform.SetParent(rootGo.transform, worldPositionStays: false);
            labelGo.transform.localPosition = new Vector3(0f, hpBarY + 0.20f, -0.04f);
            TextMesh hpLabel = labelGo.AddComponent<TextMesh>();
            hpLabel.text = $"HP {structure.CurrentHp}/{structure.MaxHp}";
            hpLabel.fontSize = 32;
            hpLabel.fontStyle = FontStyle.Bold;
            hpLabel.characterSize = 0.048f;
            hpLabel.anchor = TextAnchor.MiddleCenter;
            hpLabel.alignment = TextAlignment.Center;
            hpLabel.color = new Color(1.0f, 0.92f, 0.62f, 1f);
            MeshRenderer hpLabelMr = labelGo.GetComponent<MeshRenderer>();
            if (hpLabelMr != null)
            {
                hpLabelMr.sortingOrder = SortUnitBadge + 1;
            }

            _defenseStructureVisual = new DefenseStructureVisualHandle(
                structure.Id,
                rootGo.transform,
                visualAnchor,
                bodySr,
                hpFillGo.transform,
                hpFillSr,
                hpFillFullWidth,
                hpFillHeight,
                hpBarY,
                hpLabel);

            RefreshDefenseStructureVisual();
        }

        private void RefreshDefenseStructureVisual(int? hpOverride = null)
        {
            if (_boundSession == null ||
                _boundSession.DefenseStructure == null ||
                _defenseStructureVisual == null ||
                _defenseStructureVisual.Root == null)
            {
                return;
            }

            DefenseStructure structure = _boundSession.DefenseStructure;
            int hp = Mathf.Clamp(hpOverride ?? structure.CurrentHp, 0, structure.MaxHp);
            int maxHp = Math.Max(1, structure.MaxHp);
            float hpRatio = Mathf.Clamp01((float)hp / maxHp);

            _defenseStructureVisual.HpFillTransform.localScale = new Vector3(
                _defenseStructureVisual.HpFillFullWidth * hpRatio,
                _defenseStructureVisual.HpFillHeight,
                1f);
            _defenseStructureVisual.HpFillTransform.localPosition = new Vector3(
                -_defenseStructureVisual.HpFillFullWidth * 0.5f * (1f - hpRatio),
                _defenseStructureVisual.HpBarY,
                -0.03f);
            _defenseStructureVisual.HpFillRenderer.color = hp <= 0
                ? new Color(0.28f, 0.24f, 0.24f, 0.9f)
                : (hpRatio > 0.5f
                    ? new Color(0.24f, 0.86f, 0.36f, 1f)
                    : (hpRatio > 0.25f ? new Color(0.96f, 0.78f, 0.18f, 1f) : new Color(0.96f, 0.22f, 0.22f, 1f)));

            if (_defenseStructureVisual.BodyRenderer != null)
            {
                _defenseStructureVisual.BodyRenderer.color = hp <= 0
                    ? new Color(0.42f, 0.38f, 0.36f, 0.78f)
                    : Color.white;
            }

            if (_defenseStructureVisual.HpLabelMesh != null)
            {
                if (hp <= 0)
                {
                    _defenseStructureVisual.HpLabelMesh.text = "THÀNH TRÌ THẤT THỦ (0 HP)";
                    _defenseStructureVisual.HpLabelMesh.color = new Color(1.0f, 0.38f, 0.34f, 1f);
                }
                else
                {
                    _defenseStructureVisual.HpLabelMesh.text = $"HP {hp}/{maxHp} | DEF {structure.Def}";
                    _defenseStructureVisual.HpLabelMesh.color = new Color(1.0f, 0.92f, 0.62f, 1f);
                }
            }
        }
    }
}
