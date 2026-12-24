using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Facilities;
using Hexpanse.Game.Economy;
using UnityEngine;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 인스펙터에서 편집하는 시설 수치 한 줄. 도메인 값으로 바꿔 쓴다.
    /// </summary>
    [Serializable]
    public sealed class FacilitySettings
    {
        [SerializeField] private FacilityKind _kind;
        [SerializeField] private double _baseCost;
        [SerializeField] private double _costRate;
        [SerializeField] private double _effect;
        [SerializeField] private double _adjacencyBonus;
        [SerializeField] private int _unlockLevel;
        [SerializeField] private List<MaterialAmountSettings> _baseMaterialCosts;
        [SerializeField] private double _materialOutput;
        [SerializeField] private double _terrainBonus;

        public FacilitySettings(
            FacilityKind kind, double baseCost, double costRate, double effect, double adjacencyBonus, int unlockLevel,
            double materialOutput, double terrainBonus, params MaterialAmountSettings[] baseMaterialCosts)
        {
            _kind = kind;
            _baseCost = baseCost;
            _costRate = costRate;
            _effect = effect;
            _adjacencyBonus = adjacencyBonus;
            _unlockLevel = unlockLevel;
            _materialOutput = materialOutput;
            _terrainBonus = terrainBonus;
            _baseMaterialCosts = baseMaterialCosts.ToList();
        }

        public FacilityStats ToStats()
        {
            return new FacilityStats(
                _kind, _baseCost, _costRate, _effect, _adjacencyBonus, _unlockLevel, _baseMaterialCosts.Select(cost => cost.ToAmount()).ToArray(),
                _materialOutput, _terrainBonus);
        }
    }
}
