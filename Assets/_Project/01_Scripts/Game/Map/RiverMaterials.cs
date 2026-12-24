using System.Collections.Generic;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 타일의 상태 테두리를 입힌 강 머티리얼. 밑의 타일 머티리얼마다 한 번만 만들어 함께 쓴다.
    /// </summary>
    public sealed class RiverMaterials
    {
        private static readonly int s_stateColorId = Shader.PropertyToID("_StateColor");
        private static readonly int s_stateRimId = Shader.PropertyToID("_StateRim");
        private static readonly int s_stateRimWidthId = Shader.PropertyToID("_StateRimWidth");

        private readonly Dictionary<Material, Material> _riverByTile = new();
        private readonly Material _source;

        public RiverMaterials(Material source)
        {
            _source = source;
        }

        /// <summary>그 타일 머티리얼 위에 얹을 강 머티리얼.</summary>
        public Material Get(Material tileMaterial)
        {
            if (!_riverByTile.TryGetValue(tileMaterial, out Material river))
            {
                river = new Material(_source) { name = $"{_source.name} {tileMaterial.name}" };
                river.SetColor(s_stateColorId, tileMaterial.GetColor(s_stateColorId));
                river.SetFloat(s_stateRimId, tileMaterial.GetFloat(s_stateRimId));
                river.SetFloat(s_stateRimWidthId, tileMaterial.GetFloat(s_stateRimWidthId));
                _riverByTile.Add(tileMaterial, river);
            }

            return river;
        }

        public void Destroy()
        {
            foreach (Material river in _riverByTile.Values)
            {
                Object.Destroy(river);
            }

            _riverByTile.Clear();
        }
    }
}
