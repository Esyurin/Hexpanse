using System;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Development
{
    /// <summary>
    /// 자동 자원 강화 설정과 대상 선택. 비용 판정과 개발은 ResourceDevelopment에 맡긴다.
    /// </summary>
    public sealed class AutoDevelopment
    {
        private readonly HexWorld _world;
        private readonly ResourceDevelopment _development;
        private readonly FacilityPlacement _placement;
        private readonly Func<bool> _isUnlocked;

        // 돈은 매 프레임 바뀌므로 대상은 타일이 바뀌었을 때만 다시 찾는다.
        private HexCoord? _target;
        private bool _isTargetStale = true;
        private bool _isDeveloping;

        /// <param name="isUnlocked">자동 자원 강화를 쓸 수 있는지 알려 주는 함수. 쓸 수 없으면 설정이 켜져 있어도 개발하지 않는다.</param>
        public AutoDevelopment(
            HexWorld world, NationEconomy economy, ResourceDevelopment development, FacilityPlacement placement, Func<bool> isUnlocked, bool isEnabled)
        {
            _world = world;
            _development = development;
            _placement = placement;
            _isUnlocked = isUnlocked;
            IsEnabled = isEnabled;

            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            economy.MoneyChanged += OnMoneyChanged;
            world.TileClaimed += OnTileChanged;
            world.TileLost += OnTileChanged;
            development.TileDeveloped += OnTileChanged;
        }

        /// <summary>자동 자원 강화 설정이 바뀌었음을 알린다.</summary>
        public event Action EnabledChanged;

        /// <summary>돈이 모이면 클릭 없이 자원 타일을 개발하는지 여부.</summary>
        public bool IsEnabled { get; private set; }

        // 돈이 이미 충분한 상태에서 켜면 바로 개발한다. 바뀌기 전의 시간을 먼저 반영(Advance)한 뒤에 불러야 한다.
        public void SetEnabled(bool isEnabled)
        {
            if (IsEnabled == isEnabled)
            {
                return;
            }

            IsEnabled = isEnabled;
            EnabledChanged?.Invoke();
            DevelopWhileReady();
        }

        /// <summary>켜져 있으면 비용이 낮은 타일부터 돈이 닿는 만큼 개발한다. 게임을 시작할 때는 화면과 저장을 연결한 뒤에 부른다.</summary>
        public void DevelopWhileReady()
        {
            // 개발하며 돈을 쓰는 알림으로 다시 들어오면 같은 단계를 두 번 사게 된다.
            if (_isDeveloping)
            {
                return;
            }

            _isDeveloping = true;

            // 놓을 시설을 고르는 동안에는 그 시설을 살 돈을 쓰지 않는다. 단계마다 최고 단계에 가까워지므로 끝난다.
            while (IsEnabled && _isUnlocked() && !_placement.SelectedKind.HasValue && FindTarget() is HexCoord target && _development.TryDevelop(target))
            {
            }

            _isDeveloping = false;
        }

        private HexCoord? FindTarget()
        {
            if (!_isTargetStale)
            {
                return _target;
            }

            _target = null;
            double lowestCost = double.PositiveInfinity;
            foreach (HexCoord coord in _world.OwnedTiles)
            {
                if (_development.TryGetNextLevel(coord, out ResourceLevel nextLevel) && nextLevel.Cost < lowestCost)
                {
                    _target = coord;
                    lowestCost = nextLevel.Cost;
                }
            }

            _isTargetStale = false;
            return _target;
        }

        private void OnMoneyChanged(double money)
        {
            DevelopWhileReady();
        }

        private void OnTileChanged(HexCoord coord)
        {
            _isTargetStale = true;
        }
    }
}
