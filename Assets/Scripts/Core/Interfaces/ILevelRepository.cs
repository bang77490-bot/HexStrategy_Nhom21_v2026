using System.Collections.Generic;
using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Interfaces
{
    public interface ILevelRepository
    {
        LevelDefinition LoadLevel(string levelId);
        IReadOnlyList<LevelDefinition> LoadAllLevels();
    }
}
