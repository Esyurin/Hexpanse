using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Facilities
{
    /// <summary>
    /// 자동 시설 건설 설정과 지을 시설의 선택. 비용 판정과 자리 선택은 FacilityPlacement에 맡긴다. 하나만 지을 수 있는 특수 시설은 짓지 않는다.
    /// </summary>
    public sealed class AutoConstruction
    {
        private readonly HexWorld _world;
        private readonly NationEconomy _economy;
        private readonly NationFacilities _facilities;
        private readonly FacilityPlacement _placement;
        private readonly Func<bool> _isUnlocked;

        // 돈은 매 프레임 바뀌므로 비용과 빈자리는 시설, 영토, 수도 레벨이 바뀌었을 때만 다시 구한다.
        private readonly List<Candidate> _candidates = new();
        private bool _areCandidatesStale = true;

        /// <param name="isUnlocked">자동 건설을 쓸 수 있는지 알려 주는 함수. 쓸 수 없으면 설정이 켜져 있어도 짓지 않는다.</param>
        public AutoConstruction(
            HexWorld world, NationEconomy economy, NationCapital capital, NationFacilities facilities, FacilityPlacement placement, Func<bool> isUnlocked,
            bool isEnabled)
        {
            _world = world;
            _economy = economy;
            _facilities = facilities;
            _placement = placement;
            _isUnlocked = isUnlocked;
            IsEnabled = isEnabled;

            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            economy.MoneyChanged += OnMoneyChanged;
            world.TileClaimed += OnTileChanged;
            world.TileLost += OnTileChanged;
            facilities.FacilityPlaced += OnTileChanged;
            facilities.FacilityRemoved += OnTileChanged;
            capital.LevelChanged += OnCapitalLevelChanged;
        }

        /// <summary>자동 건설 설정이 바뀌었음을 알린다.</summary>
        public event Action EnabledChanged;

        /// <summary>돈과 자원이 모이면 클릭 없이 시설을 짓는지 여부.</summary>
        public bool IsEnabled { get; private set; }

        /// <summary>자동으로 짓는 중인지. 시설이 놓였다는 알림에서 직접 지은 것과 구별할 때 쓴다.</summary>
        public bool IsBuilding { get; private set; }

        // 돈과 자원이 이미 충분한 상태에서 켜면 바로 짓는다. 바뀌기 전의 시간을 먼저 반영(Advance)한 뒤에 불러야 한다.
        public void SetEnabled(bool isEnabled)
        {
            if (IsEnabled == isEnabled)
            {
                return;
            }

            IsEnabled = isEnabled;
            EnabledChanged?.Invoke();
            BuildWhileReady();
        }

        /// <summary>켜져 있으면 돈이 적게 드는 시설부터 돈과 자원이 닿는 만큼 짓는다. 게임을 시작할 때는 화면과 저장을 연결한 뒤에 부른다.</summary>
        public void BuildWhileReady()
        {
            // 지으며 돈을 쓰는 알림으로 다시 들어온 호출은 무시한다.
            if (IsBuilding)
            {
                return;
            }

            IsBuilding = true;

            // 놓을 시설을 고르는 동안에는 그 시설을 살 돈과 자리를 쓰지 않는다. 지을 때마다 빈자리가 줄어 끝난다.
            while (IsEnabled && _isUnlocked() && !_placement.SelectedKind.HasValue
                && FindTarget() is FacilityKind kind && _placement.TryPlaceAutomatically(kind))
            {
            }

            IsBuilding = false;
        }

        // 자원이 모자란 시설은 건너뛴다. 가장 싼 시설을 살 돈이 없으면 더 비싼 시설도 살 수 없다.
        private FacilityKind? FindTarget()
        {
            RefreshCandidates();
            foreach (Candidate candidate in _candidates)
            {
                if (_economy.Materials.CanSpend(candidate.MaterialCosts))
                {
                    return _economy.CanSpend(candidate.Cost) ? candidate.Kind : null;
                }
            }

            return null;
        }

        // 놓을 자리가 없으면 비워 둔다.
        private void RefreshCandidates()
        {
            if (!_areCandidatesStale)
            {
                return;
            }

            _areCandidatesStale = false;
            _candidates.Clear();
            if (!_world.OwnedTiles.Any(_facilities.CanPlaceAt))
            {
                return;
            }

            _candidates.AddRange(Enum.GetValues(typeof(FacilityKind)).Cast<FacilityKind>()
                .Where(kind => _facilities.IsUnlocked(kind) && !_facilities.GetStats(kind).IsSpecial)
                .Select(kind => new Candidate(kind, _facilities.GetNextCost(kind), _facilities.GetNextMaterialCosts(kind)))
                .OrderBy(candidate => candidate.Cost));
        }

        private void OnMoneyChanged(double money)
        {
            BuildWhileReady();
        }

        private void OnTileChanged(HexCoord coord)
        {
            _areCandidatesStale = true;
        }

        private void OnCapitalLevelChanged(int level)
        {
            _areCandidatesStale = true;
        }

        private readonly struct Candidate
        {
            public Candidate(FacilityKind kind, double cost, IReadOnlyList<MaterialAmount> materialCosts)
            {
                Kind = kind;
                Cost = cost;
                MaterialCosts = materialCosts;
            }

            public FacilityKind Kind { get; }
            public double Cost { get; }
            public IReadOnlyList<MaterialAmount> MaterialCosts { get; }
        }
    }
}
