using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Entities
{
    public sealed class BattleSession
    {
        private readonly string _levelId;
        private readonly int _levelIndex;
        private readonly HexGrid _grid;
        private readonly List<Unit> _units;
        private readonly ObjectiveType _objectiveType;
        private readonly int _targetTurns;
        private readonly int _parTurns;
        private readonly int _maxTurnLimit;
        private readonly int _baseClearScore;
        private int _currentRound;
        private TurnPhase _currentPhase;
        private readonly BattleMetrics _metrics;

        public BattleSession(LevelDefinition level, BalanceConfig balance)
        {
            if (level == null)
            {
                throw new InvalidLevelDataException("BattleSession requires a non-null LevelDefinition.");
            }

            if (balance == null)
            {
                throw new InvalidLevelDataException("BattleSession requires a non-null BalanceConfig.");
            }

            _levelId = level.LevelId;
            _levelIndex = level.LevelIndex;
            _grid = new HexGrid(
                level.GridWidth,
                level.GridHeight,
                level.BuildSpecialTerrainMap(),
                balance,
                level.DefensePoint);
            _units = new List<Unit>();
            _objectiveType = level.ObjectiveType;
            _targetTurns = level.TargetTurns;
            _parTurns = level.ParTurns;
            _maxTurnLimit = level.MaxTurnLimit;
            _baseClearScore = level.BaseClearScore;
            _currentRound = 1;
            _currentPhase = TurnPhase.PlayerPhase;
            _metrics = new BattleMetrics();
        }

        public string LevelId => _levelId;
        public int LevelIndex => _levelIndex;
        public HexGrid Grid => _grid;
        public IReadOnlyList<Unit> Units => _units;
        public ObjectiveType ObjectiveType => _objectiveType;
        public int TargetTurns => _targetTurns;
        public int ParTurns => _parTurns;
        public int MaxTurnLimit => _maxTurnLimit;
        public int BaseClearScore => _baseClearScore;
        public int CurrentRound => _currentRound;
        public TurnPhase CurrentPhase => _currentPhase;
        public BattleMetrics Metrics => _metrics;

        public void RegisterUnit(Unit unit)
        {
            if (unit == null)
            {
                throw new InvalidMoveException("Cannot register a null unit in BattleSession.");
            }

            for (int i = 0; i < _units.Count; i++)
            {
                if (string.Equals(_units[i].Id, unit.Id, StringComparison.Ordinal))
                {
                    throw new InvalidMoveException($"Duplicate unit id '{unit.Id}' in BattleSession.");
                }
            }

            if (unit.IsAlive)
            {
                _grid.PlaceUnit(unit, unit.Position);
            }

            _units.Add(unit);
        }

        public IReadOnlyList<Unit> GetAliveUnits(Faction faction)
        {
            var alive = new List<Unit>();
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].IsAlive && _units[i].Faction == faction)
                {
                    alive.Add(_units[i]);
                }
            }

            return alive;
        }

        public Unit GetUnitById(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            for (int i = 0; i < _units.Count; i++)
            {
                if (string.Equals(_units[i].Id, id, StringComparison.Ordinal))
                {
                    return _units[i];
                }
            }

            return null;
        }

        public Unit GetBossUnit()
        {
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].UnitClass == UnitClass.Boss)
                {
                    return _units[i];
                }
            }

            return null;
        }

        public void RemoveDefeatedFromGrid()
        {
            for (int i = 0; i < _units.Count; i++)
            {
                if (!_units[i].IsAlive)
                {
                    _grid.RemoveUnit(_units[i]);
                }
            }
        }

        public void SetPhase(TurnPhase nextPhase)
        {
            _currentPhase = nextPhase;
        }

        public void AdvanceRound()
        {
            _currentRound++;
        }

        public BattleSnapshot CreateSnapshot(int unlockedLevelIndex, int campaignTotalScore, DateTime? savedAtUtc = null)
        {
            if (_currentPhase != TurnPhase.PlayerPhase)
            {
                throw new InvalidMoveException(
                    $"Cannot save battle snapshot during phase {_currentPhase}; saving is only allowed in PlayerPhase.");
            }

            var unitSnapshots = new List<UnitSnapshot>(_units.Count);
            for (int i = 0; i < _units.Count; i++)
            {
                Unit unit = _units[i];
                if (!unit.IsAlive)
                {
                    continue;
                }

                var skillStates = new List<SkillStateSnapshot>(unit.Skills.Count);
                for (int s = 0; s < unit.Skills.Count; s++)
                {
                    skillStates.Add(new SkillStateSnapshot(unit.Skills[s].SkillId, unit.Skills[s].CurrentCooldown));
                }

                var buffStates = new List<BuffStateSnapshot>(unit.ActiveBuffs.Count);
                for (int b = 0; b < unit.ActiveBuffs.Count; b++)
                {
                    StatusBuff buff = unit.ActiveBuffs[b];
                    if (!buff.IsExpired)
                    {
                        buffStates.Add(new BuffStateSnapshot(buff.BuffType, buff.DamageReduction, buff.RemainingRounds));
                    }
                }

                unitSnapshots.Add(new UnitSnapshot(
                    unit.Id,
                    unit.Faction,
                    unit.UnitClass,
                    unit.AIType,
                    unit.Position,
                    unit.MaxHp,
                    unit.CurrentHp,
                    unit.Atk,
                    unit.Def,
                    unit.MovePoints,
                    unit.RemainingMovePoints,
                    unit.HasMoved,
                    unit.HasActed,
                    unit.IsEnragedPhase,
                    skillStates,
                    buffStates));
            }

            return new BattleSnapshot(
                "1.0",
                savedAtUtc ?? DateTime.UtcNow,
                _levelId,
                unlockedLevelIndex,
                campaignTotalScore,
                _currentRound,
                _currentPhase,
                _metrics.ToSnapshot(),
                unitSnapshots);
        }

        public static BattleSession FromSnapshot(
            LevelDefinition level,
            BalanceConfig balance,
            BattleSnapshot snapshot,
            IUnitFactory unitFactory)
        {
            if (level == null)
            {
                throw new InvalidLevelDataException("Cannot restore BattleSession with a null LevelDefinition.");
            }

            if (balance == null)
            {
                throw new InvalidLevelDataException("Cannot restore BattleSession with a null BalanceConfig.");
            }

            if (snapshot == null)
            {
                throw new SaveCorruptedException("Cannot restore BattleSession from a null BattleSnapshot.");
            }

            if (unitFactory == null)
            {
                throw new SaveCorruptedException("Cannot restore BattleSession without a valid IUnitFactory.");
            }

            if (!string.Equals(snapshot.LevelId, level.LevelId, StringComparison.Ordinal))
            {
                throw new SaveCorruptedException(
                    $"Snapshot levelId '{snapshot.LevelId}' does not match provided level '{level.LevelId}'.");
            }

            var session = new BattleSession(level, balance);
            session._currentRound = snapshot.CurrentRound;
            session._currentPhase = snapshot.CurrentPhase;
            session._metrics.Restore(
                snapshot.BattleMetrics.EnemyKills,
                snapshot.BattleMetrics.FlankCount,
                snapshot.BattleMetrics.CollisionCount);

            for (int i = 0; i < snapshot.Units.Count; i++)
            {
                UnitSnapshot unitSnap = snapshot.Units[i];
                if (!session._grid.IsInBounds(unitSnap.Position))
                {
                    throw new SaveCorruptedException(
                        $"Saved unit '{unitSnap.InstanceId}' position {unitSnap.Position} is outside level '{level.LevelId}' bounds.");
                }

                if (unitSnap.CurrentHp > 0 && !session._grid.GetTile(unitSnap.Position).CanStopOn())
                {
                    throw new SaveCorruptedException(
                        $"Saved unit '{unitSnap.InstanceId}' at {unitSnap.Position} stands on an impassable or occupied tile.");
                }

                Unit restoredUnit = unitFactory.RestoreUnit(unitSnap);
                session.RegisterUnit(restoredUnit);
            }

            return session;
        }
    }
}
