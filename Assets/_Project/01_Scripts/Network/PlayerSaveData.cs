using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Economy;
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

        /// <summary>지금의 게임 상태를 담는다. 나중에 도메인이 바뀌어도 담은 값은 그대로다.</summary>
        public static PlayerSaveData Capture(HexWorld world, NationEconomy economy)
        {
            return new PlayerSaveData(world.Seed, world.Radius, world.OwnedTiles.ToArray(), economy.Population, economy.Money);
        }
    }
}
