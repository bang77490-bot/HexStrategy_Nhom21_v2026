using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;

namespace HexStrategy.App.View
{
    public sealed partial class BattleView
    {
        public readonly struct IdleBreathingProfile
        {
            public readonly float CycleSeconds;
            public readonly float VerticalAmplitude;
            public readonly float HorizontalAmplitude;
            public readonly float SwayDegrees;

            public IdleBreathingProfile(
                float cycleSeconds,
                float verticalAmplitude,
                float horizontalAmplitude,
                float swayDegrees = 0f)
            {
                CycleSeconds = cycleSeconds;
                VerticalAmplitude = verticalAmplitude;
                HorizontalAmplitude = horizontalAmplitude;
                SwayDegrees = swayDegrees;
            }
        }

        public readonly struct MarchStepSample
        {
            public readonly float HorizontalProgress;
            public readonly float LiftHeight;
            public readonly float ForwardLeanDeg;
            public readonly float ScaleX;
            public readonly float ScaleY;
            public readonly bool IsBootPlantPhase;

            public MarchStepSample(
                float horizontalProgress,
                float liftHeight,
                float forwardLeanDeg,
                float scaleX,
                float scaleY,
                bool isBootPlantPhase)
            {
                HorizontalProgress = horizontalProgress;
                LiftHeight = liftHeight;
                ForwardLeanDeg = forwardLeanDeg;
                ScaleX = scaleX;
                ScaleY = scaleY;
                IsBootPlantPhase = isBootPlantPhase;
            }
        }

        public readonly struct WeightedAttackSample
        {
            public readonly float ForwardProgress;
            public readonly float LeanProgress;
            public readonly float ScaleX;
            public readonly float ScaleY;

            public WeightedAttackSample(
                float forwardProgress,
                float leanProgress,
                float scaleX,
                float scaleY)
            {
                ForwardProgress = forwardProgress;
                LeanProgress = leanProgress;
                ScaleX = scaleX;
                ScaleY = scaleY;
            }
        }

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
            public readonly UnitClass UnitClass;
            public readonly Transform Root;
            public readonly Transform VisualAnchor;
            public readonly Transform BodyPivot;
            public readonly SpriteRenderer GroundShadowRenderer;
            public readonly Vector3 BaseShadowScale;
            public readonly SpriteRenderer PedestalRenderer;
            public readonly SpriteRenderer BodyRenderer;
            public readonly bool HasCustomSprite;
            public readonly SpriteRenderer HpBarRimRenderer;
            public readonly SpriteRenderer HpBarBgRenderer;
            public readonly Transform HpFillTransform;
            public readonly SpriteRenderer HpFillRenderer;
            public readonly float HpFillFullWidth;
            public readonly float HpFillHeight;
            public readonly float HpBarY;
            public readonly SpriteRenderer GuardBadgeRenderer;
            public readonly SpriteRenderer ReadySkillEmblemRenderer;
            public readonly float ReadySkillEmblemBaseScale;
            public readonly MeshRenderer ClassLabelRenderer;
            public readonly SpriteRenderer StatusAuraRenderer;
            public readonly float StatusAuraBaseScale;
            public readonly SpriteRenderer EnrageAuraRenderer;
            public readonly float EnrageAuraBaseScale;
            public readonly float FootGroundY;
            public readonly float IdlePhaseOffset;

            public int FacingSign = 1;
            public bool HasActedVisual;
            public bool IsEnragedVisual;
            public Color BaseBodyColor = Color.white;
            public float HitFlashTimer;
            public float HitFlashDuration;
            public Color HitFlashColor = Color.white;
            public int LastDisplayedHp;
            public float MotionScaleX = 1f;
            public float MotionScaleY = 1f;
            public float MotionTiltDeg;
            public bool IsMovingVisual;

