using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.Networking;

namespace Hexpanse.Network
{
    /// <summary>
    /// UnityWebRequest로 서버에 요청한다. 본문에 비밀번호와 토큰이 있으므로 로그를 남기지 않는다 (Auth NFR-001).
    /// </summary>
    public sealed class UnityWebRequestTransport : IServerTransport
    {
        private readonly string _baseUrl;

        /// <param name="baseUrl">끝에 /가 없는 서버 주소</param>
        public UnityWebRequestTransport(string baseUrl)
        {
            _baseUrl = baseUrl;
        }

        private static async UniTask<ServerResponse> SendAsync(UnityWebRequest request, string accessToken, int timeoutSeconds, CancellationToken cancellationToken)
        {
            using (request)
            {
                request.timeout = timeoutSeconds;
                if (accessToken != null)
                {
                    request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
                }

                try
                {
                    await request.SendWebRequest().ToUniTask(cancellationToken: cancellationToken);
                }
                catch (UnityWebRequestException)
                {
                    // 4xx와 5xx도 이 예외로 온다. 아래에서 상태 코드로 구분한다.
                }

                if (request.result is UnityWebRequest.Result.ConnectionError or UnityWebRequest.Result.DataProcessingError)
                {
                    return ServerResponse.ConnectionFailure;
                }

                return new ServerResponse(request.responseCode, request.downloadHandler.text);
            }
        }

        public UniTask<ServerResponse> GetAsync(string path, string accessToken, int timeoutSeconds, CancellationToken cancellationToken)
        {
            return SendAsync(UnityWebRequest.Get(_baseUrl + path), accessToken, timeoutSeconds, cancellationToken);
        }

        public UniTask<ServerResponse> PostJsonAsync(string path, string jsonBody, string accessToken, int timeoutSeconds, CancellationToken cancellationToken)
        {
            return SendAsync(UnityWebRequest.Post(_baseUrl + path, jsonBody, "application/json"), accessToken, timeoutSeconds, cancellationToken);
        }
    }
}
