using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 타일 하나의 표시. 받은 메시, 머티리얼, 아이콘만 다루고 게임 규칙은 계산하지 않는다 (NFR-001).
    /// 밑의 육각기둥과 지형은 직접 그리지 않고 <see cref="TileBatchRenderer"/>가 묶어서 그린다.
    /// </summary>
    public sealed class HexTileView : MonoBehaviour
    {
        // 번지는 색이 밑의 타일과 같은 면에서 깜빡이지 않도록 조금 크게 그린다.
        private const float SpreadScale = 1.01f;

        [SerializeField] private SpriteRenderer _iconRenderer;
        [SerializeField] private MeshFilter _spreadFilter;
        [SerializeField] private MeshRenderer _spreadRenderer;

        private TileBatchRenderer _batches;
        private Mesh _baseMesh;
        private Mesh _terrainMesh;
        private Material[] _terrainMaterials;
        private RiverMaterials _riverMaterials;
        private Mesh _borderMesh;
        private Material _borderMaterial;
        private Material _baseMaterial;
        private Material _drawnBaseMaterial; // 색이 번지는 동안에는 이전 색이다.
        private Vector3 _spreadOrigin;
        private bool _isSpreading;
        private float _lift;
        private float _hoverLift;

        public HexCoord Coord { get; private set; }

        /// <summary>아이콘이 서는 자리와 카메라를 향한 방향.</summary>
        public Transform IconAnchor => _iconRenderer.transform;

        /// <summary>연출로 떠 있는 높이. 마우스로 떠오른 높이와 더한다.</summary>
        public float Lift
        {
            get => _lift;
            set
            {
                _lift = value;
                ApplyHeight();
            }
        }

        /// <summary>마우스를 올려 떠오른 높이.</summary>
        public float HoverLift
        {
            get => _hoverLift;
            set
            {
                _hoverLift = value;
                ApplyHeight();
            }
        }

        public void Initialize(HexCoord coord, Mesh mesh, Quaternion iconRotation, TileBatchRenderer batches)
        {
            Coord = coord;
            _batches = batches;
            _baseMesh = mesh;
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

        /// <summary>타일 위에 산을 얹는다. 산도 강도 얹지 않으면 평지다.</summary>
        public void SetMountain(Mesh mesh, Material[] materials)
        {
            _terrainMesh = mesh;
            _terrainMaterials = materials;
            _batches.Invalidate();
        }

        /// <summary>타일 위에 강을 얹는다. 물이 타일의 상태 테두리를 가리므로 물도 같은 테두리를 그린다.</summary>
        public void SetRiver(Mesh mesh, RiverMaterials materials)
        {
            _terrainMesh = mesh;
            _riverMaterials = materials;
            _batches.Invalidate();
        }

        /// <summary>타일의 가장자리에 국경선을 두른다. null이면 없앤다.</summary>
        public void SetBorder(Mesh mesh, Material material)
        {
            if (_borderMesh == mesh && _borderMaterial == material)
            {
                return;
            }

            _borderMesh = mesh;
            _borderMaterial = material;
            _batches.Invalidate();
        }

        /// <summary>이 타일의 육각기둥과 국경선, 지형을 묶음에 넣는다.</summary>
        public void AddTo(TileBatchRenderer batches)
        {
            Matrix4x4 matrix = transform.localToWorldMatrix;
            batches.Add(_baseMesh, 0, _drawnBaseMaterial, matrix);
            if (_borderMesh != null)
            {
                batches.Add(_borderMesh, 0, _borderMaterial, matrix);
            }

            if (_terrainMesh == null)
            {
                return;
            }

            if (_riverMaterials != null)
            {
                batches.Add(_terrainMesh, 0, _riverMaterials.Get(_drawnBaseMaterial), matrix);
                return;
            }

            for (int i = 0; i < _terrainMaterials.Length; i++)
            {
                batches.Add(_terrainMesh, i, _terrainMaterials[i], matrix);
            }
        }

        // 색이 번지는 동안에는 번지는 쪽의 색만 바꾸고, 밑의 색은 다 번진 뒤에 바뀐다.
        public void SetBaseMaterial(Material material)
        {
            _baseMaterial = material;
            _spreadRenderer.sharedMaterial = material;
            if (!_isSpreading)
            {
                ShowBaseMaterial(material);
            }
        }

        /// <summary>이전 색으로 되돌리고, 지정한 위치에서 지금 색이 번질 준비를 한다.</summary>
        public void BeginSpread(Material previousMaterial, Vector3 localOrigin)
        {
            _isSpreading = true;
            _spreadOrigin = localOrigin;
            ShowBaseMaterial(previousMaterial);
        }

        /// <summary>번진 정도를 0~1로 정한다. 1이면 번짐을 끝낸다.</summary>
        public void SetSpreadProgress(float progress)
        {
            if (progress >= 1f)
            {
                _isSpreading = false;
                _spreadRenderer.gameObject.SetActive(false);
                ShowBaseMaterial(_baseMaterial);
                return;
            }

            // 볼록한 육각형을 변 위의 점을 기준으로 줄이면 원래 타일 안에 들어간다.
            Transform spread = _spreadRenderer.transform;
            spread.localPosition = _spreadOrigin * (1f - progress);
            spread.localScale = new Vector3(progress * SpreadScale, SpreadScale, progress * SpreadScale);
            _spreadRenderer.gameObject.SetActive(true);
        }

        private void ApplyHeight()
        {
            Vector3 position = transform.localPosition;
            float height = _lift + _hoverLift;
            if (position.y == height)
            {
                return;
            }

            position.y = height;
            transform.localPosition = position;
            _batches.Invalidate();
        }

        private void ShowBaseMaterial(Material material)
        {
            _drawnBaseMaterial = material;
            _batches.Invalidate();
        }
    }
}
