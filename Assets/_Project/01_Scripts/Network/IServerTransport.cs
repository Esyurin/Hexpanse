using System.Threading;
using Cysharp.Threading.Tasks;

namespace Hexpanse.Network
{
    /// <summary>
    /// 요청 하나를 보내고 응답을 돌려준다. 연결 실패와 시간 초과는 예외가 아니라 결과로 알린다 (Auth ADR-002).
    /// </summary>
    /// <remarks>토큰이 필요 없는 요청은 accessToken에 null을 넘긴다.</remarks>
    public interface IServerTransport
    {
        UniTask<ServerResponse> GetAsync(string path, string accessToken, int timeoutSeconds, CancellationToken cancellationToken);
        UniTask<ServerResponse> PostJsonAsync(string path, string jsonBody, string accessToken, int timeoutSeconds, CancellationToken cancellationToken);
    }
}
