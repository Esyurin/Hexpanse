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
            string message = kind == TileEventKind.Storm ? $"태풍으로 시설 {tileCount}개 멈춤" : "보급품 도착";
            return $"{message}, {Math.Ceiling(remainingSeconds):0}초 남음";
        }

        /// <summary>타일을 클릭한 결과. 받은 것이 없으면 시설이 다시 일한다는 뜻이다.</summary>
        public static string FormatResult(TileEventReward reward)
        {
            if (reward.Amount <= 0d)
            {
                return "복구";
            }

            string name = reward.Material is MaterialKind material ? MaterialFormat.GetName(material) : "돈";
            return $"{name} +{EconomyNumberFormat.FormatAmount(reward.Amount)}";
        }
    }
}
