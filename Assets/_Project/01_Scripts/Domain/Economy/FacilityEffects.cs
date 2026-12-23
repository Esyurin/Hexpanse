namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 모든 시설의 효과를 합한 값. 경제는 시설 종류와 이웃을 모른다 (Facility ADR-001).
    /// </summary>
    public readonly struct FacilityEffects
    {
        public FacilityEffects(
            double populationPerSecond, double populationPerClick, double incomeRate, double resourceIncomePerSecond,
            double wheatPerSecond = 0d, double ironPerSecond = 0d)
        {
            PopulationPerSecond = populationPerSecond;
            PopulationPerClick = populationPerClick;
            IncomeRate = incomeRate;
            ResourceIncomePerSecond = resourceIncomePerSecond;
            WheatPerSecond = wheatPerSecond;
            IronPerSecond = ironPerSecond;
        }

        public double PopulationPerSecond { get; }

        /// <summary>기본 클릭당 인구에 더하는 값.</summary>
        public double PopulationPerClick { get; }

        /// <summary>돈 수입 전체에 더하는 비율. 0.25면 25% 늘어난다.</summary>
        public double IncomeRate { get; }

        /// <summary>개발 수입에 더하는 초당 수입. 비율을 곱하기 전이다.</summary>
        public double ResourceIncomePerSecond { get; }

        public double WheatPerSecond { get; }
        public double IronPerSecond { get; }
    }
}
