using Hexpanse.Domain.Achievements;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Festivals;
using Hexpanse.Domain.Map;
using Hexpanse.Domain.Rivals;

namespace Hexpanse.Network
{
    /// <summary>
    /// 게임을 시작할 때 쓰는 기획 수치 묶음. 각 설정은 만들 때 이미 검증됐다 (DesignData ADR-001).
    /// </summary>
    public sealed class GameDesignData
    {
        public GameDesignData(
            MapConfig map, EconomyConfig economy, ExpansionConfig expansion, InfluenceConfig influence, RivalConfig rivals, DefenseConfig defense,
            DevelopmentConfig development, CapitalConfig capital, FestivalConfig festival, FacilityConfig facilities, TileEventConfig tileEvents, OfflineIncomeConfig offlineIncome, MilestoneConfig milestones,
            AchievementConfig achievements)
        {
            Map = map;
            Economy = economy;
            Expansion = expansion;
            Influence = influence;
            Rivals = rivals;
            Defense = defense;
            Development = development;
            Capital = capital;
            Festival = festival;
            Facilities = facilities;
            TileEvents = tileEvents;
            OfflineIncome = offlineIncome;
            Milestones = milestones;
            Achievements = achievements;
        }

        public MapConfig Map { get; }
        public EconomyConfig Economy { get; }
        public ExpansionConfig Expansion { get; }
        public InfluenceConfig Influence { get; }
        public RivalConfig Rivals { get; }
        public DefenseConfig Defense { get; }
        public DevelopmentConfig Development { get; }
        public CapitalConfig Capital { get; }
        public FestivalConfig Festival { get; }
        public FacilityConfig Facilities { get; }
        public TileEventConfig TileEvents { get; }
        public OfflineIncomeConfig OfflineIncome { get; }
        public MilestoneConfig Milestones { get; }

        /// <summary>서버에 목표가 없으면 비어 있다. 업적이 없어도 게임은 시작한다.</summary>
        public AchievementConfig Achievements { get; }
    }
}
