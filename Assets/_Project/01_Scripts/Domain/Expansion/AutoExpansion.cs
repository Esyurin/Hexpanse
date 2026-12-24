using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 자동 확장 설정과 대상 선택. 조건 판정과 획득은 TerritoryExpansion에 맡긴다 (AutoExpand ADR-001).
    /// </summary>
    public sealed class AutoExpansion
    {
        private readonly HexWorld _world;
        private readonly TerritoryExpansion _expansion;
        private readonly Func<int, int> _pickIndex;
        private readonly Func<bool> _isUnlocked;

        /// <param name="pickIndex">후보 수를 받아 0 이상 후보 수 미만의 번호를 돌려주는 함수.</param>
        /// <param name="isUnlocked">자동 확장을 쓸 수 있는지 알려 주는 함수. 쓸 수 없으면 설정이 켜져 있어도 확장하지 않는다.</param>
        public AutoExpansion(
            HexWorld world, NationEconomy economy, TerritoryExpansion expansion, Func<int, int> pickIndex, Func<bool> isUnlocked, bool isEnabled)
        {
            _world = world;
            _expansion = expansion;
            _pickIndex = pickIndex;
            _isUnlocked = isUnlocked;
            IsEnabled = isEnabled;

            // 획득 알림은 링이 추가되기 전에 오므로 인구 알림에만 반응한다 (AutoExpand ADR-001).
            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            economy.PopulationChanged += OnPopulationChanged;
        }

        /// <summary>자동 확장 설정이 바뀌었음을 알린다.</summary>
        public event Action EnabledChanged;

        /// <summary>기준 인구에 닿으면 클릭 없이 영토를 넓히는지 여부.</summary>
        public bool IsEnabled { get; private set; }

        // 조건을 이미 채운 상태에서 켜면 바로 확장한다 (FR-006).
        public void SetEnabled(bool isEnabled)
        {
            if (IsEnabled == isEnabled)
            {
                return;
            }

            IsEnabled = isEnabled;
            EnabledChanged?.Invoke();
            ExpandWhileReady();
        }

        // 조건을 채우지 못했거나 다른 국가에 둘러싸여 얻을 타일이 없으면 false를 돌려준다.
        private bool TryPickTarget(out HexCoord target)
        {
            IReadOnlyCollection<HexCoord> claimable = _expansion.GetClaimableTiles();
            if (claimable.Count == 0)
            {
                target = default;
                return false;
            }

            HexCoord[] candidates = claimable.Where(IsResource).ToArray();
            if (candidates.Length == 0)
            {
                candidates = claimable.ToArray();
            }

            target = candidates[_pickIndex(candidates.Length)];
            return true;
        }

        private bool IsResource(HexCoord coord)
        {
            return _world.TryGetTile(coord, out ResourceTier tier) && tier != ResourceTier.None;
        }

        /// <summary>켜져 있으면 조건을 채운 만큼 확장한다. 게임을 시작할 때는 화면과 저장을 연결한 뒤에 부른다.</summary>
        public void ExpandWhileReady()
        {
            // 얻을 때마다 기준이 올라가므로 끝난다.
            while (IsEnabled && _isUnlocked() && TryPickTarget(out HexCoord target))
            {
                _expansion.TryExpand(target);
            }
        }

        private void OnPopulationChanged(double population)
        {
            ExpandWhileReady();
        }
    }
}
