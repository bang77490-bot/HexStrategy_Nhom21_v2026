using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// Immutable Pointy-Top Hex coordinate in Axial (Q, R) with implicit Cube component S = -Q - R.
    /// Invariant: Q + R + S == 0.
    /// </summary>
    public readonly struct HexCoord : IEquatable<HexCoord>
    {
        public static readonly IReadOnlyList<HexCoord> Directions = new[]
        {
            new HexCoord(1, 0),   // E
            new HexCoord(1, -1),  // NE
            new HexCoord(0, -1),  // NW
            new HexCoord(-1, 0),  // W
            new HexCoord(-1, 1),  // SW
            new HexCoord(0, 1)    // SE
        };

        private readonly int _q;
        private readonly int _r;

        public HexCoord(int q, int r)
        {
            _q = q;
            _r = r;
        }

        public int Q => _q;
        public int R => _r;
        public int S => -_q - _r;

        public int DistanceTo(HexCoord other)
        {
            int dq = Math.Abs(_q - other._q);
            int dr = Math.Abs(_r - other._r);
            int ds = Math.Abs(S - other.S);
            return (dq + dr + ds) / 2;
        }

        public HexCoord Add(HexCoord offset)
        {
            return new HexCoord(_q + offset._q, _r + offset._r);
        }

        public HexCoord Subtract(HexCoord other)
        {
            return new HexCoord(_q - other._q, _r - other._r);
        }

        public IReadOnlyList<HexCoord> GetNeighbors()
        {
            var neighbors = new HexCoord[Directions.Count];
            for (int i = 0; i < Directions.Count; i++)
            {
                neighbors[i] = Add(Directions[i]);
            }

            return neighbors;
        }

        public HexCoord GetUnitDirectionTo(HexCoord adjacent)
        {
            if (DistanceTo(adjacent) != 1)
            {
                throw new InvalidMoveException(
                    $"Cannot compute unit hex direction from {this} to non-adjacent coordinate {adjacent}.");
            }

            return adjacent.Subtract(this);
        }

        public bool TryGetRayDirection(HexCoord target, int maxSteps, out HexCoord direction, out int steps)
        {
            direction = default;
            steps = 0;

            if (maxSteps < 1 || target == this)
            {
                return false;
            }

            for (int d = 0; d < Directions.Count; d++)
            {
                HexCoord dir = Directions[d];
                for (int s = 1; s <= maxSteps; s++)
                {
                    if (_q + dir._q * s == target._q && _r + dir._r * s == target._r)
                    {
                        direction = dir;
                        steps = s;
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Computes up to <paramref name="maxSteps"/> consecutive hex tiles stepping directly away from
        /// <paramref name="target"/> (opposite vector from this tile to target) using deterministic cube-line rounding.
        /// </summary>
        public IReadOnlyList<HexCoord> GetRetreatStepPath(HexCoord target, int maxSteps)
        {
            int dist = DistanceTo(target);
            if (dist == 0 || maxSteps < 1)
            {
                return Array.Empty<HexCoord>();
            }

            int oppQ = _q - target._q;
            int oppR = _r - target._r;
            int oppS = S - target.S;

            var steps = new List<HexCoord>(maxSteps);
            for (int step = 1; step <= maxSteps; step++)
            {
                double t = step / (double)dist;
                double fq = _q + oppQ * t + 1e-6;
                double fr = _r + oppR * t + 2e-6;
                double fs = S + oppS * t - 3e-6;

                int rq = (int)Math.Round(fq);
                int rr = (int)Math.Round(fr);
                int rs = (int)Math.Round(fs);

                double dq = Math.Abs(rq - fq);
                double dr = Math.Abs(rr - fr);
                double ds = Math.Abs(rs - fs);

                if (dq > dr && dq > ds)
                {
                    rq = -rr - rs;
                }
                else if (dr > ds)
                {
                    rr = -rq - rs;
                }

                steps.Add(new HexCoord(rq, rr));
            }

            return steps;
        }

        public static HexCoord FromOddR(int col, int row)
        {
            int q = col - (row >> 1);
            return new HexCoord(q, row);
        }

        public void ToOddR(out int col, out int row)
        {
            row = _r;
            col = _q + (_r >> 1);
        }

        public bool IsInOddRBounds(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return false;
            }

            int col = _q + (_r >> 1);
            return _r >= 0 && _r < height && col >= 0 && col < width;
        }

        public bool Equals(HexCoord other)
        {
            return _q == other._q && _r == other._r;
        }

        public override bool Equals(object obj)
        {
            return obj is HexCoord other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (_q * 397) ^ _r;
            }
        }

        public static bool operator ==(HexCoord left, HexCoord right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(HexCoord left, HexCoord right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return $"({_q}, {_r})";
        }
    }
}
