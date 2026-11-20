namespace HexStrategy.Core.Entities
{
    public readonly struct SquadSlotSelection
    {
        private readonly UnitClass _unitClass;
        private readonly HexCoord _spawnCoord;

        public SquadSlotSelection(UnitClass unitClass, HexCoord spawnCoord)
        {
            _unitClass = unitClass;
            _spawnCoord = spawnCoord;
        }

        public UnitClass UnitClass => _unitClass;
        public HexCoord SpawnCoord => _spawnCoord;
    }
}
