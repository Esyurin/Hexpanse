using System;
using System.Collections.Generic;

namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 게임의 시간이 실제 시간보다 몇 배 빨리 흐르는지. 정해진 배율만 차례로 돌아가며 고른다.
    /// </summary>
    public sealed class GameSpeed
    {
        public const int Normal = 1;

        private static readonly int[] s_multipliers = { Normal, 2, 4 };

        /// <summary>고를 수 없는 배율이면 보통 속도로 시작한다.</summary>
        public GameSpeed(int multiplier)
        {
            Multiplier = Array.IndexOf(s_multipliers, multiplier) >= 0 ? multiplier : Normal;
        }

        public static IReadOnlyList<int> Multipliers => s_multipliers;

        public int Multiplier { get; private set; }

        /// <summary>다음 배율로 바꾼다. 바꾸기 전의 시간을 먼저 반영한 뒤에 불러야 한다.</summary>
        public void SelectNext()
        {
            int next = Array.IndexOf(s_multipliers, Multiplier) + 1;
            Multiplier = s_multipliers[next % s_multipliers.Length];
        }

        /// <summary>실제로 지난 시간을 게임에서 지난 시간으로 바꾼다.</summary>
        public double Scale(double realSeconds)
        {
            return realSeconds * Multiplier;
        }
    }
}
