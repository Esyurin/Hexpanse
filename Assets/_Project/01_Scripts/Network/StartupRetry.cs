using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Hexpanse.Network
{
    /// <summary>
    /// 시작할 때만 쓰는 자동 재시도. 일시 오류면 약 90초까지 다시 보낸다 (Auth FR-002, Spec 5.4).
    /// </summary>
    public sealed class StartupRetry
    {
        private const double TimeLimitSeconds = 90d;
        private const double RetryIntervalSeconds = 3d;
        // UnityWebRequest는 제한 시간이 0이면 무제한으로 기다린다.
        private const int MinRequestTimeoutSeconds = 1;
        // 응답 없는 연결 하나가 전체 시간을 쓰지 않게 한다.
        private const int MaxRequestTimeoutSeconds = 30;

        private readonly IClock _clock;

        public StartupRetry(IClock clock)
        {
            _clock = clock;
        }

        /// <param name="sendRequest">제한 시간(초)을 받아 요청을 한 번 보내는 함수</param>
        /// <returns>성공이나 거부 응답, 또는 시간이 다 됐을 때의 마지막 일시 오류</returns>
        public async UniTask<ServerResponse> SendAsync(Func<int, CancellationToken, UniTask<ServerResponse>> sendRequest, CancellationToken cancellationToken)
        {
            double deadlineSeconds = _clock.NowSeconds + TimeLimitSeconds;
            while (true)
            {
                // Web에서 탭이 숨겨지면 대기가 길어져 끝낼 시각을 넘길 수 있다.
                int remainingSeconds = (int)Math.Ceiling(deadlineSeconds - _clock.NowSeconds);
                int timeoutSeconds = Math.Clamp(remainingSeconds, MinRequestTimeoutSeconds, MaxRequestTimeoutSeconds);
                ServerResponse response = await sendRequest(timeoutSeconds, cancellationToken);
                if (!response.IsTemporaryFailure || _clock.NowSeconds + RetryIntervalSeconds >= deadlineSeconds)
                {
                    return response;
                }

                await _clock.DelayAsync(RetryIntervalSeconds, cancellationToken);
            }
        }
    }
}
