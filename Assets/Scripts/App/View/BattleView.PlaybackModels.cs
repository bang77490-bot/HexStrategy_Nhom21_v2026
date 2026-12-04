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
        private enum EnemyStepKind
        {
            Move = 0,
            Skill = 1,
            Damage = 2,
            BossPhase = 3,
            Defeated = 4
        }

        private sealed class EnemyPlaybackStep
        {
            public readonly EnemyStepKind Kind;
            public readonly string UnitId;
            public readonly IReadOnlyList<HexCoord> Path;
            public readonly string CasterId;
            public readonly SkillType SkillType;
            public readonly HexCoord TargetCoord;
            public readonly string AttackerId;
            public readonly string TargetId;
            public readonly int Damage;
            public readonly bool IsCounter;
            public readonly bool IsFlanking;
            public bool IsRetreatHop;

            private EnemyPlaybackStep(
                EnemyStepKind kind,
                string unitId = null,
                IReadOnlyList<HexCoord> path = null,
                string casterId = null,
                SkillType skillType = SkillType.Heal,
                HexCoord targetCoord = default,
                string attackerId = null,
                string targetId = null,
                int damage = 0,
                bool isCounter = false,
                bool isFlanking = false)
            {
                Kind = kind;
                UnitId = unitId;
                Path = path;
                CasterId = casterId;
                SkillType = skillType;
                TargetCoord = targetCoord;
                AttackerId = attackerId;
                TargetId = targetId;
                Damage = damage;
                IsCounter = isCounter;
                IsFlanking = isFlanking;
            }

            public static EnemyPlaybackStep CreateMove(string unitId, IReadOnlyList<HexCoord> path)
            {
                List<HexCoord> copy = path != null ? new List<HexCoord>(path) : new List<HexCoord>();
                return new EnemyPlaybackStep(EnemyStepKind.Move, unitId: unitId, path: copy);
            }

            public static EnemyPlaybackStep CreateSkill(string casterId, SkillType skillType, HexCoord targetCoord)
            {
                return new EnemyPlaybackStep(
                    EnemyStepKind.Skill,
                    casterId: casterId,
                    skillType: skillType,
                    targetCoord: targetCoord);
            }

            public static EnemyPlaybackStep CreateDamage(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
            {
                return new EnemyPlaybackStep(
                    EnemyStepKind.Damage,
                    attackerId: attackerId,
                    targetId: targetId,
                    damage: damage,
                    isCounter: isCounter,
                    isFlanking: isFlanking);
            }

            public static EnemyPlaybackStep CreateBossPhase(string bossId)
            {
                return new EnemyPlaybackStep(EnemyStepKind.BossPhase, unitId: bossId);
            }

            public static EnemyPlaybackStep CreateDefeated(string unitId)
            {
                return new EnemyPlaybackStep(EnemyStepKind.Defeated, unitId: unitId);
            }
        }

        private sealed class PlaybackUnitState
        {
            public readonly string UnitId;
            public readonly Faction Faction;
            public readonly UnitClass UnitClass;
            public HexCoord Position;
            public int Hp;
            public readonly int MaxHp;
            public bool IsAlive;
            public bool IsEnraged;
            public bool IsImmune;
            public int RemainingDamageBlocks;
            public bool HasAttackBuff;
            public bool HasGuard;

            public PlaybackUnitState(
                string unitId,
                Faction faction,
                UnitClass unitClass,
                HexCoord position,
                int hp,
                int maxHp,
                bool isAlive,
                bool isEnraged,
                bool isImmune,
                int remainingDamageBlocks,
                bool hasAttackBuff,
                bool hasGuard)
            {
                UnitId = unitId;
                Faction = faction;
                UnitClass = unitClass;
                Position = position;
                Hp = hp;
                MaxHp = maxHp;
                IsAlive = isAlive;
                IsEnraged = isEnraged;
                IsImmune = isImmune;
                RemainingDamageBlocks = remainingDamageBlocks;
                HasAttackBuff = hasAttackBuff;
                HasGuard = hasGuard;
            }
        }

        private sealed class UnitVisualHandle
        {
            public readonly Transform Root;
            public readonly Transform VisualAnchor;
            public readonly SpriteRenderer PedestalRenderer;
            public readonly SpriteRenderer BodyRenderer;
            public readonly bool HasCustomSprite;
            public readonly Transform HpFillTransform;
            public readonly SpriteRenderer HpFillRenderer;
            public readonly float HpFillFullWidth;
            public readonly float HpFillHeight;
            public readonly float HpBarY;
            public readonly SpriteRenderer GuardBadgeRenderer;
            public readonly SpriteRenderer ReadySkillEmblemRenderer;
            public readonly float ReadySkillEmblemBaseScale;
            public readonly SpriteRenderer StatusAuraRenderer;
            public readonly float StatusAuraBaseScale;
            public readonly SpriteRenderer EnrageAuraRenderer;
            public readonly float EnrageAuraBaseScale;

            public UnitVisualHandle(
                Transform root,
                Transform visualAnchor,
                SpriteRenderer pedestalRenderer,
                SpriteRenderer bodyRenderer,
                bool hasCustomSprite,
                Transform hpFillTransform,
                SpriteRenderer hpFillRenderer,
                float hpFillFullWidth,
                float hpFillHeight,
                float hpBarY,
                SpriteRenderer guardBadgeRenderer,
                SpriteRenderer readySkillEmblemRenderer,
                float readySkillEmblemBaseScale,
                SpriteRenderer statusAuraRenderer,
                float statusAuraBaseScale,
                SpriteRenderer enrageAuraRenderer,
                float enrageAuraBaseScale)
            {
                Root = root;
                VisualAnchor = visualAnchor;
                PedestalRenderer = pedestalRenderer;
                BodyRenderer = bodyRenderer;
                HasCustomSprite = hasCustomSprite;
                HpFillTransform = hpFillTransform;
                HpFillRenderer = hpFillRenderer;
                HpFillFullWidth = hpFillFullWidth;
                HpFillHeight = hpFillHeight;
                HpBarY = hpBarY;
                GuardBadgeRenderer = guardBadgeRenderer;
                ReadySkillEmblemRenderer = readySkillEmblemRenderer;
                ReadySkillEmblemBaseScale = readySkillEmblemBaseScale;
                StatusAuraRenderer = statusAuraRenderer;
                StatusAuraBaseScale = statusAuraBaseScale;
                EnrageAuraRenderer = enrageAuraRenderer;
                EnrageAuraBaseScale = enrageAuraBaseScale;
            }
        }

        private sealed class DefenseStructureVisualHandle
        {
            public readonly string StructureId;
            public readonly Transform Root;
            public readonly Transform VisualAnchor;
            public readonly SpriteRenderer BodyRenderer;
            public readonly Transform HpFillTransform;
            public readonly SpriteRenderer HpFillRenderer;
            public readonly float HpFillFullWidth;
            public readonly float HpFillHeight;
            public readonly float HpBarY;
            public readonly TextMesh HpLabelMesh;

            public DefenseStructureVisualHandle(
                string structureId,
                Transform root,
                Transform visualAnchor,
                SpriteRenderer bodyRenderer,
                Transform hpFillTransform,
                SpriteRenderer hpFillRenderer,
                float hpFillFullWidth,
                float hpFillHeight,
                float hpBarY,
                TextMesh hpLabelMesh)
            {
                StructureId = structureId;
                Root = root;
                VisualAnchor = visualAnchor;
                BodyRenderer = bodyRenderer;
                HpFillTransform = hpFillTransform;
                HpFillRenderer = hpFillRenderer;
                HpFillFullWidth = hpFillFullWidth;
                HpFillHeight = hpFillHeight;
                HpBarY = hpBarY;
                HpLabelMesh = hpLabelMesh;
            }
        }

        private sealed class MoveAnimationState
        {
            public readonly string UnitId;
            public readonly Transform TargetTransform;
            public readonly List<Vector3> Waypoints;
            public readonly float StepDuration;
            public int SegmentIndex;
            public float Elapsed;

            public MoveAnimationState(string unitId, Transform targetTransform, List<Vector3> waypoints, float stepDuration)
            {
                UnitId = unitId;
                TargetTransform = targetTransform;
                Waypoints = waypoints;
                StepDuration = stepDuration;
            }
        }

        private sealed class TileFlashState
        {
            public readonly SpriteRenderer Renderer;
            public readonly Color BaseColor;
            public readonly float Duration;
            public float Elapsed;

            public TileFlashState(SpriteRenderer renderer, Color baseColor, float duration)
            {
                Renderer = renderer;
                BaseColor = baseColor;
                Duration = duration;
            }
        }

        private sealed class TransientSpriteVfxState
        {
            public readonly Transform Transform;
            public readonly SpriteRenderer Renderer;
            public readonly Vector3 StartPos;
            public readonly Vector3 EndPos;
            public readonly Vector3 StartScale;
            public readonly Vector3 EndScale;
            public readonly float RotationSpeedDeg;
            public readonly Color BaseColor;
            public readonly float Duration;
            public float Elapsed;

            public TransientSpriteVfxState(
                Transform transform,
                SpriteRenderer renderer,
                Vector3 startPos,
                Vector3 endPos,
                Vector3 startScale,
                Vector3 endScale,
                float rotationSpeedDeg,
                Color baseColor,
                float duration)
            {
                Transform = transform;
                Renderer = renderer;
                StartPos = startPos;
                EndPos = endPos;
                StartScale = startScale;
                EndScale = endScale;
                RotationSpeedDeg = rotationSpeedDeg;
                BaseColor = baseColor;
                Duration = Mathf.Max(0.08f, duration);
            }
        }

        private enum UnitMotionKind
        {
            Lunge = 0,
            Shake = 1,
            Thump = 2
        }

        private sealed class UnitMotionVfxState
        {
            public readonly string UnitId;
            public readonly Transform Anchor;
            public readonly UnitMotionKind Kind;
            public readonly Vector3 Offset;
            public readonly float Amplitude;
            public readonly float Duration;
            public float Elapsed;

            private UnitMotionVfxState(
                string unitId,
                Transform anchor,
                UnitMotionKind kind,
                Vector3 offset,
                float amplitude,
                float duration)
            {
                UnitId = unitId;
                Anchor = anchor;
                Kind = kind;
                Offset = offset;
                Amplitude = amplitude;
                Duration = Mathf.Max(0.08f, duration);
            }

            public static UnitMotionVfxState CreateLunge(string unitId, Transform anchor, Vector3 offset, float duration)
            {
                return new UnitMotionVfxState(unitId, anchor, UnitMotionKind.Lunge, offset, 0f, duration);
            }

            public static UnitMotionVfxState CreateShake(string unitId, Transform anchor, float amplitude, float duration)
            {
                return new UnitMotionVfxState(unitId, anchor, UnitMotionKind.Shake, Vector3.zero, amplitude, duration);
            }

            public static UnitMotionVfxState CreateThump(string unitId, Transform anchor, float peakScale, float duration)
            {
                return new UnitMotionVfxState(unitId, anchor, UnitMotionKind.Thump, Vector3.zero, peakScale, duration);
            }
        }

        private sealed class FloatingTextState
        {
            public readonly Transform Transform;
            public readonly TextMesh TextMesh;
            public readonly float Lifetime;
            public readonly float BaseScale;
            public float Elapsed;

            public FloatingTextState(Transform transform, TextMesh textMesh, float lifetime, float baseScale)
            {
                Transform = transform;
                TextMesh = textMesh;
                Lifetime = lifetime;
                BaseScale = baseScale;
            }
        }
    }
}
