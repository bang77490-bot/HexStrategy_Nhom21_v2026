using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Rules
{
    public sealed class HighScoreService
    {
        public const int DefaultMaxEntries = 10;

        private readonly ISaveStorage _storage;
        private readonly int _maxEntries;

        public HighScoreService(ISaveStorage storage, int maxEntries = DefaultMaxEntries)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _maxEntries = maxEntries > 0 ? maxEntries : DefaultMaxEntries;
        }

        public IReadOnlyList<HighScoreEntry> GetTopScores()
        {
            IReadOnlyList<HighScoreEntry> loaded = _storage.LoadHighScores();
            return SortAndTrim(loaded);
        }

        public IReadOnlyList<HighScoreEntry> SubmitScore(HighScoreEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            IReadOnlyList<HighScoreEntry> existing = _storage.LoadHighScores();
            var combined = new List<HighScoreEntry>(existing.Count + 1);
            for (int i = 0; i < existing.Count; i++)
            {
                combined.Add(existing[i]);
            }

            combined.Add(entry);
            IReadOnlyList<HighScoreEntry> topScores = SortAndTrim(combined);
            _storage.SaveHighScores(topScores);
            return topScores;
        }

        public IReadOnlyList<HighScoreEntry> ResetAndSubmitScore(HighScoreEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            var fresh = new List<HighScoreEntry> { entry };
            _storage.SaveHighScores(fresh);
            return fresh;
        }

        private IReadOnlyList<HighScoreEntry> SortAndTrim(IReadOnlyList<HighScoreEntry> entries)
        {
            var sorted = new List<HighScoreEntry>(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null)
                {
                    sorted.Add(entries[i]);
                }
            }

            sorted.Sort();
            if (sorted.Count > _maxEntries)
            {
                sorted.RemoveRange(_maxEntries, sorted.Count - _maxEntries);
            }

            return sorted;
        }
    }
}
