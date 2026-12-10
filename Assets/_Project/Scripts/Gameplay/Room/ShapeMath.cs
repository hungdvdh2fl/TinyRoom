using System.Collections.Generic;
using UnityEngine;

namespace TinyRoom.Gameplay.Room
{
    public static class ShapeMath
    {
        private const float CoverEach = 0.01f;
        private const float CoverTotal = 0.045f;
        private const int CoverGrid = 40;

        private static readonly List<ClutterItem> AboveBuffer = new List<ClutterItem>(64);
        private static readonly int[] CellOwners = new int[CoverGrid * CoverGrid * 8];
        private static readonly int[] CellOwnerCounts = new int[CoverGrid * CoverGrid];
        private static int[] _hitCounts = new int[64];

        public static Vector2[] ToWorldPoint(Vector2[] local, Vector2 position, Vector2 scale, float angle)
        {
            var result = new Vector2[local.Length];
            float radians = angle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            for (int i = 0; i < local.Length; i++)
            {
                float x = local[i].x * scale.x;
                float y = local[i].y * scale.y;
                result[i] = new Vector2(x * cos - y * sin + position.x, x * sin + y * cos + position.y);
            }
            return result;
        }

        public static Rect GetBounds(Vector2[] poly)
        {
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 p = poly[i];
                if (p.x < minX) minX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.x > maxX) maxX = p.x;
                if (p.y > maxY) maxY = p.y;
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        public static bool ContainsPoint(Vector2 point, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[j];
                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        public static float DistanceToShape(Vector2 point, Vector2[] poly)
        {
            if (ContainsPoint(point, poly))
            {
                return 0f;
            }
            float best = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j];
                Vector2 b = poly[i];
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude) : 0f;
                float d = (a + ab * t - point).sqrMagnitude;
                if (d < best) best = d;
            }
            return Mathf.Sqrt(best);
        }

        public static bool IsHidden(ClutterItem item, IReadOnlyList<ClutterItem> items)
        {
            AboveBuffer.Clear();
            Rect bounds = item.Bounds;
            for (int i = item.Order + 1; i < items.Count; i++)
            {
                ClutterItem other = items[i];
                if (other.IsActive && other.Bounds.Overlaps(bounds))
                {
                    AboveBuffer.Add(other);
                }
            }
            if (AboveBuffer.Count == 0)
            {
                return false;
            }

            if (_hitCounts.Length < AboveBuffer.Count)
            {
                _hitCounts = new int[AboveBuffer.Count * 2];
            }
            System.Array.Clear(_hitCounts, 0, AboveBuffer.Count);

            int insideCells = 0;
            float stepX = bounds.width / CoverGrid;
            float stepY = bounds.height / CoverGrid;
            for (int gx = 0; gx < CoverGrid; gx++)
            {
                float x = bounds.xMin + stepX * (gx + 0.5f);
                for (int gy = 0; gy < CoverGrid; gy++)
                {
                    float y = bounds.yMin + stepY * (gy + 0.5f);
                    var point = new Vector2(x, y);
                    if (!ContainsPoint(point, item.Poly))
                    {
                        continue;
                    }

                    int cell = insideCells;
                    int owners = 0;
                    for (int k = 0; k < AboveBuffer.Count; k++)
                    {
                        ClutterItem other = AboveBuffer[k];
                        if (other.Bounds.Contains(point) && ContainsPoint(point, other.Poly))
                        {
                            _hitCounts[k]++;
                            if (owners < 8)
                            {
                                CellOwners[cell * 8 + owners] = k;
                                owners++;
                            }
                        }
                    }
                    CellOwnerCounts[cell] = owners;
                    insideCells++;
                }
            }

            if (insideCells == 0)
            {
                return false;
            }

            int coveredCells = 0;
            for (int cell = 0; cell < insideCells; cell++)
            {
                int owners = CellOwnerCounts[cell];
                for (int o = 0; o < owners; o++)
                {
                    int k = CellOwners[cell * 8 + o];
                    if ((float)_hitCounts[k] / insideCells >= CoverEach)
                    {
                        coveredCells++;
                        break;
                    }
                }
            }
            return (float)coveredCells / insideCells >= CoverTotal;
        }
    }
}
