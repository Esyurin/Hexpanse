using System.Threading;
using Cysharp.Threading.Tasks;

namespace Hexpanse.Network
{
    /// <summary>
    /// 로그인한 계정의 저장 데이터를 불러온다.
    /// </summary>
    public sealed class PlayerDataLoader
    {
        private const string PlayerPath = "/player";

        private readonly AuthSession _session;

        public PlayerDataLoader(AuthSession session)
        {
            _session = session;
        }

        public async UniTask<PlayerLoadResult> LoadAsync(CancellationToken cancellationToken)
        {
            ServerResponse response = await _session.GetAsync(PlayerPath, cancellationToken);
            if (response.IsUnauthorized)
            {
                return new PlayerLoadResult(PlayerLoadStatus.SessionEnded, null);
            }

            if (!response.IsSuccess || !PlayerDataSerializer.TryRead(response.Body, out PlayerSaveData saveData))
            {
                return new PlayerLoadResult(PlayerLoadStatus.Failed, null);
            }

            return new PlayerLoadResult(PlayerLoadStatus.Loaded, saveData);
        }
    }
}
