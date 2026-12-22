using System.Threading;
using Cysharp.Threading.Tasks;

namespace Hexpanse.Network
{
    /// <summary>
    /// 로그인한 계정의 저장 데이터를 불러온다. 일시 오류면 시작할 때의 재시도 규칙을 따른다 (PlayerData FR-003).
    /// </summary>
    public sealed class PlayerDataLoader
    {
        private const string PlayerPath = "/player";

        private readonly AuthSession _session;
        private readonly StartupRetry _retry;

        public PlayerDataLoader(AuthSession session, StartupRetry retry)
        {
            _session = session;
            _retry = retry;
        }

        public async UniTask<PlayerLoadResult> LoadAsync(CancellationToken cancellationToken)
        {
            ServerResponse response = await _retry.SendAsync((timeoutSeconds, token) => _session.GetAsync(PlayerPath, timeoutSeconds, token), cancellationToken);
            if (response.IsUnauthorized)
            {
                return new PlayerLoadResult(PlayerLoadStatus.SessionEnded, null);
            }

            if (!response.IsSuccess)
            {
                return new PlayerLoadResult(PlayerLoadStatus.Unavailable, null);
            }

            if (!PlayerDataSerializer.TryRead(response.Body, out PlayerSaveData saveData))
            {
                return new PlayerLoadResult(PlayerLoadStatus.Unreadable, null);
            }

            return new PlayerLoadResult(PlayerLoadStatus.Loaded, saveData);
        }
    }
}
