namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 모든 시설의 효과를 합한 값. 경제는 시설 종류와 이웃을 모른다 (Facility ADR-001).
    /// </summary>
    public readonly struct FacilityEffects
    {
        public FacilityEffects(double populationPerSecond)
        {
            PopulationPerSecond = populationPerSecond;
        }

        public double PopulationPerSecond { get; }
    }
}
