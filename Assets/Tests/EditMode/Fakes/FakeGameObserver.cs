using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Tests.EditMode.Fakes
{
    public readonly struct DamageEventRecord
    {
        public readonly string AttackerId;
        public readonly string TargetId;
        public readonly int Damage;
        public readonly bool IsCounter;
        public readonly bool IsFlanking;

        public DamageEventRecord(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
        {
            AttackerId = attackerId;
            TargetId = targetId;
            Damage = damage;
            IsCounter = isCounter;
            IsFlanking = isFlanking;
        }
    }

    public readonly struct SkillEventRecord
    {
        public readonly string CasterId;
        public readonly SkillType SkillType;
        public readonly HexCoord TargetCoord;
        public readonly int CollisionDamage;

        public SkillEventRecord(string casterId, SkillType skillType, HexCoord targetCoord, int collisionDamage)
        {
            CasterId = casterId;
            SkillType = skillType;
            TargetCoord = targetCoord;
            CollisionDamage = collisionDamage;
        }
    }

    public readonly struct TurnEventRecord
    {
        public readonly int Round;
        public readonly TurnPhase Phase;

        public TurnEventRecord(int round, TurnPhase phase)
        {
            Round = round;
            Phase = phase;
        }
    }

    public sealed class FakeGameObserver : IGameObserver
    {
        private readonly List<(string UnitId, IReadOnlyList<HexCoord> Path)> _movedEvents =
            new List<(string, IReadOnlyList<HexCoord>)>();
        private readonly List<DamageEventRecord> _damagedEvents = new List<DamageEventRecord>();
        private readonly List<SkillEventRecord> _skillEvents = new List<SkillEventRecord>();
        private readonly List<string> _defeatedUnitIds = new List<string>();
        private readonly List<string> _bossPhaseChangedIds = new List<string>();
        private readonly List<TurnEventRecord> _turnEvents = new List<TurnEventRecord>();
        private readonly List<(BattleOutcome Outcome, ScoreBreakdown Breakdown)> _battleEndedEvents =
            new List<(BattleOutcome, ScoreBreakdown)>();

        public Action OnAnyCallbackInvoked { get; set; }

        public IReadOnlyList<(string UnitId, IReadOnlyList<HexCoord> Path)> MovedEvents => _movedEvents;
        public IReadOnlyList<DamageEventRecord> DamagedEvents => _damagedEvents;
        public IReadOnlyList<SkillEventRecord> SkillEvents => _skillEvents;
        public IReadOnlyList<string> DefeatedUnitIds => _defeatedUnitIds;
        public IReadOnlyList<string> BossPhaseChangedIds => _bossPhaseChangedIds;
        public IReadOnlyList<TurnEventRecord> TurnEvents => _turnEvents;
        public IReadOnlyList<(BattleOutcome Outcome, ScoreBreakdown Breakdown)> BattleEndedEvents => _battleEndedEvents;

        public int TotalEventCount =>
            _movedEvents.Count +
            _damagedEvents.Count +
            _skillEvents.Count +
            _defeatedUnitIds.Count +
            _bossPhaseChangedIds.Count +
            _turnEvents.Count +
            _battleEndedEvents.Count;

        public void OnUnitMoved(string unitId, IReadOnlyList<HexCoord> path)
        {
            _movedEvents.Add((unitId, path));
            OnAnyCallbackInvoked?.Invoke();
        }

        public void OnUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
        {
            _damagedEvents.Add(new DamageEventRecord(attackerId, targetId, damage, isCounter, isFlanking));
            OnAnyCallbackInvoked?.Invoke();
        }

        public void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord, int collisionDamage)
        {
            _skillEvents.Add(new SkillEventRecord(casterId, skillType, targetCoord, collisionDamage));
            OnAnyCallbackInvoked?.Invoke();
        }

        public void OnUnitDefeated(string unitId)
        {
            _defeatedUnitIds.Add(unitId);
            OnAnyCallbackInvoked?.Invoke();
        }

        public void OnBossPhaseChanged(string bossId)
        {
            _bossPhaseChangedIds.Add(bossId);
            OnAnyCallbackInvoked?.Invoke();
        }

        public void OnTurnChanged(int round, TurnPhase phase)
        {
            _turnEvents.Add(new TurnEventRecord(round, phase));
            OnAnyCallbackInvoked?.Invoke();
        }

        public void OnBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown)
        {
            _battleEndedEvents.Add((outcome, breakdown));
            OnAnyCallbackInvoked?.Invoke();
        }
    }
}
