using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// axial 좌표와 지면(y = 0) 월드 위치를 pointy-top 배치로 변환한다 (ADR-002).
    /// size는 타일 중심에서 꼭짓점까지 거리다.
    /// </summary>
    public static class HexLayout
    {
        private static readonly float s_sqrt3 = Mathf.Sqrt(3f);

        public static Vector3 ToWorld(HexCoord coord, float size)
        {
            float x = size * s_sqrt3 * (coord.Q + coord.R / 2f);
            float z = -1.5f * size * coord.R;
            return new Vector3(x, 0f, z);
        }

        public static HexCoord FromWorld(Vector3 position, float size)
        {
            float r = -position.z / (1.5f * size);
            float q = position.x / (s_sqrt3 * size) - r / 2f;
            return RoundCube(q, r);
        }

        private static HexCoord RoundCube(float q, float r)
        {
            float s = -q - r;
            float roundedQ = Mathf.Round(q);
            float roundedR = Mathf.Round(r);
            float roundedS = Mathf.Round(s);

            float diffQ = Mathf.Abs(roundedQ - q);
            float diffR = Mathf.Abs(roundedR - r);
            float diffS = Mathf.Abs(roundedS - s);

            if (diffQ > diffR && diffQ > diffS)
            {
                roundedQ = -roundedR - roundedS;
            }
            else if (diffR > diffS)
            {
                roundedR = -roundedQ - roundedS;
            }

            return new HexCoord((int)roundedQ, (int)roundedR);
        }
    }
}
