using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Entities
{
    public abstract class Unit
    {
        private readonly string _id;
        private readonly Faction _faction;
        private readonly UnitClass _unitClass;
        private readonly WeaponType _weaponType;
        private HexCoord _position;
        private readonly int _maxHp;
        private int _currentHp;
        private readonly int _atk;
        private readonly int _def;
        private readonly int _movePoints;
        private int _remainingMovePoints;
        private readonly int _minRange;
        private readonly int _maxRange;
        private bool _hasMoved;
        private bool _hasActed;
        private readonly AIType? _aiType;
        private readonly bool _canMeleeCounter;
        private readonly List<ISkill> _skills;
        private readonly List<StatusBuff> _activeBuffs;

        protected Unit(
            string id,
            Faction faction,
            UnitClass unitClass,
            WeaponType weaponType,
            HexCoord position,
            int maxHp,
            int atk,
            int def,
            int movePoints,
            int minRange,
            int maxRange,
            AIType? aiType,
            IReadOnlyList<ISkill> skills,
            bool canMeleeCounter = true)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new InvalidLevelDataException("Unit id cannot be null or empty.");
            }

            if (maxHp <= 0)
            {
                throw new InvalidLevelDataException($"Unit '{id}' maxHp must be > 0, got {maxHp}.");
            }

            if (atk <= 0)
            {
                throw new InvalidLevelDataException($"Unit '{id}' atk must be > 0, got {atk}.");
            }

            if (def < 0)
            {
                throw new InvalidLevelDataException($"Unit '{id}' def cannot be negative, got {def}.");
            }

            if (movePoints < 0)
            {
                throw new InvalidLevelDataException($"Unit '{id}' movePoints cannot be negative, got {movePoints}.");
            }

            if (minRange < 1 || maxRange < minRange)
            {
                throw new InvalidLevelDataException(
                    $"Unit '{id}' attack range invariant violated: min={minRange}, max={maxRange}.");
            }

            if (faction == Faction.Enemy && !aiType.HasValue)
            {
                throw new InvalidLevelDataException($"Enemy unit '{id}' must have an AIType assigned.");
            }

            if (skills == null)
            {
                throw new InvalidLevelDataException($"Unit '{id}' skills collection cannot be null.");
            }

            _skills = new List<ISkill>(skills.Count);
            for (int i = 0; i < skills.Count; i++)
            {
                if (skills[i] == null)
                {
                    throw new InvalidLevelDataException($"Unit '{id}' contains a null skill reference.");
                }

                _skills.Add(skills[i]);
            }

            _id = id.Trim();
            _faction = faction;
            _unitClass = unitClass;
            _weaponType = weaponType;
            _position = position;
            _maxHp = maxHp;
            _currentHp = maxHp;
            _atk = atk;
            _def = def;
            _movePoints = movePoints;
            _remainingMovePoints = movePoints;
            _minRange = minRange;
            _maxRange = maxRange;
            _hasMoved = false;
            _hasActed = false;
            _aiType = aiType;
            _canMeleeCounter = canMeleeCounter;
            _activeBuffs = new List<StatusBuff>();
        }

        public string Id => _id;
        public Faction Faction => _faction;
        public UnitClass UnitClass => _unitClass;
        public WeaponType WeaponType => _weaponType;
        public HexCoord Position => _position;
        public int MaxHp => _maxHp;
        public int CurrentHp => _currentHp;
        public int Atk => _atk;
        public int Def => _def;
        public int MovePoints => _movePoints;
        public int RemainingMovePoints => _remainingMovePoints;
        public int MinRange => _minRange;
        public int MaxRange => _maxRange;
        public bool HasMoved => _hasMoved;
        public bool HasActed => _hasActed;
        public AIType? AIType => _aiType;
        public bool IsAlive => _currentHp > 0;
        public bool CanMoveMore => IsAlive && !_hasActed && _remainingMovePoints > 0;
        public virtual bool CanMeleeCounter => _canMeleeCounter;
        public virtual bool IsEnragedPhase => false;
        public IReadOnlyList<ISkill> Skills => _skills;
        public IReadOnlyList<StatusBuff> ActiveBuffs => _activeBuffs;

        public virtual void TakeDamage(int amount)
        {
            if (amount < 0)
            {
                throw new InvalidMoveException($"Damage amount cannot be negative, got {amount}.");
            }

            _currentHp = Math.Max(0, _currentHp - amount);
        }

        public int Heal(int amount)
        {
            if (amount < 0)
            {
                throw new InvalidMoveException($"Heal amount cannot be negative, got {amount}.");
            }

            if (!IsAlive)
            {
                return 0;
            }

            int previousHp = _currentHp;
            _currentHp = Math.Min(_maxHp, _currentHp + amount);
            return _currentHp - previousHp;
        }

        public void MoveTo(HexCoord destination, int moveCost)
        {
            if (!IsAlive)
            {
                throw new InvalidMoveException($"Defeated unit '{_id}' cannot move.");
            }

            if (_hasActed)
            {
                throw new InvalidMoveException($"Unit '{_id}' has already acted this turn and cannot move.");
            }

            if (moveCost < 0 || (destination != _position && moveCost == 0))
            {
                throw new InvalidMoveException(
                    $"Unit '{_id}' received invalid moveCost {moveCost} for destination {destination}.");
            }

            if (_remainingMovePoints <= 0)
            {
                throw new InvalidMoveException(
                    $"Unit '{_id}' has 0 MovePoints remaining this turn (0/{GetEffectiveMovePoints()} MP).");
            }

            if (moveCost > _remainingMovePoints)
            {
                throw new InvalidMoveException(
                    $"Insufficient MovePoints: unit '{_id}' cannot spend {moveCost} MP (remaining: {_remainingMovePoints}/{GetEffectiveMovePoints()} MP).");
            }

            _position = destination;
            _remainingMovePoints -= moveCost;
            _hasMoved = true;
        }

        public void ForceDisplaceTo(HexCoord destination)
        {
            if (!IsAlive)
            {
                throw new InvalidMoveException($"Defeated unit '{_id}' cannot be displaced.");
            }

            _position = destination;
        }

        public virtual int GetEffectiveMaxRange(TerrainType terrain)
        {
            return _maxRange;
        }

        public void ApplyBuff(StatusBuff buff)
        {
            if (buff == null)
            {
                throw new InvalidMoveException("Cannot apply a null StatusBuff.");
            }

            if (buff.IsExpired)
            {
                return;
            }

            for (int i = _activeBuffs.Count - 1; i >= 0; i--)
            {
                if (_activeBuffs[i].BuffType == buff.BuffType)
                {
                    _activeBuffs.RemoveAt(i);
                }
            }

            _activeBuffs.Add(buff);
        }

        public bool HasDamageBlock()
        {
            for (int i = 0; i < _activeBuffs.Count; i++)
            {
                if (_activeBuffs[i].HasDamageBlock)
                {
                    return true;
                }
            }

            return false;
        }

        public int GetRemainingDamageBlocks()
        {
            int total = 0;
            for (int i = 0; i < _activeBuffs.Count; i++)
            {
                if (_activeBuffs[i].HasDamageBlock)
                {
                    total += _activeBuffs[i].RemainingBlocks;
                }
            }

            return total;
        }

        public bool TryConsumeDamageBlock()
        {
            for (int i = _activeBuffs.Count - 1; i >= 0; i--)
            {
                if (_activeBuffs[i].TryConsumeHitBlock())
                {
                    if (_activeBuffs[i].IsExpired)
                    {
                        _activeBuffs.RemoveAt(i);
                    }

                    return true;
                }
            }

            return false;
        }

        public bool IsDamageImmune()
        {
            for (int i = 0; i < _activeBuffs.Count; i++)
            {
                if (_activeBuffs[i].GrantsDamageImmunity)
                {
                    return true;
                }
            }

            return false;
        }

        public float GetTotalDamageReduction()
        {
            if (IsDamageImmune())
            {
                return 1.0f;
            }

            float total = 0f;
            for (int i = 0; i < _activeBuffs.Count; i++)
            {
                if (!_activeBuffs[i].IsExpired)
                {
                    total += _activeBuffs[i].DamageReduction;
                }
            }

            return total > 0.99f ? 0.99f : total;
        }

        public int GetTotalDefenseBonus()
        {
            int total = 0;
            for (int i = 0; i < _activeBuffs.Count; i++)
            {
                if (!_activeBuffs[i].IsExpired)
                {
                    total += _activeBuffs[i].DefenseBonus;
                }
            }

            return total;
        }

        public float GetTotalAttackMultiplier()
        {
            float bonus = 0f;
            for (int i = 0; i < _activeBuffs.Count; i++)
            {
                if (!_activeBuffs[i].IsExpired)
                {
                    bonus += _activeBuffs[i].AttackBonusMultiplier;
                }
            }

            return 1.0f + bonus;
        }

        public void ConsumeAttackBuffs()
        {
            for (int i = _activeBuffs.Count - 1; i >= 0; i--)
            {
                if (_activeBuffs[i].ConsumeOnAttack)
                {
                    _activeBuffs.RemoveAt(i);
                }
            }
        }

        public int GetActiveMovePointsPenalty()
        {
            int total = 0;
            for (int i = 0; i < _activeBuffs.Count; i++)
            {
                if (_activeBuffs[i].IsActiveThisTurn && _activeBuffs[i].MovePointsPenalty > 0)
                {
                    total += _activeBuffs[i].MovePointsPenalty;
                }
            }

            return total;
        }

        public int GetPendingMovePointsPenalty()
        {
            int total = 0;
            for (int i = 0; i < _activeBuffs.Count; i++)
            {
                if (!_activeBuffs[i].IsExpired && _activeBuffs[i].IsPendingNextTurn && _activeBuffs[i].MovePointsPenalty > 0)
                {
                    total += _activeBuffs[i].MovePointsPenalty;
                }
            }

            return total;
        }

        public int GetEffectiveMovePoints()
        {
            return Math.Max(0, _movePoints - GetActiveMovePointsPenalty());
        }

        public void TickTurnStart()
        {
            TickTurnStartAndCollectReadySkills();
        }

        public IReadOnlyList<string> TickTurnStartAndCollectReadySkills()
        {
            if (!IsAlive)
            {
                return Array.Empty<string>();
            }

            for (int i = _activeBuffs.Count - 1; i >= 0; i--)
            {
                _activeBuffs[i].TickRound();
                if (_activeBuffs[i].IsExpired)
                {
                    _activeBuffs.RemoveAt(i);
                }
            }

            _remainingMovePoints = GetEffectiveMovePoints();
            _hasMoved = false;
            _hasActed = false;

            var newlyReadySkillIds = new List<string>();
            for (int i = 0; i < _skills.Count; i++)
            {
                ISkill skill = _skills[i];
                bool wasCoolingDown = skill.CurrentCooldown > 0;
                skill.TickCooldown();
                if (wasCoolingDown && skill.IsReady)
                {
                    newlyReadySkillIds.Add(skill.SkillId);
                }
            }

            return newlyReadySkillIds;
        }

        public void MarkActed()
        {
            if (!IsAlive)
            {
                throw new InvalidMoveException($"Defeated unit '{_id}' cannot be marked as acted.");
            }

            _hasActed = true;
        }

        public ISkill GetSkillById(string skillId)
        {
            if (string.IsNullOrWhiteSpace(skillId))
            {
                return null;
            }

            for (int i = 0; i < _skills.Count; i++)
            {
                if (string.Equals(_skills[i].SkillId, skillId, StringComparison.Ordinal))
                {
                    return _skills[i];
                }
            }

            return null;
        }

        public void RestoreState(
            int currentHp,
            int remainingMovePoints,
            bool hasMoved,
            bool hasActed,
            IReadOnlyList<StatusBuff> activeBuffs)
        {
            if (currentHp < 0 || currentHp > _maxHp)
            {
                throw new SaveCorruptedException(
                    $"Cannot restore unit '{_id}' with currentHp {currentHp} outside [0, {_maxHp}].");
            }

            _activeBuffs.Clear();
            if (activeBuffs != null)
            {
                for (int i = 0; i < activeBuffs.Count; i++)
                {
                    if (activeBuffs[i] != null && !activeBuffs[i].IsExpired)
                    {
                        _activeBuffs.Add(activeBuffs[i]);
                    }
                }
            }

            int maxAllowedMove = GetEffectiveMovePoints();
            if (remainingMovePoints < 0 || remainingMovePoints > maxAllowedMove)
            {
                throw new SaveCorruptedException(
                    $"Cannot restore unit '{_id}' with remainingMovePoints {remainingMovePoints} outside [0, {maxAllowedMove}].");
            }

            _currentHp = currentHp;
            _remainingMovePoints = remainingMovePoints;
            _hasMoved = hasMoved;
            _hasActed = hasActed;
        }
    }
}
