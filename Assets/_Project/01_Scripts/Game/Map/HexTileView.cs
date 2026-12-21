using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 타일 하나의 표시. 받은 메시와 머티리얼만 그리고 게임 규칙은 계산하지 않는다 (NFR-001).
    /// </summary>
    public sealed class HexTileView : MonoBehaviour
    {
        [SerializeField] private MeshFilter _baseFilter;
        [SerializeField] private MeshRenderer _baseRenderer;
        [SerializeField] private MeshFilter _markerFilter;
        [SerializeField] private MeshRenderer _markerRenderer;

        public HexCoord Coord { get; private set; }

        public void Initialize(HexCoord coord, Mesh mesh, Material markerMaterial)
        {
            Coord = coord;
            _baseFilter.sharedMesh = mesh;
            _markerFilter.sharedMesh = mesh;

            if (markerMaterial == null)
            {
                _markerRenderer.gameObject.SetActive(false);
                return;
            }

            _markerRenderer.sharedMaterial = markerMaterial;
            _markerRenderer.gameObject.SetActive(true);
        }

        public void SetBaseMaterial(Material material)
        {
            _baseRenderer.sharedMaterial = material;
        }
    }
}
