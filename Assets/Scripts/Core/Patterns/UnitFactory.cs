using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.Patterns
{
    public sealed class UnitFactory : IUnitFactory
    {
        private readonly BalanceConfig _balance;
        private readonly RuleEngine _ruleEngine;

        public UnitFactory(BalanceConfig balance, RuleEngine ruleEngine)
        {
            _balance = balance ?? throw new ArgumentNullException(nameof(balance));
            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
        }

        public Unit CreateUnit(
            string id,
            Faction faction,
            UnitClass unitClass,
            HexCoord position,
            AIType? aiType = null,
            float statScale = 1.0f)
        {
            if (statScale <= 0f)
            {
                throw new InvalidLevelDataException($"Unit '{id}' statScale must be > 0, got {statScale}.");
            }

            UnitClassConfig cfg = _balance.GetUnitClassConfig(unitClass);
            int scaledMaxHp = Math.Max(1, (int)Math.Round(cfg.MaxHp * (double)statScale, MidpointRounding.AwayFromZero));
            int scaledAtk = Math.Max(1, (int)Math.Round(cfg.Atk * (double)statScale, MidpointRounding.AwayFromZero));
            int scaledDef = Math.Max(0, (int)Math.Round(cfg.Def * (double)statScale, MidpointRounding.AwayFromZero));

            IReadOnlyList<ISkill> skills = CreateSkills(cfg.Skills);

            return InstantiateUnit(
                id,
                faction,
                unitClass,
                position,
                scaledMaxHp,
                scaledAtk,
                scaledDef,
                cfg.MovePoints,
                cfg.MinRange,
                cfg.MaxRange,
                cfg.EnrageHpThreshold,
                aiType,
                skills,
                cfg.CanMeleeCounter);
        }

        public Unit RestoreUnit(UnitSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new SaveCorruptedException("Cannot restore unit from null UnitSnapshot.");
            }

            UnitClassConfig cfg = _balance.GetUnitClassConfig(snapshot.UnitClass);
            IReadOnlyList<ISkill> skills = CreateSkills(cfg.Skills);

            for (int i = 0; i < snapshot.SkillStates.Count; i++)
            {
                SkillStateSnapshot skillSnap = snapshot.SkillStates[i];
                ISkill matchedSkill = FindSkill(skills, skillSnap.SkillId);
                if (matchedSkill == null)
                {
                    throw new SaveCorruptedException(
                        $"Saved unit '{snapshot.InstanceId}' references skill '{skillSnap.SkillId}' which is not configured for {snapshot.UnitClass}.");
                }

                matchedSkill.RestoreState(skillSnap.CurrentCooldown, skillSnap.UsesUsed);
            }

            var restoredBuffs = new List<StatusBuff>(snapshot.ActiveBuffs.Count);
            for (int i = 0; i < snapshot.ActiveBuffs.Count; i++)
            {
                BuffStateSnapshot buffSnap = snapshot.ActiveBuffs[i];
                restoredBuffs.Add(new StatusBuff(
                    buffSnap.BuffType,
                    buffSnap.DamageReduction,
                    buffSnap.RemainingRounds,
                    buffSnap.DefenseBonus,
                    buffSnap.AttackBonusMultiplier,
                    buffSnap.ConsumeOnAttack,
                    buffSnap.RemainingBlocks,
                    buffSnap.MovePointsPenalty,
                    buffSnap.PendingNextTurn));
            }

            if (snapshot.UnitClass == UnitClass.Boss)
            {
                var boss = new BossUnit(
                    snapshot.InstanceId,
                    snapshot.Faction,
                    snapshot.Position,
                    snapshot.MaxHp,
                    snapshot.Atk,
                    snapshot.Def,
                    snapshot.MovePoints,
                    cfg.MinRange,
                    cfg.MaxRange,
                    cfg.EnrageHpThreshold,
                    snapshot.AIType,
                    skills,
                    cfg.CanMeleeCounter);

                boss.RestoreState(
                    snapshot.CurrentHp,
                    snapshot.RemainingMovePoints,
                    snapshot.HasMoved,
                    snapshot.HasActed,
                    restoredBuffs);
                boss.RestoreEnragedState(snapshot.IsEnragedPhase);
                return boss;
            }

            Unit unit = InstantiateUnit(
                snapshot.InstanceId,
                snapshot.Faction,
                snapshot.UnitClass,
                snapshot.Position,
                snapshot.MaxHp,
                snapshot.Atk,
                snapshot.Def,
                snapshot.MovePoints,
                cfg.MinRange,
                cfg.MaxRange,
                cfg.EnrageHpThreshold,
                snapshot.AIType,
                skills,
                cfg.CanMeleeCounter);

            unit.RestoreState(
                snapshot.CurrentHp,
                snapshot.RemainingMovePoints,
                snapshot.HasMoved,
                snapshot.HasActed,
                restoredBuffs);

            return unit;
        }

        private Unit InstantiateUnit(
            string id,
            Faction faction,
            UnitClass unitClass,
            HexCoord position,
            int maxHp,
            int atk,
            int def,
            int movePoints,
            int minRange,
            int maxRange,
            float enrageThreshold,
            AIType? aiType,
            IReadOnlyList<ISkill> skills,
            bool canMeleeCounter)
        {
            switch (unitClass)
            {
                case UnitClass.Sword:
                    return new SwordUnit(id, faction, position, maxHp, atk, def, movePoints, minRange, maxRange, aiType, skills, canMeleeCounter);
                case UnitClass.Axe:
                    return new AxeUnit(id, faction, position, maxHp, atk, def, movePoints, minRange, maxRange, aiType, skills, canMeleeCounter);
                case UnitClass.Lance:
                    return new LanceUnit(id, faction, position, maxHp, atk, def, movePoints, minRange, maxRange, aiType, skills, canMeleeCounter);
                case UnitClass.Archer:
                    int hillRangeBonus = _balance.GetTerrainConfig(TerrainType.Hill).ArcherRangeBonus;
                    return new ArcherUnit(
                        id,
                        faction,
                        position,
                        maxHp,
                        atk,
                        def,
                        movePoints,
                        minRange,
                        maxRange,
                        hillRangeBonus,
                        aiType,
                        skills);
                case UnitClass.Shield:
                    return new ShieldUnit(id, faction, position, maxHp, atk, def, movePoints, minRange, maxRange, aiType, skills, canMeleeCounter);
                case UnitClass.Boss:
                    return new BossUnit(
                        id,
                        faction,
                        position,
                        maxHp,
                        atk,
                        def,
                        movePoints,
                        minRange,
                        maxRange,
                        enrageThreshold,
                        aiType,
                        skills,
                        canMeleeCounter);
                default:
                    throw new InvalidLevelDataException($"Unsupported UnitClass '{unitClass}'.");
            }
        }

        public IReadOnlyList<ISkill> CreatePlayerTacticalSkills()
        {
            return CreateSkills(_balance.PlayerTacticalSkills);
        }

        private IReadOnlyList<ISkill> CreateSkills(IReadOnlyList<string> skillIds)
        {
            var skills = new List<ISkill>(skillIds.Count);
            for (int i = 0; i < skillIds.Count; i++)
            {
                SkillConfig cfg = _balance.GetSkillConfig(skillIds[i]);
                skills.Add(CreateSkill(cfg));
            }

            return skills;
        }

        private ISkill CreateSkill(SkillConfig cfg)
        {
            switch (cfg.SkillType)
            {
                case SkillType.Heal:
                    return new HealSkill(
                        cfg.SkillId,
                        cfg.CooldownTurns,
                        cfg.MinRange,
                        cfg.MaxRange,
                        cfg.HealAmount,
                        cfg.MaxUsesPerBattle);
                case SkillType.Whirlwind:
                    return new WhirlwindSkill(
                        cfg.SkillId,
                        cfg.CooldownTurns,
                        cfg.MinRange,
                        cfg.MaxRange,
                        cfg.DamageMultiplier,
                        _ruleEngine,
                        cfg.MaxUsesPerBattle,
                        cfg.HealPerTargetHit);
                case SkillType.PiercingThrust:
                    return new PiercingThrustSkill(
                        cfg.SkillId,
                        cfg.CooldownTurns,
                        cfg.MinRange,
                        cfg.MaxRange,
                        cfg.DamageMultiplier,
                        cfg.LineLength,
                        _ruleEngine,
                        cfg.MaxUsesPerBattle,
                        cfg.MovePointsPenalty,
                        cfg.DurationRounds > 0 ? cfg.DurationRounds : 1);
                case SkillType.AttackBuff:
                    return new AttackBuffSkill(
                        cfg.SkillId,
                        cfg.CooldownTurns,
                        cfg.MinRange,
                        cfg.MaxRange,
                        cfg.AttackBonusMultiplier,
                        cfg.DurationRounds,
                        cfg.MaxUsesPerBattle);
                case SkillType.Guard:
                    return new GuardSkill(
                        cfg.SkillId,
                        cfg.CooldownTurns,
                        cfg.MinRange,
                        cfg.MaxRange,
                        cfg.AoeRadius,
                        cfg.DamageReduction,
                        cfg.DurationRounds,
                        cfg.MaxUsesPerBattle,
                        cfg.BlockHits);
                case SkillType.RetreatShot:
                    return new RetreatShotSkill(
                        cfg.SkillId,
                        cfg.CooldownTurns,
                        cfg.MinRange,
                        cfg.MaxRange,
                        cfg.DamageMultiplier,
                        cfg.RetreatDistance,
                        _ruleEngine,
                        cfg.MaxUsesPerBattle);
                case SkillType.SiegeQuake:
                    return new SiegeQuakeSkill(
                        cfg.SkillId,
                        cfg.CooldownTurns,
                        cfg.MinRange,
                        cfg.MaxRange,
                        cfg.DamageMultiplier,
                        cfg.DefenseBonus,
                        cfg.DamageReduction,
                        cfg.DurationRounds,
                        _ruleEngine,
                        cfg.MaxUsesPerBattle);
                case SkillType.StoneBarrage:
                    return new StoneBarrageSkill(
                        cfg.SkillId,
                        cfg.CooldownTurns,
                        cfg.MinRange,
                        cfg.MaxRange,
                        cfg.BaseDamage,
                        cfg.AoeRadius,
                        _ruleEngine,
                        cfg.MaxUsesPerBattle);
                case SkillType.FireArrowVolley:
                    return new FireArrowVolleySkill(
                        cfg.SkillId,
                        cfg.CooldownTurns,
                        cfg.MinRange,
                        cfg.MaxRange,
                        cfg.BaseDamage,
                        cfg.AoeRadius,
                        _ruleEngine,
                        cfg.MaxUsesPerBattle);
                default:
                    throw new InvalidLevelDataException($"Unsupported SkillType '{cfg.SkillType}'.");
            }
        }

        private static ISkill FindSkill(IReadOnlyList<ISkill> skills, string skillId)
        {
            for (int i = 0; i < skills.Count; i++)
            {
                if (string.Equals(skills[i].SkillId, skillId, StringComparison.Ordinal))
                {
                    return skills[i];
                }
            }

            return null;
        }
    }
}
