using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 메시와 머티리얼이 같은 타일을 묶어 GPU 인스턴싱으로 한 번에 그린다. 타일이 바뀐 프레임에만 다시 묶는다.
    /// </summary>
    // 타일을 움직이는 연출의 LateUpdate가 끝난 뒤에 그려야 한 프레임 늦지 않는다.
    [DefaultExecutionOrder(100)]
    public sealed class TileBatchRenderer : MonoBehaviour
    {
        // RenderMeshInstanced가 한 번에 받는 최대 수.
        private const int MaxInstancesPerCall = 1023;

        private readonly List<HexTileView> _tiles = new();
        private readonly Dictionary<BatchKey, List<Matrix4x4>> _matricesByKey = new();
        private Bounds _bounds;
        private bool _isDirty;

        public void Register(HexTileView tile)
        {
            _tiles.Add(tile);
            _isDirty = true;
        }

        /// <summary>타일의 자리, 메시, 머티리얼이 바뀌었음을 알린다.</summary>
        public void Invalidate()
        {
            _isDirty = true;
        }

        public void Add(Mesh mesh, int subMesh, Material material, Matrix4x4 matrix)
        {
            var key = new BatchKey(mesh, subMesh, material);
            if (!_matricesByKey.TryGetValue(key, out List<Matrix4x4> matrices))
            {
                matrices = new List<Matrix4x4>();
                _matricesByKey.Add(key, matrices);
            }

            matrices.Add(matrix);
        }

        private void Rebuild()
        {
            _isDirty = false;
            foreach (List<Matrix4x4> matrices in _matricesByKey.Values)
            {
                matrices.Clear();
            }

            _bounds = new Bounds(transform.position, Vector3.one);
            foreach (HexTileView tile in _tiles)
            {
                tile.AddTo(this);
                _bounds.Encapsulate(tile.transform.position);
            }

            // 가장자리 타일의 폭과 산의 높이까지 넉넉히 덮는다.
            _bounds.Expand(4f);
        }

        private void Draw(BatchKey key, List<Matrix4x4> matrices)
        {
            var renderParams = new RenderParams(key.Material)
            {
                worldBounds = _bounds,
                shadowCastingMode = ShadowCastingMode.On,
                receiveShadows = true,
            };

            for (int start = 0; start < matrices.Count; start += MaxInstancesPerCall)
            {
                int count = Mathf.Min(MaxInstancesPerCall, matrices.Count - start);
                Graphics.RenderMeshInstanced(renderParams, key.Mesh, key.SubMesh, matrices, count, start);
            }
        }

        private void LateUpdate()
        {
            if (_isDirty)
            {
                Rebuild();
            }

            foreach (KeyValuePair<BatchKey, List<Matrix4x4>> batch in _matricesByKey)
            {
                Draw(batch.Key, batch.Value);
            }
        }

        private readonly struct BatchKey : System.IEquatable<BatchKey>
        {
            public BatchKey(Mesh mesh, int subMesh, Material material)
            {
                Mesh = mesh;
                SubMesh = subMesh;
                Material = material;
            }

            public Mesh Mesh { get; }
            public int SubMesh { get; }
            public Material Material { get; }

            public bool Equals(BatchKey other)
            {
                return ReferenceEquals(Mesh, other.Mesh) && SubMesh == other.SubMesh && ReferenceEquals(Material, other.Material);
            }

            public override bool Equals(object obj)
            {
                return obj is BatchKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return System.HashCode.Combine(Mesh, SubMesh, Material);
            }
        }
    }
}
