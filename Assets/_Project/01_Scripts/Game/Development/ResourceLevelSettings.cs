using System;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Development
{
    /// <summary>
    /// 인스펙터에서 편집하는 개발 단계 한 줄. 도메인 값으로 바꿔 쓴다.
    /// </summary>
    [Serializable]
    public sealed class ResourceLevelSettings
    {
        [SerializeField] private ResourceTier _tier;
        [SerializeField, Min(1)] private int _level;
        [SerializeField] private double _cost;
        [SerializeField] private double _income;

        public ResourceLevelSettings(ResourceTier tier, int level, double cost, double income)
        {
            _tier = tier;
            _level = level;
            _cost = cost;
            _income = income;
        }

        public ResourceLevel ToLevel()
        {
            return new ResourceLevel(_tier, _level, _cost, _income);
        }
    }
}
