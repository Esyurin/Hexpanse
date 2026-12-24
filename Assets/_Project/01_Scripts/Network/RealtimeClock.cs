using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Hexpanse.Network
{
    /// <summary>
    /// 게임의 시간 배율과 무관한 실제 시간.
    /// </summary>
    public sealed class RealtimeClock : IClock
    {
        public double NowSeconds => Time.realtimeSinceStartupAsDouble;

        public UniTask DelayAsync(double seconds, CancellationToken cancellationToken)
        {
            return UniTask.Delay(TimeSpan.FromSeconds(seconds), DelayType.Realtime, cancellationToken: cancellationToken);
        }
    }
}