            public UnitVisualHandle(
                UnitClass unitClass,
                Transform root,
                Transform visualAnchor,
                Transform bodyPivot,
                SpriteRenderer groundShadowRenderer,
                Vector3 baseShadowScale,
                SpriteRenderer pedestalRenderer,
                SpriteRenderer bodyRenderer,
                bool hasCustomSprite,
                SpriteRenderer hpBarRimRenderer,
                SpriteRenderer hpBarBgRenderer,
                Transform hpFillTransform,
                SpriteRenderer hpFillRenderer,
                float hpFillFullWidth,
                float hpFillHeight,
                float hpBarY,
                SpriteRenderer guardBadgeRenderer,
                SpriteRenderer readySkillEmblemRenderer,
                float readySkillEmblemBaseScale,
                MeshRenderer classLabelRenderer,
                SpriteRenderer statusAuraRenderer,
                float statusAuraBaseScale,
                SpriteRenderer enrageAuraRenderer,
                float enrageAuraBaseScale,
                float footGroundY,
                float idlePhaseOffset,
                int initialFacingSign,
                int initialHp)
            {
                UnitClass = unitClass;
                Root = root;
                VisualAnchor = visualAnchor;
                BodyPivot = bodyPivot;
                GroundShadowRenderer = groundShadowRenderer;
                BaseShadowScale = baseShadowScale;
                PedestalRenderer = pedestalRenderer;
                BodyRenderer = bodyRenderer;
                HasCustomSprite = hasCustomSprite;
                HpBarRimRenderer = hpBarRimRenderer;
                HpBarBgRenderer = hpBarBgRenderer;
                HpFillTransform = hpFillTransform;
                HpFillRenderer = hpFillRenderer;
                HpFillFullWidth = hpFillFullWidth;
                HpFillHeight = hpFillHeight;
                HpBarY = hpBarY;
                GuardBadgeRenderer = guardBadgeRenderer;
                ReadySkillEmblemRenderer = readySkillEmblemRenderer;
                ReadySkillEmblemBaseScale = readySkillEmblemBaseScale;
                ClassLabelRenderer = classLabelRenderer;
                StatusAuraRenderer = statusAuraRenderer;
                StatusAuraBaseScale = statusAuraBaseScale;
                EnrageAuraRenderer = enrageAuraRenderer;
                EnrageAuraBaseScale = enrageAuraBaseScale;
                FootGroundY = footGroundY;
                IdlePhaseOffset = idlePhaseOffset;
                FacingSign = initialFacingSign >= 0 ? 1 : -1;
                LastDisplayedHp = initialHp;
            }
        }

        private sealed class DefenseStructureVisualHandle
        {
            public readonly string StructureId;
            public readonly Transform Root;
            public readonly Transform VisualAnchor;
            public readonly SpriteRenderer GroundShadowRenderer;
            public readonly SpriteRenderer PedestalRenderer;
            public readonly SpriteRenderer BodyRenderer;
            public readonly SpriteRenderer HpBarRimRenderer;
            public readonly SpriteRenderer HpBarBgRenderer;
            public readonly Transform HpFillTransform;
            public readonly SpriteRenderer HpFillRenderer;
            public readonly float HpFillFullWidth;
            public readonly float HpFillHeight;
            public readonly float HpBarY;
            public readonly TextMesh HpLabelMesh;
            public readonly MeshRenderer HpLabelRenderer;

            public DefenseStructureVisualHandle(
                string structureId,
                Transform root,
                Transform visualAnchor,
                SpriteRenderer groundShadowRenderer,
                SpriteRenderer pedestalRenderer,
                SpriteRenderer bodyRenderer,
                SpriteRenderer hpBarRimRenderer,
                SpriteRenderer hpBarBgRenderer,
                Transform hpFillTransform,
                SpriteRenderer hpFillRenderer,
                float hpFillFullWidth,
                float hpFillHeight,
                float hpBarY,
                TextMesh hpLabelMesh,
                MeshRenderer hpLabelRenderer)
            {
                StructureId = structureId;
                Root = root;
                VisualAnchor = visualAnchor;
                GroundShadowRenderer = groundShadowRenderer;
                PedestalRenderer = pedestalRenderer;
                BodyRenderer = bodyRenderer;
                HpBarRimRenderer = hpBarRimRenderer;
                HpBarBgRenderer = hpBarBgRenderer;
                HpFillTransform = hpFillTransform;
                HpFillRenderer = hpFillRenderer;
                HpFillFullWidth = hpFillFullWidth;
                HpFillHeight = hpFillHeight;
                HpBarY = hpBarY;
                HpLabelMesh = hpLabelMesh;
                HpLabelRenderer = hpLabelRenderer;
            }
        }

        private sealed class MoveAnimationState
        {
            public readonly string UnitId;
            public readonly Transform TargetTransform;
            public readonly List<Vector3> Waypoints;
            public readonly float StepDuration;
            public readonly UnitClass UnitClass;
            public readonly bool IsRetreatHop;
            public readonly bool FacingLocked;
            public int SegmentIndex;
            public int LastDustSegment = -1;
            public int LastLandingDustSegment = -1;
            public float Elapsed;

