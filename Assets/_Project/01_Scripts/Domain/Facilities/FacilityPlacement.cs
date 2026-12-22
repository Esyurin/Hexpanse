using System;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Facilities
{
    /// <summary>
    /// 놓을 시설을 고르고 타일을 정할 때까지의 진행. 저장하지 않는다 (Facility ADR-002).
    /// </summary>
    public sealed class FacilityPlacement
    {
        private readonly NationFacilities _facilities;

        public FacilityPlacement(NationFacilities facilities)
        {
            _facilities = facilities;
        }

        /// <summary>놓으려는 시설이 바뀌어 다시 조회해야 함을 알린다.</summary>
        public event Action Changed;

        /// <summary>놓으려는 시설. 배치 모드가 아니면 null이다.</summary>
        public FacilityKind? SelectedKind { get; private set; }

        // 지금 살 수 없는 시설이면 진행을 바꾸지 않고 false를 돌려준다.
        public bool TryBegin(FacilityKind kind)
        {
            if (!_facilities.CanPurchase(kind))
            {
                return false;
            }

            SetSelectedKind(kind);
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

        public void Cancel()
        {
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
