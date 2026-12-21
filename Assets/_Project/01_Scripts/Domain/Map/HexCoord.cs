using System;
using System.Collections.Generic;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// axial (q, r) 육각 좌표. cube 좌표의 세 번째 축 s는 -q - r로 계산한다.
    /// </summary>
    public readonly struct HexCoord : IEquatable<HexCoord>
    {
        public const int DirectionCount = 6;

        public static readonly HexCoord Zero = new HexCoord(0, 0);

        // 고정 순서 (ADR-001): 0:(+1,0) 1:(+1,-1) 2:(0,-1) 3:(-1,0) 4:(-1,+1) 5:(0,+1)
        // 링 순회 순서와 최소 보장 선택이 이 순서에 기대므로 바꾸지 않는다.
        private static readonly HexCoord[] s_directions =
        {
            new HexCoord(1, 0), new HexCoord(1, -1), new HexCoord(0, -1),
            new HexCoord(-1, 0), new HexCoord(-1, 1), new HexCoord(0, 1),
        };

        public HexCoord(int q, int r)
        {
            Q = q;
            R = r;
        }

        public int Q { get; }
        public int R { get; }
        public int S => -Q - R;

        public static HexCoord Direction(int direction)
        {
            return s_directions[direction];
        }

        public static HexCoord operator +(HexCoord a, HexCoord b)
        {
            return new HexCoord(a.Q + b.Q, a.R + b.R);
        }

        public static HexCoord operator *(HexCoord a, int scale)
        {
            return new HexCoord(a.Q * scale, a.R * scale);
        }

        public static bool operator ==(HexCoord a, HexCoord b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(HexCoord a, HexCoord b)
        {
            return !a.Equals(b);
        }

        public HexCoord Neighbor(int direction)
        {
            return this + Direction(direction);
        }

        public IReadOnlyList<HexCoord> Neighbors()
        {
            var neighbors = new HexCoord[DirectionCount];
            for (int direction = 0; direction < DirectionCount; direction++)
            {
                neighbors[direction] = Neighbor(direction);
            }

            return neighbors;
        }

        public int DistanceTo(HexCoord other)
        {
            int dq = Math.Abs(Q - other.Q);
            int dr = Math.Abs(R - other.R);
            int ds = Math.Abs(S - other.S);
            return Math.Max(dq, Math.Max(dr, ds));
        }

        public static IReadOnlyList<HexCoord> Ring(HexCoord center, int radius)
        {
            if (radius == 0)
            {
                return new[] { center };
            }

            var ring = new List<HexCoord>(DirectionCount * radius);
            HexCoord current = center + Direction(4) * radius;
            for (int direction = 0; direction < DirectionCount; direction++)
            {
                for (int step = 0; step < radius; step++)
                {
                    ring.Add(current);
                    current = current.Neighbor(direction);
                }
            }

            return ring;
        }

        public static IReadOnlyList<HexCoord> Range(HexCoord center, int radius)
        {
            var range = new List<HexCoord>(3 * radius * (radius + 1) + 1);
            for (int dq = -radius; dq <= radius; dq++)
            {
                int minDr = Math.Max(-radius, -dq - radius);
                int maxDr = Math.Min(radius, -dq + radius);
                for (int dr = minDr; dr <= maxDr; dr++)
                {
                    range.Add(new HexCoord(center.Q + dq, center.R + dr));
                }
            }

            return range;
        }

        public bool Equals(HexCoord other)
        {
            return Q == other.Q && R == other.R;
        }

        public override bool Equals(object obj)
        {
            return obj is HexCoord other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Q * 397) ^ R;
            }
        }

        public override string ToString()
        {
            return $"({Q}, {R})";
        }
    }
}
