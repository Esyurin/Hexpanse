using Hexpanse.Domain.Achievements;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Game.Economy;
using Hexpanse.Game.Facilities;

namespace Hexpanse.Game.Achievements
{
    /// <summary>
    /// 업적의 화면 표기. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class AchievementFormat
    {
        public static string GetTitle(AchievementKind kind)
        {
            return kind switch
            {
                AchievementKind.Tiles => "넓은 영토",
                AchievementKind.MapRadius => "지도의 끝",
                AchievementKind.CapturedTiles => "정복",
                AchievementKind.RetakenRebelTiles => "반란군 토벌",
                AchievementKind.Defenses => "영토 방어",
                AchievementKind.Clicks => "부지런한 손",
                AchievementKind.Population => "늘어나는 인구",
                AchievementKind.EarnedMoney => "번 돈",
                AchievementKind.HeldMoney => "가득 찬 금고",
                AchievementKind.Income => "높은 수입",
                AchievementKind.CapitalLevel => "수도 발전",
                AchievementKind.Facilities => "건설",
                AchievementKind.FacilityKinds => "다양한 시설",
                AchievementKind.SpecialFacilities => "특수 시설",
                AchievementKind.DevelopedTiles => "자원 개발",
                AchievementKind.MaxedTiles => "최고 단계 개발",
                AchievementKind.Festivals => "축제",
                AchievementKind.Supplies => "보급 수령",
                AchievementKind.StormRepairs => "태풍 복구",
                AchievementKind.Rebellions => "반란 진압",
                _ => GetFacilityOrMaterialName(kind),
            };
        }

        /// <summary>목표 한 줄. 단위가 붙을 만큼 큰 수도 짧게 보인다.</summary>
        public static string FormatGoal(AchievementKind kind, double goal)
        {
            string amount = EconomyNumberFormat.FormatAmount(goal);
            return kind switch
            {
                AchievementKind.Tiles => $"영토 {amount}타일",
                AchievementKind.MapRadius => $"지도 반지름 {amount}",
                AchievementKind.CapturedTiles => $"다른 국가의 타일 {amount}개 점령",
                AchievementKind.RetakenRebelTiles => $"반란군의 타일 {amount}개 점령",
                AchievementKind.Defenses => $"위험한 타일 {amount}번 방어",
                AchievementKind.Clicks => $"내 타일 {amount}번 클릭",
                AchievementKind.Population => $"인구 {amount}",
                AchievementKind.EarnedMoney => $"지금까지 번 돈 {amount}",
                AchievementKind.HeldMoney => $"가진 돈 {amount}",
                AchievementKind.Income => $"초당 수입 {amount}",
                AchievementKind.CapitalLevel => $"수도 레벨 {amount}",
                AchievementKind.Facilities => $"시설 {amount}개",
                AchievementKind.FacilityKinds => $"시설 {amount}종류",
                AchievementKind.SpecialFacilities => $"특수 시설 {amount}종류",
                AchievementKind.DevelopedTiles => $"자원 타일 {amount}개 개발",
                AchievementKind.MaxedTiles => $"자원 타일 {amount}개 최고 단계",
                AchievementKind.Festivals => $"축제 {amount}번",
                AchievementKind.Supplies => $"보급 {amount}번 받기",
                AchievementKind.StormRepairs => $"태풍 피해 {amount}번 복구",
                AchievementKind.Rebellions => $"반란 {amount}번 진압",
                >= AchievementKind.Wheat => $"{GetFacilityOrMaterialName(kind)} {amount} 보유",
                _ => $"{GetFacilityOrMaterialName(kind)} {amount}개",
            };
        }

        /// <summary>목표까지 얼마나 왔는지.</summary>
        public static string FormatProgress(double value, double goal)
        {
            return $"{EconomyNumberFormat.FormatAmount(value)} / {EconomyNumberFormat.FormatAmount(goal)}";
        }

        private static string GetFacilityOrMaterialName(AchievementKind kind)
        {
            return kind switch
            {
                AchievementKind.Farms => FacilityNames.GetName(FacilityKind.Farm),
                AchievementKind.Lumberyards => FacilityNames.GetName(FacilityKind.Lumberyard),
                AchievementKind.Temples => FacilityNames.GetName(FacilityKind.Temple),
                AchievementKind.Quarries => FacilityNames.GetName(FacilityKind.Quarry),
                AchievementKind.Markets => FacilityNames.GetName(FacilityKind.Market),
                AchievementKind.Mines => FacilityNames.GetName(FacilityKind.Mine),
                AchievementKind.Fisheries => FacilityNames.GetName(FacilityKind.Fishery),
                AchievementKind.Ranches => FacilityNames.GetName(FacilityKind.Ranch),
                AchievementKind.Smithies => FacilityNames.GetName(FacilityKind.Smithy),
                AchievementKind.Libraries => FacilityNames.GetName(FacilityKind.Library),
                AchievementKind.Wheat => MaterialFormat.GetName(MaterialKind.Wheat),
                AchievementKind.Wood => MaterialFormat.GetName(MaterialKind.Wood),
                AchievementKind.Stone => MaterialFormat.GetName(MaterialKind.Stone),
                AchievementKind.Iron => MaterialFormat.GetName(MaterialKind.Iron),
                AchievementKind.Fish => MaterialFormat.GetName(MaterialKind.Fish),
                AchievementKind.Leather => MaterialFormat.GetName(MaterialKind.Leather),
                AchievementKind.Tools => MaterialFormat.GetName(MaterialKind.Tools),
                AchievementKind.Knowledge => MaterialFormat.GetName(MaterialKind.Knowledge),
                _ => string.Empty,
            };
        }
    }
}
