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
        private void PlayDirectAttackVfx(
            Unit attacker,
            HexCoord attackerCoord,
            HexCoord targetCoord,
            bool isCounter,
            bool isFlanking)
        {
            Vector3 attackerWorld = _mapper.HexToWorld(attackerCoord, -0.25f);
            Vector3 targetWorld = _mapper.HexToWorld(targetCoord, -0.25f);
            Vector3 delta = targetWorld - attackerWorld;
            float angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            TriggerUnitLunge(attacker.Id, delta, 0.22f);

            int hexDist = attackerCoord.DistanceTo(targetCoord);
            bool isRanged = attacker.UnitClass == UnitClass.Archer || hexDist > 1;
            Color accent = isCounter
                ? new Color(1.0f, 0.76f, 0.22f, 1f)
                : (isFlanking ? new Color(1.0f, 0.56f, 0.14f, 1f) : new Color(1.0f, 0.92f, 0.72f, 1f));

            if (isRanged)
            {
                SpawnProjectileStreak(attackerWorld, targetWorld, accent, width: 0.95f, height: 0.34f, duration: 0.32f);
            }
            else
            {
                Vector3 slashPos = Vector3.Lerp(attackerWorld, targetWorld, 0.78f);
                SpawnSlashArc(slashPos, angleDeg, 1.25f, accent, 0.34f, isCounter ? -240f : 240f);
            }

            if (!isCounter && !isFlanking)
            {
                FlashTile(targetCoord, new Color(1.0f, 0.24f, 0.22f, 0.55f), 0.40f);
            }
        }

        private void PlaySkillVfx(
            Unit caster,
            string casterId,
            HexCoord casterCoord,
            Vector3 casterVisualPos,
            bool hasCasterPos,
            SkillType skillType,
            HexCoord targetCoord,
            bool isPlayback)
        {
            Vector3 targetWorld = _mapper.HexToWorld(targetCoord, -0.25f);

            switch (skillType)
            {
                case SkillType.Heal:
                {
                    Color healColor = new Color(0.32f, 1.0f, 0.48f, 1f);
                    FlashTile(targetCoord, new Color(0.28f, 0.95f, 0.45f, 0.65f), 0.58f);
                    SpawnRingBurst(targetWorld, 0.40f, 1.65f, healColor, 0.58f);
                    SpawnRisingPlusParticles(targetWorld, healColor, count: 3, duration: 0.68f);
                    TriggerUnitThump(casterId, 1.10f, 0.28f);
                    SpawnFloatingText(targetCoord, "+HỒI MÁU", healColor, 0.85f);
                    break;
                }

                case SkillType.Whirlwind:
                {
                    Color spinColor = new Color(1.0f, 0.52f, 0.16f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: false, new Color(1.0f, 0.46f, 0.14f, 0.62f), 0.52f);
                    SpawnSlashArc(targetWorld, 0f, 2.75f, spinColor, 0.48f, 540f);
                    SpawnSlashArc(targetWorld, 180f, 2.55f, new Color(1.0f, 0.85f, 0.35f, 0.95f), 0.48f, 540f);
                    SpawnRingBurst(targetWorld, 0.80f, 2.95f, new Color(1.0f, 0.42f, 0.14f, 0.75f), 0.48f);
                    SpawnRingBurst(targetWorld, 0.35f, 1.45f, new Color(0.28f, 0.92f, 0.52f, 0.85f), 0.42f);
                    TriggerUnitThump(casterId, 1.14f, 0.30f);
                    SpawnFloatingText(targetCoord, "CHÉM QUAY! (+HP)", spinColor, 0.84f);
                    break;
                }

                case SkillType.PiercingThrust:
                {
                    Color pierceColor = new Color(0.84f, 0.46f, 1.0f, 1f);
                    Vector3 originWorld = hasCasterPos ? casterVisualPos : targetWorld;
                    Vector3 rayEndWorld = targetWorld;

                    if (caster != null && casterCoord.TryGetRayDirection(targetCoord, 2, out HexCoord dir, out _))
                    {
                        originWorld = _mapper.HexToWorld(casterCoord, -0.25f);
                        HexCoord furthest = targetCoord;
                        for (int step = 1; step <= 2; step++)
                        {
                            HexCoord rayCoord = new HexCoord(casterCoord.Q + dir.Q * step, casterCoord.R + dir.R * step);
                            if (!_boundSession.Grid.IsInBounds(rayCoord) || !_boundSession.Grid.GetTile(rayCoord).IsPassable)
                            {
                                break;
                            }

                            FlashTile(rayCoord, new Color(0.76f, 0.36f, 1.0f, 0.68f), 0.52f);
                            furthest = rayCoord;
                        }

                        rayEndWorld = _mapper.HexToWorld(furthest, -0.25f);
                    }
                    else
                    {
                        FlashTile(targetCoord, new Color(0.76f, 0.36f, 1.0f, 0.68f), 0.52f);
                    }

                    Vector3 delta = rayEndWorld - originWorld;
                    TriggerUnitLunge(casterId, delta, 0.24f);
                    SpawnBeamLine(originWorld, rayEndWorld, pierceColor, thickness: 0.42f, duration: 0.46f);
                    SpawnProjectileStreak(originWorld, rayEndWorld, new Color(0.95f, 0.88f, 1.0f, 1f), width: 1.35f, height: 0.38f, duration: 0.38f);
                    SpawnFloatingText(targetCoord, "ĐÂM XUYÊN! (-1 MP)", pierceColor, 0.84f);
                    break;
                }

                case SkillType.AttackBuff:
                {
                    Color buffColor = new Color(1.0f, 0.40f, 0.18f, 1f);
                    FlashTile(targetCoord, new Color(1.0f, 0.42f, 0.16f, 0.68f), 0.58f);
                    SpawnRingBurst(targetWorld, 0.45f, 1.85f, buffColor, 0.56f);
                    SpawnRingBurst(targetWorld, 0.30f, 1.30f, new Color(1.0f, 0.86f, 0.28f, 0.95f), 0.44f);
                    TriggerUnitThump(casterId, 1.15f, 0.32f);
                    SpawnFloatingText(targetCoord, "TĂNG CÔNG! (ĐÁNH NGAY)", buffColor, 0.88f);
                    break;
                }

                case SkillType.Guard:
                {
                    Color shieldColor = new Color(0.32f, 0.95f, 1.0f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(0.28f, 0.88f, 1.0f, 0.58f), 0.68f);
                    SpawnRingBurst(targetWorld, 0.65f, 3.15f, shieldColor, 0.64f);
                    SpawnRingBurst(targetWorld, 0.45f, 2.25f, new Color(1.0f, 0.92f, 0.38f, 0.90f), 0.52f);
                    TriggerUnitThump(casterId, 1.12f, 0.30f);

                    if (isPlayback)
                    {
                        foreach (KeyValuePair<string, PlaybackUnitState> kv in _playbackUnitStates)
                        {
                            PlaybackUnitState st = kv.Value;
                            if (st.IsAlive && st.IsImmune && st.Position.DistanceTo(targetCoord) <= 1)
                            {
                                SpawnRingBurst(_mapper.HexToWorld(st.Position, -0.25f), 0.45f, 1.40f, shieldColor, 0.52f);
                            }
                        }
                    }
                    else
                    {
                        IReadOnlyList<Unit> allUnits = _boundSession.Units;
                        for (int i = 0; i < allUnits.Count; i++)
                        {
                            Unit u = allUnits[i];
                            if (u.IsAlive && u.IsDamageImmune() && u.Position.DistanceTo(targetCoord) <= 1)
                            {
                                SpawnRingBurst(_mapper.HexToWorld(u.Position, -0.25f), 0.45f, 1.40f, shieldColor, 0.52f);
                            }
                        }
                    }

                    SpawnFloatingText(targetCoord, "KHIÊN ĐỠ 1 ĐÒN!", shieldColor, 0.88f);
                    break;
                }

                case SkillType.RetreatShot:
                {
                    Color retreatColor = new Color(0.38f, 0.96f, 0.86f, 1f);
                    Vector3 originWorld = hasCasterPos ? casterVisualPos : targetWorld;
                    SpawnProjectileStreak(originWorld, targetWorld, new Color(0.50f, 1.0f, 0.90f, 1f), width: 1.10f, height: 0.34f, duration: 0.36f);
                    SpawnRingBurst(originWorld, 0.35f, 1.25f, retreatColor, 0.42f);
                    FlashTile(targetCoord, new Color(0.38f, 0.96f, 0.86f, 0.62f), 0.46f);
                    SpawnRingBurst(targetWorld, 0.30f, 1.35f, new Color(1.0f, 0.86f, 0.34f, 0.95f), 0.40f);
                    SpawnFloatingText(targetCoord, "BẮN NHẢY LÙI!", retreatColor, 0.82f);
                    break;
                }

                case SkillType.SiegeQuake:
                {
                    Color quakeColor = new Color(1.0f, 0.22f, 0.32f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(0.98f, 0.20f, 0.28f, 0.66f), 0.65f);
                    SpawnRingBurst(targetWorld, 0.60f, 3.25f, quakeColor, 0.62f);
                    SpawnRingBurst(targetWorld, 0.45f, 2.35f, new Color(1.0f, 0.68f, 0.20f, 0.92f), 0.48f);
                    TriggerUnitThump(casterId, 1.16f, 0.35f);
                    SpawnFloatingText(targetCoord, "ĐỊA CHẤN!", quakeColor, 0.88f, scaleMultiplier: 1.12f);
                    break;
                }

                case SkillType.StoneBarrage:
                {
                    Color stoneColor = new Color(0.90f, 0.82f, 0.62f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(0.84f, 0.74f, 0.52f, 0.62f), 0.68f);
                    SpawnSkyBarrageVfx(targetCoord, stoneColor, new Color(0.55f, 0.48f, 0.40f, 0.95f), projectileCount: 4, isFireArrow: false);
                    SpawnRingBurst(targetWorld, 0.60f, 3.10f, stoneColor, 0.65f);
                    SpawnFloatingText(targetCoord, "PHÁO BẮN ĐÁ!", stoneColor, 0.88f, scaleMultiplier: 1.10f);
                    break;
                }

                case SkillType.FireArrowVolley:
                {
                    Color fireColor = new Color(1.0f, 0.44f, 0.12f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(1.0f, 0.40f, 0.10f, 0.65f), 0.68f);
                    SpawnSkyBarrageVfx(targetCoord, fireColor, new Color(1.0f, 0.84f, 0.25f, 1f), projectileCount: 6, isFireArrow: true);
                    SpawnRingBurst(targetWorld, 0.55f, 3.15f, fireColor, 0.64f);
                    SpawnFloatingText(targetCoord, "MƯA TÊN LỬA!", fireColor, 0.88f, scaleMultiplier: 1.10f);
                    break;
                }
            }
        }

        private void PlayRetreatHopTrailVfx(IReadOnlyList<HexCoord> retreatPath)
        {
            Color trailColor = new Color(0.38f, 0.96f, 0.86f, 0.72f);
            for (int i = 0; i < retreatPath.Count; i++)
            {
                HexCoord coord = retreatPath[i];
                FlashTile(coord, new Color(0.35f, 0.95f, 0.84f, 0.48f), 0.45f);
                if (i < retreatPath.Count - 1)
                {
                    Vector3 pos = _mapper.HexToWorld(coord, -0.22f);
                    SpawnRingBurst(pos, 0.35f, 1.15f, trailColor, 0.42f);
                }
            }
        }

        private void FlashTile(HexCoord coord, Color color, float duration)
        {
            if (!_vfxTileFlashRenderers.TryGetValue(coord, out SpriteRenderer sr) || sr == null)
            {
                return;
            }

            sr.color = color;
            sr.enabled = true;
            _activeTileFlashes[coord] = new TileFlashState(sr, color, Mathf.Max(0.12f, duration));
        }

        private void FlashRingAround(HexCoord center, int radius, bool includeCenter, Color color, float duration)
        {
            if (includeCenter)
            {
                FlashTile(center, color, duration);
            }

            if (radius < 1)
            {
                return;
            }

            foreach (KeyValuePair<HexCoord, SpriteRenderer> kv in _vfxTileFlashRenderers)
            {
                int dist = center.DistanceTo(kv.Key);
                if (dist >= 1 && dist <= radius)
                {
                    FlashTile(kv.Key, color, duration);
                }
            }
        }

        private void SpawnRingBurst(Vector3 worldPos, float startScale, float endScale, Color color, float duration)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            var go = new GameObject("VfxRingBurst");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = worldPos;
            go.transform.localScale = Vector3.one * (startScale * _hexSize);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _spriteFactory.GetRingSprite();
            sr.color = color;
            sr.sortingOrder = SortCombatVfx;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                worldPos,
                worldPos,
                Vector3.one * (startScale * _hexSize),
                Vector3.one * (endScale * _hexSize),
                rotationSpeedDeg: 0f,
                color,
                duration));
        }

        private void SpawnSlashArc(
            Vector3 worldPos,
            float initialAngleDeg,
            float diameterScale,
            Color color,
            float duration,
            float spinSpeedDeg)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            var go = new GameObject("VfxSlashArc");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, initialAngleDeg);
            Vector3 startScale = Vector3.one * (diameterScale * 0.72f * _hexSize);
            Vector3 endScale = Vector3.one * (diameterScale * 1.12f * _hexSize);
            go.transform.localScale = startScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _spriteFactory.GetSlashArcSprite();
            sr.color = color;
            sr.sortingOrder = SortCombatVfx;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                worldPos,
                worldPos,
                startScale,
                endScale,
                spinSpeedDeg,
                color,
                duration));
        }

        private void SpawnProjectileStreak(
            Vector3 fromWorld,
            Vector3 toWorld,
            Color color,
            float width,
            float height,
            float duration)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3 delta = toWorld - fromWorld;
            float angleDeg = delta.sqrMagnitude > 0.0001f
                ? Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg
                : 0f;

            Sprite projectileSprite = _spriteFactory.GetProjectileSprite();
            Vector2 bounds = projectileSprite.bounds.size;
            float scaleX = (width * _hexSize) / Mathf.Max(0.001f, bounds.x);
            float scaleY = (height * _hexSize) / Mathf.Max(0.001f, bounds.y);

            var go = new GameObject("VfxProjectile");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = fromWorld;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            Vector3 scale = new Vector3(scaleX, scaleY, 1f);
            go.transform.localScale = scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = projectileSprite;
            sr.color = color;
            sr.sortingOrder = SortCombatVfx;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                fromWorld,
                toWorld,
                scale,
                scale * 0.85f,
                rotationSpeedDeg: 0f,
                color,
                duration));
        }

        private void SpawnBeamLine(Vector3 fromWorld, Vector3 toWorld, Color color, float thickness, float duration)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3 delta = toWorld - fromWorld;
            float length = Mathf.Max(0.4f * _hexSize, delta.magnitude);
            float angleDeg = delta.sqrMagnitude > 0.0001f
                ? Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg
                : 0f;

            Sprite beamSprite = _spriteFactory.GetProjectileSprite();
            Vector2 bounds = beamSprite.bounds.size;
            float baseScaleX = (length * 1.05f) / Mathf.Max(0.001f, bounds.x);
            float baseScaleY = (thickness * _hexSize) / Mathf.Max(0.001f, bounds.y);

            Vector3 mid = (fromWorld + toWorld) * 0.5f;
            var go = new GameObject("VfxPiercingBeam");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = mid;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            Vector3 startScale = new Vector3(baseScaleX, baseScaleY, 1f);
            Vector3 endScale = new Vector3(baseScaleX * 1.08f, baseScaleY * 0.22f, 1f);
            go.transform.localScale = startScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = beamSprite;
            sr.color = color;
            sr.sortingOrder = SortCombatVfx;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                mid,
                mid,
                startScale,
                endScale,
                rotationSpeedDeg: 0f,
                color,
                duration));
        }

        private void SpawnRisingPlusParticles(Vector3 centerWorld, Color color, int count, float duration)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3[] offsets =
            {
                new Vector3(0f, 0.12f, 0f),
                new Vector3(-0.36f, -0.05f, 0f),
                new Vector3(0.36f, -0.02f, 0f)
            };

            Sprite plusSprite = _spriteFactory.GetPlusSprite();
            int spawnCount = Mathf.Min(count, offsets.Length);
            for (int i = 0; i < spawnCount; i++)
            {
                Vector3 start = centerWorld + offsets[i] * _hexSize;
                Vector3 end = start + new Vector3(0f, (0.72f + i * 0.14f) * _hexSize, 0f);

                var go = new GameObject("VfxHealPlus");
                go.transform.SetParent(_vfxRoot, worldPositionStays: false);
                go.transform.position = start;
                Vector3 scale = Vector3.one * ((i == 0 ? 0.34f : 0.25f) * _hexSize);
                go.transform.localScale = scale;

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = plusSprite;
                sr.color = color;
                sr.sortingOrder = SortCombatVfx;

                _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                    go.transform,
                    sr,
                    start,
                    end,
                    scale,
                    scale * 1.15f,
                    rotationSpeedDeg: 0f,
                    color,
                    duration));
            }
        }

        private void SpawnSkyBarrageVfx(
            HexCoord centerCoord,
            Color primaryColor,
            Color secondaryColor,
            int projectileCount,
            bool isFireArrow)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3 centerWorld = _mapper.HexToWorld(centerCoord, -0.28f);
            Vector2[] impactOffsets =
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(-0.95f, 0.45f),
                new Vector2(0.95f, 0.40f),
                new Vector2(-0.85f, -0.50f),
                new Vector2(0.85f, -0.45f),
                new Vector2(0.05f, 0.90f)
            };

            int count = Mathf.Min(projectileCount, impactOffsets.Length);
            for (int i = 0; i < count; i++)
            {
                Vector3 impact = centerWorld + new Vector3(impactOffsets[i].x, impactOffsets[i].y, 0f) * _hexSize;
                Vector3 skyOrigin = impact + new Vector3(isFireArrow ? -1.45f : -0.45f, 2.35f + (i % 3) * 0.35f, 0f) * _hexSize;
                Color col = (i % 2 == 0) ? primaryColor : secondaryColor;

                if (isFireArrow)
                {
                    SpawnProjectileStreak(skyOrigin, impact, col, width: 1.05f, height: 0.30f, duration: 0.44f + i * 0.04f);
                }
                else
                {
                    // Falling heavy boulder
                    var go = new GameObject("VfxFallingStone");
                    go.transform.SetParent(_vfxRoot, worldPositionStays: false);
                    go.transform.position = skyOrigin;
                    Vector3 scale = Vector3.one * (0.48f * _hexSize);
                    go.transform.localScale = scale;

                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _spriteFactory.GetUnitDiscSprite();
                    sr.color = col;
                    sr.sortingOrder = SortCombatVfx;

                    _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                        go.transform,
                        sr,
                        skyOrigin,
                        impact,
                        scale * 1.15f,
                        scale * 0.85f,
                        rotationSpeedDeg: 220f,
                        col,
                        duration: 0.42f + i * 0.04f));
                }
            }
        }

        private void TriggerUnitLunge(string unitId, Vector3 worldDelta, float duration)
        {
            if (string.IsNullOrEmpty(unitId) || !_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.VisualAnchor == null)
            {
                return;
            }

            Vector3 dir = worldDelta.sqrMagnitude > 0.0001f ? worldDelta.normalized : Vector3.right;
            ReplaceUnitMotion(unitId, handle, UnitMotionVfxState.CreateLunge(unitId, handle.VisualAnchor, dir * 0.24f, duration));
        }

        private void TriggerUnitHitShake(string unitId, float amplitude, float duration)
        {
            if (string.IsNullOrEmpty(unitId) || !_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.VisualAnchor == null)
            {
                return;
            }

            ReplaceUnitMotion(unitId, handle, UnitMotionVfxState.CreateShake(unitId, handle.VisualAnchor, amplitude, duration));
        }

        private void TriggerDefenseStructureHitShake(float amplitude, float duration)
        {
            if (_defenseStructureVisual == null || _defenseStructureVisual.VisualAnchor == null)
            {
                return;
            }

            string id = _defenseStructureVisual.StructureId;
            _activeUnitMotions.RemoveAll(m => m.UnitId == id);
            _defenseStructureVisual.VisualAnchor.localPosition = Vector3.zero;
            _defenseStructureVisual.VisualAnchor.localScale = Vector3.one;
            _activeUnitMotions.Add(UnitMotionVfxState.CreateShake(
                id,
                _defenseStructureVisual.VisualAnchor,
                amplitude,
                duration));
        }

        private void TriggerUnitThump(string unitId, float peakScale, float duration)
        {
            if (string.IsNullOrEmpty(unitId) || !_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.VisualAnchor == null)
            {
                return;
            }

            ReplaceUnitMotion(unitId, handle, UnitMotionVfxState.CreateThump(unitId, handle.VisualAnchor, peakScale, duration));
        }

        private void ReplaceUnitMotion(string unitId, UnitVisualHandle handle, UnitMotionVfxState nextMotion)
        {
            _activeUnitMotions.RemoveAll(m => m.UnitId == unitId);
            handle.VisualAnchor.localPosition = Vector3.zero;
            handle.VisualAnchor.localScale = Vector3.one;
            _activeUnitMotions.Add(nextMotion);
        }

        private void SpawnFloatingText(
            HexCoord coord,
            string message,
            Color color,
            float lifetime = -1f,
            float scaleMultiplier = 1.0f)
        {
            if (_boardRoot == null)
            {
                return;
            }

            if (_lastFloatingTextFrame != Time.frameCount)
            {
                _floatingTextFrameStack.Clear();
                _lastFloatingTextFrame = Time.frameCount;
            }

            _floatingTextFrameStack.TryGetValue(coord, out int stackIndex);
            _floatingTextFrameStack[coord] = stackIndex + 1;

            float verticalOffset = (0.48f + stackIndex * 0.34f) * _hexSize;
            var textGo = new GameObject("FloatingCombatText");
            textGo.transform.SetParent(_boardRoot, worldPositionStays: false);
            textGo.transform.position = _mapper.HexToWorld(coord, -0.35f) + new Vector3(0f, verticalOffset, 0f);
            textGo.transform.localScale = Vector3.one * scaleMultiplier;

            TextMesh tm = textGo.AddComponent<TextMesh>();
            tm.text = message;
            tm.fontSize = 36;
            tm.characterSize = 0.082f * _hexSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;

            MeshRenderer mr = textGo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = SortFloatingText;
            }

            float finalLifetime = lifetime > 0f ? lifetime : _floatingTextLifetime;
            _floatingTexts.Add(new FloatingTextState(textGo.transform, tm, finalLifetime, scaleMultiplier));
        }

        private void UpdateMoveAnimations(float dt)
        {
            for (int i = _activeMoveAnimations.Count - 1; i >= 0; i--)
            {
                MoveAnimationState anim = _activeMoveAnimations[i];
                if (anim.TargetTransform == null)
                {
                    _activeMoveAnimations.RemoveAt(i);
                    continue;
                }

                anim.Elapsed += dt;
                float t = Mathf.Clamp01(anim.Elapsed / Mathf.Max(0.01f, anim.StepDuration));
                Vector3 from = anim.Waypoints[anim.SegmentIndex];
                Vector3 to = anim.Waypoints[anim.SegmentIndex + 1];
                anim.TargetTransform.position = Vector3.Lerp(from, to, t);

                if (t >= 1f)
                {
                    anim.SegmentIndex++;
                    anim.Elapsed = 0f;
                    if (anim.SegmentIndex >= anim.Waypoints.Count - 1)
                    {
                        anim.TargetTransform.position = anim.Waypoints[anim.Waypoints.Count - 1];
                        _activeMoveAnimations.RemoveAt(i);
                    }
                }
            }
        }

        private void UpdateTileFlashes(float dt)
        {
            if (_activeTileFlashes.Count == 0)
            {
                return;
            }

            _expiredTileFlashes.Clear();
            foreach (KeyValuePair<HexCoord, TileFlashState> kv in _activeTileFlashes)
            {
                TileFlashState state = kv.Value;
                if (state.Renderer == null)
                {
                    _expiredTileFlashes.Add(kv.Key);
                    continue;
                }

                state.Elapsed += dt;
                float norm = Mathf.Clamp01(state.Elapsed / state.Duration);
                float fade = 1f - norm * norm;
                Color c = state.BaseColor;
                c.a = state.BaseColor.a * fade;
                state.Renderer.color = c;

                if (norm >= 1f)
                {
                    state.Renderer.enabled = false;
                    _expiredTileFlashes.Add(kv.Key);
                }
            }

            for (int i = 0; i < _expiredTileFlashes.Count; i++)
            {
                _activeTileFlashes.Remove(_expiredTileFlashes[i]);
            }
        }

        private void UpdateSpriteVfxs(float dt)
        {
            for (int i = _activeSpriteVfxs.Count - 1; i >= 0; i--)
            {
                TransientSpriteVfxState vfx = _activeSpriteVfxs[i];
                if (vfx.Transform == null || vfx.Renderer == null)
                {
                    _activeSpriteVfxs.RemoveAt(i);
                    continue;
                }

                vfx.Elapsed += dt;
                float t = Mathf.Clamp01(vfx.Elapsed / vfx.Duration);
                float eased = 1f - (1f - t) * (1f - t);

                vfx.Transform.position = Vector3.Lerp(vfx.StartPos, vfx.EndPos, eased);
                vfx.Transform.localScale = Vector3.Lerp(vfx.StartScale, vfx.EndScale, eased);
                if (Mathf.Abs(vfx.RotationSpeedDeg) > 0.01f)
                {
                    vfx.Transform.Rotate(0f, 0f, vfx.RotationSpeedDeg * dt);
                }

                Color c = vfx.BaseColor;
                c.a = vfx.BaseColor.a * Mathf.Clamp01(1f - t * t);
                vfx.Renderer.color = c;

                if (t >= 1f)
                {
                    DestroySafe(vfx.Transform.gameObject);
                    _activeSpriteVfxs.RemoveAt(i);
                }
            }
        }

        private void UpdateUnitMotions(float dt)
        {
            for (int i = _activeUnitMotions.Count - 1; i >= 0; i--)
            {
                UnitMotionVfxState motion = _activeUnitMotions[i];
                if (motion.Anchor == null)
                {
                    _activeUnitMotions.RemoveAt(i);
                    continue;
                }

                motion.Elapsed += dt;
                float t = Mathf.Clamp01(motion.Elapsed / motion.Duration);

                switch (motion.Kind)
                {
                    case UnitMotionKind.Lunge:
                    {
                        float wave = Mathf.Sin(t * Mathf.PI);
                        motion.Anchor.localPosition = motion.Offset * wave;
                        break;
                    }
                    case UnitMotionKind.Shake:
                    {
                        float decay = 1f - t;
                        float x = Mathf.Sin(t * Mathf.PI * 6f) * motion.Amplitude * decay;
                        motion.Anchor.localPosition = new Vector3(x, 0f, 0f);
                        break;
                    }
                    case UnitMotionKind.Thump:
                    {
                        float pulse = Mathf.Sin(t * Mathf.PI);
                        float scale = Mathf.Lerp(1f, motion.Amplitude, pulse);
                        motion.Anchor.localScale = Vector3.one * scale;
                        break;
                    }
                }

                if (t >= 1f)
                {
                    motion.Anchor.localPosition = Vector3.zero;
                    motion.Anchor.localScale = Vector3.one;
                    _activeUnitMotions.RemoveAt(i);
                }
            }
        }

        private void UpdateAmbientAuras()
        {
            if (_unitVisuals.Count == 0)
            {
                return;
            }

            float pulse = 1f + 0.05f * Mathf.Sin(Time.time * 5.0f);
            foreach (KeyValuePair<string, UnitVisualHandle> kv in _unitVisuals)
            {
                UnitVisualHandle handle = kv.Value;
                if (handle.Root == null || !handle.Root.gameObject.activeSelf)
                {
                    continue;
                }

                if (handle.StatusAuraRenderer != null && handle.StatusAuraRenderer.enabled)
                {
                    handle.StatusAuraRenderer.transform.localScale = Vector3.one * (handle.StatusAuraBaseScale * pulse);
                }

                if (handle.EnrageAuraRenderer != null && handle.EnrageAuraRenderer.enabled)
                {
                    handle.EnrageAuraRenderer.transform.localScale = Vector3.one * (handle.EnrageAuraBaseScale * pulse);
                }

                if (handle.ReadySkillEmblemRenderer != null && handle.ReadySkillEmblemRenderer.enabled)
                {
                    float starPulse = 0.29f + 0.06f * Mathf.Sin(Time.time * 7.0f);
                    handle.ReadySkillEmblemRenderer.transform.localScale = Vector3.one * starPulse;
                    float glowT = 0.5f + 0.5f * Mathf.Sin(Time.time * 8.0f);
                    handle.ReadySkillEmblemRenderer.color = Color.Lerp(
                        new Color(0.98f, 0.76f, 0.20f, 0.94f),
                        new Color(1.0f, 0.98f, 0.72f, 1.0f),
                        glowT);
                }
            }
        }

        private void SpawnCooldownReadyPulses()
        {
            if (_boundSession == null || _boundSession.RecentlyReadySkillKeys.Count == 0)
            {
                return;
            }

            IReadOnlyList<Unit> alivePlayers = _boundSession.GetAliveUnits(Faction.Player);
            for (int i = 0; i < alivePlayers.Count; i++)
            {
                Unit unit = alivePlayers[i];
                if (_boundSession.HasAnyRecentlyReadySkillForUnit(unit.Id))
                {
                    Vector3 worldPos = _mapper.HexToWorld(unit.Position, -0.25f);
                    Color goldColor = new Color(1.0f, 0.86f, 0.28f, 0.95f);
                    FlashTile(unit.Position, new Color(1.0f, 0.84f, 0.28f, 0.50f), 0.52f);
                    SpawnRingBurst(worldPos, 0.36f, 1.48f, goldColor, 0.56f);
                    SpawnFloatingText(unit.Position, "KỸ NĂNG SẴN SÀNG!", goldColor, 0.95f, scaleMultiplier: 0.92f);
                }
            }
        }

        private void UpdateFloatingTexts(float dt)
        {
            for (int i = _floatingTexts.Count - 1; i >= 0; i--)
            {
                FloatingTextState state = _floatingTexts[i];
                if (state.Transform == null)
                {
                    _floatingTexts.RemoveAt(i);
                    continue;
                }

                state.Elapsed += dt;
                float t = Mathf.Clamp01(state.Elapsed / Mathf.Max(0.1f, state.Lifetime));
                state.Transform.position += new Vector3(0f, 0.58f * _hexSize * dt, 0f);

                // Quick crisp pop-in then steady readable scale
                float pop = t < 0.16f ? Mathf.Lerp(0.75f, 1.08f, t / 0.16f) : 1.0f;
                state.Transform.localScale = Vector3.one * (state.BaseScale * pop);

                float alpha = t < 0.65f ? 1f : Mathf.Clamp01(1f - (t - 0.65f) / 0.35f);
                Color c = state.TextMesh.color;
                c.a = alpha;
                state.TextMesh.color = c;

                if (state.Elapsed >= state.Lifetime)
                {
                    DestroySafe(state.Transform.gameObject);
                    _floatingTexts.RemoveAt(i);
                }
            }
        }

        private Sprite GetTerrainSprite(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Plain: return _plainTileSprite;
                case TerrainType.Forest: return _forestTileSprite;
                case TerrainType.Hill: return _hillTileSprite;
                case TerrainType.Obstacle: return _obstacleTileSprite;
                default: return _plainTileSprite;
            }
        }

        private Sprite GetUnitSprite(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Sword: return _swordSprite;
                case UnitClass.Axe: return _axeSprite;
                case UnitClass.Lance: return _lanceSprite;
                case UnitClass.Archer: return _archerSprite;
                case UnitClass.Shield: return _shieldSprite;
                case UnitClass.Boss: return _bossSprite;
                default: return null;
            }
        }

        private static float ComputeUniformFitScale(Sprite sprite, float targetMaxWidth, float targetMaxHeight)
        {
            if (sprite == null)
            {
                return 1f;
            }

            Vector2 boundsSize = sprite.bounds.size;
            if (boundsSize.x <= 0.0001f || boundsSize.y <= 0.0001f)
            {
                return 1f;
            }

            return Mathf.Min(targetMaxWidth / boundsSize.x, targetMaxHeight / boundsSize.y);
        }

        private static Color GetTerrainBaseColor(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Plain: return new Color(0.64f, 0.78f, 0.50f, 1f);
                case TerrainType.Forest: return new Color(0.20f, 0.46f, 0.25f, 1f);
                case TerrainType.Hill: return new Color(0.84f, 0.67f, 0.36f, 1f);
                case TerrainType.Obstacle: return new Color(0.26f, 0.28f, 0.33f, 1f);
                default: return Color.white;
            }
        }

        private static Color GetTerrainBorderColor(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Plain: return new Color(0.42f, 0.56f, 0.34f, 0.85f);
                case TerrainType.Forest: return new Color(0.11f, 0.32f, 0.15f, 0.96f);
                case TerrainType.Hill: return new Color(0.56f, 0.35f, 0.13f, 0.98f);
                case TerrainType.Obstacle: return new Color(0.14f, 0.16f, 0.20f, 0.98f);
                default: return new Color(0.4f, 0.4f, 0.4f, 0.85f);
            }
        }

        private static Color GetHighlightColor(TileHighlightKind kind)
        {
            switch (kind)
            {
                case TileHighlightKind.Selected: return new Color(1.0f, 0.90f, 0.20f, 0.52f);
                case TileHighlightKind.Move: return new Color(0.20f, 0.58f, 1.0f, 0.40f);
                case TileHighlightKind.Attack: return new Color(0.95f, 0.22f, 0.22f, 0.48f);
                case TileHighlightKind.Skill: return new Color(0.68f, 0.28f, 0.95f, 0.48f);
                case TileHighlightKind.Flanking: return new Color(1.0f, 0.52f, 0.12f, 0.54f);
                case TileHighlightKind.Deployment: return new Color(0.14f, 0.86f, 0.70f, 0.44f);
                case TileHighlightKind.EnemyActor: return new Color(1.0f, 0.74f, 0.14f, 0.64f);
                case TileHighlightKind.EnemyTarget: return new Color(1.0f, 0.24f, 0.28f, 0.46f);
                case TileHighlightKind.MovePath: return new Color(0.24f, 0.92f, 0.86f, 0.60f);
                case TileHighlightKind.MoveBlocked: return new Color(0.92f, 0.26f, 0.22f, 0.42f);
                default: return new Color(1f, 1f, 1f, 0.35f);
            }
        }

        private static string GetShortClassCode(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Sword: return "SWD";
                case UnitClass.Axe: return "AXE";
                case UnitClass.Lance: return "LNC";
                case UnitClass.Archer: return "ARC";
                case UnitClass.Shield: return "SHD";
                case UnitClass.Boss: return "BOSS";
                default: return "?";
            }
        }
    }
}
