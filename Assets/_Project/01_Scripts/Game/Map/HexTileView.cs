using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 타일 하나의 표시. 받은 메시, 머티리얼, 아이콘만 그리고 게임 규칙은 계산하지 않는다 (NFR-001).
    /// </summary>
    public sealed class HexTileView : MonoBehaviour
    {
        // 번지는 색이 밑의 타일과 같은 면에서 깜빡이지 않도록 조금 크게 그린다.
        private const float SpreadScale = 1.01f;

        [SerializeField] private MeshFilter _baseFilter;
        [SerializeField] private MeshRenderer _baseRenderer;
        [SerializeField] private SpriteRenderer _iconRenderer;
        [SerializeField] private MeshFilter _terrainFilter;
        [SerializeField] private MeshRenderer _terrainRenderer;
        [SerializeField] private MeshFilter _spreadFilter;
        [SerializeField] private MeshRenderer _spreadRenderer;

        private Material _baseMaterial;
        private Vector3 _spreadOrigin;
        private bool _isSpreading;

        public HexCoord Coord { get; private set; }

        /// <summary>아이콘이 서는 자리와 카메라를 향한 방향.</summary>
        public Transform IconAnchor => _iconRenderer.transform;

        /// <summary>타일이 제자리에서 떠 있는 높이.</summary>
        public float Lift
        {
            get => transform.localPosition.y;
            set
            {
                Vector3 position = transform.localPosition;
                position.y = value;
                transform.localPosition = position;
            }
        }

        public void Initialize(HexCoord coord, Mesh mesh, Quaternion iconRotation)
        {
            Coord = coord;
            _baseFilter.sharedMesh = mesh;
            _spreadFilter.sharedMesh = mesh;

            // 카메라는 회전하지 않으므로 만들 때 한 번만 맞춘다.
            _iconRenderer.transform.rotation = iconRotation;
        }

        /// <summary>타일 위 아이콘을 바꾼다. null이면 숨긴다.</summary>
        public void SetIcon(Sprite icon)
        {
            _iconRenderer.sprite = icon;
            _iconRenderer.gameObject.SetActive(icon != null);
        }

        /// <summary>타일 위에 산이나 강을 얹는다. 부르지 않으면 평지다.</summary>
        public void SetTerrain(Mesh mesh, Material[] materials)
        {
            _terrainFilter.sharedMesh = mesh;
            _terrainRenderer.sharedMaterials = materials;
            _terrainRenderer.gameObject.SetActive(true);
        }

        // 색이 번지는 동안에는 번지는 쪽의 색만 바꾸고, 밑의 색은 다 번진 뒤에 바뀐다.
        public void SetBaseMaterial(Material material)
        {
            _baseMaterial = material;
            _spreadRenderer.sharedMaterial = material;
            if (!_isSpreading)
            {
                _baseRenderer.sharedMaterial = material;
            }
        }

        /// <summary>이전 색으로 되돌리고, 지정한 위치에서 지금 색이 번질 준비를 한다.</summary>
        public void BeginSpread(Material previousMaterial, Vector3 localOrigin)
        {
            _isSpreading = true;
            _spreadOrigin = localOrigin;
            _baseRenderer.sharedMaterial = previousMaterial;
        }

        /// <summary>번진 정도를 0~1로 정한다. 1이면 번짐을 끝낸다.</summary>
        public void SetSpreadProgress(float progress)
        {
            if (progress >= 1f)
            {
                _isSpreading = false;
                _spreadRenderer.gameObject.SetActive(false);
                _baseRenderer.sharedMaterial = _baseMaterial;
                return;
            }

            // 볼록한 육각형을 변 위의 점을 기준으로 줄이면 원래 타일 안에 들어간다.
            Transform spread = _spreadRenderer.transform;
            spread.localPosition = _spreadOrigin * (1f - progress);
            spread.localScale = new Vector3(progress * SpreadScale, SpreadScale, progress * SpreadScale);
            _spreadRenderer.gameObject.SetActive(true);
        }
    }
}
