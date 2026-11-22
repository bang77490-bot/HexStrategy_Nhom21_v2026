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
        private readonly List<ISkill> _playerTacticalSkills;
        private readonly List<SquadSlotSelection> _initialSquadDeployment;
        private readonly ObjectiveType _objectiveType;
        private readonly int _targetTurns;
        private readonly int _parTurns;
        private readonly int _maxTurnLimit;
        private readonly int _baseClearScore;
        private int _currentRound;
        private TurnPhase _currentPhase;
        private readonly BattleMetrics _metrics;

        public BattleSession(
            LevelDefinition level,
            BalanceConfig balance,
            IReadOnlyList<ISkill> playerTacticalSkills = null,
            TurnPhase initialPhase = TurnPhase.PlayerPhase)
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
            _playerTacticalSkills = new List<ISkill>();
            if (playerTacticalSkills != null)
            {
                for (int i = 0; i < playerTacticalSkills.Count; i++)
                {
                    if (playerTacticalSkills[i] != null)
                    {
                        _playerTacticalSkills.Add(playerTacticalSkills[i]);
                    }
                }
            }

            _initialSquadDeployment = new List<SquadSlotSelection>();
            _objectiveType = level.ObjectiveType;
            _targetTurns = level.TargetTurns;
            _parTurns = level.ParTurns;
            _maxTurnLimit = level.MaxTurnLimit;
            _baseClearScore = level.BaseClearScore;
            _currentRound = 1;
            _currentPhase = initialPhase;
            _metrics = new BattleMetrics();
        }

        public string LevelId => _levelId;
        public int LevelIndex => _levelIndex;
        public HexGrid Grid => _grid;
        public IReadOnlyList<Unit> Units => _units;
        public IReadOnlyList<ISkill> PlayerTacticalSkills => _playerTacticalSkills;
        public IReadOnlyList<SquadSlotSelection> InitialSquadDeployment => _initialSquadDeployment;
        public ObjectiveType ObjectiveType => _objectiveType;
        public int TargetTurns => _targetTurns;
        public int ParTurns => _parTurns;
        public int MaxTurnLimit => _maxTurnLimit;
        public int BaseClearScore => _baseClearScore;
        public int CurrentRound => _currentRound;
        public TurnPhase CurrentPhase => _currentPhase;
        public BattleMetrics Metrics => _metrics;

        public ISkill GetPlayerTacticalSkillById(string skillId)
        {
            if (string.IsNullOrWhiteSpace(skillId))
            {
                return null;
            }

            for (int i = 0; i < _playerTacticalSkills.Count; i++)
            {
                if (string.Equals(_playerTacticalSkills[i].SkillId, skillId, StringComparison.Ordinal))
                {
                    return _playerTacticalSkills[i];
                }
            }

            return null;
        }

        public void TickPlayerTacticalSkillCooldowns()
        {
            for (int i = 0; i < _playerTacticalSkills.Count; i++)
            {
                _playerTacticalSkills[i].TickCooldown();
            }
        }

        public void CaptureCurrentDeployment()
        {
            _initialSquadDeployment.Clear();
            for (int i = 0; i < _units.Count; i++)
            {
                Unit u = _units[i];
                if (u.Faction == Faction.Player && u.IsAlive)
                {
                    _initialSquadDeployment.Add(new SquadSlotSelection(u.UnitClass, u.Position));
                }
            }
        }

        public void SetInitialSquadDeployment(IReadOnlyList<SquadSlotSelection> deployment)
        {
            _initialSquadDeployment.Clear();
            if (deployment == null)
            {
                return;
            }

            for (int i = 0; i < deployment.Count; i++)
            {
                _initialSquadDeployment.Add(deployment[i]);
            }
        }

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

        public BattleSnapshot CreateSnapshot(
            int unlockedLevelIndex,
            int campaignTotalScore,
            DateTime? savedAtUtc = null,
            string playerName = CampaignProfile.DefaultPlayerName)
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
                    skillStates.Add(new SkillStateSnapshot(
                        unit.Skills[s].SkillId,
                        unit.Skills[s].CurrentCooldown,
                        unit.Skills[s].UsesUsed));
                }

                var buffStates = new List<BuffStateSnapshot>(unit.ActiveBuffs.Count);
                for (int b = 0; b < unit.ActiveBuffs.Count; b++)
                {
                    StatusBuff buff = unit.ActiveBuffs[b];
                    if (!buff.IsExpired)
                    {
                        buffStates.Add(new BuffStateSnapshot(
                            buff.BuffType,
                            buff.DamageReduction,
                            buff.RemainingRounds,
                            buff.DefenseBonus,
                            buff.AttackBonusMultiplier,
                            buff.ConsumeOnAttack,
                            buff.RemainingBlocks,
                            buff.MovePointsPenalty,
                            buff.IsPendingNextTurn));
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

            var tacticalSkillStates = new List<SkillStateSnapshot>(_playerTacticalSkills.Count);
            for (int i = 0; i < _playerTacticalSkills.Count; i++)
            {
                tacticalSkillStates.Add(new SkillStateSnapshot(
                    _playerTacticalSkills[i].SkillId,
                    _playerTacticalSkills[i].CurrentCooldown,
                    _playerTacticalSkills[i].UsesUsed));
            }

            var deploymentSnapshot = new List<SquadSlotSelection>(_initialSquadDeployment);
            if (deploymentSnapshot.Count == 0)
            {
                for (int i = 0; i < _units.Count; i++)
                {
                    if (_units[i].Faction == Faction.Player && _units[i].IsAlive)
                    {
                        deploymentSnapshot.Add(new SquadSlotSelection(_units[i].UnitClass, _units[i].Position));
                    }
                }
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
                unitSnapshots,
                tacticalSkillStates,
                deploymentSnapshot,
                playerName);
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

            IReadOnlyList<ISkill> tacticalSkills = unitFactory.CreatePlayerTacticalSkills();
            for (int i = 0; i < snapshot.PlayerTacticalSkillStates.Count; i++)
            {
                SkillStateSnapshot skillSnap = snapshot.PlayerTacticalSkillStates[i];
                ISkill matched = null;
                for (int t = 0; t < tacticalSkills.Count; t++)
                {
                    if (string.Equals(tacticalSkills[t].SkillId, skillSnap.SkillId, StringComparison.Ordinal))
                    {
                        matched = tacticalSkills[t];
                        break;
                    }
                }

                if (matched == null)
                {
                    throw new SaveCorruptedException(
                        $"Saved tactical skill '{skillSnap.SkillId}' is not configured in balance.json.");
                }

                matched.RestoreState(skillSnap.CurrentCooldown, skillSnap.UsesUsed);
            }

            var session = new BattleSession(level, balance, tacticalSkills, snapshot.CurrentPhase);
            session._currentRound = snapshot.CurrentRound;
            session._currentPhase = snapshot.CurrentPhase;
            session._metrics.Restore(
                snapshot.BattleMetrics.EnemyKills,
                snapshot.BattleMetrics.FlankCount);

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

            if (snapshot.InitialSquadDeployment.Count > 0)
            {
                session.SetInitialSquadDeployment(snapshot.InitialSquadDeployment);
            }

            return session;
        }
    }
}