            public MoveAnimationState(
                string unitId,
                Transform targetTransform,
                List<Vector3> waypoints,
                float stepDuration,
                UnitClass unitClass,
                bool isRetreatHop = false)
            {
                UnitId = unitId;
                TargetTransform = targetTransform;
                Waypoints = waypoints;
                StepDuration = stepDuration;
                UnitClass = unitClass;
                IsRetreatHop = isRetreatHop;
                FacingLocked = isRetreatHop;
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
            public readonly float Delay;
            public readonly float ArcHeight;
            public readonly bool AlignRotationToVelocity;
            public readonly bool UseLinearPosition;
            public readonly float AlphaFadeStart;
            public float Elapsed;
            public Vector3 PreviousPos;

            public TransientSpriteVfxState(
                Transform transform,
                SpriteRenderer renderer,
                Vector3 startPos,
                Vector3 endPos,
                Vector3 startScale,
                Vector3 endScale,
                float rotationSpeedDeg,
                Color baseColor,
                float duration,
                float delay = 0f,
                float arcHeight = 0f,
                bool alignRotationToVelocity = false,
                bool useLinearPosition = false,
                float alphaFadeStart = 0.0f)
            {
                Transform = transform;
                Renderer = renderer;
                StartPos = startPos;
                EndPos = endPos;
                StartScale = startScale;
                EndScale = endScale;
                RotationSpeedDeg = rotationSpeedDeg;
                BaseColor = baseColor;
                Duration = Mathf.Max(0.06f, duration);
                Delay = Mathf.Max(0f, delay);
                ArcHeight = arcHeight;
                AlignRotationToVelocity = alignRotationToVelocity;
                UseLinearPosition = useLinearPosition;
                AlphaFadeStart = Mathf.Clamp(alphaFadeStart, 0f, 0.95f);
                PreviousPos = startPos;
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
            public readonly float LeanAngleDeg;
            public readonly float ScaleX;
            public readonly float ScaleY;
            public readonly float Duration;
            public readonly float WindupRatio;
            public readonly float StrikeEndRatio;
            public readonly float WindupPullbackRatio;
            public float Elapsed;

            private UnitMotionVfxState(
                string unitId,
                Transform anchor,
                UnitMotionKind kind,
                Vector3 offset,
                float amplitude,
                float leanAngleDeg,
                float scaleX,
                float scaleY,
                float duration,
                float windupRatio = 0.28f,
                float strikeEndRatio = 0.54f,
                float windupPullbackRatio = 0.34f)
            {
                UnitId = unitId;
                Anchor = anchor;
                Kind = kind;
                Offset = offset;
                Amplitude = amplitude;
                LeanAngleDeg = leanAngleDeg;
                ScaleX = scaleX;
                ScaleY = scaleY;
                Duration = Mathf.Max(0.08f, duration);
                WindupRatio = Mathf.Clamp(windupRatio, 0.10f, 0.45f);
                StrikeEndRatio = Mathf.Clamp(strikeEndRatio, WindupRatio + 0.12f, 0.85f);
                WindupPullbackRatio = Mathf.Clamp(windupPullbackRatio, 0f, 0.80f);
            }

            public static UnitMotionVfxState CreateLunge(
                string unitId,
                Transform anchor,
                Vector3 offset,
                float duration,
                float leanAngleDeg = 0f,
                float windupRatio = 0.28f,
                float strikeEndRatio = 0.54f,
                float windupPullbackRatio = 0.34f)
            {
                return new UnitMotionVfxState(
                    unitId,
                    anchor,
                    UnitMotionKind.Lunge,
                    offset,
                    amplitude: 0f,
                    leanAngleDeg: leanAngleDeg,
                    scaleX: 1.025f,
                    scaleY: 0.975f,
                    duration: duration,
                    windupRatio: windupRatio,
                    strikeEndRatio: strikeEndRatio,
                    windupPullbackRatio: windupPullbackRatio);
            }

            public static UnitMotionVfxState CreateShake(string unitId, Transform anchor, float amplitude, float duration)
            {
                return new UnitMotionVfxState(
                    unitId,
                    anchor,
                    UnitMotionKind.Shake,
                    Vector3.zero,
                    amplitude,
                    leanAngleDeg: 0f,
                    scaleX: 1.025f,
                    scaleY: 0.975f,
                    duration: duration);
            }

            public static UnitMotionVfxState CreateThump(
                string unitId,
                Transform anchor,
                float peakScaleX,
                float peakScaleY,
                float duration)
            {
                return new UnitMotionVfxState(
                    unitId,
                    anchor,
                    UnitMotionKind.Thump,
                    Vector3.zero,
                    amplitude: peakScaleY,
                    leanAngleDeg: 0f,
                    scaleX: peakScaleX,
                    scaleY: peakScaleY,
                    duration: duration);
            }
        }

        private sealed class FloatingTextState
        {
            public readonly Transform Transform;
            public readonly TextMesh TextMesh;
            public readonly TextMesh ShadowMesh;
            public readonly float Lifetime;
            public readonly float BaseScale;
            public float Elapsed;

            public FloatingTextState(
                Transform transform,
                TextMesh textMesh,
                TextMesh shadowMesh,
                float lifetime,
                float baseScale)
            {
                Transform = transform;
                TextMesh = textMesh;
                ShadowMesh = shadowMesh;
                Lifetime = lifetime;
                BaseScale = baseScale;
            }
        }
    }
}
