using System;
using HexStrategy.Core.Entities;
using UnityEngine;

namespace HexStrategy.App.Input
{
    /// <summary>
    /// Stateless helper converting between Pointy-Top Axial HexCoord (q, r) and Unity 2D World positions.
    /// Contains presentation projection math only (no domain rules).
    /// </summary>
    public sealed class HexCoordinateMapper
    {
        private static readonly float Sqrt3 = Mathf.Sqrt(3f);

        private readonly float _hexSize;
        private readonly Vector2 _originOffset;

        public HexCoordinateMapper(float hexSize = 1.0f, Vector2 originOffset = default)
        {
            _hexSize = hexSize > 0.01f ? hexSize : 1.0f;
            _originOffset = originOffset;
        }

        public float HexSize => _hexSize;

        public Vector3 HexToWorld(HexCoord coord, float z = 0f)
        {
            float x = _hexSize * Sqrt3 * (coord.Q + coord.R * 0.5f) + _originOffset.x;
            float y = -_hexSize * 1.5f * coord.R + _originOffset.y;
            return new Vector3(x, y, z);
        }

        public HexCoord WorldToHex(Vector3 worldPos)
        {
            float px = worldPos.x - _originOffset.x;
            float py = -(worldPos.y - _originOffset.y);

            float qFrac = (Sqrt3 / 3f * px - py / 3f) / _hexSize;
            float rFrac = (2f / 3f * py) / _hexSize;
            float sFrac = -qFrac - rFrac;

            int q = Mathf.RoundToInt(qFrac);
            int r = Mathf.RoundToInt(rFrac);
            int s = Mathf.RoundToInt(sFrac);

            float qDiff = Mathf.Abs(q - qFrac);
            float rDiff = Mathf.Abs(r - rFrac);
            float sDiff = Mathf.Abs(s - sFrac);

            if (qDiff > rDiff && qDiff > sDiff)
            {
                q = -r - s;
            }
            else if (rDiff > sDiff)
            {
                r = -q - s;
            }

            return new HexCoord(q, r);
        }

        public Bounds ComputeGridWorldBounds(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return new Bounds(Vector3.zero, Vector3.one);
            }

            Vector3 min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, 0f);
            Vector3 max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, 0f);

            for (int row = 0; row < height; row++)
            {
                for (int col = 0; col < width; col++)
                {
                    Vector3 pos = HexToWorld(HexCoord.FromOddR(col, row));
                    min.x = Math.Min(min.x, pos.x);
                    min.y = Math.Min(min.y, pos.y);
                    max.x = Math.Max(max.x, pos.x);
                    max.y = Math.Max(max.y, pos.y);
                }
            }

            float padding = _hexSize * 1.25f;
            min.x -= padding;
            min.y -= padding;
            max.x += padding;
            max.y += padding;

            var bounds = new Bounds();
            bounds.SetMinMax(min, max);
            return bounds;
        }
    }
}
