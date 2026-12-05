using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;

namespace HexStrategy.App.View
{
    public sealed partial class BattleView
    {
        public static IdleBreathingProfile GetIdleBreathingProfile(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Boss:
                    return new IdleBreathingProfile(cycleSeconds: 1.75f, verticalAmplitude: 0.024f, horizontalAmplitude: 0.0050f, swayDegrees: 0.55f);
                case UnitClass.Shield:
                    return new IdleBreathingProfile(cycleSeconds: 1.65f, verticalAmplitude: 0.026f, horizontalAmplitude: 0.0055f, swayDegrees: 0.65f);
                case UnitClass.Axe:
                    return new IdleBreathingProfile(cycleSeconds: 1.45f, verticalAmplitude: 0.031f, horizontalAmplitude: 0.0070f, swayDegrees: 0.85f);
                case UnitClass.Lance:
                    return new IdleBreathingProfile(cycleSeconds: 1.35f, verticalAmplitude: 0.033f, horizontalAmplitude: 0.0075f, swayDegrees: 0.90f);
                case UnitClass.Sword:
                    return new IdleBreathingProfile(cycleSeconds: 1.30f, verticalAmplitude: 0.034f, horizontalAmplitude: 0.0080f, swayDegrees: 0.95f);
                case UnitClass.Archer:
                default:
                    return new IdleBreathingProfile(cycleSeconds: 1.15f, verticalAmplitude: 0.038f, horizontalAmplitude: 0.0090f, swayDegrees: 1.10f);
            }
        }

        public static float EvaluateArmoredBreathCurve(float normalizedPhase01)
        {
            float u = normalizedPhase01 - Mathf.Floor(normalizedPhase01);
            if (u < 0.08f)
            {
                return -1f;
            }

            if (u < 0.54f)
            {
                return Mathf.Lerp(-1f, 1f, SmoothStep01((u - 0.08f) / 0.46f));
            }

            if (u < 0.58f)
            {
                return 1f;
            }

            return Mathf.Lerp(1f, -1f, SmoothStep01((u - 0.58f) / 0.42f));
        }

