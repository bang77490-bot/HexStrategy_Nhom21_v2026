using System.Collections.Generic;
using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Interfaces
{
    public interface ISaveStorage
    {
        void SaveBattle(BattleSnapshot snapshot);
        BattleSnapshot LoadBattle();
        bool HasSavedBattle();
        void SaveHighScores(IReadOnlyList<HighScoreEntry> entries);
        IReadOnlyList<HighScoreEntry> LoadHighScores();
    }
}
