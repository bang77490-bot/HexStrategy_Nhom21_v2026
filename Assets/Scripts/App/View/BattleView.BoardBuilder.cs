using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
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
            Sprite hexHighlightSprite = _spriteFactory.GetHexHighlightSprite();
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

                // Layer 0: Solid pointy-top hex base with gentle coordinate micro-variation on Plains
                SpriteRenderer baseSr = tileGo.AddComponent<SpriteRenderer>();
                baseSr.sprite = hexFillSprite;
                baseSr.color = GetTerrainBaseColor(tile.TerrainType, coord);
                baseSr.sortingOrder = SortTileBase;

                // Layer 1: Engraved pointy-top hex outline ring
                var borderGo = new GameObject("TileBorder");
                borderGo.transform.SetParent(tileGo.transform, worldPositionStays: false);
                borderGo.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                SpriteRenderer borderSr = borderGo.AddComponent<SpriteRenderer>();
                borderSr.sprite = hexBorderSprite;
                borderSr.color = tile.IsDefensePoint
                    ? new Color(1.0f, 0.84f, 0.22f, 0.96f)
                    : GetTerrainBorderColor(tile.TerrainType);
                borderSr.sortingOrder = SortTileBorder;

                // Layer 2: Custom terrain sprite (if assigned) OR multi-variant procedural medieval terrain art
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
                    int variant = ((coord.Q * 7 + coord.R * 13) & 3);
                    featureSr.sprite = _spriteFactory.GetTerrainFeatureSprite(tile.TerrainType, variant);
                    featureSr.color = Color.white;
                    featureGo.transform.localScale = Vector3.one;
                }

                featureSr.sortingOrder = SortTerrainFeatureBase + Mathf.Clamp(coord.R, 0, 20);

                // Layer 3: Defense Point banner (only shown on open DefensePoint tiles without a stationary Keep structure)
                bool hasDefenseKeepHere = _boundSession != null &&
                                          _boundSession.DefenseStructure != null &&
                                          coord.Equals(_boundSession.DefenseStructure.Position);
                if (tile.IsDefensePoint && !hasDefenseKeepHere)
                {
                    var flagGo = new GameObject("DefensePointMarker");
                    flagGo.transform.SetParent(tileGo.transform, worldPositionStays: false);
                    flagGo.transform.localPosition = new Vector3(0.44f, -0.34f, -0.04f);
                    SpriteRenderer flagSr = flagGo.AddComponent<SpriteRenderer>();
                    Sprite flagSprite = _defenseFlagSprite != null ? _defenseFlagSprite : _spriteFactory.GetDefenseFlagSprite();
                    flagSr.sprite = flagSprite;
                    flagSr.color = Color.white;
                    float flagScale = ComputeUniformFitScale(flagSprite, 0.58f, 0.58f);
                    flagGo.transform.localScale = Vector3.one * flagScale;
                    flagSr.sortingOrder = SortDefenseFlag;
                }

                // Layer 4: Crisp rimmed tactical selection / range highlight
                var hlGo = new GameObject($"HL_{coord.Q}_{coord.R}");
                hlGo.transform.SetParent(highlightsParent, worldPositionStays: false);
                hlGo.transform.position = new Vector3(worldPos.x, worldPos.y, -0.08f);
                hlGo.transform.localScale = Vector3.one * (_hexSize * 0.96f);
                SpriteRenderer hlSr = hlGo.AddComponent<SpriteRenderer>();
                hlSr.sprite = hexHighlightSprite;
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
                costGo.transform.position = new Vector3(worldPos.x, worldPos.y - 0.52f * _hexSize, -0.12f);
                TextMesh costMesh = costGo.AddComponent<TextMesh>();
                costMesh.text = string.Empty;
                costMesh.fontSize = 32;
                costMesh.fontStyle = FontStyle.Bold;
                costMesh.characterSize = 0.052f * _hexSize;
                costMesh.anchor = TextAnchor.MiddleCenter;
                costMesh.alignment = TextAlignment.Center;
                costMesh.color = Color.white;
                MeshRenderer costMr = costGo.GetComponent<MeshRenderer>();
                if (costMr != null)
                {
                    costMr.sortingOrder = SortTileCostLabel;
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
            Sprite footRingSprite = _spriteFactory.GetFootRingSprite();
            Sprite shadowSprite = _spriteFactory.GetUnitShadowSprite();
            Sprite rectSprite = _spriteFactory.GetSolidRectSprite();

            float normalRatio = Mathf.Clamp(_normalUnitHexRatio, 0.50f, 0.90f);
            float bossRatio = Mathf.Clamp(_bossHexRatio, 0.85f, 1.15f);

            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                bool isBoss = unit.UnitClass == UnitClass.Boss;
                float hexRatio = isBoss ? bossRatio : normalRatio;
                float footGroundY = isBoss ? -0.52f : -0.44f;

                var unitGo = new GameObject($"Unit_{unit.Id}_{unit.UnitClass}");
                unitGo.transform.SetParent(unitsParent, worldPositionStays: false);
                Vector3 worldPos = _mapper.HexToWorld(unit.Position, -0.2f);
                unitGo.transform.position = worldPos;
                unitGo.transform.localScale = Vector3.one * _hexSize;

                // Separate child anchor for brief lunge / hit-shake VFX without disturbing tile Root
                var visualAnchorGo = new GameObject("VisualAnchor");
                visualAnchorGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                Transform visualAnchor = visualAnchorGo.transform;

                // Boss enraged aura ring around feet
                var enrageGo = new GameObject("EnrageAura");
                enrageGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                enrageGo.transform.localPosition = new Vector3(0f, footGroundY + 0.01f, 0.04f);
                float enrageScale = (isBoss ? 1.44f : 1.18f) * hexRatio;
                enrageGo.transform.localScale = new Vector3(enrageScale, enrageScale * 0.44f, 1f);
                SpriteRenderer enrageSr = enrageGo.AddComponent<SpriteRenderer>();
                enrageSr.sprite = ringSprite;
                enrageSr.color = new Color(1.0f, 0.16f, 0.18f, 0.90f);
                enrageSr.enabled = false;

                // Active buff aura ring (Shield immunity / Sword AttackBuff / Guarding)
                var statusAuraGo = new GameObject("StatusAura");
                statusAuraGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                statusAuraGo.transform.localPosition = new Vector3(0f, footGroundY + 0.01f, 0.03f);
                float statusAuraScale = (isBoss ? 1.38f : 1.12f) * hexRatio;
                statusAuraGo.transform.localScale = new Vector3(statusAuraScale, statusAuraScale * 0.42f, 1f);
                SpriteRenderer statusAuraSr = statusAuraGo.AddComponent<SpriteRenderer>();
                statusAuraSr.sprite = ringSprite;
                statusAuraSr.color = new Color(0.32f, 0.96f, 1.0f, 0.90f);
                statusAuraSr.enabled = false;

                // Soft dark ground drop-shadow anchored right beneath the boots
                Vector3 shadowScale = isBoss ? new Vector3(1.02f, 0.38f, 1f) : new Vector3(0.76f, 0.30f, 1f);
                var shadowGo = new GameObject("GroundShadow");
                shadowGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                shadowGo.transform.localPosition = new Vector3(0f, footGroundY + 0.01f, 0.025f);
                shadowGo.transform.localScale = shadowScale;
                SpriteRenderer shadowSr = shadowGo.AddComponent<SpriteRenderer>();
                shadowSr.sprite = shadowSprite;
                shadowSr.color = new Color(1f, 1f, 1f, 0.85f);

                // Slim perspective faction ring under boots
                Vector3 footRingScale = isBoss ? new Vector3(1.16f, 0.46f, 1f) : new Vector3(0.94f, 0.40f, 1f);
                var pedestalGo = new GameObject("FactionPedestal");
                pedestalGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                pedestalGo.transform.localPosition = new Vector3(0f, footGroundY + 0.01f, 0.015f);
                pedestalGo.transform.localScale = footRingScale;
                SpriteRenderer pedestalSr = pedestalGo.AddComponent<SpriteRenderer>();
                pedestalSr.sprite = footRingSprite;

                // Ground-locked BodyPivot: feet sit at y = 0 in BodyPivot local space so squash/stretch never lifts boots!
                int initialFacing = unit.Faction == Faction.Player ? 1 : -1;
                var bodyPivotGo = new GameObject("BodyPivot");
                bodyPivotGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                bodyPivotGo.transform.localPosition = new Vector3(0f, footGroundY, 0f);
                bodyPivotGo.transform.localScale = new Vector3(initialFacing, 1f, 1f);
                Transform bodyPivot = bodyPivotGo.transform;

                Sprite customSprite = GetUnitSprite(unit.UnitClass);
                bool hasCustomSprite = customSprite != null;
                Sprite bodySprite = hasCustomSprite
                    ? customSprite
                    : _spriteFactory.GetWarriorSprite(unit.UnitClass, unit.Faction);

                float maxW = isBoss ? Sqrt3 * hexRatio * 0.80f : Sqrt3 * hexRatio * 0.88f;
                float maxH = isBoss ? 1.24f * hexRatio : 1.40f * hexRatio;
                float bodyScale = ComputeUniformFitScale(bodySprite, maxW, maxH);

                var bodyGo = new GameObject("Body");
                bodyGo.transform.SetParent(bodyPivot, worldPositionStays: false);
                bodyGo.transform.localScale = Vector3.one * bodyScale;
                // Align sprite bottom edge directly to BodyPivot origin (0 for procedural bottom-pivot warriors,
                // and automatically grounds center-pivoted external sprites!)
                float bottomOffset = -bodySprite.bounds.min.y * bodyScale;
                bodyGo.transform.localPosition = new Vector3(0f, bottomOffset, 0f);
                SpriteRenderer bodySr = bodyGo.AddComponent<SpriteRenderer>();
                bodySr.sprite = bodySprite;

                // HP bar strictly within hex footprint above head
                float hpBarWidth = isBoss ? 0.92f : 0.80f;
                float hpBarHeight = isBoss ? 0.125f : 0.105f;
                float hpBarY = isBoss ? 0.72f : 0.68f;

                var hpRimGo = new GameObject("HpBarRim");
                hpRimGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                hpRimGo.transform.localPosition = new Vector3(0f, hpBarY, -0.015f);
                hpRimGo.transform.localScale = new Vector3(hpBarWidth + 0.04f, hpBarHeight + 0.035f, 1f);
                SpriteRenderer hpRimSr = hpRimGo.AddComponent<SpriteRenderer>();
                hpRimSr.sprite = rectSprite;
                hpRimSr.color = unit.Faction == Faction.Player
                    ? new Color(0.28f, 0.56f, 0.96f, 0.85f)
                    : (isBoss ? new Color(0.95f, 0.72f, 0.24f, 0.95f) : new Color(0.86f, 0.26f, 0.24f, 0.88f));

                var hpBgGo = new GameObject("HpBarBg");
                hpBgGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                hpBgGo.transform.localPosition = new Vector3(0f, hpBarY, -0.02f);
                hpBgGo.transform.localScale = new Vector3(hpBarWidth, hpBarHeight, 1f);
                SpriteRenderer hpBgSr = hpBgGo.AddComponent<SpriteRenderer>();
                hpBgSr.sprite = rectSprite;
                hpBgSr.color = new Color(0.08f, 0.09f, 0.12f, 0.92f);

                float hpFillFullWidth = hpBarWidth - 0.04f;
                float hpFillHeight = hpBarHeight - 0.035f;
                var hpFillGo = new GameObject("HpBarFill");
                hpFillGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                hpFillGo.transform.localPosition = new Vector3(0f, hpBarY, -0.03f);
                hpFillGo.transform.localScale = new Vector3(hpFillFullWidth, hpFillHeight, 1f);
                SpriteRenderer hpFillSr = hpFillGo.AddComponent<SpriteRenderer>();
                hpFillSr.sprite = rectSprite;

                // Compact status badge near right of HP bar
                var guardGo = new GameObject("StatusBadge");
                guardGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                guardGo.transform.localPosition = new Vector3(hpBarWidth * 0.5f + 0.12f, hpBarY, -0.04f);
                guardGo.transform.localScale = Vector3.one * (isBoss ? 0.22f : 0.18f);
                SpriteRenderer guardSr = guardGo.AddComponent<SpriteRenderer>();
                guardSr.sprite = discSprite;
                guardSr.color = new Color(0.30f, 0.92f, 1.0f, 0.98f);
                guardSr.enabled = false;

                // Compact golden star emblem near left of HP bar when cooldown skill becomes ready
                float readyEmblemScale = isBoss ? 0.26f : 0.22f;
                var readyGo = new GameObject("ReadySkillEmblem");
                readyGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                readyGo.transform.localPosition = new Vector3(-hpBarWidth * 0.5f - 0.13f, hpBarY, -0.045f);
                readyGo.transform.localScale = Vector3.one * readyEmblemScale;
                SpriteRenderer readySr = readyGo.AddComponent<SpriteRenderer>();
                readySr.sprite = _spriteFactory.GetReadyStarSprite();
                readySr.color = new Color(1.0f, 0.88f, 0.28f, 0.98f);
                readySr.enabled = false;

                // Optional short class tag near feet (disabled by default now that silhouettes clearly show each warrior)
                var labelGo = new GameObject("ClassLabel");
                labelGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                labelGo.transform.localPosition = new Vector3(0f, footGroundY - 0.12f, -0.05f);
                TextMesh labelMesh = labelGo.AddComponent<TextMesh>();
                labelMesh.text = GetShortClassCode(unit.UnitClass);
                labelMesh.fontSize = 32;
                labelMesh.characterSize = isBoss ? 0.050f : 0.044f;
                labelMesh.anchor = TextAnchor.MiddleCenter;
                labelMesh.alignment = TextAlignment.Center;
                labelMesh.color = new Color(0.98f, 0.98f, 0.98f, 0.95f);
                MeshRenderer labelRenderer = labelGo.GetComponent<MeshRenderer>();
                if (labelRenderer != null)
                {
                    labelRenderer.enabled = _showClassLabelOnCustomSprite;
                }

                var handle = new UnitVisualHandle(
                    unit.UnitClass,
                    unitGo.transform,
                    visualAnchor,
                    bodyPivot,
                    shadowSr,
                    shadowScale,
                    pedestalSr,
                    bodySr,
                    hasCustomSprite,
                    hpRimSr,
                    hpBgSr,
                    hpFillGo.transform,
                    hpFillSr,
                    hpFillFullWidth,
                    hpFillHeight,
                    hpBarY,
                    guardSr,
                    readySr,
                    readyEmblemScale,
                    labelRenderer,
                    statusAuraSr,
                    statusAuraScale,
                    enrageSr,
                    enrageScale,
                    footGroundY,
                    ComputeDeterministicPhaseOffset(unit.Id),
                    initialFacing,
                    unit.CurrentHp);

                _unitVisuals[unit.Id] = handle;
                ApplyUnitDepthSorting(handle, worldPos.y);
                RefreshUnitVisual(unit);
            }
        }

        private void ApplyUnitDepthSorting(UnitVisualHandle handle, float worldY)
        {
            if (handle == null)
            {
                return;
            }

            int bodyBase = ComputeUnitDepthSortBase(worldY);
            int hpBase = ComputeHpSortBase(worldY);

            if (handle.EnrageAuraRenderer != null) handle.EnrageAuraRenderer.sortingOrder = bodyBase;
            if (handle.StatusAuraRenderer != null) handle.StatusAuraRenderer.sortingOrder = bodyBase;
            if (handle.GroundShadowRenderer != null) handle.GroundShadowRenderer.sortingOrder = bodyBase + 1;
            if (handle.PedestalRenderer != null) handle.PedestalRenderer.sortingOrder = bodyBase + 2;
            if (handle.BodyRenderer != null) handle.BodyRenderer.sortingOrder = bodyBase + 3;

            if (handle.HpBarRimRenderer != null) handle.HpBarRimRenderer.sortingOrder = hpBase;
            if (handle.HpBarBgRenderer != null) handle.HpBarBgRenderer.sortingOrder = hpBase + 1;
            if (handle.HpFillRenderer != null) handle.HpFillRenderer.sortingOrder = hpBase + 2;
            if (handle.GuardBadgeRenderer != null) handle.GuardBadgeRenderer.sortingOrder = hpBase + 3;
            if (handle.ReadySkillEmblemRenderer != null) handle.ReadySkillEmblemRenderer.sortingOrder = hpBase + 3;
            if (handle.ClassLabelRenderer != null) handle.ClassLabelRenderer.sortingOrder = hpBase + 3;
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
            handle.HasActedVisual = unit.HasActed;
            handle.IsEnragedVisual = unit.IsEnragedPhase;
            handle.LastDisplayedHp = unit.CurrentHp;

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
                Vector3 pos = _mapper.HexToWorld(unit.Position, -0.2f);
                handle.Root.position = pos;
                ApplyUnitDepthSorting(handle, pos.y);
            }

            Color factionRingColor = unit.Faction == Faction.Player
                ? new Color(0.22f, 0.58f, 1.0f, 0.96f)
                : (unit.UnitClass == UnitClass.Boss
                    ? new Color(0.92f, 0.18f, 0.28f, 0.98f)
                    : new Color(0.94f, 0.24f, 0.22f, 0.96f));

            if (unit.HasActed)
            {
                factionRingColor = Color.Lerp(factionRingColor, new Color(0.32f, 0.34f, 0.38f, 0.72f), 0.52f);
            }

            handle.PedestalRenderer.color = factionRingColor;
            handle.BaseBodyColor = unit.HasActed
                ? new Color(0.62f, 0.64f, 0.68f, 1f)
                : Color.white;

            if (handle.HitFlashTimer <= 0f)
            {
                handle.BodyRenderer.color = handle.BaseBodyColor;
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
            Sprite footRingSprite = _spriteFactory.GetFootRingSprite();
            Sprite shadowSprite = _spriteFactory.GetUnitShadowSprite();
            Sprite rectSprite = _spriteFactory.GetSolidRectSprite();
            Sprite structureSprite = GetDefenseStructureDisplaySprite();

            var rootGo = new GameObject($"DefenseStructure_{structure.Id}");
            rootGo.transform.SetParent(_boardRoot, worldPositionStays: false);
            Vector3 worldPos = _mapper.HexToWorld(structure.Position, -0.18f);
            rootGo.transform.position = worldPos;
            rootGo.transform.localScale = Vector3.one * _hexSize;

            var anchorGo = new GameObject("VisualAnchor");
            anchorGo.transform.SetParent(rootGo.transform, worldPositionStays: false);
            Transform visualAnchor = anchorGo.transform;

            var shadowGo = new GameObject("KeepGroundShadow");
            shadowGo.transform.SetParent(visualAnchor, worldPositionStays: false);
            shadowGo.transform.localPosition = new Vector3(0f, -0.46f, 0.025f);
            shadowGo.transform.localScale = new Vector3(1.26f, 0.44f, 1f);
            SpriteRenderer shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            shadowSr.sprite = shadowSprite;
            shadowSr.color = new Color(1f, 1f, 1f, 0.85f);

            var pedestalGo = new GameObject("KeepPedestalRing");
            pedestalGo.transform.SetParent(visualAnchor, worldPositionStays: false);
            pedestalGo.transform.localPosition = new Vector3(0f, -0.46f, 0.02f);
            pedestalGo.transform.localScale = new Vector3(1.42f, 0.56f, 1f);
            SpriteRenderer pedestalSr = pedestalGo.AddComponent<SpriteRenderer>();
            pedestalSr.sprite = footRingSprite;
            pedestalSr.color = new Color(0.96f, 0.78f, 0.30f, 0.94f);

            var bodyGo = new GameObject("KeepBody");
            bodyGo.transform.SetParent(visualAnchor, worldPositionStays: false);
            bodyGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            SpriteRenderer bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = structureSprite;
            float bodyScale = ComputeUniformFitScale(structureSprite, Sqrt3 * 0.90f, HexHeightUnit * 0.90f);
            bodyGo.transform.localScale = Vector3.one * bodyScale;

            const float hpBarWidth = 1.18f;
            const float hpBarHeight = 0.145f;
            const float hpBarY = 0.84f;

            var rimGo = new GameObject("KeepHpBarRim");
            rimGo.transform.SetParent(rootGo.transform, worldPositionStays: false);
            rimGo.transform.localPosition = new Vector3(0f, hpBarY, -0.015f);
            rimGo.transform.localScale = new Vector3(hpBarWidth + 0.05f, hpBarHeight + 0.045f, 1f);
            SpriteRenderer rimSr = rimGo.AddComponent<SpriteRenderer>();
            rimSr.sprite = rectSprite;
            rimSr.color = new Color(0.92f, 0.74f, 0.28f, 0.96f);

            var hpBgGo = new GameObject("KeepHpBarBg");
            hpBgGo.transform.SetParent(rootGo.transform, worldPositionStays: false);
            hpBgGo.transform.localPosition = new Vector3(0f, hpBarY, -0.02f);
            hpBgGo.transform.localScale = new Vector3(hpBarWidth, hpBarHeight, 1f);
            SpriteRenderer hpBgSr = hpBgGo.AddComponent<SpriteRenderer>();
            hpBgSr.sprite = rectSprite;
            hpBgSr.color = new Color(0.08f, 0.09f, 0.12f, 0.94f);

            float hpFillFullWidth = hpBarWidth - 0.05f;
            float hpFillHeight = hpBarHeight - 0.04f;
            var hpFillGo = new GameObject("KeepHpBarFill");
            hpFillGo.transform.SetParent(rootGo.transform, worldPositionStays: false);
            hpFillGo.transform.localPosition = new Vector3(0f, hpBarY, -0.03f);
            hpFillGo.transform.localScale = new Vector3(hpFillFullWidth, hpFillHeight, 1f);
            SpriteRenderer hpFillSr = hpFillGo.AddComponent<SpriteRenderer>();
            hpFillSr.sprite = rectSprite;

            var labelGo = new GameObject("KeepHpLabel");
            labelGo.transform.SetParent(rootGo.transform, worldPositionStays: false);
            labelGo.transform.localPosition = new Vector3(0f, hpBarY + 0.18f, -0.04f);
            TextMesh hpLabel = labelGo.AddComponent<TextMesh>();
            hpLabel.text = $"HP {structure.CurrentHp}/{structure.MaxHp}";
            hpLabel.fontSize = 32;
            hpLabel.fontStyle = FontStyle.Bold;
            hpLabel.characterSize = 0.044f;
            hpLabel.anchor = TextAnchor.MiddleCenter;
            hpLabel.alignment = TextAlignment.Center;
            hpLabel.color = new Color(1.0f, 0.92f, 0.62f, 1f);
            MeshRenderer hpLabelMr = labelGo.GetComponent<MeshRenderer>();

            _defenseStructureVisual = new DefenseStructureVisualHandle(
                structure.Id,
                rootGo.transform,
                visualAnchor,
                shadowSr,
                pedestalSr,
                bodySr,
                rimSr,
                hpBgSr,
                hpFillGo.transform,
                hpFillSr,
                hpFillFullWidth,
                hpFillHeight,
                hpBarY,
                hpLabel,
                hpLabelMr);

            ApplyDefenseStructureDepthSorting(worldPos.y);
            RefreshDefenseStructureVisual();
        }

        private void ApplyDefenseStructureDepthSorting(float worldY)
        {
            if (_defenseStructureVisual == null)
            {
                return;
            }

            int bodyBase = ComputeUnitDepthSortBase(worldY);
            int hpBase = ComputeHpSortBase(worldY);

            if (_defenseStructureVisual.GroundShadowRenderer != null) _defenseStructureVisual.GroundShadowRenderer.sortingOrder = bodyBase + 1;
            if (_defenseStructureVisual.PedestalRenderer != null) _defenseStructureVisual.PedestalRenderer.sortingOrder = bodyBase + 2;
            if (_defenseStructureVisual.BodyRenderer != null) _defenseStructureVisual.BodyRenderer.sortingOrder = bodyBase + 3;
            if (_defenseStructureVisual.HpBarRimRenderer != null) _defenseStructureVisual.HpBarRimRenderer.sortingOrder = hpBase;
            if (_defenseStructureVisual.HpBarBgRenderer != null) _defenseStructureVisual.HpBarBgRenderer.sortingOrder = hpBase + 1;
            if (_defenseStructureVisual.HpFillRenderer != null) _defenseStructureVisual.HpFillRenderer.sortingOrder = hpBase + 2;
            if (_defenseStructureVisual.HpLabelRenderer != null) _defenseStructureVisual.HpLabelRenderer.sortingOrder = hpBase + 3;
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

        private static float ComputeDeterministicPhaseOffset(string unitId)
        {
            if (string.IsNullOrEmpty(unitId))
            {
                return 0f;
            }

            unchecked
            {
                int hash = 23;
                for (int i = 0; i < unitId.Length; i++)
                {
                    hash = hash * 31 + unitId[i];
                }

                float norm = ((hash & 0xFFFF) / 65535f);
                return norm * Mathf.PI * 2f;
            }
        }
    }
}
