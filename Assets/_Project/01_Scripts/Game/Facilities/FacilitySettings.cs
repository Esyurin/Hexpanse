using System;
using Hexpanse.Domain.Facilities;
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
        [SerializeField] private double _baseWheatCost;
        [SerializeField] private double _materialOutput;
        [SerializeField] private double _terrainBonus;

        public FacilitySettings(
            FacilityKind kind, double baseCost, double costRate, double effect, double adjacencyBonus, int unlockLevel, double baseWheatCost,
            double materialOutput, double terrainBonus)
        {
            _kind = kind;
            _baseCost = baseCost;
            _costRate = costRate;
            _effect = effect;
            _adjacencyBonus = adjacencyBonus;
            _unlockLevel = unlockLevel;
            _baseWheatCost = baseWheatCost;
            _materialOutput = materialOutput;
            _terrainBonus = terrainBonus;
        }

        public FacilityStats ToStats()
        {
            return new FacilityStats(_kind, _baseCost, _costRate, _effect, _adjacencyBonus, _unlockLevel, _baseWheatCost, _materialOutput, _terrainBonus);
        }
    }
}
