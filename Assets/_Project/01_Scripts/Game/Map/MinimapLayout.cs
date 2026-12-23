using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 지도 전체가 들어가는 정사각형 미니맵의 자리(0~1)와 지면의 위치를 서로 바꾼다. 수도가 언제나 가운데에 있다.
    /// </summary>
    public sealed class MinimapLayout
    {
        // 가장자리 타일이 틀에 붙지 않게 두는 여백.
        private const float Margin = 1.03f;

        private readonly float _tileSize;
        private readonly float _halfExtent;

        public MinimapLayout(int mapRadius, float tileSize)
        {
            _tileSize = tileSize;

            // 가운데 줄의 가로가 가장 길다.
            _halfExtent = Mathf.Sqrt(3f) * tileSize * (mapRadius + 0.5f) * Margin;
        }

        public Vector2 ToNormalized(Vector3 groundPosition)
        {
            return new Vector2(ToNormalized(groundPosition.x), ToNormalized(groundPosition.z));
        }

        public Vector3 ToGround(Vector2 normalized)
        {
            return new Vector3(ToGround(normalized.x), 0f, ToGround(normalized.y));
        }

        /// <summary>그 자리에 있는 타일의 좌표. 지도에 없는 좌표일 수 있다.</summary>
        public HexCoord ToCoord(Vector2 normalized)
        {
            return HexLayout.FromWorld(ToGround(normalized), _tileSize);
        }

        private float ToNormalized(float ground)
        {
            return ((ground / _halfExtent) + 1f) / 2f;
        }

        private float ToGround(float normalized)
        {
            return ((normalized * 2f) - 1f) * _halfExtent;
        }
    }
}
