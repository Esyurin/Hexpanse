using Hexpanse.Domain.Facilities;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 화면에 보이는 시설 이름. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    internal static class FacilityNames
    {
        public static string GetName(FacilityKind kind)
        {
            return kind switch
            {
                FacilityKind.Farm => "농장",
                FacilityKind.Temple => "신전",
                FacilityKind.Market => "시장",
                FacilityKind.Mine => "광산",
                FacilityKind.Lumberyard => "벌목장",
                FacilityKind.Quarry => "채석장",
                FacilityKind.Fishery => "어장",
                FacilityKind.Ranch => "목장",
                FacilityKind.Smithy => "대장간",
                FacilityKind.Library => "도서관",
                FacilityKind.Fortress => "요새",
                FacilityKind.Lighthouse => "등대",
                FacilityKind.Pyramid => "피라미드",
                FacilityKind.Sphinx => "스핑크스",
                FacilityKind.Outpost => "개척소",
                FacilityKind.SurveyOffice => "측량소",
                FacilityKind.Workshop => "작업장",
                FacilityKind.ConstructionOffice => "건설청",
                _ => string.Empty,
            };
        }
    }
}
