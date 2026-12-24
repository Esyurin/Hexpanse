using System;
using System.Collections.Generic;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Facilities
{
    /// <summary>
    /// 놓을 시설을 고르고 타일을 정할 때까지의 진행과 자동 배치 설정. 설정만 저장한다 (Facility ADR-002).
    /// </summary>
    public sealed class FacilityPlacement
    {
        private readonly NationFacilities _facilities;
        private readonly FacilitySiteSelector _siteSelector;
        private readonly Func<int, int> _pickIndex;
        private readonly Func<bool> _isAutoPlaceUnlocked;

        /// <param name="pickIndex">후보 수를 받아 0 이상 후보 수 미만의 번호를 돌려주는 함수.</param>
        /// <param name="isAutoPlaceUnlocked">자동 배치를 쓸 수 있는지 알려 주는 함수. 쓸 수 없으면 설정이 켜져 있어도 자리를 직접 고른다.</param>
        public FacilityPlacement(
            NationFacilities facilities, FacilitySiteSelector siteSelector, Func<int, int> pickIndex, Func<bool> isAutoPlaceUnlocked, bool isAutoPlaceEnabled)
        {
            _facilities = facilities;
            _siteSelector = siteSelector;
            _pickIndex = pickIndex;
            _isAutoPlaceUnlocked = isAutoPlaceUnlocked;
            IsAutoPlaceEnabled = isAutoPlaceEnabled;
        }

        /// <summary>놓으려는 시설이 바뀌어 다시 조회해야 함을 알린다.</summary>
        public event Action Changed;

        /// <summary>자동 배치 설정이 바뀌었음을 알린다.</summary>
        public event Action AutoPlaceChanged;

        /// <summary>놓으려는 시설. 배치 모드가 아니면 null이다.</summary>
        public FacilityKind? SelectedKind { get; private set; }

        /// <summary>구매하면 배치 모드 없이 바로 좋은 자리에 놓는지 여부.</summary>
        public bool IsAutoPlaceEnabled { get; private set; }

        // 지금 살 수 없는 시설이면 진행을 바꾸지 않고 false를 돌려준다.
        public bool TryPurchase(FacilityKind kind)
        {
            if (!_facilities.CanPurchase(kind))
            {
                return false;
            }

            if (IsAutoPlaceEnabled && _isAutoPlaceUnlocked())
            {
                PlaceAutomatically(kind);
            }
            else
            {
                SetSelectedKind(kind);
            }

            return true;
        }

        // 놓을 수 없는 타일이면 배치 모드를 유지한다 (Spec 5.3).
        public bool TryPlace(HexCoord coord)
        {
            if (SelectedKind is not FacilityKind kind || !_facilities.TryPlace(kind, coord))
            {
                return false;
            }

            SetSelectedKind(null);
            return true;
        }

        /// <summary>고른 시설을 가장 좋은 자리에 놓는다.</summary>
        public bool TryPlaceAutomatically()
        {
            return SelectedKind is FacilityKind kind && TryPlaceAutomatically(kind);
        }

        /// <summary>자동 배치 설정과 상관없이 그 시설을 가장 좋은 자리에 놓는다.</summary>
        public bool TryPlaceAutomatically(FacilityKind kind)
        {
            if (!_facilities.CanPurchase(kind))
            {
                return false;
            }

            PlaceAutomatically(kind);
            return true;
        }

        // 진행 중인 배치 모드는 그대로 두고 다음 구매부터 적용한다 (Spec 5.3).
        public void SetAutoPlaceEnabled(bool isEnabled)
        {
            if (IsAutoPlaceEnabled == isEnabled)
            {
                return;
            }

            IsAutoPlaceEnabled = isEnabled;
            AutoPlaceChanged?.Invoke();
        }

        public void Cancel()
        {
            SetSelectedKind(null);
        }

        // 살 수 있음을 확인한 종류만 받으므로 후보가 하나 이상 있다. 똑같이 좋은 자리가 여럿이면 그중에서 뽑는다.
        private void PlaceAutomatically(FacilityKind kind)
        {
            IReadOnlyList<HexCoord> tiles = _siteSelector.GetBestTiles(kind);
            _facilities.TryPlace(kind, tiles[_pickIndex(tiles.Count)]);
            SetSelectedKind(null);
        }

        private void SetSelectedKind(FacilityKind? kind)
        {
            if (SelectedKind == kind)
            {
                return;
            }

            SelectedKind = kind;
            Changed?.Invoke();
        }
    }
}
