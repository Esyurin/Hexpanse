using System;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Facilities
{
    /// <summary>
    /// 시설 한 종류의 수치 (서버 facilities 한 행). 효과와 보너스의 의미는 종류마다 다르다 (FacilitySpec 5.1).
    /// </summary>
    public sealed class FacilityStats
    {
        public FacilityStats(
            FacilityKind kind, double baseCost, double costRate, double effect, double adjacencyBonus, int unlockLevel, double baseWheatCost,
            double materialOutput, double terrainBonus)
        {
            if (!Enum.IsDefined(typeof(FacilityKind), kind))
            {
                throw new ArgumentException($"시설 종류가 올바르지 않다: {kind}", nameof(kind));
            }

            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
            bool isBaseCostValid = baseCost > 0d && !double.IsInfinity(baseCost);
            if (!isBaseCostValid)
            {
                throw new ArgumentException($"{kind}의 기본 비용은 0보다 큰 유한한 수여야 한다: {baseCost}", nameof(baseCost));
            }

            bool isCostRateValid = costRate >= 1d && !double.IsInfinity(costRate);
            if (!isCostRateValid)
            {
                throw new ArgumentException($"{kind}의 비용 증가율은 1 이상의 유한한 수여야 한다: {costRate}", nameof(costRate));
            }

            bool isEffectValid = effect >= 0d && !double.IsInfinity(effect);
            if (!isEffectValid)
            {
                throw new ArgumentException($"{kind}의 효과는 0 이상의 유한한 수여야 한다: {effect}", nameof(effect));
            }

            bool isBonusValid = adjacencyBonus >= 0d && !double.IsInfinity(adjacencyBonus);
            if (!isBonusValid)
            {
                throw new ArgumentException($"{kind}의 인접 보너스는 0 이상의 유한한 수여야 한다: {adjacencyBonus}", nameof(adjacencyBonus));
            }

            if (unlockLevel < NationCapital.StartLevel)
            {
                throw new ArgumentException($"{kind}의 해금 레벨은 {NationCapital.StartLevel} 이상이어야 한다: {unlockLevel}", nameof(unlockLevel));
            }

            bool isWheatCostValid = baseWheatCost >= 0d && !double.IsInfinity(baseWheatCost);
            if (!isWheatCostValid)
            {
                throw new ArgumentException($"{kind}의 기본 밀 비용은 0 이상의 유한한 수여야 한다: {baseWheatCost}", nameof(baseWheatCost));
            }

            // 밀은 농장만 만들므로 농장이 밀을 요구하면 첫 농장을 지을 수 없다.
            if (kind == FacilityKind.Farm && baseWheatCost != 0d)
            {
                throw new ArgumentException($"{kind}의 기본 밀 비용은 0이어야 한다: {baseWheatCost}", nameof(baseWheatCost));
            }

            bool isMaterialOutputValid = materialOutput >= 0d && !double.IsInfinity(materialOutput);
            if (!isMaterialOutputValid)
            {
                throw new ArgumentException($"{kind}의 자원 생산량은 0 이상의 유한한 수여야 한다: {materialOutput}", nameof(materialOutput));
            }

            bool isTerrainBonusValid = terrainBonus >= 0d && !double.IsInfinity(terrainBonus);
            if (!isTerrainBonusValid)
            {
                throw new ArgumentException($"{kind}의 지형 보너스는 0 이상의 유한한 수여야 한다: {terrainBonus}", nameof(terrainBonus));
            }

            Kind = kind;
            BaseCost = baseCost;
            CostRate = costRate;
            Effect = effect;
            AdjacencyBonus = adjacencyBonus;
            UnlockLevel = unlockLevel;
            BaseWheatCost = baseWheatCost;
            MaterialOutput = materialOutput;
            TerrainBonus = terrainBonus;
        }

        public FacilityKind Kind { get; }
        public double BaseCost { get; }

        /// <summary>같은 종류를 하나 놓을 때마다 비용에 곱하는 값.</summary>
        public double CostRate { get; }

        public double Effect { get; }
        public double AdjacencyBonus { get; }

        /// <summary>이 시설을 지을 수 있는 가장 낮은 수도 레벨.</summary>
        public int UnlockLevel { get; }

        /// <summary>돈과 함께 쓰는 밀. 같은 종류를 놓을 때마다 돈과 같은 비율로 늘어난다.</summary>
        public double BaseWheatCost { get; }

        /// <summary>하나가 1초에 만드는 자원의 양. 만드는 자원이 없는 종류에서는 쓰지 않는다.</summary>
        public double MaterialOutput { get; }

        /// <summary>어울리는 지형에 지었을 때 효과와 생산에 더하는 비율. 어울리는 지형이 없는 종류에서는 쓰지 않는다.</summary>
        public double TerrainBonus { get; }

        /// <summary>이 시설이 만드는 자원. 없으면 null이다.</summary>
        public MaterialKind? Material => Kind switch
        {
            FacilityKind.Farm => MaterialKind.Wheat,
            FacilityKind.Mine => MaterialKind.Iron,
            _ => null,
        };

        /// <summary>지형 보너스를 받는 지형. 없으면 null이다.</summary>
        public TerrainKind? FavoredTerrain => Kind switch
        {
            FacilityKind.Farm => TerrainKind.River,
            FacilityKind.Mine => TerrainKind.Mountain,
            _ => null,
        };
    }
}
