using System.Collections.Generic;
using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Interfaces
{
    public interface IUnitFactory
    {
        Unit CreateUnit(
            string id,
            Faction faction,
            UnitClass unitClass,
            HexCoord position,
            AIType? aiType = null,
            float statScale = 1.0f);

        Unit RestoreUnit(UnitSnapshot snapshot);

        IReadOnlyList<ISkill> CreatePlayerTacticalSkills();
    }
}
