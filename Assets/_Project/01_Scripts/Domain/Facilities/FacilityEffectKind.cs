namespace Hexpanse.Domain.Facilities
{
    /// <summary>시설이 자원 말고 내는 효과의 종류.</summary>
    public enum FacilityEffectKind
    {
        /// <summary>자원만 만든다.</summary>
        None,

        /// <summary>초당 인구.</summary>
        Population,

        /// <summary>클릭당 인구.</summary>
        Click,

        /// <summary>돈 수입 전체에 더하는 비율.</summary>
        IncomeRate,

        /// <summary>이웃한 자원의 초당 수입.</summary>
        ResourceIncome,

        /// <summary>범위 안의 내 타일마다 더하는 영향력.</summary>
        Influence,

        /// <summary>자동 옵션 하나를 쓸 수 있게 한다.</summary>
        Automation,
    }
}
