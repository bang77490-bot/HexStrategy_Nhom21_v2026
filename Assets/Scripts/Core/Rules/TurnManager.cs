using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Rules
{
    public sealed class TurnManager
    {
        private readonly BattleSession _session;
        private readonly MoveValidator _validator;
        private readonly RuleEngine _ruleEngine;
        private readonly IPathfinder _pathfinder;
        private readonly VictoryEvaluator _victoryEvaluator;
        private readonly ScoreCalculator _scoreCalculator;
        private readonly IReadOnlyDictionary<AIType, IAIStrategy> _aiStrategies;
        private readonly List<IGameObserver> _observers;

        public TurnManager(
            BattleSession session,
            MoveValidator validator,
            RuleEngine ruleEngine,
            IPathfinder pathfinder,
            VictoryEvaluator victoryEvaluator,
            ScoreCalculator scoreCalculator,
            IReadOnlyDictionary<AIType, IAIStrategy> aiStrategies)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));
            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _victoryEvaluator = victoryEvaluator ?? throw new ArgumentNullException(nameof(victoryEvaluator));
            _scoreCalculator = scoreCalculator ?? throw new ArgumentNullException(nameof(scoreCalculator));
            _aiStrategies = aiStrategies ?? throw new ArgumentNullException(nameof(aiStrategies));
            _observers = new List<IGameObserver>();
        }

        public BattleSession Session => _session;

        public void Subscribe(IGameObserver observer)
        {
            if (observer == null || _observers.Contains(observer))
            {
                return;
            }

            _observers.Add(observer);
        }

        public void Unsubscribe(IGameObserver observer)
        {
            if (observer == null)
            {
                return;
            }

            _observers.Remove(observer);
        }

        public void StartBattle()
        {
            NotifyTurnChanged(_session.CurrentRound, _session.CurrentPhase);
        }

        public void ExecutePlayerMove(string unitId, HexCoord dest)
        {
            EnsurePlayerPhase();
            Unit unit = RequireUnit(unitId);
            _validator.ValidateMove(_session, unit, dest);

            IReadOnlyDictionary<HexCoord, int> reachable = _pathfinder.GetReachableTiles(_session.Grid, unit);
            int moveCost = reachable[dest];
            IReadOnlyList<HexCoord> path = _pathfinder.FindShortestPath(_session.Grid, unit, dest, ignoreMoveLimit: false);

            _session.Grid.MoveUnit(unit, dest);
            unit.MoveTo(dest, moveCost);

            NotifyUnitMoved(unit.Id, path);
        }

        public void ExecutePlayerAttack(string attackerId, string targetId)
        {
            EnsurePlayerPhase();
            Unit attacker = RequireUnit(attackerId);
            Unit target = RequireUnit(targetId);
            _validator.ValidateAttack(_session, attacker, target);

            CombatResolution resolution = _ruleEngine.ResolveAttack(_session, attacker, target);
            if (attacker.IsAlive)
            {
                attacker.MarkActed();
            }

            _session.RemoveDefeatedFromGrid();
            NotifyCombatResolution(resolution);

            EvaluateAndAdvanceIfNeeded();
        }

        public void ExecutePlayerSkill(string casterId, string skillId, HexCoord targetCoord)
        {
            EnsurePlayerPhase();
            Unit caster = RequireUnit(casterId);
            _validator.ValidateSkill(_session, caster, skillId, targetCoord);

            ISkill skill = caster.GetSkillById(skillId);
            SkillExecutionResult result = skill.Execute(_session, caster, targetCoord);
            if (caster.IsAlive)
            {
                caster.MarkActed();
            }

            _session.RemoveDefeatedFromGrid();
            NotifySkillResult(result);

            EvaluateAndAdvanceIfNeeded();
        }

        public void ExecutePlayerWait(string unitId)
        {
            EnsurePlayerPhase();
            Unit unit = RequireUnit(unitId);
            if (unit.Faction != Faction.Player || !unit.IsAlive || unit.HasActed)
            {
                throw new InvalidMoveException($"Unit '{unitId}' cannot wait in its current state.");
            }

            unit.MarkActed();
            EvaluateAndAdvanceIfNeeded();
        }

        public void EndPlayerTurn()
        {
            EnsurePlayerPhase();
            BeginEnemyPhase();
        }

        public void ExecuteEnemyPhase()
        {
            if (_session.CurrentPhase != TurnPhase.EnemyPhase)
            {
                throw new InvalidMoveException(
                    $"ExecuteEnemyPhase can only run during EnemyPhase, current phase is {_session.CurrentPhase}.");
            }

            IReadOnlyList<Unit> aliveEnemies = _session.GetAliveUnits(Faction.Enemy);
            var orderedEnemies = new List<Unit>(aliveEnemies);
            orderedEnemies.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.Ordinal));

            for (int i = 0; i < orderedEnemies.Count; i++)
            {
                orderedEnemies[i].TickTurnStart();
            }

            for (int i = 0; i < orderedEnemies.Count; i++)
            {
                Unit enemy = orderedEnemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                if (!enemy.AIType.HasValue || !_aiStrategies.TryGetValue(enemy.AIType.Value, out IAIStrategy strategy))
                {
                    throw new InvalidLevelDataException(
                        $"No IAIStrategy registered for enemy '{enemy.Id}' with AIType '{enemy.AIType}'.");
                }

                AIAction action = strategy.DecideAction(_session, enemy);
                ApplyAIAction(enemy, action);

                if (CheckAndFinalizeOutcome(isEndOfEnemyPhase: false))
                {
                    return;
                }
            }

            if (CheckAndFinalizeOutcome(isEndOfEnemyPhase: true))
            {
                return;
            }

            _session.AdvanceRound();
            _session.SetPhase(TurnPhase.PlayerPhase);

            IReadOnlyList<Unit> alivePlayers = _session.GetAliveUnits(Faction.Player);
            for (int i = 0; i < alivePlayers.Count; i++)
            {
                alivePlayers[i].TickTurnStart();
            }

            NotifyTurnChanged(_session.CurrentRound, TurnPhase.PlayerPhase);
        }

        private void ApplyAIAction(Unit enemy, AIAction action)
        {
            if (action.MoveDestination != enemy.Position)
            {
                IReadOnlyDictionary<HexCoord, int> reachable = _pathfinder.GetReachableTiles(_session.Grid, enemy);
                if (reachable.TryGetValue(action.MoveDestination, out int moveCost))
                {
                    IReadOnlyList<HexCoord> path = action.MovePath != null && action.MovePath.Count > 0
                        ? action.MovePath
                        : _pathfinder.FindShortestPath(_session.Grid, enemy, action.MoveDestination, ignoreMoveLimit: false);

                    _session.Grid.MoveUnit(enemy, action.MoveDestination);
                    enemy.MoveTo(action.MoveDestination, moveCost);
                    NotifyUnitMoved(enemy.Id, path);
                }
            }

            switch (action.ActionType)
            {
                case AIActionType.Attack:
                    HexTile targetTile = _session.Grid.GetTile(action.TargetCoord.Value);
                    Unit target = targetTile.Occupant;
                    if (target != null && target.IsAlive && target.Faction != enemy.Faction)
                    {
                        _validator.ValidateAttack(_session, enemy, target);
                        CombatResolution resolution = _ruleEngine.ResolveAttack(_session, enemy, target);
                        if (enemy.IsAlive)
                        {
                            enemy.MarkActed();
                        }

                        _session.RemoveDefeatedFromGrid();
                        NotifyCombatResolution(resolution);
                    }
                    else if (enemy.IsAlive)
                    {
                        enemy.MarkActed();
                    }

                    break;

                case AIActionType.UseSkill:
                    ISkill skill = enemy.GetSkillById(action.SkillId);
                    if (skill != null && skill.CanExecute(_session, enemy, action.TargetCoord.Value))
                    {
                        SkillExecutionResult result = skill.Execute(_session, enemy, action.TargetCoord.Value);
                        if (enemy.IsAlive)
                        {
                            enemy.MarkActed();
                        }

                        _session.RemoveDefeatedFromGrid();
                        NotifySkillResult(result);
                    }
                    else if (enemy.IsAlive)
                    {
                        enemy.MarkActed();
                    }

                    break;

                case AIActionType.Wait:
                default:
                    if (enemy.IsAlive)
                    {
                        enemy.MarkActed();
                    }

                    break;
            }
        }

        private void EvaluateAndAdvanceIfNeeded()
        {
            if (CheckAndFinalizeOutcome(isEndOfEnemyPhase: false))
            {
                return;
            }

            if (AreAllPlayerUnitsActed())
            {
                BeginEnemyPhase();
            }
        }

        private void BeginEnemyPhase()
        {
            _session.SetPhase(TurnPhase.EnemyPhase);
            NotifyTurnChanged(_session.CurrentRound, TurnPhase.EnemyPhase);
            ExecuteEnemyPhase();
        }

        private bool AreAllPlayerUnitsActed()
        {
            IReadOnlyList<Unit> alivePlayers = _session.GetAliveUnits(Faction.Player);
            for (int i = 0; i < alivePlayers.Count; i++)
            {
                if (!alivePlayers[i].HasActed)
                {
                    return false;
                }
            }

            return true;
        }

        private bool CheckAndFinalizeOutcome(bool isEndOfEnemyPhase)
        {
            BattleOutcome outcome = _victoryEvaluator.Evaluate(_session, isEndOfEnemyPhase);
            if (outcome == BattleOutcome.Ongoing)
            {
                return false;
            }

            TurnPhase terminalPhase = outcome == BattleOutcome.Victory ? TurnPhase.Victory : TurnPhase.Defeat;
            _session.SetPhase(terminalPhase);
            ScoreBreakdown breakdown = _scoreCalculator.Calculate(_session, outcome);
            NotifyBattleEnded(outcome, breakdown);
            return true;
        }

        private void EnsurePlayerPhase()
        {
            if (_session.CurrentPhase != TurnPhase.PlayerPhase)
            {
                throw new InvalidMoveException(
                    $"Player commands are forbidden during phase {_session.CurrentPhase}.");
            }
        }

        private Unit RequireUnit(string unitId)
        {
            Unit unit = _session.GetUnitById(unitId);
            if (unit == null)
            {
                throw new InvalidMoveException($"Unit '{unitId}' does not exist in the current BattleSession.");
            }

            return unit;
        }

        private IGameObserver[] SnapshotObservers()
        {
            return _observers.ToArray();
        }

        private void NotifyUnitMoved(string unitId, IReadOnlyList<HexCoord> path)
        {
            IGameObserver[] snapshot = SnapshotObservers();
            for (int i = 0; i < snapshot.Length; i++)
            {
                snapshot[i].OnUnitMoved(unitId, path);
            }
        }

        private void NotifyCombatResolution(CombatResolution resolution)
        {
            IGameObserver[] snapshot = SnapshotObservers();
            for (int i = 0; i < snapshot.Length; i++)
            {
                snapshot[i].OnUnitDamaged(
                    resolution.AttackerId,
                    resolution.TargetId,
                    resolution.PrimaryDamage,
                    isCounter: false,
                    resolution.IsFlanking);

                if (resolution.CounterDamage > 0)
                {
                    snapshot[i].OnUnitDamaged(
                        resolution.TargetId,
                        resolution.AttackerId,
                        resolution.CounterDamage,
                        isCounter: true,
                        isFlanking: false);
                }

                if (resolution.BossPhaseChanged)
                {
                    snapshot[i].OnBossPhaseChanged(resolution.BossPhaseChangedUnitId);
                }

                if (resolution.TargetDefeated)
                {
                    snapshot[i].OnUnitDefeated(resolution.TargetId);
                }

                if (resolution.AttackerDefeated)
                {
                    snapshot[i].OnUnitDefeated(resolution.AttackerId);
                }
            }
        }

        private void NotifySkillResult(SkillExecutionResult result)
        {
            IGameObserver[] snapshot = SnapshotObservers();
            for (int i = 0; i < snapshot.Length; i++)
            {
                snapshot[i].OnSkillUsed(
                    result.CasterId,
                    result.SkillType,
                    result.TargetCoord,
                    result.CollisionDamage);

                if (result.TargetDisplaced && !string.IsNullOrEmpty(result.TargetUnitId))
                {
                    snapshot[i].OnUnitMoved(
                        result.TargetUnitId,
                        new[] { result.TargetCoord, result.DisplacedTo });
                }

                if (result.BossPhaseChanged && !string.IsNullOrEmpty(result.TargetUnitId))
                {
                    snapshot[i].OnBossPhaseChanged(result.TargetUnitId);
                }

                if (result.TargetDefeated && !string.IsNullOrEmpty(result.TargetUnitId))
                {
                    snapshot[i].OnUnitDefeated(result.TargetUnitId);
                }
            }
        }

        private void NotifyTurnChanged(int round, TurnPhase phase)
        {
            IGameObserver[] snapshot = SnapshotObservers();
            for (int i = 0; i < snapshot.Length; i++)
            {
                snapshot[i].OnTurnChanged(round, phase);
            }
        }

        private void NotifyBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown)
        {
            IGameObserver[] snapshot = SnapshotObservers();
            for (int i = 0; i < snapshot.Length; i++)
            {
                snapshot[i].OnBattleEnded(outcome, breakdown);
            }
        }
    }
}
