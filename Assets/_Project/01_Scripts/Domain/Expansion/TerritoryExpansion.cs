using System;
using System.Collections.Generic;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 인구가 기준에 닿았을 때만 영토를 넓히는 규칙. 기준과 조건은 저장하지 않고 조회할 때마다 계산한다 (Expansion ADR-001).
    /// </summary>
    public sealed class TerritoryExpansion
    {
        private readonly HexWorld _world;
        private readonly NationEconomy _economy;
        private readonly ExpansionConfig _config;

        // 마지막으로 확인한 확장 조건. 알림을 낼지 정하는 데만 쓴다.
        private bool _couldExpand;

        public TerritoryExpansion(HexWorld world, NationEconomy economy, ExpansionConfig config)
        {
            _world = world;
            _economy = economy;
            _config = config;
            _couldExpand = CanExpand;

            // 세 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            _economy.PopulationChanged += OnPopulationChanged;
            _world.TileClaimed += OnTerritoryChanged;
            _world.TileLost += OnTerritoryChanged;
            _world.RivalTileClaimed += OnTerritoryChanged;
        }

        /// <summary>인구나 영토가 바뀌어 확장 상태를 다시 조회해야 함을 알린다.</summary>
        public event Action Changed;

        /// <summary>얻을 수 있는 타일이 바뀌었음을 알린다. 인구만 늘고 조건이 그대로면 오지 않는다 (Facility ADR-003).</summary>
        public event Action ClaimableTilesChanged;

        /// <summary>다음 확장에 필요한 인구. 보유 타일 수로 정해진다 (Spec 5.1).</summary>
        public double RequiredPopulation =>
            _config.PopulationBase * Math.Pow(_world.OwnedTiles.Count, _config.PopulationExponent);

        public bool CanExpand => _economy.Population >= RequiredPopulation;

        /// <summary>다음 확장까지 남은 인구. 조건을 채웠으면 0이다.</summary>
        public double RemainingPopulation => Math.Max(0d, RequiredPopulation - _economy.Population);

        /// <summary>지금 얻을 수 있는 타일. 조건을 채우지 못했으면 비어 있다.</summary>
        public IReadOnlyCollection<HexCoord> GetClaimableTiles()
        {
            return CanExpand ? _world.GetExpandableTiles() : Array.Empty<HexCoord>();
        }

        // 조건을 채우지 못했거나 확장 가능 타일이 아니면 상태를 바꾸지 않고 false를 돌려준다 (FR-005).
        public bool TryExpand(HexCoord coord)
        {
            return CanExpand && _world.TryClaim(coord);
        }

        private void OnPopulationChanged(double population)
        {
            Changed?.Invoke();

            bool canExpand = CanExpand;
            if (canExpand == _couldExpand)
            {
                return;
            }

            _couldExpand = canExpand;
            ClaimableTilesChanged?.Invoke();
        }

        // 다른 국가가 빈 타일을 얻으면 내가 얻을 수 있는 타일이 줄어든다.
        private void OnTerritoryChanged(HexCoord coord)
        {
            Changed?.Invoke();
            _couldExpand = CanExpand;
            ClaimableTilesChanged?.Invoke();
        }
    }
}
