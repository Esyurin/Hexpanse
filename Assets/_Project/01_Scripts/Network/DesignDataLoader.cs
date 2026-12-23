using System.Threading;
using Cysharp.Threading.Tasks;

namespace Hexpanse.Network
{
    /// <summary>
    /// 기획 데이터를 받는다. 로그인 토큰은 필요 없고, 일시 오류면 시작할 때의 재시도 규칙을 따른다 (DesignData FR-004).
    /// </summary>
    public sealed class DesignDataLoader
    {
        // 시설이 4종이던 이전 빌드는 schema 없이 요청해 그때의 형식을 받는다.
        private const string TablesPath = "/tables?schema=3";

        private readonly IServerTransport _transport;
        private readonly StartupRetry _retry;

        public DesignDataLoader(IServerTransport transport, StartupRetry retry)
        {
            _transport = transport;
            _retry = retry;
        }

        public async UniTask<DesignLoadResult> LoadAsync(CancellationToken cancellationToken)
        {
            ServerResponse response = await _retry.SendAsync((timeoutSeconds, token) => _transport.GetAsync(TablesPath, null, timeoutSeconds, token), cancellationToken);
            if (!response.IsSuccess)
            {
                return new DesignLoadResult(DesignLoadStatus.Unavailable, null, null);
            }

            if (!DesignDataParser.TryRead(response.Body, out GameDesignData designData, out string error))
            {
                return new DesignLoadResult(DesignLoadStatus.Unreadable, null, error);
            }

            return new DesignLoadResult(DesignLoadStatus.Loaded, designData, null);
        }
    }
}
