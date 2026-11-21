using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public sealed class BattleMetrics
    {
        private int _enemyKills;
        private int _flankCount;

        public BattleMetrics()
        {
            _enemyKills = 0;
            _flankCount = 0;
        }

        public int EnemyKills => _enemyKills;
        public int FlankCount => _flankCount;

        public void RecordKill()
        {
            _enemyKills++;
        }

        public void RecordFlank()
        {
            _flankCount++;
        }

        public void Restore(int kills, int flanks)
        {
            if (kills < 0 || flanks < 0)
            {
                throw new SaveCorruptedException(
                    $"BattleMetrics cannot be restored with negative values ({kills}, {flanks}).");
            }

            _enemyKills = kills;
            _flankCount = flanks;
        }

        public BattleMetricsSnapshot ToSnapshot()
        {
            return new BattleMetricsSnapshot(_enemyKills, _flankCount);
        }
    }
}
