using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Rules
{
    public sealed class Pathfinder : IPathfinder
    {
        public IReadOnlyDictionary<HexCoord, int> GetReachableTiles(HexGrid grid, Unit unit)
        {
            var result = new Dictionary<HexCoord, int>();
            if (grid == null || unit == null || !unit.IsAlive || unit.RemainingMovePoints <= 0)
            {
                return result;
            }

            HexCoord start = unit.Position;
            if (!grid.IsInBounds(start))
            {
                return result;
            }

            int maxBudget = unit.RemainingMovePoints;
            var bestCost = new Dictionary<HexCoord, int> { [start] = 0 };
            var openSet = new MinHeap<DijkstraKey, HexCoord>();
            openSet.Enqueue(new DijkstraKey(0, start.R, start.Q), start);

            while (openSet.Count > 0)
            {
                openSet.Dequeue(out DijkstraKey currentKey, out HexCoord current);
                if (currentKey.Cost > bestCost[current])
                {
                    continue;
                }

                for (int i = 0; i < HexCoord.Directions.Count; i++)
                {
                    HexCoord nextCoord = current.Add(HexCoord.Directions[i]);
                    if (!grid.IsInBounds(nextCoord))
                    {
                        continue;
                    }

                    HexTile nextTile = grid.GetTile(nextCoord);
                    if (!nextTile.CanPassThrough(unit))
                    {
                        continue;
                    }

                    int newCost = currentKey.Cost + nextTile.MoveCost;
                    if (newCost > maxBudget)
                    {
                        continue;
                    }

                    if (!bestCost.TryGetValue(nextCoord, out int existingCost) || newCost < existingCost)
                    {
                        bestCost[nextCoord] = newCost;
                        openSet.Enqueue(new DijkstraKey(newCost, nextCoord.R, nextCoord.Q), nextCoord);

                        if (nextTile.CanStopOn())
                        {
                            result[nextCoord] = newCost;
                        }
                    }
                }
            }

            return result;
        }

        public IReadOnlyList<HexCoord> FindShortestPath(
            HexGrid grid,
            Unit unit,
            HexCoord goal,
            bool ignoreMoveLimit = false)
        {
            if (unit == null)
            {
                return Array.Empty<HexCoord>();
            }

            return FindShortestPathFrom(grid, unit, unit.Position, goal, ignoreMoveLimit);
        }

        public IReadOnlyList<HexCoord> FindShortestPathFrom(
            HexGrid grid,
            Unit unit,
            HexCoord startPos,
            HexCoord goal,
            bool ignoreMoveLimit = false)
        {
            if (grid == null || unit == null || !unit.IsAlive)
            {
                return Array.Empty<HexCoord>();
            }

            if (!grid.IsInBounds(startPos) || !grid.IsInBounds(goal))
            {
                return Array.Empty<HexCoord>();
            }

            if (startPos == goal)
            {
                return new[] { startPos };
            }

            HexTile goalTile = grid.GetTile(goal);
            bool goalOccupiedBySelf = ReferenceEquals(goalTile.Occupant, unit);
            if (!goalTile.IsPassable ||
                goalTile.HasAliveDefenseStructure ||
                (goalTile.Occupant != null && !goalOccupiedBySelf))
            {
                return Array.Empty<HexCoord>();
            }

            int maxBudget = ignoreMoveLimit ? int.MaxValue : unit.RemainingMovePoints;
            if (maxBudget <= 0)
            {
                return Array.Empty<HexCoord>();
            }

            var gScore = new Dictionary<HexCoord, int> { [startPos] = 0 };
            var cameFrom = new Dictionary<HexCoord, HexCoord>();
            var closedSet = new HashSet<HexCoord>();
            var openSet = new MinHeap<AStarKey, HexCoord>();

            int hStart = startPos.DistanceTo(goal);
            openSet.Enqueue(new AStarKey(hStart, hStart, startPos.R, startPos.Q), startPos);

            while (openSet.Count > 0)
            {
                openSet.Dequeue(out _, out HexCoord current);
                if (!closedSet.Add(current))
                {
                    continue;
                }

                if (current == goal)
                {
                    return ReconstructPath(cameFrom, startPos, goal);
                }

                int currentG = gScore[current];
                for (int i = 0; i < HexCoord.Directions.Count; i++)
                {
                    HexCoord neighbor = current.Add(HexCoord.Directions[i]);
                    if (!grid.IsInBounds(neighbor) || closedSet.Contains(neighbor))
                    {
                        continue;
                    }

                    HexTile neighborTile = grid.GetTile(neighbor);
                    if (!neighborTile.CanPassThrough(unit))
                    {
                        continue;
                    }

                    int tentativeG = currentG + neighborTile.MoveCost;
                    if (tentativeG > maxBudget)
                    {
                        continue;
                    }

                    if (!gScore.TryGetValue(neighbor, out int existingG) || tentativeG < existingG)
                    {
                        cameFrom[neighbor] = current;
                        gScore[neighbor] = tentativeG;
                        int h = neighbor.DistanceTo(goal);
                        int f = tentativeG + h;
                        openSet.Enqueue(new AStarKey(f, h, neighbor.R, neighbor.Q), neighbor);
                    }
                }
            }

            return Array.Empty<HexCoord>();
        }

        private static IReadOnlyList<HexCoord> ReconstructPath(
            Dictionary<HexCoord, HexCoord> cameFrom,
            HexCoord start,
            HexCoord goal)
        {
            var path = new List<HexCoord>();
            HexCoord cursor = goal;
            while (cursor != start)
            {
                path.Add(cursor);
                cursor = cameFrom[cursor];
            }

            path.Add(start);
            path.Reverse();
            return path;
        }

        private readonly struct DijkstraKey : IComparable<DijkstraKey>
        {
            public readonly int Cost;
            public readonly int R;
            public readonly int Q;

            public DijkstraKey(int cost, int r, int q)
            {
                Cost = cost;
                R = r;
                Q = q;
            }

            public int CompareTo(DijkstraKey other)
            {
                int cmp = Cost.CompareTo(other.Cost);
                if (cmp != 0) return cmp;
                cmp = R.CompareTo(other.R);
                if (cmp != 0) return cmp;
                return Q.CompareTo(other.Q);
            }
        }

        private readonly struct AStarKey : IComparable<AStarKey>
        {
            public readonly int F;
            public readonly int H;
            public readonly int R;
            public readonly int Q;

            public AStarKey(int f, int h, int r, int q)
            {
                F = f;
                H = h;
                R = r;
                Q = q;
            }

            public int CompareTo(AStarKey other)
            {
                int cmp = F.CompareTo(other.F);
                if (cmp != 0) return cmp;
                cmp = H.CompareTo(other.H);
                if (cmp != 0) return cmp;
                cmp = R.CompareTo(other.R);
                if (cmp != 0) return cmp;
                return Q.CompareTo(other.Q);
            }
        }

        private sealed class MinHeap<TKey, TValue> where TKey : IComparable<TKey>
        {
            private readonly List<(TKey Key, TValue Value)> _heap = new List<(TKey, TValue)>();

            public int Count => _heap.Count;

            public void Enqueue(TKey key, TValue value)
            {
                _heap.Add((key, value));
                SiftUp(_heap.Count - 1);
            }

            public void Dequeue(out TKey key, out TValue value)
            {
                (TKey Key, TValue Value) root = _heap[0];
                key = root.Key;
                value = root.Value;

                int lastIndex = _heap.Count - 1;
                _heap[0] = _heap[lastIndex];
                _heap.RemoveAt(lastIndex);

                if (_heap.Count > 0)
                {
                    SiftDown(0);
                }
            }

            private void SiftUp(int index)
            {
                while (index > 0)
                {
                    int parent = (index - 1) >> 1;
                    if (_heap[index].Key.CompareTo(_heap[parent].Key) >= 0)
                    {
                        break;
                    }

                    Swap(index, parent);
                    index = parent;
                }
            }

            private void SiftDown(int index)
            {
                int count = _heap.Count;
                while (true)
                {
                    int left = (index << 1) + 1;
                    int right = left + 1;
                    int smallest = index;

                    if (left < count && _heap[left].Key.CompareTo(_heap[smallest].Key) < 0)
                    {
                        smallest = left;
                    }

                    if (right < count && _heap[right].Key.CompareTo(_heap[smallest].Key) < 0)
                    {
                        smallest = right;
                    }

                    if (smallest == index)
                    {
                        break;
                    }

                    Swap(index, smallest);
                    index = smallest;
                }
            }

            private void Swap(int a, int b)
            {
                (TKey Key, TValue Value) temp = _heap[a];
                _heap[a] = _heap[b];
                _heap[b] = temp;
            }
        }
    }
}
