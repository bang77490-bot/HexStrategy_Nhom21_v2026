using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Tests.EditMode.Fakes
{
    public sealed class FakeSaveStorage : ISaveStorage
    {
        private BattleSnapshot _storedBattle;
        private readonly List<HighScoreEntry> _storedHighScores = new List<HighScoreEntry>();

        public bool ThrowCorruptedOnLoadBattle { get; set; }
        public bool ThrowCorruptedOnLoadHighScores { get; set; }
        public int SaveBattleCallCount { get; private set; }
        public int SaveHighScoresCallCount { get; private set; }

        public bool HasSavedBattle()
        {
            return _storedBattle != null;
        }

        public void SaveBattle(BattleSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new SaveCorruptedException("FakeSaveStorage rejected null BattleSnapshot.");
            }

            _storedBattle = snapshot;
            SaveBattleCallCount++;
        }

        public BattleSnapshot LoadBattle()
        {
            if (ThrowCorruptedOnLoadBattle || _storedBattle == null)
            {
                throw new SaveCorruptedException("Simulated corrupted or missing save snapshot.");
            }

            return _storedBattle;
        }

        public void SaveHighScores(IReadOnlyList<HighScoreEntry> entries)
        {
            if (entries == null)
            {
                throw new SaveCorruptedException("FakeSaveStorage rejected null HighScore entries.");
            }

            _storedHighScores.Clear();
            for (int i = 0; i < entries.Count; i++)
            {
                _storedHighScores.Add(entries[i]);
            }

            SaveHighScoresCallCount++;
        }

        public IReadOnlyList<HighScoreEntry> LoadHighScores()
        {
            if (ThrowCorruptedOnLoadHighScores)
            {
                throw new SaveCorruptedException("Simulated corrupted highscores file.");
            }

            return new List<HighScoreEntry>(_storedHighScores);
        }
    }
}
