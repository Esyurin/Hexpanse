using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hexpanse.Network;

namespace Hexpanse.Tests.EditMode.Network
{
    /// <summary>
    /// 기다리는 대신 시각을 바로 앞당기는 시계.
    /// </summary>
    internal sealed class FakeClock : IClock
    {
        private readonly List<double> _delays = new();

        public double NowSeconds { get; private set; } = 100d;
        public IReadOnlyList<double> Delays => _delays;

        /// <summary>대기가 요청한 시간보다 더 걸리는 시간</summary>
        public double ExtraDelaySeconds { get; set; }

        public void Advance(double seconds)
        {
            NowSeconds += seconds;
        }

        public UniTask DelayAsync(double seconds, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return UniTask.FromCanceled(cancellationToken);
            }

            _delays.Add(seconds);
            Advance(seconds + ExtraDelaySeconds);
            return UniTask.CompletedTask;
        }
    }
}
