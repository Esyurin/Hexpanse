using System.Collections.Generic;
using Hexpanse.Domain.Map;

namespace Hexpanse.Network
{
    /// <summary>
    /// 저장된 게임 상태의 값. 게임 규칙에 맞는지는 복원할 때 도메인이 판정한다.
    /// </summary>
    public sealed class PlayerSaveData
    {
        public PlayerSaveData(int seed, int radius, IReadOnlyList<HexCoord> ownedTiles, double population, double money)
        {
            Seed = seed;
            Radius = radius;
            OwnedTiles = ownedTiles;
            Population = population;
            Money = money;
        }

        public int Seed { get; }
        public int Radius { get; }
        public IReadOnlyList<HexCoord> OwnedTiles { get; }
        public double Population { get; }
        public double Money { get; }
    }
}
