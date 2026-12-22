using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Map;

namespace Hexpanse.Network
{
    /// <summary>
    /// 게임을 시작할 때 쓰는 기획 수치 묶음. 각 설정은 만들 때 이미 검증됐다 (DesignData ADR-001).
    /// </summary>
    public sealed class GameDesignData
    {
        public GameDesignData(MapConfig map, EconomyConfig economy, ExpansionConfig expansion)
        {
            Map = map;
            Economy = economy;
            Expansion = expansion;
        }

        public MapConfig Map { get; }
        public EconomyConfig Economy { get; }
        public ExpansionConfig Expansion { get; }
    }
}
