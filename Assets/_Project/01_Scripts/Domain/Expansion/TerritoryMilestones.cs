using System;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 영토가 축하할 타일 수에 닿는 순간을 알린다. 저장된 영토를 복원할 때는 알리지 않는다.
    /// </summary>
    public sealed class TerritoryMilestones
    {
        private readonly HexWorld _world;
        private readonly MilestoneConfig _config;
        private int _highestTileCount;

        public TerritoryMilestones(HexWorld world, MilestoneConfig config)
        {
            _world = world;
            _config = config;
            _highestTileCount = world.OwnedTiles.Count;

            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            _world.TileClaimed += OnTileClaimed;
        }

        /// <summary>방금 닿은 타일 수를 알린다.</summary>
        public event Action<int> Reached;

        // 빼앗긴 타일을 되찾아 같은 수에 다시 닿아도 두 번 축하하지 않는다.
        private void OnTileClaimed(HexCoord coord)
        {
            int tileCount = _world.OwnedTiles.Count;
            if (tileCount <= _highestTileCount)
            {
                return;
            }

            _highestTileCount = tileCount;
            if (_config.Contains(tileCount))
            {
                Reached?.Invoke(tileCount);
            }
        }
    }
}
