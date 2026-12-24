using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Map;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 배치 모드에서 마우스가 가리키는 자리의 효과를 보여 준다 (Facility FR-010).
    /// </summary>
    public sealed class FacilityPreviewView : MonoBehaviour
    {
        [SerializeField] private MapPointerInput _pointerInput;
        [SerializeField] private TMP_Text _text;

        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private (FacilityKind Kind, HexCoord Coord)? _shownPreview;

        public void Bind(NationFacilities facilities, FacilityPlacement placement)
        {
            _facilities = facilities;
            _placement = placement;
        }

        private void Awake()
        {
            _text.enabled = false;
        }

        private (FacilityKind Kind, HexCoord Coord)? FindPreview()
        {
            if (_placement.SelectedKind is FacilityKind kind
                && _pointerInput.TryGetPointedTile(out HexCoord coord)
                && _facilities.CanPlaceAt(coord))
            {
                return (kind, coord);
            }

            return null;
        }

        private void Update()
        {
            // 저장 데이터가 거부되면 연결 없이 남는다.
            if (_placement == null)
            {
                return;
            }

            // 배치 모드 동안에는 이웃의 시설과 개발 단계가 바뀌지 않으므로 같은 자리면 값도 같다.
            (FacilityKind Kind, HexCoord Coord)? preview = FindPreview();
            if (preview.Equals(_shownPreview))
            {
                return;
            }

            _shownPreview = preview;
            _text.enabled = preview.HasValue;
            if (preview is (FacilityKind kind, HexCoord coord))
            {
                _text.text = FacilityOutputFormat.FormatWithMaterial(
                    _facilities.GetStats(kind), _facilities.CalculateOutput(kind, coord), _facilities.CalculateMaterialOutput(kind, coord));
            }
        }
    }
}
