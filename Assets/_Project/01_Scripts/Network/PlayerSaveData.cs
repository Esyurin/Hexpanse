using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Achievements;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Festivals;
using Hexpanse.Domain.Map;
using Hexpanse.Domain.Rivals;

namespace Hexpanse.Network
{
    /// <summary>
    /// 저장된 게임 상태의 값. 게임 규칙에 맞는지는 복원할 때 도메인이 판정한다.
    /// </summary>
    public sealed class PlayerSaveData
    {
        public PlayerSaveData(
            int seed, int radius, IReadOnlyList<HexCoord> ownedTiles, double population, double money,
            IReadOnlyList<MaterialAmount> materials, int? capitalLevel,
            IReadOnlyList<DevelopedTile> developedTiles, IReadOnlyList<PlacedFacility> placedFacilities, IReadOnlyList<TileInfluence> influencedTiles,
            IReadOnlyList<RivalTerritory> rivals, IReadOnlyList<HexCoord> rebelTiles, FestivalRecord festival,
            IReadOnlyList<AchievementRecord> achievements, bool isAutoPlaceEnabled, bool isAutoExpandEnabled, bool isAutoDevelopEnabled,
            bool isAutoConstructEnabled)
        {
            Seed = seed;
            Radius = radius;
            OwnedTiles = ownedTiles;
            Population = population;
            Money = money;
            Materials = materials;
            CapitalLevel = capitalLevel;
            DevelopedTiles = developedTiles;
            PlacedFacilities = placedFacilities;
            InfluencedTiles = influencedTiles;
            Rivals = rivals;
            RebelTiles = rebelTiles;
            Festival = festival;
            Achievements = achievements;
            IsAutoPlaceEnabled = isAutoPlaceEnabled;
            IsAutoExpandEnabled = isAutoExpandEnabled;
            IsAutoDevelopEnabled = isAutoDevelopEnabled;
            IsAutoConstructEnabled = isAutoConstructEnabled;
        }

        public int Seed { get; }
        public int Radius { get; }
        public IReadOnlyList<HexCoord> OwnedTiles { get; }
        public double Population { get; }
        public double Money { get; }

        /// <summary>자원별 보유량. 없는 종류는 0이다.</summary>
        public IReadOnlyList<MaterialAmount> Materials { get; }

        /// <summary>수도 업그레이드가 없던 때의 저장 데이터면 null이다.</summary>
        public int? CapitalLevel { get; }

        public IReadOnlyList<DevelopedTile> DevelopedTiles { get; }
        public IReadOnlyList<PlacedFacility> PlacedFacilities { get; }

        /// <summary>주인이 바뀌고 있는 타일의 영향도와, 고정한 내 타일의 남은 시간. 둘 다 0인 타일은 없다.</summary>
        public IReadOnlyList<TileInfluence> InfluencedTiles { get; }

        /// <summary>다른 국가의 수도와 타일. 다른 국가가 없던 때의 저장 데이터면 비어 있다.</summary>
        public IReadOnlyList<RivalTerritory> Rivals { get; }

        /// <summary>반란군이 차지한 타일. 반란이 없던 때의 저장 데이터면 비어 있다.</summary>
        public IReadOnlyList<HexCoord> RebelTiles { get; }

        /// <summary>축제를 연 횟수와 남은 시간. 축제가 없던 때의 저장 데이터면 한 번도 열지 않은 상태다.</summary>
        public FestivalRecord Festival { get; }

        /// <summary>업적의 최고값과 누적값. 업적이 없던 때의 저장 데이터면 비어 있다.</summary>
        public IReadOnlyList<AchievementRecord> Achievements { get; }

        public bool IsAutoPlaceEnabled { get; }
        public bool IsAutoExpandEnabled { get; }

        /// <summary>자동 자원 강화가 없던 때의 저장 데이터면 꺼져 있다.</summary>
        public bool IsAutoDevelopEnabled { get; }

        /// <summary>자동 시설 건설이 없던 때의 저장 데이터면 꺼져 있다.</summary>
        public bool IsAutoConstructEnabled { get; }

        public double GetMaterial(MaterialKind kind)
        {
            return Materials.Where(material => material.Kind == kind).Sum(material => material.Amount);
        }

        /// <summary>지금의 게임 상태를 담는다. 나중에 도메인이 바뀌어도 담은 값은 그대로다.</summary>
        public static PlayerSaveData Capture(
            HexWorld world, NationEconomy economy, ResourceDevelopment development, NationCapital capital, NationFacilities facilities,
            TerritoryInfluence influence, RivalNations rivals, NationFestival festival, NationAchievements achievements,
            FacilityPlacement placement, AutoExpansion autoExpansion, AutoDevelopment autoDevelopment, AutoConstruction autoConstruction)
        {
            var influencedTiles = new List<TileInfluence>();
            influence.CopyTo(influencedTiles);
            return new PlayerSaveData(
                world.Seed, world.Radius, world.OwnedTiles.ToArray(), economy.Population, economy.Money,
                economy.Materials.GetAmounts(), capital.Level,
                development.GetDevelopedTiles(), facilities.GetPlacedFacilities(), influencedTiles, rivals.GetTerritories(),
                world.GetRivalTiles(HexWorld.Rebels).ToArray(), festival.GetRecord(), achievements.GetRecords(),
                placement.IsAutoPlaceEnabled, autoExpansion.IsEnabled, autoDevelopment.IsEnabled, autoConstruction.IsEnabled);
        }
    }
}
