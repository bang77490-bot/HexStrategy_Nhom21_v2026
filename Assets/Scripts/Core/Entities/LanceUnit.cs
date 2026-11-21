using System.Collections.Generic;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Entities
{
    public sealed class LanceUnit : Unit
    {
        public LanceUnit(
            string id,
            Faction faction,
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
            : base(
                id,
                faction,
                UnitClass.Lance,
                WeaponType.Lance,
                position,
                maxHp,
                atk,
                def,
                movePoints,
                minRange,
                maxRange,
                aiType,
                skills,
                canMeleeCounter)
        {
        }
    }
}
