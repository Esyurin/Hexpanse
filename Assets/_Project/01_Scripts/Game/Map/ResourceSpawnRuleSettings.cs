using System;
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 인스펙터에서 편집하는 자원 등장 규칙 한 줄. 도메인 규칙으로 바꿔 쓴다.
    /// </summary>
    [Serializable]
    public sealed class ResourceSpawnRuleSettings
    {
        [SerializeField, Min(1)] private int _minRing;
        [SerializeField, Min(0)] private int _maxRing; // 0이면 상한 없음
        [SerializeField] private ResourceTier _tier;
        [SerializeField] private double _chance; // 도메인·서버 값과 같은 배정밀도로 받는다
        [SerializeField, Min(0)] private int _guaranteed;

        public ResourceSpawnRuleSettings(int minRing, int maxRing, ResourceTier tier, double chance, int guaranteed)
        {
            _minRing = minRing;
            _maxRing = maxRing;
            _tier = tier;
            _chance = chance;
            _guaranteed = guaranteed;
        }

        public ResourceSpawnRule ToRule()
        {
            int? maxRing = _maxRing == 0 ? null : _maxRing;
            return new ResourceSpawnRule(_minRing, maxRing, _tier, _chance, _guaranteed);
        }
    }
}
