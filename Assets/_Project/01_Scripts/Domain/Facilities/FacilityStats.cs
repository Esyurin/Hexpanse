using System;
using System.Collections.Generic;
using System.Linq;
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
            FacilityKind kind, double baseCost, double costRate, double effect, double adjacencyBonus, int unlockLevel,
            IReadOnlyList<MaterialAmount> baseMaterialCosts, double materialOutput, double terrainBonus)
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

            // 영향력 시설의 인접 보너스는 칸 수로 쓴다.
            if (GetEffectKind(kind) == FacilityEffectKind.Influence && (int)adjacencyBonus != adjacencyBonus)
            {
                throw new ArgumentException($"{kind}의 영향 범위는 정수여야 한다: {adjacencyBonus}", nameof(adjacencyBonus));
            }

            if (unlockLevel < NationCapital.StartLevel)
            {
                throw new ArgumentException($"{kind}의 해금 레벨은 {NationCapital.StartLevel} 이상이어야 한다: {unlockLevel}", nameof(unlockLevel));
            }

            ValidateMaterialCosts(kind, baseMaterialCosts);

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
            BaseMaterialCosts = baseMaterialCosts;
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

        /// <summary>돈과 함께 쓰는 자원. 같은 종류를 놓을 때마다 돈과 같은 비율로 늘어난다.</summary>
        public IReadOnlyList<MaterialAmount> BaseMaterialCosts { get; }

        /// <summary>하나가 1초에 만드는 자원의 양. 만드는 자원이 없는 종류에서는 쓰지 않는다.</summary>
        public double MaterialOutput { get; }

        /// <summary>어울리는 지형에 지었을 때 효과와 생산에 더하는 비율. 어울리는 지형이 없는 종류에서는 쓰지 않는다.</summary>
        public double TerrainBonus { get; }

        /// <summary>이 시설이 만드는 자원. 없으면 null이다.</summary>
        public MaterialKind? Material => GetMaterial(Kind);

        /// <summary>자원 말고 내는 효과의 종류.</summary>
        public FacilityEffectKind EffectKind => GetEffectKind(Kind);

        /// <summary>영향력을 올리거나 자동 옵션을 여는 특수 시설인지. 종류마다 하나만 지을 수 있고 태풍에 멈추지 않는다.</summary>
        public bool IsSpecial => EffectKind is FacilityEffectKind.Influence or FacilityEffectKind.Automation;

        /// <summary>영향력 시설이 영향력을 올리는 칸 수. 0이면 내 영토 전체다.</summary>
        public int InfluenceRange => (int)AdjacencyBonus;

        /// <summary>지형 보너스를 받는 지형. 없으면 null이다.</summary>
        public TerrainKind? FavoredTerrain => Kind switch
        {
            FacilityKind.Farm or FacilityKind.Fishery => TerrainKind.River,
            FacilityKind.Mine or FacilityKind.Quarry => TerrainKind.Mountain,
            _ => null,
        };

        private static FacilityEffectKind GetEffectKind(FacilityKind kind)
        {
            return kind switch
            {
                FacilityKind.Farm or FacilityKind.Fishery or FacilityKind.Ranch or FacilityKind.Library => FacilityEffectKind.Population,
                FacilityKind.Temple => FacilityEffectKind.Click,
                FacilityKind.Market or FacilityKind.Smithy => FacilityEffectKind.IncomeRate,
                FacilityKind.Mine => FacilityEffectKind.ResourceIncome,
                FacilityKind.Fortress or FacilityKind.Lighthouse or FacilityKind.Pyramid or FacilityKind.Sphinx => FacilityEffectKind.Influence,
                FacilityKind.Outpost or FacilityKind.SurveyOffice or FacilityKind.Workshop or FacilityKind.ConstructionOffice => FacilityEffectKind.Automation,
                _ => FacilityEffectKind.None,
            };
        }

        private static MaterialKind? GetMaterial(FacilityKind kind)
        {
            return kind switch
            {
                FacilityKind.Farm => MaterialKind.Wheat,
                FacilityKind.Mine => MaterialKind.Iron,
                FacilityKind.Lumberyard => MaterialKind.Wood,
                FacilityKind.Quarry => MaterialKind.Stone,
                FacilityKind.Fishery => MaterialKind.Fish,
                FacilityKind.Ranch => MaterialKind.Leather,
                FacilityKind.Smithy => MaterialKind.Tools,
                FacilityKind.Library => MaterialKind.Knowledge,
                _ => null,
            };
        }

        private static void ValidateMaterialCosts(FacilityKind kind, IReadOnlyList<MaterialAmount> baseMaterialCosts)
        {
            // 농장이 자원을 요구하면 자원을 처음 만들 방법이 없다.
            if (kind == FacilityKind.Farm && baseMaterialCosts.Count > 0)
            {
                throw new ArgumentException($"{kind}은 돈만으로 지을 수 있어야 한다", nameof(baseMaterialCosts));
            }

            foreach (MaterialAmount cost in baseMaterialCosts)
            {
                bool isAmountValid = cost.Amount > 0d && !double.IsInfinity(cost.Amount);
                if (!isAmountValid)
                {
                    throw new ArgumentException($"{kind}의 {cost.Kind} 비용은 0보다 큰 유한한 수여야 한다: {cost.Amount}", nameof(baseMaterialCosts));
                }

                // 스스로 만드는 자원을 요구하면 첫 시설을 지을 수 없다.
                if (cost.Kind == GetMaterial(kind))
                {
                    throw new ArgumentException($"{kind}이 만드는 {cost.Kind}을 비용으로 쓸 수 없다", nameof(baseMaterialCosts));
                }
            }

            if (baseMaterialCosts.Select(cost => cost.Kind).Distinct().Count() != baseMaterialCosts.Count)
            {
                throw new ArgumentException($"{kind}의 비용에 같은 자원이 두 번 이상 있다", nameof(baseMaterialCosts));
            }
        }
    }
}
