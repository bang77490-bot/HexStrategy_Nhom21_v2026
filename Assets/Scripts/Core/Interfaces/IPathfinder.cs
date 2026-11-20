using System.Collections.Generic;
using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Interfaces
{
    public interface IPathfinder
    {
        IReadOnlyDictionary<HexCoord, int> GetReachableTiles(HexGrid grid, Unit unit);
        IReadOnlyList<HexCoord> FindShortestPath(HexGrid grid, Unit unit, HexCoord goal, bool ignoreMoveLimit = false);
        IReadOnlyList<HexCoord> FindShortestPathFrom(
            HexGrid grid,
            Unit unit,
            HexCoord startPos,
            HexCoord goal,
            bool ignoreMoveLimit = false);
    }
}
