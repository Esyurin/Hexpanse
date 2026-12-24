using System;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Economy;
using UnityEngine;

namespace Hexpanse.Game.Capital
{
    /// <summary>
    /// 인스펙터에서 편집하는 수도 업그레이드의 자원 비용 한 줄. 도메인 값으로 바꿔 쓴다.
    /// </summary>
    [Serializable]
    public sealed class CapitalMaterialCostSettings
    {
        [SerializeField] private MaterialKind _kind;
        [SerializeField] private int _startLevel;
        [SerializeField] private double _baseCost;
        [SerializeField] private double _costRate;

        public CapitalMaterialCostSettings(MaterialKind kind, int startLevel, double baseCost, double costRate)
        {
            _kind = kind;
            _startLevel = startLevel;
            _baseCost = baseCost;
            _costRate = costRate;
        }

        public CapitalMaterialCost ToCost()
        {
            return new CapitalMaterialCost(_kind, _startLevel, _baseCost, _costRate);
        }
    }
}