        public static float GetMoveStepDurationMultiplier(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Boss: return 1.22f;
                case UnitClass.Shield: return 1.15f;
                case UnitClass.Axe: return 1.08f;
                case UnitClass.Lance: return 1.00f;
                case UnitClass.Sword: return 1.00f;
                case UnitClass.Archer: return 0.92f;
                default: return 1.0f;
            }
        }

        public static MarchStepSample EvaluateMarchStep(float t, UnitClass unitClass, bool isRetreatHop)
        {
            float clamped = Mathf.Clamp01(t);
            if (isRetreatHop)
            {
                float hop = Mathf.Sin(clamped * Mathf.PI);
                return new MarchStepSample(
                    horizontalProgress: clamped,
                    liftHeight: hop * 0.20f,
                    forwardLeanDeg: -5.5f * hop,
                    scaleX: 1f - 0.02f * hop,
                    scaleY: 1f + 0.03f * hop,
                    isBootPlantPhase: clamped >= 0.90f);
            }

            float maxLift;
            float maxLeanDeg;
            float plantSquash;
            switch (unitClass)
            {
                case UnitClass.Boss:
                    maxLift = 0.048f;
                    maxLeanDeg = 2.6f;
                    plantSquash = 0.034f;
                    break;
                case UnitClass.Shield:
                    maxLift = 0.052f;
                    maxLeanDeg = 2.8f;
                    plantSquash = 0.032f;
                    break;
                case UnitClass.Axe:
                    maxLift = 0.058f;
                    maxLeanDeg = 3.3f;
                    plantSquash = 0.028f;
                    break;
                case UnitClass.Sword:
                case UnitClass.Lance:
                    maxLift = 0.062f;
                    maxLeanDeg = 3.6f;
                    plantSquash = 0.025f;
                    break;
                case UnitClass.Archer:
                default:
                    maxLift = 0.068f;
                    maxLeanDeg = 4.0f;
                    plantSquash = 0.022f;
                    break;
            }

            float horizontalProgress = Mathf.Lerp(clamped, SmoothStep01(clamped), 0.35f);
            if (clamped < 0.48f)
            {
                float u = clamped / 0.48f;
                float liftCurve = Mathf.Sin(u * Mathf.PI * 0.5f);
                return new MarchStepSample(
                    horizontalProgress: horizontalProgress,
                    liftHeight: liftCurve * maxLift,
                    forwardLeanDeg: maxLeanDeg * liftCurve,
                    scaleX: 1f - 0.003f * u,
                    scaleY: 1f + 0.008f * u,
                    isBootPlantPhase: false);
            }

            if (clamped < 0.86f)
            {
                float u = (clamped - 0.48f) / 0.38f;
                float weightedDrop = 1f - u * u;
                return new MarchStepSample(
                    horizontalProgress: horizontalProgress,
                    liftHeight: weightedDrop * maxLift,
                    forwardLeanDeg: maxLeanDeg * (1f - 0.35f * u),
                    scaleX: 1f - 0.003f * (1f - u),
                    scaleY: 1f + 0.008f * (1f - u),
                    isBootPlantPhase: false);
            }

            float settleU = (clamped - 0.86f) / 0.14f;
            float impact = Mathf.Sin(settleU * Mathf.PI);
            return new MarchStepSample(
                horizontalProgress: horizontalProgress,
                liftHeight: 0f,
                forwardLeanDeg: maxLeanDeg * 0.65f * (1f - settleU),
                scaleX: 1f + plantSquash * 0.40f * impact,
                scaleY: 1f - plantSquash * impact,
                isBootPlantPhase: true);
        }

        public static float GetWeightedAttackDuration(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Boss: return 0.30f;
                case UnitClass.Axe:
                case UnitClass.Shield:
                    return 0.27f;
                case UnitClass.Sword:
                case UnitClass.Lance:
                case UnitClass.Archer:
                default:
                    return 0.25f;
            }
        }

        public static WeightedAttackSample EvaluateWeightedAttackCurve(
            float t,
            float windupRatio = 0.28f,
            float strikeEndRatio = 0.54f,
            float windupPullbackRatio = 0.34f)
        {
            float clamped = Mathf.Clamp01(t);
            float safeWindup = Mathf.Clamp(windupRatio, 0.10f, 0.45f);
            float safeStrikeEnd = Mathf.Clamp(strikeEndRatio, safeWindup + 0.12f, 0.85f);

            if (clamped < safeWindup)
            {
                float u = SmoothStep01(clamped / safeWindup);
                return new WeightedAttackSample(
                    forwardProgress: -windupPullbackRatio * u,
                    leanProgress: -0.45f * u,
                    scaleX: Mathf.Lerp(1f, 1.015f, u),
                    scaleY: Mathf.Lerp(1f, 0.985f, u));
            }

            if (clamped < safeStrikeEnd)
            {
                float u = (clamped - safeWindup) / (safeStrikeEnd - safeWindup);
                float inv = 1f - u;
                float snap = 1f - inv * inv * inv;
                return new WeightedAttackSample(
                    forwardProgress: Mathf.Lerp(-windupPullbackRatio, 1.0f, snap),
                    leanProgress: Mathf.Lerp(-0.45f, 1.0f, snap),
                    scaleX: Mathf.Lerp(1.015f, 1.028f, snap),
                    scaleY: Mathf.Lerp(0.985f, 0.975f, snap));
            }

            float recU = SmoothStep01((clamped - safeStrikeEnd) / (1f - safeStrikeEnd));
            return new WeightedAttackSample(
                forwardProgress: Mathf.Lerp(1.0f, 0.0f, recU),
                leanProgress: Mathf.Lerp(1.0f, 0.0f, recU),
                scaleX: Mathf.Lerp(1.028f, 1.0f, recU),
                scaleY: Mathf.Lerp(0.975f, 1.0f, recU));
        }

        private static float SmoothStep01(float x)
        {
            float c = Mathf.Clamp01(x);
            return c * c * (3f - 2f * c);
        }

        private void FaceUnitToward(string unitId, Vector3 targetWorldPos)
        {
            if (string.IsNullOrEmpty(unitId) || !_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.Root == null)
            {
                return;
            }

            float dx = targetWorldPos.x - handle.Root.position.x;
            if (Mathf.Abs(dx) > 0.04f)
            {
                handle.FacingSign = dx >= 0f ? 1 : -1;
            }
        }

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

            FaceUnitToward(attacker.Id, targetWorld);
            int facing = delta.x >= 0f ? 1 : -1;
            int hexDist = attackerCoord.DistanceTo(targetCoord);
            bool isRanged = attacker.UnitClass == UnitClass.Archer || hexDist > 1;
            float attackDur = GetWeightedAttackDuration(attacker.UnitClass);
            const float windupDelay = 0.065f;
            float windupRatio = Mathf.Clamp(windupDelay / attackDur, 0.22f, 0.32f);
            float leanDeg = -facing * (isRanged ? 5f : (attacker.UnitClass == UnitClass.Boss ? 10f : 9f));
            TriggerUnitLunge(
                attacker.Id,
                delta,
                attackDur,
                leanAngleDeg: leanDeg,
                windupRatio: windupRatio,
                strikeEndRatio: 0.54f,
                windupPullbackRatio: isRanged ? 0.48f : 0.40f);

            Color accent = isCounter
                ? new Color(1.0f, 0.78f, 0.24f, 1f)
                : (isFlanking ? new Color(1.0f, 0.56f, 0.14f, 1f) : new Color(1.0f, 0.94f, 0.78f, 1f));

            if (isRanged)
            {
                Vector3 bowOrigin = attackerWorld + new Vector3(facing * 0.22f * _hexSize, 0.06f * _hexSize, 0f);
                float arcHeight = Mathf.Clamp((0.32f + hexDist * 0.14f) * _hexSize, 0.34f, 0.75f * _hexSize);
                SpawnCurvedArrow(bowOrigin, targetWorld, isFire: false, width: 0.96f, height: 0.32f, duration: 0.28f, delay: windupDelay, arcHeight: arcHeight);
            }
            else
            {
                Vector3 strikePos = Vector3.Lerp(attackerWorld, targetWorld, 0.76f);
                switch (attacker.UnitClass)
                {
                    case UnitClass.Axe:
                        SpawnSlashArc(strikePos, angleDeg - 18f, 1.46f, new Color(1.0f, 0.62f, 0.18f, 1f), 0.36f, isCounter ? -300f : 300f, delay: windupDelay);
                        SpawnSlashArc(strikePos, angleDeg + 10f, 1.18f, accent, 0.30f, isCounter ? -240f : 240f, delay: windupDelay);
                        SpawnFootDustPuffs(attackerWorld + new Vector3(0f, -0.40f * _hexSize, 0f), 2, lowGrounded: true);
                        break;

                    case UnitClass.Lance:
                        SpawnLanceThrustVfx(attackerWorld, targetWorld, new Color(0.88f, 0.94f, 1.0f, 1f), width: 1.25f, height: 0.44f, duration: 0.26f, delay: windupDelay);
                        SpawnSlashArc(strikePos, angleDeg, 0.85f, accent, 0.24f, 120f, delay: windupDelay);
                        break;

                    case UnitClass.Shield:
                        SpawnSlashArc(strikePos, angleDeg, 1.12f, new Color(0.74f, 0.90f, 1.0f, 1f), 0.30f, isCounter ? -180f : 180f, delay: windupDelay);
                        SpawnRingBurst(strikePos, 0.28f, 1.15f, new Color(1.0f, 0.88f, 0.38f, 0.95f), 0.32f, delay: windupDelay);
                        break;

                    case UnitClass.Boss:
                        SpawnSlashArc(strikePos, angleDeg, 1.62f, new Color(1.0f, 0.24f, 0.26f, 1f), 0.38f, isCounter ? -320f : 320f, delay: windupDelay);
                        SpawnSlashArc(strikePos, angleDeg + 20f, 1.32f, new Color(1.0f, 0.82f, 0.30f, 1f), 0.32f, isCounter ? -260f : 260f, delay: windupDelay);
                        SpawnRingBurst(targetWorld, 0.35f, 1.50f, new Color(1.0f, 0.34f, 0.18f, 0.88f), 0.36f, delay: windupDelay);
                        break;

                    case UnitClass.Sword:
                    default:
                        SpawnSlashArc(strikePos, angleDeg, 1.28f, accent, 0.32f, isCounter ? -260f : 260f, delay: windupDelay);
                        SpawnSlashArc(strikePos, angleDeg - 15f, 0.96f, new Color(1.0f, 0.88f, 0.42f, 0.92f), 0.26f, isCounter ? -220f : 220f, delay: windupDelay);
                        break;
                }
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
            bool isPlayback,
            int healDeltaHint = 0)
        {
            Vector3 targetWorld = _mapper.HexToWorld(targetCoord, -0.25f);
            if (!string.IsNullOrEmpty(casterId) && !targetCoord.Equals(casterCoord))
            {
                FaceUnitToward(casterId, targetWorld);
            }

            switch (skillType)
            {
                case SkillType.Heal:
                {
                    Color healGold = new Color(1.0f, 0.88f, 0.34f, 1f);
                    Color healGreen = new Color(0.36f, 1.0f, 0.54f, 1f);
                    FlashTile(targetCoord, new Color(0.95f, 0.82f, 0.28f, 0.58f), 0.58f);
                    Vector3 footOrigin = targetWorld + new Vector3(0f, -0.38f * _hexSize, 0f);
                    SpawnRisingRing(footOrigin, 0.55f, 1.48f, healGold, 0.58f);
                    SpawnRingBurst(targetWorld, 0.35f, 1.55f, healGreen, 0.52f);
                    SpawnRisingHealParticles(footOrigin, healGold, healGreen, count: 5, duration: 0.72f);
                    TriggerUnitThump(casterId, 0.94f, 1.12f, 0.28f);
                    string healLabel = healDeltaHint > 0 ? $"+{healDeltaHint} HP" : "+HỒI MÁU";
                    SpawnFloatingText(targetCoord, healLabel, healGreen, 0.88f, scaleMultiplier: 1.06f);
                    break;
                }

                case SkillType.Whirlwind:
                {
                    Color spinColor = new Color(1.0f, 0.52f, 0.16f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: false, new Color(1.0f, 0.46f, 0.14f, 0.62f), 0.52f);
                    SpawnSlashArc(targetWorld, 0f, 2.75f, spinColor, 0.46f, 720f);
                    SpawnSlashArc(targetWorld, 180f, 2.55f, new Color(1.0f, 0.88f, 0.38f, 0.95f), 0.46f, 680f);
                    SpawnRingBurst(targetWorld, 0.80f, 2.90f, new Color(1.0f, 0.42f, 0.14f, 0.78f), 0.46f);
                    SpawnDustBurst(targetWorld + new Vector3(0f, -0.36f * _hexSize, 0f), 6, 0.65f);
                    TriggerUnitThump(casterId, 1.14f, 0.90f, 0.30f);

                    // Lifesteal emerald-gold orbs flying back from adjacent opposing units to Axe warrior
                    List<HexCoord> adjacentEnemyCoords = CollectActiveOpposingCoordsInRadius(caster, casterCoord, 1, isPlayback);
                    for (int i = 0; i < adjacentEnemyCoords.Count; i++)
                    {
                        Vector3 enemyPos = _mapper.HexToWorld(adjacentEnemyCoords[i], -0.25f);
                        SpawnHitSparks(enemyPos, new Color(1.0f, 0.76f, 0.24f, 1f), count: 4, radius: 0.40f);
                        SpawnLifestealOrb(enemyPos, targetWorld, delay: 0.12f);
                    }

                    if (adjacentEnemyCoords.Count > 0)
                    {
                        SpawnRingBurst(targetWorld, 0.32f, 1.38f, new Color(0.32f, 1.0f, 0.54f, 0.90f), 0.42f, delay: 0.34f);
                    }

                    SpawnFloatingText(targetCoord, "CHÉM QUAY! (+HP)", spinColor, 0.84f);
                    break;
                }

                case SkillType.PiercingThrust:
                {
                    Color pierceColor = new Color(0.84f, 0.46f, 1.0f, 1f);
                    Vector3 originWorld = hasCasterPos ? casterVisualPos : targetWorld;
                    Vector3 rayEndWorld = targetWorld;
                    var rayEnemyCoords = new List<HexCoord>();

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
                            Vector3 rayTileWorld = _mapper.HexToWorld(rayCoord, -0.25f);
                            SpawnHitSparks(rayTileWorld, new Color(0.92f, 0.76f, 1.0f, 1f), count: 4, radius: 0.38f);
                            if (HasOpposingUnitAtCoord(caster, rayCoord, isPlayback))
                            {
                                rayEnemyCoords.Add(rayCoord);
                            }

                            furthest = rayCoord;
                        }

                        rayEndWorld = _mapper.HexToWorld(furthest, -0.25f);
                    }
                    else
                    {
                        FlashTile(targetCoord, new Color(0.76f, 0.36f, 1.0f, 0.68f), 0.52f);
                        if (HasOpposingUnitAtCoord(caster, targetCoord, isPlayback))
                        {
                            rayEnemyCoords.Add(targetCoord);
                        }
                    }

                    Vector3 delta = rayEndWorld - originWorld;
                    int facing = delta.x >= 0f ? 1 : -1;
                    TriggerUnitLunge(casterId, delta, 0.30f, leanAngleDeg: -facing * 10f);
                    SpawnBeamLine(originWorld, rayEndWorld, pierceColor, thickness: 0.38f, duration: 0.42f);
                    SpawnLanceThrustVfx(originWorld, rayEndWorld, new Color(0.96f, 0.90f, 1.0f, 1f), width: 1.55f, height: 0.48f, duration: 0.36f);

                    for (int i = 0; i < rayEnemyCoords.Count; i++)
                    {
                        Vector3 hitWorld = _mapper.HexToWorld(rayEnemyCoords[i], -0.25f);
                        SpawnSlowShackleVfx(hitWorld + new Vector3(0f, -0.26f * _hexSize, 0f), delay: 0.08f);
                        SpawnFloatingText(rayEnemyCoords[i], "-1 MP", new Color(0.94f, 0.44f, 0.92f, 1f), 0.75f, scaleMultiplier: 0.88f);
                    }

                    SpawnFloatingText(targetCoord, "ĐÂM XUYÊN! (-1 MP)", pierceColor, 0.84f);
                    break;
                }

                case SkillType.AttackBuff:
                {
                    Color buffColor = new Color(1.0f, 0.42f, 0.18f, 1f);
                    FlashTile(targetCoord, new Color(1.0f, 0.42f, 0.16f, 0.68f), 0.58f);
                    SpawnRingBurst(targetWorld, 0.42f, 1.80f, buffColor, 0.56f);
                    SpawnRingBurst(targetWorld, 0.28f, 1.25f, new Color(1.0f, 0.86f, 0.28f, 0.95f), 0.44f);
                    SpawnFlameBurst(targetWorld + new Vector3(0f, -0.34f * _hexSize, 0f), 4);
                    SpawnHitSparks(targetWorld, new Color(1.0f, 0.88f, 0.38f, 1f), count: 6, radius: 0.52f);
                    TriggerUnitThump(casterId, 1.12f, 1.10f, 0.30f);
                    SpawnFloatingText(targetCoord, "TĂNG CÔNG! (ĐÁNH NGAY)", buffColor, 0.88f);
                    break;
                }

                case SkillType.Guard:
                {
                    Color shieldColor = new Color(0.32f, 0.95f, 1.0f, 1f);
                    Color goldSteel = new Color(1.0f, 0.90f, 0.40f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(0.28f, 0.88f, 1.0f, 0.58f), 0.68f);
                    SpawnRingBurst(targetWorld, 0.65f, 3.05f, goldSteel, 0.62f);
                    SpawnRingBurst(targetWorld, 0.45f, 2.25f, shieldColor, 0.52f);
                    TriggerUnitThump(casterId, 1.14f, 0.90f, 0.30f);
                    TriggerCameraShake(0.05f, 0.14f);

                    if (isPlayback)
                    {
                        foreach (KeyValuePair<string, PlaybackUnitState> kv in _playbackUnitStates)
                        {
                            PlaybackUnitState st = kv.Value;
                            if (st.IsAlive && st.IsImmune && st.Position.DistanceTo(targetCoord) <= 1)
                            {
                                Vector3 allyPos = _mapper.HexToWorld(st.Position, -0.25f);
                                SpawnRingBurst(allyPos, 0.42f, 1.38f, goldSteel, 0.52f);
                                SpawnShieldBlockCrest(allyPos + new Vector3(0f, 0.14f, 0f));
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
                                Vector3 allyPos = _mapper.HexToWorld(u.Position, -0.25f);
                                SpawnRingBurst(allyPos, 0.42f, 1.38f, goldSteel, 0.52f);
                                SpawnShieldBlockCrest(allyPos + new Vector3(0f, 0.14f, 0f));
                            }
                        }
                    }

                    SpawnFloatingText(targetCoord, "KHIÊN ĐỠ 1 ĐÒN!", goldSteel, 0.88f);
                    break;
                }

                case SkillType.RetreatShot:
                {
                    Color retreatColor = new Color(0.38f, 0.96f, 0.86f, 1f);
                    Vector3 originWorld = hasCasterPos ? casterVisualPos : targetWorld;
                    int facing = targetWorld.x >= originWorld.x ? 1 : -1;
                    Vector3 bowOrigin = originWorld + new Vector3(facing * 0.22f * _hexSize, 0.06f * _hexSize, 0f);

                    SpawnCurvedArrow(bowOrigin, targetWorld, isFire: false, width: 0.95f, height: 0.30f, duration: 0.25f, delay: 0.00f, arcHeight: 0.38f * _hexSize);
                    SpawnCurvedArrow(bowOrigin, targetWorld + new Vector3(0.06f * _hexSize, 0.08f * _hexSize, 0f), isFire: false, width: 0.95f, height: 0.30f, duration: 0.27f, delay: 0.045f, arcHeight: 0.50f * _hexSize);
                    SpawnCurvedArrow(bowOrigin, targetWorld + new Vector3(-0.06f * _hexSize, -0.05f * _hexSize, 0f), isFire: false, width: 0.95f, height: 0.30f, duration: 0.25f, delay: 0.09f, arcHeight: 0.30f * _hexSize);

                    SpawnFootDustPuffs(originWorld + new Vector3(0f, -0.40f * _hexSize, 0f), 3);
                    FlashTile(targetCoord, new Color(0.38f, 0.96f, 0.86f, 0.62f), 0.46f);
                    SpawnHitSparks(targetWorld, new Color(1.0f, 0.88f, 0.40f, 1f), count: 5, radius: 0.45f, delay: 0.22f);
                    SpawnRingBurst(targetWorld, 0.28f, 1.30f, new Color(1.0f, 0.86f, 0.34f, 0.95f), 0.38f, delay: 0.22f);
                    SpawnFloatingText(targetCoord, "BẮN NHẢY LÙI!", retreatColor, 0.82f);
                    break;
                }

                case SkillType.SiegeQuake:
                {
                    Color quakeColor = new Color(1.0f, 0.24f, 0.32f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(0.98f, 0.20f, 0.28f, 0.68f), 0.65f);
                    SpawnShockwaveCrack(targetWorld + new Vector3(0f, -0.18f * _hexSize, 0f), 3.10f, new Color(1.0f, 0.48f, 0.20f, 0.96f), 0.58f);
                    SpawnRingBurst(targetWorld, 0.60f, 3.25f, quakeColor, 0.60f);
                    SpawnRingBurst(targetWorld, 0.45f, 2.35f, new Color(1.0f, 0.70f, 0.22f, 0.92f), 0.48f);
                    SpawnDustBurst(targetWorld + new Vector3(0f, -0.34f * _hexSize, 0f), 8, 0.85f);
                    SpawnHitSparks(targetWorld, new Color(1.0f, 0.62f, 0.24f, 1f), count: 8, radius: 0.95f);
                    TriggerUnitThump(casterId, 1.18f, 0.86f, 0.35f);
                    TriggerCameraShake(0.16f, 0.26f);
                    SpawnFloatingText(targetCoord, "ĐỊA CHẤN!", quakeColor, 0.88f, scaleMultiplier: 1.12f);
                    break;
                }

                case SkillType.StoneBarrage:
                {
                    Color stoneColor = new Color(0.95f, 0.82f, 0.48f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(0.84f, 0.70f, 0.42f, 0.62f), 0.72f);
                    SpawnTacticalTargetReticle(targetWorld, new Color(0.96f, 0.78f, 0.32f, 0.95f), 0.34f);
                    SpawnStoneBarrageVfx(targetCoord);
                    TriggerCameraShake(0.14f, 0.24f, delay: 0.22f);
                    SpawnFloatingText(targetCoord, "PHÁO BẮN ĐÁ!", stoneColor, 0.90f, scaleMultiplier: 1.12f);
                    break;
                }

                case SkillType.FireArrowVolley:
                {
                    Color fireColor = new Color(1.0f, 0.46f, 0.14f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(1.0f, 0.38f, 0.10f, 0.65f), 0.72f);
                    SpawnTacticalTargetReticle(targetWorld, new Color(1.0f, 0.50f, 0.18f, 0.95f), 0.34f);
                    SpawnFireArrowVolleyVfx(targetCoord);
                    TriggerCameraShake(0.09f, 0.20f, delay: 0.20f);
                    SpawnFloatingText(targetCoord, "MƯA TÊN LỬA!", fireColor, 0.90f, scaleMultiplier: 1.12f);
                    break;
                }
            }
        }

        private List<HexCoord> CollectActiveOpposingCoordsInRadius(Unit caster, HexCoord center, int radius, bool isPlayback)
        {
            var result = new List<HexCoord>();
            if (_boundSession == null)
            {
                return result;
            }

            Faction casterFaction = caster != null ? caster.Faction : Faction.Enemy;
            if (isPlayback)
            {
                foreach (KeyValuePair<string, PlaybackUnitState> kv in _playbackUnitStates)
                {
                    PlaybackUnitState st = kv.Value;
                    if (st.IsAlive && st.Faction != casterFaction && st.Position.DistanceTo(center) <= radius)
                    {
                        result.Add(st.Position);
                    }
                }

                return result;
            }

            IReadOnlyList<Unit> allUnits = _boundSession.Units;
            for (int i = 0; i < allUnits.Count; i++)
            {
                Unit u = allUnits[i];
                if (u.Faction != casterFaction && u.Position.DistanceTo(center) <= radius)
                {
                    if (u.IsAlive || (_unitVisuals.TryGetValue(u.Id, out UnitVisualHandle vh) && vh.Root != null && vh.Root.gameObject.activeInHierarchy))
                    {
                        result.Add(u.Position);
                    }
                }
            }

            return result;
        }

        private bool HasOpposingUnitAtCoord(Unit caster, HexCoord coord, bool isPlayback)
        {
            if (_boundSession == null)
            {
                return false;
            }

            Faction casterFaction = caster != null ? caster.Faction : Faction.Enemy;
            if (isPlayback)
            {
                foreach (KeyValuePair<string, PlaybackUnitState> kv in _playbackUnitStates)
                {
                    PlaybackUnitState st = kv.Value;
                    if (st.IsAlive && st.Faction != casterFaction && st.Position.Equals(coord))
                    {
                        return true;
                    }
                }

                return false;
            }

            IReadOnlyList<Unit> allUnits = _boundSession.Units;
            for (int i = 0; i < allUnits.Count; i++)
            {
                Unit u = allUnits[i];
                if (u.Faction != casterFaction && u.Position.Equals(coord))
                {
                    if (u.IsAlive || (_unitVisuals.TryGetValue(u.Id, out UnitVisualHandle vh) && vh.Root != null && vh.Root.gameObject.activeInHierarchy))
                    {
                        return true;
                    }
                }
            }

            return false;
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
                    SpawnRingBurst(pos, 0.32f, 1.05f, trailColor, 0.38f);
                    SpawnFootDustPuffs(pos + new Vector3(0f, -0.40f * _hexSize, 0f), 2);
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

        private void SpawnRingBurst(
            Vector3 worldPos,
            float startScale,
            float endScale,
            Color color,
            float duration,
            float delay = 0f,
            int sortingOrder = SortCombatVfx)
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
            sr.sortingOrder = sortingOrder;
            sr.enabled = delay <= 0f;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                worldPos,
                worldPos,
                Vector3.one * (startScale * _hexSize),
                Vector3.one * (endScale * _hexSize),
                rotationSpeedDeg: 0f,
                color,
                duration,
                delay: delay));
        }

        private void SpawnRisingRing(Vector3 footPos, float startScale, float endScale, Color color, float duration)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            var go = new GameObject("VfxRisingRing");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = footPos;
            Vector3 s0 = new Vector3(startScale * _hexSize, startScale * 0.44f * _hexSize, 1f);
            Vector3 s1 = new Vector3(endScale * _hexSize, endScale * 0.44f * _hexSize, 1f);
            go.transform.localScale = s0;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _spriteFactory.GetRingSprite();
            sr.color = color;
            sr.sortingOrder = SortCombatVfx;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                footPos,
                footPos + new Vector3(0f, 0.85f * _hexSize, 0f),
                s0,
                s1,
                rotationSpeedDeg: 0f,
                color,
                duration,
                useLinearPosition: true));
        }

        private void SpawnTacticalTargetReticle(Vector3 centerWorld, Color color, float duration)
        {
            SpawnRingBurst(centerWorld, 1.95f, 0.58f, color, duration, delay: 0f, sortingOrder: SortGroundVfx);
        }

        private void SpawnSlashArc(
            Vector3 worldPos,
            float initialAngleDeg,
            float diameterScale,
            Color color,
            float duration,
            float spinSpeedDeg,
            float delay = 0f)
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
            sr.enabled = delay <= 0f;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                worldPos,
                worldPos,
                startScale,
                endScale,
                spinSpeedDeg,
                color,
                duration,
                delay: delay));
        }

        private void SpawnCurvedArrow(
            Vector3 fromWorld,
            Vector3 toWorld,
            bool isFire,
            float width,
            float height,
            float duration,
            float delay,
            float arcHeight)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Sprite arrowSprite = isFire ? _spriteFactory.GetFireArrowSprite() : _spriteFactory.GetArrowSprite();
            Vector2 bounds = arrowSprite.bounds.size;
            float scaleX = (width * _hexSize) / Mathf.Max(0.001f, bounds.x);
            float scaleY = (height * _hexSize) / Mathf.Max(0.001f, bounds.y);

            Vector3 delta = toWorld - fromWorld;
            float initialAngle = delta.sqrMagnitude > 0.0001f
                ? Mathf.Atan2(delta.y + arcHeight * 2f, delta.x) * Mathf.Rad2Deg
                : 0f;

            var go = new GameObject(isFire ? "VfxFireArrow" : "VfxArrow");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = fromWorld;
            go.transform.rotation = Quaternion.Euler(0f, 0f, initialAngle);
            Vector3 scale = new Vector3(scaleX, scaleY, 1f);
            go.transform.localScale = scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = arrowSprite;
            sr.color = Color.white;
            sr.sortingOrder = SortCombatVfx;
            sr.enabled = delay <= 0f;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                fromWorld,
                toWorld,
                scale,
                scale * 0.94f,
                rotationSpeedDeg: 0f,
                Color.white,
                duration,
                delay: delay,
                arcHeight: arcHeight,
                alignRotationToVelocity: true,
                useLinearPosition: true,
                alphaFadeStart: 0.78f));
        }

        private void SpawnLanceThrustVfx(
            Vector3 fromWorld,
            Vector3 toWorld,
            Color color,
            float width,
            float height,
            float duration,
            float delay = 0f)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3 delta = toWorld - fromWorld;
            float angleDeg = delta.sqrMagnitude > 0.0001f ? Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg : 0f;
            Sprite thrustSprite = _spriteFactory.GetLanceThrustSprite();
            Vector2 bounds = thrustSprite.bounds.size;
            float scaleX = (width * _hexSize) / Mathf.Max(0.001f, bounds.x);
            float scaleY = (height * _hexSize) / Mathf.Max(0.001f, bounds.y);

            var go = new GameObject("VfxLanceThrust");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            Vector3 startPos = Vector3.Lerp(fromWorld, toWorld, 0.25f);
            go.transform.position = startPos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            Vector3 scale = new Vector3(scaleX, scaleY, 1f);
            go.transform.localScale = scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = thrustSprite;
            sr.color = color;
            sr.sortingOrder = SortCombatVfx;
            sr.enabled = delay <= 0f;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                startPos,
                toWorld,
                scale,
                new Vector3(scaleX * 1.18f, scaleY * 0.55f, 1f),
                rotationSpeedDeg: 0f,
                color,
                duration,
                delay: delay));
        }

        private void SpawnBeamLine(Vector3 fromWorld, Vector3 toWorld, Color color, float thickness, float duration)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3 delta = toWorld - fromWorld;
            float length = Mathf.Max(0.4f * _hexSize, delta.magnitude);
            float angleDeg = delta.sqrMagnitude > 0.0001f ? Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg : 0f;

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
            Vector3 endScale = new Vector3(baseScaleX * 1.08f, baseScaleY * 0.20f, 1f);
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

        private void SpawnRisingHealParticles(Vector3 footOrigin, Color goldColor, Color greenColor, int count, float duration)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector2[] offsets =
            {
                new Vector2(0.00f, 0.14f),
                new Vector2(-0.34f, 0.04f),
                new Vector2(0.34f, 0.06f),
                new Vector2(-0.18f, 0.28f),
                new Vector2(0.20f, 0.24f)
            };

            Sprite plusSprite = _spriteFactory.GetPlusSprite();
            Sprite sparkSprite = _spriteFactory.GetSparkSprite();
            int spawnCount = Mathf.Min(count, offsets.Length);
            for (int i = 0; i < spawnCount; i++)
            {
                Vector3 start = footOrigin + new Vector3(offsets[i].x, offsets[i].y, 0f) * _hexSize;
                Vector3 end = start + new Vector3(0f, (0.85f + (i % 3) * 0.16f) * _hexSize, 0f);
                bool isPlus = (i % 2) == 0;
                Color col = isPlus ? greenColor : goldColor;

                var go = new GameObject(isPlus ? "VfxHealPlus" : "VfxHealSpark");
                go.transform.SetParent(_vfxRoot, worldPositionStays: false);
                go.transform.position = start;
                Vector3 scale = Vector3.one * ((i == 0 ? 0.34f : 0.24f) * _hexSize);
                go.transform.localScale = scale;

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = isPlus ? plusSprite : sparkSprite;
                sr.color = col;
                sr.sortingOrder = SortCombatVfx;
                sr.enabled = i == 0;

                _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                    go.transform,
                    sr,
                    start,
                    end,
                    scale,
                    scale * 1.15f,
                    rotationSpeedDeg: isPlus ? 0f : 120f,
                    col,
                    duration,
                    delay: i * 0.05f,
                    alphaFadeStart: 0.45f));
            }
        }

        private void SpawnLifestealOrb(Vector3 fromWorld, Vector3 toWorld, float delay)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            var go = new GameObject("VfxLifestealOrb");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = fromWorld;
            Vector3 startScale = Vector3.one * (0.28f * _hexSize);
            go.transform.localScale = startScale;

            Color orbCol = new Color(0.42f, 1.0f, 0.56f, 0.96f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _spriteFactory.GetSparkSprite();
            sr.color = orbCol;
            sr.sortingOrder = SortCombatVfx;
            sr.enabled = delay <= 0f;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                fromWorld,
                toWorld,
                startScale,
                startScale * 0.55f,
                rotationSpeedDeg: 240f,
                orbCol,
                duration: 0.28f,
                delay: delay,
                arcHeight: 0.35f * _hexSize,
                useLinearPosition: true,
                alphaFadeStart: 0.65f));
        }

        private void SpawnSlowShackleVfx(Vector3 footPos, float delay)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            var go = new GameObject("VfxSlowShackle");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = footPos;
            Vector3 startScale = Vector3.one * (1.25f * _hexSize);
            Vector3 endScale = Vector3.one * (0.78f * _hexSize);
            go.transform.localScale = startScale;

            Color shackleCol = new Color(0.92f, 0.34f, 0.92f, 0.96f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _spriteFactory.GetSlowShackleRingSprite();
            sr.color = shackleCol;
            sr.sortingOrder = SortCombatVfx;
            sr.enabled = delay <= 0f;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                footPos,
                footPos,
                startScale,
                endScale,
                rotationSpeedDeg: 90f,
                shackleCol,
                duration: 0.56f,
                delay: delay,
                alphaFadeStart: 0.45f));
        }

        private void SpawnShieldBlockCrest(Vector3 worldPos)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            var go = new GameObject("VfxShieldCrest");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = worldPos;
            Vector3 startScale = Vector3.one * (0.45f * _hexSize);
            Vector3 endScale = Vector3.one * (0.88f * _hexSize);
            go.transform.localScale = startScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _spriteFactory.GetShieldCrestSprite();
            sr.color = Color.white;
            sr.sortingOrder = SortCombatVfx;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                worldPos,
                worldPos + new Vector3(0f, 0.14f * _hexSize, 0f),
                startScale,
                endScale,
                rotationSpeedDeg: 0f,
                Color.white,
                duration: 0.48f,
                alphaFadeStart: 0.40f));
        }

        private void SpawnShockwaveCrack(Vector3 groundPos, float endDiameter, Color color, float duration, float delay = 0f)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            var go = new GameObject("VfxShockwaveCrack");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = groundPos;
            Vector3 s0 = new Vector3(0.45f * _hexSize, 0.26f * _hexSize, 1f);
            Vector3 s1 = new Vector3(endDiameter * _hexSize, endDiameter * 0.58f * _hexSize, 1f);
            go.transform.localScale = s0;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _spriteFactory.GetShockwaveCrackSprite();
            sr.color = color;
            sr.sortingOrder = SortGroundVfx;
            sr.enabled = delay <= 0f;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                groundPos,
                groundPos,
                s0,
                s1,
                rotationSpeedDeg: 0f,
                color,
                duration,
                delay: delay,
                alphaFadeStart: 0.35f));
        }

        private void SpawnFootDustPuffs(Vector3 footWorld, int count, bool lowGrounded = false)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Sprite dustSprite = _spriteFactory.GetDustPuffSprite();
            Color dustColor = lowGrounded
                ? new Color(0.80f, 0.72f, 0.56f, 0.62f)
                : new Color(0.84f, 0.76f, 0.60f, 0.72f);

            for (int i = 0; i < count; i++)
            {
                float spreadX = (i - (count - 1) * 0.5f) * (lowGrounded ? 0.19f : 0.22f) * _hexSize;
                Vector3 start = footWorld + new Vector3(spreadX, (lowGrounded ? 0.00f : 0.02f) * _hexSize, 0f);
                float liftY = lowGrounded ? (0.06f + (i % 2) * 0.03f) : (0.18f + (i % 2) * 0.08f);
                Vector3 end = start + new Vector3(spreadX * (lowGrounded ? 1.25f : 1.4f), liftY * _hexSize, 0f);

                var go = new GameObject("VfxFootDust");
                go.transform.SetParent(_vfxRoot, worldPositionStays: false);
                go.transform.position = start;
                Vector3 s0 = Vector3.one * ((lowGrounded ? 0.18f : 0.24f) * _hexSize);
                Vector3 s1 = Vector3.one * ((lowGrounded ? 0.36f : 0.48f) * _hexSize);
                go.transform.localScale = s0;

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = dustSprite;
                sr.color = dustColor;
                sr.sortingOrder = SortGroundVfx;

                _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                    go.transform,
                    sr,
                    start,
                    end,
                    s0,
                    s1,
                    rotationSpeedDeg: (i % 2 == 0 ? 35f : -35f),
                    dustColor,
                    duration: lowGrounded ? 0.28f : 0.34f,
                    alphaFadeStart: 0.25f));
            }
        }

        private void SpawnDustBurst(Vector3 centerGround, int count, float spreadRadius)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Sprite dustSprite = _spriteFactory.GetDustPuffSprite();
            Color dustColor = new Color(0.78f, 0.70f, 0.54f, 0.78f);
            for (int i = 0; i < count; i++)
            {
                float ang = (360f / Mathf.Max(1, count)) * i * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) * 0.55f, 0f);
                Vector3 start = centerGround + dir * (0.14f * _hexSize);
                Vector3 end = centerGround + dir * (spreadRadius * _hexSize) + new Vector3(0f, 0.16f * _hexSize, 0f);

                var go = new GameObject("VfxDustBurst");
                go.transform.SetParent(_vfxRoot, worldPositionStays: false);
                go.transform.position = start;
                Vector3 s0 = Vector3.one * (0.30f * _hexSize);
                Vector3 s1 = Vector3.one * (0.64f * _hexSize);
                go.transform.localScale = s0;

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = dustSprite;
                sr.color = dustColor;
                sr.sortingOrder = SortGroundVfx;

                _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                    go.transform,
                    sr,
                    start,
                    end,
                    s0,
                    s1,
                    rotationSpeedDeg: (i % 2 == 0 ? 60f : -60f),
                    dustColor,
                    duration: 0.44f,
                    alphaFadeStart: 0.25f));
            }
        }

        private void SpawnHitSparks(Vector3 worldPos, Color color, int count, float radius, float delay = 0f)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Sprite sparkSprite = _spriteFactory.GetSparkSprite();
            for (int i = 0; i < count; i++)
            {
                float ang = ((360f / Mathf.Max(1, count)) * i + 18f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                Vector3 end = worldPos + dir * (radius * _hexSize);

                var go = new GameObject("VfxSpark");
                go.transform.SetParent(_vfxRoot, worldPositionStays: false);
                go.transform.position = worldPos;
                Vector3 s0 = Vector3.one * (0.24f * _hexSize);
                Vector3 s1 = Vector3.one * (0.08f * _hexSize);
                go.transform.localScale = s0;

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sparkSprite;
                sr.color = color;
                sr.sortingOrder = SortCombatVfx;
                sr.enabled = delay <= 0f;

                _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                    go.transform,
                    sr,
                    worldPos,
                    end,
                    s0,
                    s1,
                    rotationSpeedDeg: 280f,
                    color,
                    duration: 0.28f,
                    delay: delay,
                    alphaFadeStart: 0.25f));
            }
        }

        private void SpawnFlameBurst(Vector3 basePos, int count, float delay = 0f)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Sprite flameSprite = _spriteFactory.GetFlamePlumeSprite();
            for (int i = 0; i < count; i++)
            {
                float angle = (360f / Mathf.Max(1, count)) * i * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * 0.28f, Mathf.Sin(angle) * 0.14f, 0f) * _hexSize;
                Vector3 start = basePos + offset;
                Vector3 end = start + new Vector3(0f, (0.38f + (i % 2) * 0.16f) * _hexSize, 0f);

                var go = new GameObject("VfxFlamePlume");
                go.transform.SetParent(_vfxRoot, worldPositionStays: false);
                go.transform.position = start;
                Vector3 s0 = Vector3.one * (0.34f * _hexSize);
                Vector3 s1 = Vector3.one * (0.48f * _hexSize);
                go.transform.localScale = s0;

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = flameSprite;
                sr.color = Color.white;
                sr.sortingOrder = SortCombatVfx;
                sr.enabled = delay <= 0f;

                _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                    go.transform,
                    sr,
                    start,
                    end,
                    s0,
                    s1,
                    rotationSpeedDeg: 0f,
                    Color.white,
                    duration: 0.42f,
                    delay: delay + (i % 2) * 0.04f,
                    alphaFadeStart: 0.35f));
            }
        }

        private void SpawnStoneBarrageVfx(HexCoord centerCoord)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3 centerWorld = _mapper.HexToWorld(centerCoord, -0.28f);
            Vector2[] offsets =
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(-0.92f, 0.48f),
                new Vector2(0.92f, 0.42f),
                new Vector2(-0.88f, -0.46f),
                new Vector2(0.88f, -0.42f),
                new Vector2(0.04f, 0.92f)
            };

            Sprite boulderSprite = _spriteFactory.GetSiegeBoulderSprite();
            Sprite shadowSprite = _spriteFactory.GetUnitShadowSprite();
            Sprite dustSprite = _spriteFactory.GetDustPuffSprite();

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 impact = centerWorld + new Vector3(offsets[i].x, offsets[i].y, 0f) * _hexSize;
                Vector3 skyOrigin = impact + new Vector3(-0.62f, 2.55f + (i % 3) * 0.25f, 0f) * _hexSize;
                float delay = i * 0.028f;
                float fallDuration = 0.24f;

                // Growing target shadow on ground while boulder falls
                var shadowGo = new GameObject("VfxBoulderShadow");
                shadowGo.transform.SetParent(_vfxRoot, worldPositionStays: false);
                shadowGo.transform.position = impact + new Vector3(0f, -0.18f * _hexSize, 0f);
                Vector3 sh0 = new Vector3(0.18f * _hexSize, 0.08f * _hexSize, 1f);
                Vector3 sh1 = new Vector3(0.76f * _hexSize, 0.30f * _hexSize, 1f);
                shadowGo.transform.localScale = sh0;

                SpriteRenderer shSr = shadowGo.AddComponent<SpriteRenderer>();
                shSr.sprite = shadowSprite;
                shSr.color = new Color(1f, 1f, 1f, 0.75f);
                shSr.sortingOrder = SortGroundVfx;
                shSr.enabled = delay <= 0f;

                _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                    shadowGo.transform,
                    shSr,
                    shadowGo.transform.position,
                    shadowGo.transform.position,
                    sh0,
                    sh1,
                    rotationSpeedDeg: 0f,
                    shSr.color,
                    duration: fallDuration,
                    delay: delay,
                    alphaFadeStart: 0.85f));

                // Falling angular siege boulder
                var stoneGo = new GameObject("VfxSiegeBoulder");
                stoneGo.transform.SetParent(_vfxRoot, worldPositionStays: false);
                stoneGo.transform.position = skyOrigin;
                Vector3 rockScale = Vector3.one * (0.56f * _hexSize);
                stoneGo.transform.localScale = rockScale;

                SpriteRenderer stoneSr = stoneGo.AddComponent<SpriteRenderer>();
                stoneSr.sprite = boulderSprite;
                stoneSr.color = Color.white;
                stoneSr.sortingOrder = SortCombatVfx;
                stoneSr.enabled = delay <= 0f;

                _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                    stoneGo.transform,
                    stoneSr,
                    skyOrigin,
                    impact,
                    rockScale * 1.15f,
                    rockScale * 0.90f,
                    rotationSpeedDeg: 260f,
                    Color.white,
                    duration: fallDuration,
                    delay: delay,
                    arcHeight: 0.25f * _hexSize,
                    useLinearPosition: true,
                    alphaFadeStart: 0.85f));

                float impactDelay = delay + fallDuration;
                // Ground shockwave crack + dust cloud + stone splinters upon impact
                if (i < 3)
                {
                    SpawnShockwaveCrack(impact + new Vector3(0f, -0.14f * _hexSize, 0f), i == 0 ? 2.45f : 1.45f, new Color(0.95f, 0.78f, 0.42f, 0.92f), 0.48f, delay: impactDelay);
                }

                SpawnRingBurst(impact, 0.30f, i == 0 ? 2.65f : 1.35f, new Color(0.96f, 0.80f, 0.46f, 0.90f), 0.38f, delay: impactDelay);
                SpawnHitSparks(impact, new Color(0.92f, 0.84f, 0.64f, 1f), count: 4, radius: 0.56f, delay: impactDelay);

                var dustGo = new GameObject("VfxImpactDust");
                dustGo.transform.SetParent(_vfxRoot, worldPositionStays: false);
                dustGo.transform.position = impact;
                Vector3 d0 = Vector3.one * (0.38f * _hexSize);
                Vector3 d1 = Vector3.one * (1.05f * _hexSize);
                dustGo.transform.localScale = d0;
                SpriteRenderer dustSr = dustGo.AddComponent<SpriteRenderer>();
                dustSr.sprite = dustSprite;
                Color dCol = new Color(0.76f, 0.68f, 0.54f, 0.82f);
                dustSr.color = dCol;
                dustSr.sortingOrder = SortGroundVfx;
                dustSr.enabled = false;
                _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                    dustGo.transform,
                    dustSr,
                    impact,
                    impact + new Vector3(0f, 0.28f * _hexSize, 0f),
                    d0,
                    d1,
                    rotationSpeedDeg: 45f,
                    dCol,
                    duration: 0.42f,
                    delay: impactDelay,
                    alphaFadeStart: 0.30f));
            }
        }

        private void SpawnFireArrowVolleyVfx(HexCoord centerCoord)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3 centerWorld = _mapper.HexToWorld(centerCoord, -0.28f);
            Vector2[] offsets =
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(-0.92f, 0.46f),
                new Vector2(0.92f, 0.40f),
                new Vector2(-0.88f, -0.46f),
                new Vector2(0.88f, -0.42f),
                new Vector2(0.02f, 0.90f),
                new Vector2(-0.04f, -0.88f),
                new Vector2(-0.48f, 0.24f),
                new Vector2(0.48f, -0.22f),
                new Vector2(-0.46f, -0.28f),
                new Vector2(0.46f, 0.26f),
                new Vector2(0.14f, 0.48f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 impact = centerWorld + new Vector3(offsets[i].x, offsets[i].y, 0f) * _hexSize;
                Vector3 skyOrigin = impact + new Vector3(-1.55f, 2.35f + (i % 3) * 0.22f, 0f) * _hexSize;
                float delay = (i < 6 ? i * 0.022f : 0.06f + (i - 6) * 0.018f);
                float flightDur = 0.22f;

                SpawnCurvedArrow(
                    skyOrigin,
                    impact,
                    isFire: true,
                    width: 1.05f,
                    height: 0.34f,
                    duration: flightDur,
                    delay: delay,
                    arcHeight: 0.16f * _hexSize);

                float impactDelay = delay + flightDur;
                if (i < 6)
                {
                    SpawnRingBurst(impact, 0.22f, i == 0 ? 2.40f : 1.05f, new Color(1.0f, 0.46f, 0.12f, 0.88f), 0.36f, delay: impactDelay);
                    SpawnHitSparks(impact, new Color(1.0f, 0.88f, 0.30f, 1f), count: 3, radius: 0.46f, delay: impactDelay);
                }
            }

            // Ground flame tongues bursting on center and perimeter
            SpawnFlameBurst(centerWorld + new Vector3(0f, -0.22f * _hexSize, 0f), 5, delay: 0.22f);
            SpawnFlameBurst(centerWorld + new Vector3(-0.75f * _hexSize, 0.18f * _hexSize, 0f), 2, delay: 0.26f);
            SpawnFlameBurst(centerWorld + new Vector3(0.75f * _hexSize, -0.18f * _hexSize, 0f), 2, delay: 0.28f);
        }

        private void TriggerUnitLunge(
            string unitId,
            Vector3 worldDelta,
            float duration,
            float leanAngleDeg = 0f,
            float windupRatio = 0.28f,
            float strikeEndRatio = 0.54f,
            float windupPullbackRatio = 0.40f)
        {
            if (string.IsNullOrEmpty(unitId) || !_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.VisualAnchor == null)
            {
                return;
            }

            Vector3 dir = worldDelta.sqrMagnitude > 0.0001f ? worldDelta.normalized : Vector3.right;
            ReplaceUnitMotion(
                unitId,
                handle,
                UnitMotionVfxState.CreateLunge(
                    unitId,
                    handle.VisualAnchor,
                    dir * 0.25f,
                    duration,
                    leanAngleDeg,
                    windupRatio,
                    strikeEndRatio,
                    windupPullbackRatio));
        }

        private void TriggerUnitHitShake(string unitId, float amplitude, float duration)
        {
            if (string.IsNullOrEmpty(unitId) || !_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.VisualAnchor == null)
            {
                return;
            }

            ReplaceUnitMotion(unitId, handle, UnitMotionVfxState.CreateShake(unitId, handle.VisualAnchor, amplitude, duration));
        }

        private void TriggerUnitHitFlash(string unitId, Color flashColor, float duration)
        {
            if (string.IsNullOrEmpty(unitId) || !_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.BodyRenderer == null)
            {
                return;
            }

            handle.HitFlashDuration = Mathf.Max(0.08f, duration);
            handle.HitFlashTimer = handle.HitFlashDuration;
            handle.HitFlashColor = flashColor;
            handle.BodyRenderer.color = Color.white;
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

        private void TriggerUnitThump(string unitId, float peakScaleX, float peakScaleY, float duration)
        {
            if (string.IsNullOrEmpty(unitId) || !_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.VisualAnchor == null)
            {
                return;
            }

            ReplaceUnitMotion(unitId, handle, UnitMotionVfxState.CreateThump(unitId, handle.VisualAnchor, peakScaleX, peakScaleY, duration));
        }

        private void TriggerUnitThump(string unitId, float peakScale, float duration)
        {
            TriggerUnitThump(unitId, peakScale, peakScale, duration);
        }

        private void ReplaceUnitMotion(string unitId, UnitVisualHandle handle, UnitMotionVfxState nextMotion)
        {
            _activeUnitMotions.RemoveAll(m => m.UnitId == unitId);
            handle.VisualAnchor.localPosition = Vector3.zero;
            handle.VisualAnchor.localScale = Vector3.one;
            handle.MotionScaleX = 1f;
            handle.MotionScaleY = 1f;
            handle.MotionTiltDeg = 0f;
            _activeUnitMotions.Add(nextMotion);
        }

        private void TriggerCameraShake(float amplitude, float duration, float delay = 0f)
        {
            if (!_enableCameraShake)
            {
                return;
            }

            Camera cam = _battleCamera != null ? _battleCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            bool alreadyActivelyShaking = _cameraShakeRemaining > 0f && _cameraShakeDelay <= 0f;
            _cameraShakeAmplitude = Mathf.Max(_cameraShakeAmplitude, amplitude * _hexSize);
            _cameraShakeDuration = Mathf.Max(_cameraShakeRemaining, duration);
            _cameraShakeRemaining = _cameraShakeDuration;
            _cameraShakeDelay = alreadyActivelyShaking ? 0f : Mathf.Max(0f, delay);
            _cameraShakeSeed += 1.7f;
        }

        private void UpdateCameraShake(float dt)
        {
            Camera cam = _battleCamera != null ? _battleCamera : Camera.main;
            if (cam == null)
            {
                _appliedCameraShakeOffset = Vector3.zero;
                _cameraShakeRemaining = 0f;
                _cameraShakeDelay = 0f;
                return;
            }

            if (_appliedCameraShakeOffset.sqrMagnitude > 0f)
            {
                cam.transform.position -= _appliedCameraShakeOffset;
                _appliedCameraShakeOffset = Vector3.zero;
            }

            if (_cameraShakeDelay > 0f)
            {
                _cameraShakeDelay = Mathf.Max(0f, _cameraShakeDelay - dt);
                return;
            }

            if (_cameraShakeRemaining <= 0f || _cameraShakeDuration <= 0.001f)
            {
                _cameraShakeAmplitude = 0f;
                return;
            }

            _cameraShakeRemaining = Mathf.Max(0f, _cameraShakeRemaining - dt);
            float progress = 1f - (_cameraShakeRemaining / _cameraShakeDuration);
            float damper = 1f - progress;
            float freq = Time.time * 48f + _cameraShakeSeed;
            Vector3 nextOffset = new Vector3(
                Mathf.Sin(freq * 1.13f) * _cameraShakeAmplitude * damper,
                Mathf.Cos(freq * 1.47f) * _cameraShakeAmplitude * damper * 0.78f,
                0f);

            cam.transform.position += nextOffset;
            _appliedCameraShakeOffset = nextOffset;

            if (_cameraShakeRemaining <= 0f)
            {
                _cameraShakeAmplitude = 0f;
            }
        }

        private void ResetCameraShake()
        {
            Camera cam = _battleCamera != null ? _battleCamera : Camera.main;
            if (cam != null && _appliedCameraShakeOffset.sqrMagnitude > 0f)
            {
                cam.transform.position -= _appliedCameraShakeOffset;
            }

            _appliedCameraShakeOffset = Vector3.zero;
            _cameraShakeDelay = 0f;
            _cameraShakeRemaining = 0f;
            _cameraShakeDuration = 0f;
            _cameraShakeAmplitude = 0f;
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

            float verticalOffset = (0.56f + stackIndex * 0.34f) * _hexSize;
            var textGo = new GameObject("FloatingCombatText");
            textGo.transform.SetParent(_boardRoot, worldPositionStays: false);
            textGo.transform.position = _mapper.HexToWorld(coord, -0.35f) + new Vector3(0f, verticalOffset, 0f);
            textGo.transform.localScale = Vector3.one * scaleMultiplier;

            TextMesh tm = textGo.AddComponent<TextMesh>();
            tm.text = message;
            tm.fontSize = 36;
            tm.fontStyle = FontStyle.Bold;
            tm.characterSize = 0.078f * _hexSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;

            MeshRenderer mr = textGo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = SortFloatingText;
            }

            // Crisp dark shadow backing for instant readability over bright terrain or combat sparks
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(textGo.transform, worldPositionStays: false);
            shadowGo.transform.localPosition = new Vector3(0.025f * _hexSize, -0.025f * _hexSize, 0.01f);
            TextMesh shadowTm = shadowGo.AddComponent<TextMesh>();
            shadowTm.text = message;
            shadowTm.fontSize = 36;
            shadowTm.fontStyle = FontStyle.Bold;
            shadowTm.characterSize = 0.078f * _hexSize;
            shadowTm.anchor = TextAnchor.MiddleCenter;
            shadowTm.alignment = TextAlignment.Center;
            shadowTm.color = new Color(0.05f, 0.04f, 0.04f, 0.92f);
            MeshRenderer shadowMr = shadowGo.GetComponent<MeshRenderer>();
            if (shadowMr != null)
            {
                shadowMr.sortingOrder = SortFloatingText - 1;
            }

            float finalLifetime = lifetime > 0f ? lifetime : _floatingTextLifetime;
            _floatingTexts.Add(new FloatingTextState(textGo.transform, tm, shadowTm, finalLifetime, scaleMultiplier));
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

                _unitVisuals.TryGetValue(anim.UnitId, out UnitVisualHandle handle);

                Vector3 from = anim.Waypoints[anim.SegmentIndex];
                Vector3 to = anim.Waypoints[anim.SegmentIndex + 1];

                if (anim.LastDustSegment != anim.SegmentIndex)
                {
                    anim.LastDustSegment = anim.SegmentIndex;
                    if (!anim.FacingLocked && handle != null)
                    {
                        float segDx = to.x - from.x;
                        if (Mathf.Abs(segDx) > 0.04f)
                        {
                            handle.FacingSign = segDx >= 0f ? 1 : -1;
                        }
                    }
                }

                anim.Elapsed += dt;
                float t = Mathf.Clamp01(anim.Elapsed / Mathf.Max(0.01f, anim.StepDuration));
                MarchStepSample sample = EvaluateMarchStep(t, anim.UnitClass, anim.IsRetreatHop);
                Vector3 pos = Vector3.Lerp(from, to, sample.HorizontalProgress);
                anim.TargetTransform.position = pos;

                if (handle != null)
                {
                    ApplyUnitDepthSorting(handle, pos.y);
                    if (handle.BodyPivot != null)
                    {
                        handle.BodyPivot.localPosition = new Vector3(0f, handle.FootGroundY + sample.LiftHeight, 0f);
                        handle.BodyPivot.localScale = new Vector3(
                            handle.FacingSign * sample.ScaleX,
                            sample.ScaleY,
                            1f);
                        float leanDeg = -handle.FacingSign * sample.ForwardLeanDeg;
                        handle.BodyPivot.localRotation = Quaternion.Euler(0f, 0f, leanDeg);
                    }

                    if (sample.IsBootPlantPhase && anim.LastLandingDustSegment != anim.SegmentIndex)
                    {
                        anim.LastLandingDustSegment = anim.SegmentIndex;
                        SpawnFootDustPuffs(to + new Vector3(0f, handle.FootGroundY * _hexSize, 0f), count: 2, lowGrounded: true);
                    }
                }

                if (t >= 1f)
                {
                    anim.SegmentIndex++;
                    anim.Elapsed = 0f;
                    if (anim.SegmentIndex >= anim.Waypoints.Count - 1)
                    {
                        Vector3 finalPos = anim.Waypoints[anim.Waypoints.Count - 1];
                        anim.TargetTransform.position = finalPos;
                        if (handle != null)
                        {
                            handle.IsMovingVisual = false;
                            ApplyUnitDepthSorting(handle, finalPos.y);
                            if (handle.BodyPivot != null)
                            {
                                handle.BodyPivot.localPosition = new Vector3(0f, handle.FootGroundY, 0f);
                                handle.BodyPivot.localScale = new Vector3(handle.FacingSign, 1f, 1f);
                                handle.BodyPivot.localRotation = Quaternion.identity;
                            }
                        }

                        _activeMoveAnimations.RemoveAt(i);
                    }
                }
            }
        }

        private void UpdateUnitIdleBobbing()
        {
            if (_unitVisuals.Count == 0)
            {
                return;
            }

            float currentTime = Time.time;

            foreach (KeyValuePair<string, UnitVisualHandle> kv in _unitVisuals)
            {
                UnitVisualHandle handle = kv.Value;
                if (handle == null || handle.Root == null || !handle.Root.gameObject.activeSelf || handle.BodyPivot == null)
                {
                    continue;
                }

                if (handle.IsMovingVisual)
                {
                    continue;
                }

                IdleBreathingProfile profile = GetIdleBreathingProfile(handle.UnitClass);
                bool hasMotionVfx = HasActiveMotionForUnit(kv.Key);
                float speedMult = handle.IsEnragedVisual ? 1.22f : (handle.HasActedVisual ? 0.78f : 1.0f);
                float ampMult = handle.IsEnragedVisual ? 1.25f : (handle.HasActedVisual ? 0.65f : 1.0f);
                if (hasMotionVfx)
                {
                    ampMult *= 0.15f;
                }

                float phase01 = (currentTime * speedMult * _idleBreathSpeedScale) / Mathf.Max(0.2f, profile.CycleSeconds) +
                                (handle.IdlePhaseOffset / (Mathf.PI * 2f));
                float wave = EvaluateArmoredBreathCurve(phase01);
                float bobY = 1f + profile.VerticalAmplitude * _idleBreathAmplitudeScale * ampMult * wave;
                float bobX = 1f - profile.HorizontalAmplitude * _idleBreathAmplitudeScale * ampMult * wave;
                float breathTilt = -handle.FacingSign * profile.SwayDegrees * _idleBreathAmplitudeScale * ampMult * (0.5f * (wave + 1f));

                // Ground-locked heavy armored breathing: BodyPivot stays anchored to FootGroundY
                handle.BodyPivot.localPosition = new Vector3(0f, handle.FootGroundY, 0f);
                handle.BodyPivot.localScale = new Vector3(
                    handle.FacingSign * bobX * handle.MotionScaleX,
                    bobY * handle.MotionScaleY,
                    1f);
                handle.BodyPivot.localRotation = Quaternion.Euler(0f, 0f, breathTilt + handle.MotionTiltDeg);

                if (handle.GroundShadowRenderer != null)
                {
                    float shadowBreath = 1f - (bobY - 1f) * 0.45f;
                    handle.GroundShadowRenderer.transform.localScale = new Vector3(
                        handle.BaseShadowScale.x * shadowBreath,
                        handle.BaseShadowScale.y,
                        1f);
                }
            }
        }

        private bool HasActiveMotionForUnit(string unitId)
        {
            for (int i = 0; i < _activeUnitMotions.Count; i++)
            {
                if (string.Equals(_activeUnitMotions[i].UnitId, unitId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private void UpdateUnitHitFlashes(float dt)
        {
            foreach (KeyValuePair<string, UnitVisualHandle> kv in _unitVisuals)
            {
                UnitVisualHandle handle = kv.Value;
                if (handle == null || handle.HitFlashTimer <= 0f || handle.BodyRenderer == null)
                {
                    continue;
                }

                handle.HitFlashTimer = Mathf.Max(0f, handle.HitFlashTimer - dt);
                float progress = 1f - (handle.HitFlashTimer / Mathf.Max(0.01f, handle.HitFlashDuration));

                if (handle.HitFlashTimer <= 0f)
                {
                    handle.BodyRenderer.color = handle.BaseBodyColor;
                }
                else if (progress < 0.35f)
                {
                    handle.BodyRenderer.color = Color.white;
                }
                else
                {
                    float fadeT = (progress - 0.35f) / 0.65f;
                    handle.BodyRenderer.color = Color.Lerp(handle.HitFlashColor, handle.BaseBodyColor, fadeT);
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
                if (vfx.Elapsed < vfx.Delay)
                {
                    vfx.Renderer.enabled = false;
                    continue;
                }

                vfx.Renderer.enabled = true;
                float activeElapsed = vfx.Elapsed - vfx.Delay;
                float t = Mathf.Clamp01(activeElapsed / vfx.Duration);
                float posT = vfx.UseLinearPosition ? t : (1f - (1f - t) * (1f - t));
                float scaleT = 1f - (1f - t) * (1f - t);

                Vector3 nextPos = Vector3.Lerp(vfx.StartPos, vfx.EndPos, posT);
                if (Mathf.Abs(vfx.ArcHeight) > 0.0001f)
                {
                    nextPos.y += Mathf.Sin(t * Mathf.PI) * vfx.ArcHeight;
                }

                if (vfx.AlignRotationToVelocity)
                {
                    Vector3 vel = nextPos - vfx.PreviousPos;
                    if (vel.sqrMagnitude > 0.000001f)
                    {
                        float angle = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
                        vfx.Transform.rotation = Quaternion.Euler(0f, 0f, angle);
                    }
                }
                else if (Mathf.Abs(vfx.RotationSpeedDeg) > 0.01f)
                {
                    vfx.Transform.Rotate(0f, 0f, vfx.RotationSpeedDeg * dt);
                }

                vfx.PreviousPos = nextPos;
                vfx.Transform.position = nextPos;
                vfx.Transform.localScale = Vector3.Lerp(vfx.StartScale, vfx.EndScale, scaleT);

                float alphaNorm = t <= vfx.AlphaFadeStart
                    ? 0f
                    : (t - vfx.AlphaFadeStart) / Mathf.Max(0.05f, 1f - vfx.AlphaFadeStart);
                Color c = vfx.BaseColor;
                c.a = vfx.BaseColor.a * Mathf.Clamp01(1f - alphaNorm * alphaNorm);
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
                _unitVisuals.TryGetValue(motion.UnitId, out UnitVisualHandle handle);

                switch (motion.Kind)
                {
                    case UnitMotionKind.Lunge:
                    {
                        WeightedAttackSample sample = EvaluateWeightedAttackCurve(
                            t,
                            motion.WindupRatio,
                            motion.StrikeEndRatio,
                            motion.WindupPullbackRatio);
                        motion.Anchor.localPosition = motion.Offset * sample.ForwardProgress;
                        if (handle != null)
                        {
                            handle.MotionScaleX = sample.ScaleX;
                            handle.MotionScaleY = sample.ScaleY;
                            handle.MotionTiltDeg = motion.LeanAngleDeg * sample.LeanProgress;
                        }

                        break;
                    }
                    case UnitMotionKind.Shake:
                    {
                        float decay = 1f - t;
                        float x = Mathf.Sin(t * Mathf.PI * 6f) * motion.Amplitude * decay;
                        motion.Anchor.localPosition = new Vector3(x, 0f, 0f);
                        if (handle != null)
                        {
                            handle.MotionScaleX = Mathf.Lerp(1f, motion.ScaleX, decay);
                            handle.MotionScaleY = Mathf.Lerp(1f, motion.ScaleY, decay);
                            handle.MotionTiltDeg = Mathf.Sin(t * Mathf.PI * 4f) * 3.5f * decay;
                        }

                        break;
                    }
                    case UnitMotionKind.Thump:
                    {
                        float pulse = Mathf.Sin(t * Mathf.PI);
                        if (handle != null)
                        {
                            handle.MotionScaleX = Mathf.Lerp(1f, motion.ScaleX, pulse);
                            handle.MotionScaleY = Mathf.Lerp(1f, motion.ScaleY, pulse);
                            handle.MotionTiltDeg = 0f;
                        }
                        else
                        {
                            motion.Anchor.localScale = new Vector3(
                                Mathf.Lerp(1f, motion.ScaleX, pulse),
                                Mathf.Lerp(1f, motion.ScaleY, pulse),
                                1f);
                        }

                        break;
                    }
                }

                if (t >= 1f)
                {
                    motion.Anchor.localPosition = Vector3.zero;
                    motion.Anchor.localScale = Vector3.one;
                    if (handle != null)
                    {
                        handle.MotionScaleX = 1f;
                        handle.MotionScaleY = 1f;
                        handle.MotionTiltDeg = 0f;
                    }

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
                    handle.StatusAuraRenderer.transform.localScale = new Vector3(
                        handle.StatusAuraBaseScale * pulse,
                        handle.StatusAuraBaseScale * 0.42f * pulse,
                        1f);
                }

                if (handle.EnrageAuraRenderer != null && handle.EnrageAuraRenderer.enabled)
                {
                    handle.EnrageAuraRenderer.transform.localScale = new Vector3(
                        handle.EnrageAuraBaseScale * pulse,
                        handle.EnrageAuraBaseScale * 0.44f * pulse,
                        1f);
                }

                if (handle.ReadySkillEmblemRenderer != null && handle.ReadySkillEmblemRenderer.enabled)
                {
                    float starPulse = handle.ReadySkillEmblemBaseScale * (1.0f + 0.20f * Mathf.Sin(Time.time * 7.0f));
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

                float pop = t < 0.16f ? Mathf.Lerp(0.75f, 1.08f, t / 0.16f) : 1.0f;
                state.Transform.localScale = Vector3.one * (state.BaseScale * pop);

                float alpha = t < 0.65f ? 1f : Mathf.Clamp01(1f - (t - 0.65f) / 0.35f);
                Color c = state.TextMesh.color;
                c.a = alpha;
                state.TextMesh.color = c;

                if (state.ShadowMesh != null)
                {
                    Color sc = state.ShadowMesh.color;
                    sc.a = 0.92f * alpha;
                    state.ShadowMesh.color = sc;
                }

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

        private static Color GetTerrainBaseColor(TerrainType terrain, HexCoord coord)
        {
            switch (terrain)
            {
                case TerrainType.Plain:
                {
                    int hash = ((coord.Q * 5 + coord.R * 11) & 3);
                    float tint = hash * 0.022f - 0.033f;
                    return new Color(0.62f + tint, 0.77f + tint, 0.49f + tint * 0.6f, 1f);
                }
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
                case TerrainType.Plain: return new Color(0.38f, 0.52f, 0.30f, 0.88f);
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
                case TileHighlightKind.Selected: return new Color(1.0f, 0.90f, 0.22f, 0.72f);
                case TileHighlightKind.Move: return new Color(0.22f, 0.62f, 1.0f, 0.62f);
                case TileHighlightKind.Attack: return new Color(0.96f, 0.24f, 0.24f, 0.72f);
                case TileHighlightKind.Skill: return new Color(0.72f, 0.30f, 0.96f, 0.68f);
                case TileHighlightKind.Flanking: return new Color(1.0f, 0.54f, 0.14f, 0.76f);
                case TileHighlightKind.Deployment: return new Color(0.16f, 0.88f, 0.72f, 0.66f);
                case TileHighlightKind.EnemyActor: return new Color(1.0f, 0.76f, 0.16f, 0.82f);
                case TileHighlightKind.EnemyTarget: return new Color(1.0f, 0.26f, 0.30f, 0.70f);
                case TileHighlightKind.MovePath: return new Color(0.26f, 0.94f, 0.88f, 0.84f);
                case TileHighlightKind.MoveBlocked: return new Color(0.92f, 0.26f, 0.22f, 0.58f);
                case TileHighlightKind.SkillAreaPreview: return new Color(1.0f, 0.78f, 0.22f, 0.86f);
                default: return new Color(1f, 1f, 1f, 0.45f);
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
