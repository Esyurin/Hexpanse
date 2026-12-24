using System;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 영향력으로 타일의 주인이 바뀌는 규칙에 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class InfluenceConfig
    {
        /// <param name="claimSeconds">유효 영향력이 6일 때 영향도가 0%에서 100%가 되는 시간.</param>
        /// <param name="growthBase">유효 영향력이 1 줄 때마다 시간이 늘어나는 배수.</param>
        /// <param name="tileInfluence">내 타일 하나의 기본 영향력.</param>
        /// <param name="facilityBonus">시설이 있는 타일에 더하는 영향력.</param>
        /// <param name="capitalLevelBonus">수도가 한 레벨 오를 때마다 모든 내 타일에 더하는 영향력.</param>
        /// <param name="maxCapitalBonus">수도 레벨로 더하는 영향력의 상한.</param>
        /// <param name="defenseRate">빼앗기지 않으려고 버틸 때 그 타일 자신의 영향력을 더하는 비율.</param>
        /// <param name="rivalTileInfluence">다른 국가의 타일 하나의 영향력.</param>
        /// <param name="neutralBonusRate">빈 타일을 점령할 때 특수 시설의 영향력 합에 곱하는 비율.</param>
        /// <param name="maxNeutralBonus">빈 타일을 점령할 때 특수 시설로 더하는 영향력의 상한.</param>
        public InfluenceConfig(
            double claimSeconds, double growthBase, double tileInfluence, double facilityBonus, double capitalLevelBonus, double maxCapitalBonus,
            double defenseRate, double rivalTileInfluence, double neutralBonusRate, double maxNeutralBonus)
        {
            Validate(claimSeconds > 0d, claimSeconds, nameof(claimSeconds), "점령 시간은 0보다 큰");
            Validate(growthBase >= 1d, growthBase, nameof(growthBase), "영향력 증가 배수는 1 이상인");
            Validate(tileInfluence > 0d, tileInfluence, nameof(tileInfluence), "타일의 영향력은 0보다 큰");
            Validate(facilityBonus >= 0d, facilityBonus, nameof(facilityBonus), "시설의 영향력은 0 이상인");
            Validate(capitalLevelBonus >= 0d, capitalLevelBonus, nameof(capitalLevelBonus), "수도 레벨의 영향력은 0 이상인");
            Validate(maxCapitalBonus >= 0d, maxCapitalBonus, nameof(maxCapitalBonus), "수도 영향력의 상한은 0 이상인");
            Validate(defenseRate >= 0d, defenseRate, nameof(defenseRate), "방어 비율은 0 이상인");
            Validate(rivalTileInfluence > 0d, rivalTileInfluence, nameof(rivalTileInfluence), "다른 국가의 영향력은 0보다 큰");
            Validate(neutralBonusRate >= 0d, neutralBonusRate, nameof(neutralBonusRate), "빈 타일의 특수 시설 비율은 0 이상인");
            Validate(maxNeutralBonus >= 0d, maxNeutralBonus, nameof(maxNeutralBonus), "빈 타일의 특수 시설 상한은 0 이상인");

            ClaimSeconds = claimSeconds;
            GrowthBase = growthBase;
            TileInfluence = tileInfluence;
            FacilityBonus = facilityBonus;
            CapitalLevelBonus = capitalLevelBonus;
            MaxCapitalBonus = maxCapitalBonus;
            DefenseRate = defenseRate;
            RivalTileInfluence = rivalTileInfluence;
            NeutralBonusRate = neutralBonusRate;
            MaxNeutralBonus = maxNeutralBonus;
        }

        public double ClaimSeconds { get; }
        public double GrowthBase { get; }
        public double TileInfluence { get; }
        public double FacilityBonus { get; }
        public double CapitalLevelBonus { get; }
        public double MaxCapitalBonus { get; }
        public double DefenseRate { get; }
        public double RivalTileInfluence { get; }
        public double NeutralBonusRate { get; }
        public double MaxNeutralBonus { get; }

        /// <summary>유효 영향력이 그대로일 때 영향도가 0%에서 100%가 되는 시간. 6을 넘어도 더 빨라지지 않는다.</summary>
        public double GetClaimSeconds(double effectiveInfluence)
        {
            return ClaimSeconds * Math.Pow(GrowthBase, HexCoord.DirectionCount - Math.Min(effectiveInfluence, HexCoord.DirectionCount));
        }

        /// <summary>내 타일 하나의 영향력. 보너스는 서로 곱하지 않고 더한다.</summary>
        public double GetTileInfluence(bool hasFacility, int capitalLevel)
        {
            double capitalBonus = Math.Min(CapitalLevelBonus * (capitalLevel - NationCapital.StartLevel), MaxCapitalBonus);
            return TileInfluence + capitalBonus + (hasFacility ? FacilityBonus : 0d);
        }

        /// <summary>
        /// 빈 타일이 이웃한 내 타일에서 받는 영향력. 보너스가 쌓이면 점령이 빨라져 영토의 굴곡이 모두 메워지므로 이웃의 수를 위주로 센다.
        /// </summary>
        /// <param name="specialInfluence">이웃한 내 타일이 받는 특수 시설의 영향력을 모두 더한 값.</param>
        public double GetNeutralInfluence(int ownedNeighborCount, double specialInfluence)
        {
            return (TileInfluence * ownedNeighborCount) + Math.Min(NeutralBonusRate * specialInfluence, MaxNeutralBonus);
        }

        // NaN은 모든 비교가 거짓이라 범위 검사에서 함께 걸러진다.
        private static void Validate(bool isInRange, double value, string paramName, string rule)
        {
            if (!isInRange || double.IsInfinity(value))
            {
                throw new ArgumentException($"{rule} 유한한 수여야 한다: {value}", paramName);
            }
        }
    }
}
