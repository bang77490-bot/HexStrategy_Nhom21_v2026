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
        // =====================================================================
        // SEQUENTIAL ENEMY TURN PLAYBACK (PURE PRESENTATION IN APP LAYER)
        // =====================================================================
        private void SnapshotPlaybackStates()
        {
            _playbackUnitStates.Clear();
            _defenseStructurePlaybackHp = _boundSession != null && _boundSession.DefenseStructure != null
                ? _boundSession.DefenseStructure.CurrentHp
                : 0;
            if (_boundSession == null)
            {
                return;
            }

            IReadOnlyList<Unit> units = _boundSession.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                _playbackUnitStates[u.Id] = new PlaybackUnitState(
                    u.Id,
                    u.Faction,
                    u.UnitClass,
                    u.Position,
                    u.CurrentHp,
                    u.MaxHp,
                    u.IsAlive,
                    u.IsEnragedPhase,
                    u.IsDamageImmune(),
                    u.GetRemainingDamageBlocks(),
                    u.GetTotalAttackMultiplier() > 1.001f,
                    u.GetTotalDamageReduction() > 0f || u.GetTotalDefenseBonus() > 0);
            }
        }

        private HexCoord ResolveVisualCoord(string unitId, HexCoord fallbackCoord, bool isPlayback)
        {
            if (isPlayback && !string.IsNullOrEmpty(unitId) &&
                _playbackUnitStates.TryGetValue(unitId, out PlaybackUnitState state))
            {
                return state.Position;
            }

            return fallbackCoord;
        }

        private void RefreshUnitVisualFromPlayback(PlaybackUnitState state)
        {
            if (state == null || !_unitVisuals.TryGetValue(state.UnitId, out UnitVisualHandle handle) || handle.Root == null)
            {
                return;
            }

            if (!state.IsAlive)
            {
                handle.Root.gameObject.SetActive(false);
                return;
            }

            handle.Root.gameObject.SetActive(true);
            handle.IsEnragedVisual = state.IsEnraged;
            handle.LastDisplayedHp = state.Hp;

            float hpRatio = Mathf.Clamp01((float)state.Hp / Mathf.Max(1, state.MaxHp));
            handle.HpFillTransform.localScale = new Vector3(handle.HpFillFullWidth * hpRatio, handle.HpFillHeight, 1f);
            handle.HpFillTransform.localPosition = new Vector3(
                -handle.HpFillFullWidth * 0.5f * (1f - hpRatio),
                handle.HpBarY,
                -0.03f);
            handle.HpFillRenderer.color = hpRatio > 0.5f
                ? new Color(0.24f, 0.86f, 0.36f, 1f)
                : (hpRatio > 0.25f ? new Color(0.96f, 0.78f, 0.18f, 1f) : new Color(0.96f, 0.22f, 0.22f, 1f));

            if (state.IsImmune)
            {
                handle.StatusAuraRenderer.enabled = true;
                handle.StatusAuraRenderer.color = new Color(0.32f, 0.96f, 1.0f, 0.92f);
                handle.GuardBadgeRenderer.enabled = true;
                handle.GuardBadgeRenderer.color = new Color(1.0f, 0.92f, 0.30f, 0.98f);
            }
            else if (state.HasAttackBuff)
            {
                handle.StatusAuraRenderer.enabled = true;
                handle.StatusAuraRenderer.color = new Color(1.0f, 0.44f, 0.16f, 0.92f);
                handle.GuardBadgeRenderer.enabled = true;
                handle.GuardBadgeRenderer.color = new Color(1.0f, 0.42f, 0.16f, 0.98f);
            }
            else if (state.HasGuard)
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

            handle.EnrageAuraRenderer.enabled = state.IsEnraged;
        }

        private void StartEnemyTurnPlayback()
        {
            NormalizeRecordedEnemyQueue();
            _isPlayingEnemyTurn = true;
            _enemyPlaybackIndex = 0;
            _currentEnemyActorId = null;
            _enemyPlaybackWaitTimer = _enemyPlaybackQueue.Count > 0 ? 0.18f : 0.30f;
        }

        private void NormalizeRecordedEnemyQueue()
        {
            // Reorder Archer RetreatShot sequence [Skill(RetreatShot), Move(caster), Damage(caster->target), (Defeated/BossPhase)]
            // into [Skill(RetreatShot), Damage, (Defeated/BossPhase), Move(caster, IsRetreatHop=true)]
            // so the player clearly watches: Aim & Shoot -> Hit Target -> Jump Backward!
            for (int i = 0; i < _enemyPlaybackQueue.Count - 2; i++)
            {
                EnemyPlaybackStep s0 = _enemyPlaybackQueue[i];
                if (s0.Kind != EnemyStepKind.Skill || s0.SkillType != SkillType.RetreatShot)
                {
                    continue;
                }

                EnemyPlaybackStep s1 = _enemyPlaybackQueue[i + 1];
                if (s1.Kind != EnemyStepKind.Move || !string.Equals(s1.UnitId, s0.CasterId, StringComparison.Ordinal))
                {
                    continue;
                }

                s1.IsRetreatHop = true;

                int insertAfter = i + 1;
                int cursor = i + 2;
                while (cursor < _enemyPlaybackQueue.Count)
                {
                    EnemyPlaybackStep candidate = _enemyPlaybackQueue[cursor];
                    bool belongsToRetreatShotHit =
                        (candidate.Kind == EnemyStepKind.Damage && !candidate.IsCounter && string.Equals(candidate.AttackerId, s0.CasterId, StringComparison.Ordinal)) ||
                        candidate.Kind == EnemyStepKind.BossPhase ||
                        candidate.Kind == EnemyStepKind.Defeated;
                    if (!belongsToRetreatShotHit)
                    {
                        break;
                    }

                    insertAfter = cursor;
                    cursor++;
                }

                if (insertAfter > i + 1)
                {
                    _enemyPlaybackQueue.RemoveAt(i + 1);
                    _enemyPlaybackQueue.Insert(insertAfter, s1);
                }
            }
        }

        private void UpdateEnemyPlayback(float dt)
        {
            if (!_isPlayingEnemyTurn || _isPlaybackPaused)
            {
                return;
            }

            if (_activeMoveAnimations.Count > 0)
            {
                return;
            }

            if (_enemyPlaybackWaitTimer > 0f)
            {
                _enemyPlaybackWaitTimer -= dt;
                if (_enemyPlaybackWaitTimer > 0f)
                {
                    return;
                }
            }

            if (_enemyPlaybackIndex >= _enemyPlaybackQueue.Count)
            {
                FinishEnemyTurnPlayback();
                return;
            }

            EnemyPlaybackStep nextStep = _enemyPlaybackQueue[_enemyPlaybackIndex];
            string stepActorId = ResolveStepEnemyActorId(nextStep);
            if (!string.IsNullOrEmpty(stepActorId) &&
                !string.IsNullOrEmpty(_currentEnemyActorId) &&
                !string.Equals(stepActorId, _currentEnemyActorId, StringComparison.Ordinal))
            {
                // Distinct AI unit starting its turn: show brief focus highlight before acting
                _currentEnemyActorId = stepActorId;
                ClearHighlights();
                if (_playbackUnitStates.TryGetValue(stepActorId, out PlaybackUnitState actorState) && actorState.IsAlive)
                {
                    SetTileHighlight(actorState.Position, TileHighlightKind.EnemyActor);
                    _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {FormatUnitDisplayName(stepActorId)} chuẩn bị hành động...");
                }

                _enemyPlaybackWaitTimer = Mathf.Max(0.10f, _enemyUnitSwitchDelay);
                return;
            }

            if (!string.IsNullOrEmpty(stepActorId))
            {
                _currentEnemyActorId = stepActorId;
            }

            _enemyPlaybackIndex++;
            ExecuteEnemyPlaybackStep(nextStep);
        }

        private void ExecuteEnemyPlaybackStep(EnemyPlaybackStep step)
        {
            switch (step.Kind)
            {
                case EnemyStepKind.Move:
                {
                    ClearHighlights();
                    if (step.Path != null && step.Path.Count > 0)
                    {
                        for (int i = 0; i < step.Path.Count - 1; i++)
                        {
                            SetTileHighlight(step.Path[i], TileHighlightKind.EnemyTarget);
                        }

                        HexCoord dest = step.Path[step.Path.Count - 1];
                        SetTileHighlight(dest, TileHighlightKind.EnemyActor);

                        if (step.IsRetreatHop)
                        {
                            _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {FormatUnitDisplayName(step.UnitId)}: Nhảy lùi giữ khoảng cách!");
                            SpawnFloatingText(step.Path[0], "NHẢY LÙI", new Color(0.42f, 0.96f, 0.88f, 1f), 0.65f, 0.88f);
                        }
                        else
                        {
                            _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {FormatUnitDisplayName(step.UnitId)}: Di chuyển");
                            SpawnFloatingText(step.Path[0], "DI CHUYỂN", new Color(1.0f, 0.84f, 0.34f, 1f), 0.62f, 0.85f);
                        }

                        if (_playbackUnitStates.TryGetValue(step.UnitId, out PlaybackUnitState movedState))
                        {
                            movedState.Position = dest;
                        }
                    }

                    PlayUnitMovedVisual(step.UnitId, step.Path, isRetreatHopOverride: step.IsRetreatHop, isEnemyStep: true);
                    ForwardUnitMoved(step.UnitId, step.Path);
                    _enemyPlaybackWaitTimer = step.IsRetreatHop
                        ? Mathf.Max(0.18f, _enemyMoveBeatDelay + 0.14f)
                        : Mathf.Max(0.12f, _enemyMoveBeatDelay);
                    break;
                }

                case EnemyStepKind.Skill:
                {
                    ClearHighlights();
                    int healDeltaHint = 0;
                    if (!string.IsNullOrEmpty(step.CasterId) &&
                        _playbackUnitStates.TryGetValue(step.CasterId, out PlaybackUnitState casterState))
                    {
                        SetTileHighlight(casterState.Position, TileHighlightKind.EnemyActor);
                        int prevHp = casterState.Hp;
                        ApplySkillPlaybackStateMutation(step, casterState);
                        if (step.SkillType == SkillType.Heal && casterState.Hp > prevHp)
                        {
                            healDeltaHint = casterState.Hp - prevHp;
                        }
                    }

                    SetTileHighlight(step.TargetCoord, TileHighlightKind.EnemyTarget);
                    _onEnemyActionStatusChanged?.Invoke(
                        $"Lượt AI — {FormatUnitDisplayName(step.CasterId)}: {FormatSkillActionDescription(step.SkillType)}");

                    PlaySkillUsedVisual(step.CasterId, step.SkillType, step.TargetCoord, isPlayback: true);
                    if (healDeltaHint > 0 && _floatingTexts.Count > 0)
                    {
                        FloatingTextState lastText = _floatingTexts[_floatingTexts.Count - 1];
                        if (lastText.TextMesh != null && lastText.TextMesh.text == "+HỒI MÁU")
                        {
                            lastText.TextMesh.text = $"+{healDeltaHint} HP";
                            if (lastText.ShadowMesh != null)
                            {
                                lastText.ShadowMesh.text = lastText.TextMesh.text;
                            }
                        }
                    }

                    ForwardSkillUsed(step.CasterId, step.SkillType, step.TargetCoord);

                    // Co-play immediate skill-triggered hit records in the same visual beat so damage numbers align with skill VFX
                    while (_enemyPlaybackIndex < _enemyPlaybackQueue.Count)
                    {
                        EnemyPlaybackStep follow = _enemyPlaybackQueue[_enemyPlaybackIndex];
                        bool isSkillImpact =
                            (follow.Kind == EnemyStepKind.Damage && !follow.IsCounter &&
                             string.Equals(follow.AttackerId, step.CasterId, StringComparison.Ordinal)) ||
                            follow.Kind == EnemyStepKind.BossPhase ||
                            follow.Kind == EnemyStepKind.Defeated;

                        if (!isSkillImpact)
                        {
                            break;
                        }

                        _enemyPlaybackIndex++;
                        ExecuteImmediateFollowUpStep(follow);
                    }

                    _enemyPlaybackWaitTimer = Mathf.Max(0.28f, _enemyActionBeatDelay);
                    break;
                }

                case EnemyStepKind.Damage:
                {
                    ClearHighlights();
                    if (!string.IsNullOrEmpty(step.AttackerId) &&
                        _playbackUnitStates.TryGetValue(step.AttackerId, out PlaybackUnitState atkState))
                    {
                        SetTileHighlight(atkState.Position, step.IsCounter ? TileHighlightKind.Selected : TileHighlightKind.EnemyActor);
                    }

                    if (!string.IsNullOrEmpty(step.TargetId) &&
                        _playbackUnitStates.TryGetValue(step.TargetId, out PlaybackUnitState tgtState))
                    {
                        SetTileHighlight(tgtState.Position, TileHighlightKind.EnemyTarget);
                    }
                    else if (_boundSession?.DefenseStructure != null &&
                             string.Equals(step.TargetId, _boundSession.DefenseStructure.Id, StringComparison.Ordinal))
                    {
                        SetTileHighlight(_boundSession.DefenseStructure.Position, TileHighlightKind.EnemyTarget);
                    }

                    string attackerName = FormatUnitDisplayName(step.AttackerId);
                    string targetName = FormatUnitDisplayName(step.TargetId);
                    if (step.IsCounter)
                    {
                        _onEnemyActionStatusChanged?.Invoke($"Phản đòn — {attackerName} đáp trả {targetName} (-{step.Damage} HP)");
                    }
                    else if (step.Damage == 0)
                    {
                        _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {attackerName} tấn công {targetName} (BỊ KHIÊN ĐỠ 0 ST!)");
                    }
                    else if (step.IsFlanking)
                    {
                        _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {attackerName} đánh kẹp đôi {targetName} (-{step.Damage} HP!)");
                    }
                    else
                    {
                        _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {attackerName} tấn công {targetName} (-{step.Damage} HP)");
                    }

                    PlayUnitDamagedVisual(step.AttackerId, step.TargetId, step.Damage, step.IsCounter, step.IsFlanking, isPlayback: true);
                    ForwardUnitDamaged(step.AttackerId, step.TargetId, step.Damage, step.IsCounter, step.IsFlanking);

                    while (_enemyPlaybackIndex < _enemyPlaybackQueue.Count)
                    {
                        EnemyPlaybackStep follow = _enemyPlaybackQueue[_enemyPlaybackIndex];
                        if (follow.Kind != EnemyStepKind.BossPhase && follow.Kind != EnemyStepKind.Defeated)
                        {
                            break;
                        }

                        _enemyPlaybackIndex++;
                        ExecuteImmediateFollowUpStep(follow);
                    }

                    _enemyPlaybackWaitTimer = step.IsCounter
                        ? Mathf.Max(0.20f, _enemyCounterBeatDelay)
                        : Mathf.Max(0.28f, _enemyActionBeatDelay);
                    break;
                }

                case EnemyStepKind.BossPhase:
                case EnemyStepKind.Defeated:
                {
                    ExecuteImmediateFollowUpStep(step);
                    _enemyPlaybackWaitTimer = 0.28f;
                    break;
                }
            }
        }

        private void ExecuteImmediateFollowUpStep(EnemyPlaybackStep step)
        {
            switch (step.Kind)
            {
                case EnemyStepKind.Damage:
                    PlayUnitDamagedVisual(step.AttackerId, step.TargetId, step.Damage, step.IsCounter, step.IsFlanking, isPlayback: true);
                    ForwardUnitDamaged(step.AttackerId, step.TargetId, step.Damage, step.IsCounter, step.IsFlanking);
                    break;
                case EnemyStepKind.BossPhase:
                    PlayBossPhaseChangedVisual(step.UnitId, isPlayback: true);
                    ForwardBossPhaseChanged(step.UnitId);
                    break;
                case EnemyStepKind.Defeated:
                    if (_playbackUnitStates.TryGetValue(step.UnitId, out PlaybackUnitState defeatedState))
                    {
                        defeatedState.IsAlive = false;
                    }

                    PlayUnitDefeatedVisual(step.UnitId);
                    ForwardUnitDefeated(step.UnitId);
                    break;
            }
        }

        private void ApplySkillPlaybackStateMutation(EnemyPlaybackStep step, PlaybackUnitState casterState)
        {
            switch (step.SkillType)
            {
                case SkillType.Heal:
                case SkillType.Whirlwind:
                {
                    Unit actual = _boundSession != null ? _boundSession.GetUnitById(step.CasterId) : null;
                    if (actual != null)
                    {
                        int futureDamage = 0;
                        for (int i = _enemyPlaybackIndex; i < _enemyPlaybackQueue.Count; i++)
                        {
                            EnemyPlaybackStep s = _enemyPlaybackQueue[i];
                            if (s.Kind == EnemyStepKind.Damage && string.Equals(s.TargetId, step.CasterId, StringComparison.Ordinal))
                            {
                                futureDamage += s.Damage;
                            }
                        }

                        casterState.Hp = Mathf.Clamp(actual.CurrentHp + futureDamage, casterState.Hp, actual.MaxHp);
                        RefreshUnitVisualFromPlayback(casterState);
                    }

                    break;
                }

                case SkillType.AttackBuff:
                    casterState.HasAttackBuff = true;
                    RefreshUnitVisualFromPlayback(casterState);
                    break;

                case SkillType.Guard:
                    foreach (KeyValuePair<string, PlaybackUnitState> kv in _playbackUnitStates)
                    {
                        PlaybackUnitState st = kv.Value;
                        if (st.IsAlive && st.Faction == casterState.Faction && st.Position.DistanceTo(casterState.Position) <= 1)
                        {
                            st.IsImmune = true;
                            st.RemainingDamageBlocks = 1;
                            RefreshUnitVisualFromPlayback(st);
                        }
                    }

                    break;

                case SkillType.SiegeQuake:
                    casterState.HasGuard = true;
                    RefreshUnitVisualFromPlayback(casterState);
                    break;
            }
        }

        private void FinishEnemyTurnPlayback()
        {
            _isPlayingEnemyTurn = false;
            _enemyPlaybackQueue.Clear();
            _playbackUnitStates.Clear();
            _currentEnemyActorId = null;

            ClearHighlights();
            RefreshAllUnits();
            _onEnemyActionStatusChanged?.Invoke(null);

            if (_hasPendingBattleEnd)
            {
                _hasPendingBattleEnd = false;
                ForwardBattleEnded(_pendingBattleOutcome, _pendingScoreBreakdown);
                return;
            }

            if (_hasPendingTurnChange)
            {
                _hasPendingTurnChange = false;
                if (_pendingNextPhase == TurnPhase.PlayerPhase)
                {
                    SpawnCooldownReadyPulses();
                }

                ForwardTurnChanged(_pendingNextRound, _pendingNextPhase);
            }
        }

        private string ResolveStepEnemyActorId(EnemyPlaybackStep step)
        {
            switch (step.Kind)
            {
                case EnemyStepKind.Move:
                    return step.UnitId;
                case EnemyStepKind.Skill:
                    return step.CasterId;
                case EnemyStepKind.Damage:
                    return step.IsCounter ? null : step.AttackerId;
                default:
                    return null;
            }
        }

        private string FormatUnitDisplayName(string unitId)
        {
            if (string.IsNullOrEmpty(unitId))
            {
                return "Đơn vị";
            }

            if (_boundSession != null &&
                _boundSession.DefenseStructure != null &&
                string.Equals(unitId, _boundSession.DefenseStructure.Id, StringComparison.Ordinal))
            {
                return _boundSession.DefenseStructure.DisplayName;
            }

            Unit unit = _boundSession != null ? _boundSession.GetUnitById(unitId) : null;
            if (unit == null)
            {
                return unitId;
            }

            return $"{unit.Id} [{FormatVietnameseClassName(unit.UnitClass)}]";
        }

        private static string FormatVietnameseClassName(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Sword: return "Kiếm";
                case UnitClass.Axe: return "Rìu";
                case UnitClass.Lance: return "Thương";
                case UnitClass.Archer: return "Cung";
                case UnitClass.Shield: return "Khiên";
                case UnitClass.Boss: return "Boss";
                default: return unitClass.ToString();
            }
        }

        private static string FormatSkillActionDescription(SkillType skillType)
        {
            switch (skillType)
            {
                case SkillType.Heal: return "Hồi máu!";
                case SkillType.Whirlwind: return "Chém Quay 6 ô (+2 HP/địch)!";
                case SkillType.PiercingThrust: return "Đâm Xuyên 2 ô (-1 MP lượt sau)!";
                case SkillType.AttackBuff: return "Kích hoạt Tăng Công!";
                case SkillType.Guard: return "Bật Khiên Đỡ 1 Đòn cho đồng minh 1 ô kề!";
                case SkillType.RetreatShot: return "Bắn & Nhảy lùi!";
                case SkillType.SiegeQuake: return "Tung Địa Chấn Thiết Giáp!";
                case SkillType.StoneBarrage: return "Pháo Bắn Đá!";
                case SkillType.FireArrowVolley: return "Mưa Tên Lửa!";
                default: return skillType.ToString();
            }
        }

        private void ForwardUnitMoved(string unitId, IReadOnlyList<HexCoord> path)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnUnitMoved(unitId, path);
            }
        }

        private void ForwardUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnUnitDamaged(attackerId, targetId, damage, isCounter, isFlanking);
            }
        }

        private void ForwardSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnSkillUsed(casterId, skillType, targetCoord);
            }
        }

        private void ForwardUnitDefeated(string unitId)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnUnitDefeated(unitId);
            }
        }

        private void ForwardBossPhaseChanged(string bossId)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnBossPhaseChanged(bossId);
            }
        }

        private void ForwardTurnChanged(int round, TurnPhase phase)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnTurnChanged(round, phase);
            }
        }

        private void ForwardBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnBattleEnded(outcome, breakdown);
            }
        }
    }
}
