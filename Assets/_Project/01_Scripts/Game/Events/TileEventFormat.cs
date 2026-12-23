using System;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Events;
using Hexpanse.Game.Economy;

namespace Hexpanse.Game.Events
{
    /// <summary>
    /// 사건 알림과 보상의 표기. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class TileEventFormat
    {
        /// <summary>무슨 일이 어디까지 남았는지 알리는 한 줄.</summary>
        public static string FormatNotice(TileEventKind kind, int tileCount, double remainingSeconds)
        {
            string message = kind switch
            {
                TileEventKind.Storm => $"태풍으로 시설 {tileCount}개 멈춤",
                TileEventKind.Rebellion => "반란 발생",
                _ => "보급품 도착",
            };
            return $"{message}, {Math.Ceiling(remainingSeconds):0}초 남음";
        }

        /// <summary>타일을 클릭한 결과. 보급이면 받은 것을 알린다.</summary>
        public static string FormatResult(TileEventKind kind, TileEventReward reward)
        {
            if (kind != TileEventKind.Supply)
            {
                return kind == TileEventKind.Storm ? "복구" : "진압";
            }

            string name = reward.Material is MaterialKind material ? MaterialFormat.GetName(material) : "돈";
            return $"{name} +{EconomyNumberFormat.FormatAmount(reward.Amount)}";
        }
    }
}
