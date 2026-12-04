using System;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// Stationary fortification objective for Defense stages (e.g., Citadel Keep / North Gate).
    /// Possesses its own HP and DEF loaded from configuration/level data, does not move or attack,
    /// triggers Defeat when HP reaches 0, and persists cleanly across Save/Load.
    /// </summary>
    public sealed class DefenseStructure
    {
        public const string DefaultStructureId = "DEFENSE_KEEP";

        private readonly string _id;
        private readonly string _displayName;
        private readonly Faction _faction;
        private readonly HexCoord _position;
        private readonly int _maxHp;
        private int _currentHp;
        private readonly int _def;

        public DefenseStructure(
            string id,
            string displayName,
            HexCoord position,
            int maxHp,
            int def)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new InvalidLevelDataException("DefenseStructure id cannot be null or empty.");
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new InvalidLevelDataException($"DefenseStructure '{id}' displayName cannot be empty.");
            }

            if (maxHp <= 0)
            {
                throw new InvalidLevelDataException($"DefenseStructure '{id}' maxHp must be > 0, got {maxHp}.");
            }

            if (def < 0)
            {
                throw new InvalidLevelDataException($"DefenseStructure '{id}' def cannot be negative, got {def}.");
            }

            _id = id.Trim();
            _displayName = displayName.Trim();
            _faction = Faction.Player;
            _position = position;
            _maxHp = maxHp;
            _currentHp = maxHp;
            _def = def;
        }

        public string Id => _id;
        public string DisplayName => _displayName;
        public Faction Faction => _faction;
        public HexCoord Position => _position;
        public int MaxHp => _maxHp;
        public int CurrentHp => _currentHp;
        public int Def => _def;
        public bool IsAlive => _currentHp > 0;
        public bool IsDestroyed => _currentHp == 0;

        public void TakeDamage(int amount)
        {
            if (amount < 0)
            {
                throw new InvalidMoveException($"DefenseStructure damage cannot be negative, got {amount}.");
            }

            _currentHp = Math.Max(0, _currentHp - amount);
        }

        public void RestoreHp(int currentHp)
        {
            if (currentHp < 0 || currentHp > _maxHp)
            {
                throw new SaveCorruptedException(
                    $"Cannot restore DefenseStructure '{_id}' currentHp {currentHp} outside [0, {_maxHp}].");
            }

            _currentHp = currentHp;
        }
    }
}
