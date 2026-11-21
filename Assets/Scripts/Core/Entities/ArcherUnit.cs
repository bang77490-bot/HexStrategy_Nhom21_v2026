using System.Collections.Generic;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Entities
{
    public sealed class ArcherUnit : Unit
    {
        private readonly int _hillRangeBonus;

        public ArcherUnit(
            string id,
            Faction faction,
            HexCoord position,
            int maxHp,
            int atk,
            int def,
            int movePoints,
            int minRange,
            int maxRange,
            int hillRangeBonus,
            AIType? aiType,
            IReadOnlyList<ISkill> skills)
            : base(
                id,
                faction,
                UnitClass.Archer,
                WeaponType.Bow,
                position,
                maxHp,
                atk,
                def,
                movePoints,
                minRange,
                maxRange,
                aiType,
                skills,
                canMeleeCounter: false)
        {
            if (minRange < 2)
            {
                throw new InvalidLevelDataException($"ArcherUnit '{id}' minRange must be >= 2, got {minRange}.");
            }

            if (hillRangeBonus < 0)
            {
                throw new InvalidLevelDataException(
                    $"ArcherUnit '{id}' hillRangeBonus cannot be negative, got {hillRangeBonus}.");
            }

            _hillRangeBonus = hillRangeBonus;
        }

        public override bool CanMeleeCounter => false;

        public override int GetEffectiveMaxRange(TerrainType terrain)
        {
            return terrain == TerrainType.Hill ? MaxRange + _hillRangeBonus : MaxRange;
        }
    }
}
