using System.Threading;
using Cysharp.Threading.Tasks;

namespace Hexpanse.Network
{
    /// <summary>
    /// 잠든 서버에 요청해 깨우고 응답할 때까지 기다린다 (Auth FR-001).
    /// </summary>
    public sealed class ServerWakeUp
    {
        private const string TimePath = "/time";

        private readonly IServerTransport _transport;
        private readonly StartupRetry _retry;
        // 앱을 켠 뒤 한 번 응답했으면 로그아웃해도 다시 깨우지 않는다.
        private bool _isAwake;

        public ServerWakeUp(IServerTransport transport, StartupRetry retry)
        {
            _transport = transport;
            _retry = retry;
        }

        /// <returns>서버가 응답했으면 참, 시간이 다 됐거나 서버가 오류를 돌려줬으면 거짓</returns>
        public async UniTask<bool> WaitUntilAwakeAsync(CancellationToken cancellationToken)
        {
            if (_isAwake)
            {
                return true;
            }

            ServerResponse response = await _retry.SendAsync((timeoutSeconds, token) => _transport.GetAsync(TimePath, null, timeoutSeconds, token), cancellationToken);
            _isAwake = response.IsSuccess;
            return _isAwake;
        }
    }
}
