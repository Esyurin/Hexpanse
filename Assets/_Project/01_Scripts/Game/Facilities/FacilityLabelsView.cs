using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Map;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 시설이 놓인 타일 위에 이름을 표시한다. 시설은 바뀌거나 사라지지 않으므로 만든 글자를 갱신하지 않는다.
    /// </summary>
    public sealed class FacilityLabelsView : MonoBehaviour
    {
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private TMP_Text _labelPrefab;
        [SerializeField] private Vector3 _labelOffset = new(0f, 0.75f, -0.25f);

        private NationFacilities _facilities;

        // 카메라 각도를 읽으므로 카메라를 맞춘 뒤에 부른다.
        public void Bind(NationFacilities facilities)
        {
            _facilities = facilities;
            foreach (PlacedFacility facility in facilities.GetPlacedFacilities())
            {
                CreateLabel(facility.Coord);
            }

            _facilities.FacilityPlaced += CreateLabel;
        }

        private void CreateLabel(HexCoord coord)
        {
            _facilities.TryGetFacility(coord, out FacilityKind kind);
            Vector3 position = HexLayout.ToWorld(coord, _mapView.TileSize) + _labelOffset;
            TMP_Text label = Instantiate(_labelPrefab, position, _cameraTransform.rotation, transform);
            label.name = $"Label {coord}";
            label.text = FacilityNames.GetName(kind);
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_facilities != null)
            {
                _facilities.FacilityPlaced -= CreateLabel;
            }
        }
    }
}
