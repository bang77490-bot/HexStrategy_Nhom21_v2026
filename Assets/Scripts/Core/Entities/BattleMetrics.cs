using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public sealed class BattleMetrics
    {
        private int _enemyKills;
        private int _flankCount;
        private int _collisionCount;

        public BattleMetrics()
        {
            _enemyKills = 0;
            _flankCount = 0;
            _collisionCount = 0;
        }

        public int EnemyKills => _enemyKills;
        public int FlankCount => _flankCount;
        public int CollisionCount => _collisionCount;

        public void RecordKill()
        {
            _enemyKills++;
        }

        public void RecordFlank()
        {
            _flankCount++;
        }

        public void RecordCollision()
        {
            _collisionCount++;
        }

        public void Restore(int kills, int flanks, int collisions)
        {
            if (kills < 0 || flanks < 0 || collisions < 0)
            {
                throw new SaveCorruptedException(
                    $"BattleMetrics cannot be restored with negative values ({kills}, {flanks}, {collisions}).");
            }

            _enemyKills = kills;
            _flankCount = flanks;
            _collisionCount = collisions;
        }

        public BattleMetricsSnapshot ToSnapshot()
        {
            return new BattleMetricsSnapshot(_enemyKills, _flankCount, _collisionCount);
        }
    }
}
