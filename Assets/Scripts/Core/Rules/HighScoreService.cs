using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Rules
{
    public sealed class HighScoreService
    {
        public const int DefaultMaxEntriesPerLevel = 10;

        private readonly ISaveStorage _storage;
        private readonly int _maxEntriesPerLevel;

        public HighScoreService(ISaveStorage storage, int maxEntriesPerLevel = DefaultMaxEntriesPerLevel)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _maxEntriesPerLevel = maxEntriesPerLevel > 0 ? maxEntriesPerLevel : DefaultMaxEntriesPerLevel;
        }

        public IReadOnlyList<HighScoreEntry> GetTopScores()
        {
            IReadOnlyList<HighScoreEntry> loaded = _storage.LoadHighScores();
            return SortAllEntries(loaded);
        }

        public IReadOnlyList<HighScoreEntry> GetTopScoresForLevel(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId))
            {
                return Array.Empty<HighScoreEntry>();
            }

            IReadOnlyList<HighScoreEntry> loaded = _storage.LoadHighScores();
            var filtered = new List<HighScoreEntry>();
            for (int i = 0; i < loaded.Count; i++)
            {
                HighScoreEntry e = loaded[i];
                if (e != null && string.Equals(e.LevelId, levelId, StringComparison.OrdinalIgnoreCase))
                {
                    filtered.Add(e);
                }
            }

            return SortAndTrimBucket(filtered);
        }

        public IReadOnlyDictionary<string, IReadOnlyList<HighScoreEntry>> GetTopScoresByLevel()
        {
            IReadOnlyList<HighScoreEntry> loaded = _storage.LoadHighScores();
            Dictionary<string, List<HighScoreEntry>> buckets = GroupAndTrimByLevel(loaded);
            var result = new Dictionary<string, IReadOnlyList<HighScoreEntry>>(StringComparer.OrdinalIgnoreCase);
            for (int levelIdx = CampaignProfile.MinLevelIndex; levelIdx <= CampaignProfile.MaxLevelIndex; levelIdx++)
            {
                string levelId = $"level_{levelIdx:D2}";
                result[levelId] = buckets.TryGetValue(levelId, out List<HighScoreEntry> list)
                    ? list
                    : Array.Empty<HighScoreEntry>();
            }

            foreach (KeyValuePair<string, List<HighScoreEntry>> kv in buckets)
            {
                if (!result.ContainsKey(kv.Key))
                {
                    result[kv.Key] = kv.Value;
                }
            }

            return result;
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
                if (existing[i] != null)
                {
                    combined.Add(existing[i]);
                }
            }

            combined.Add(entry);
            Dictionary<string, List<HighScoreEntry>> buckets = GroupAndTrimByLevel(combined);
            List<HighScoreEntry> flattened = FlattenBuckets(buckets);
            _storage.SaveHighScores(flattened);

            return buckets.TryGetValue(entry.LevelId, out List<HighScoreEntry> levelScores)
                ? levelScores
                : Array.Empty<HighScoreEntry>();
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

        public void ResetScoresForLevel(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId))
            {
                return;
            }

            IReadOnlyList<HighScoreEntry> existing = _storage.LoadHighScores();
            var remaining = new List<HighScoreEntry>(existing.Count);
            for (int i = 0; i < existing.Count; i++)
            {
                HighScoreEntry e = existing[i];
                if (e != null && !string.Equals(e.LevelId, levelId, StringComparison.OrdinalIgnoreCase))
                {
                    remaining.Add(e);
                }
            }

            _storage.SaveHighScores(remaining);
        }

        public void ResetAllScores()
        {
            _storage.SaveHighScores(Array.Empty<HighScoreEntry>());
        }

        private Dictionary<string, List<HighScoreEntry>> GroupAndTrimByLevel(IReadOnlyList<HighScoreEntry> entries)
        {
            var buckets = new Dictionary<string, List<HighScoreEntry>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < entries.Count; i++)
            {
                HighScoreEntry e = entries[i];
                if (e == null)
                {
                    continue;
                }

                string key = e.LevelId;
                if (!buckets.TryGetValue(key, out List<HighScoreEntry> list))
                {
                    list = new List<HighScoreEntry>();
                    buckets[key] = list;
                }

                list.Add(e);
            }

            foreach (List<HighScoreEntry> bucket in buckets.Values)
            {
                bucket.Sort();
                if (bucket.Count > _maxEntriesPerLevel)
                {
                    bucket.RemoveRange(_maxEntriesPerLevel, bucket.Count - _maxEntriesPerLevel);
                }
            }

            return buckets;
        }

        private List<HighScoreEntry> SortAndTrimBucket(List<HighScoreEntry> bucket)
        {
            bucket.Sort();
            if (bucket.Count > _maxEntriesPerLevel)
            {
                bucket.RemoveRange(_maxEntriesPerLevel, bucket.Count - _maxEntriesPerLevel);
            }

            return bucket;
        }

        private static List<HighScoreEntry> SortAllEntries(IReadOnlyList<HighScoreEntry> entries)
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
            return sorted;
        }

        private static List<HighScoreEntry> FlattenBuckets(Dictionary<string, List<HighScoreEntry>> buckets)
        {
            var levelKeys = new List<string>(buckets.Keys);
            levelKeys.Sort(StringComparer.OrdinalIgnoreCase);
            var flattened = new List<HighScoreEntry>();
            for (int k = 0; k < levelKeys.Count; k++)
            {
                flattened.AddRange(buckets[levelKeys[k]]);
            }

            return flattened;
        }
    }
}
