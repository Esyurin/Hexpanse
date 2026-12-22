using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hexpanse.Network;

namespace Hexpanse.Tests.EditMode.Network
{
    /// <summary>
    /// 정해 둔 응답을 바로 돌려주고 받은 요청을 기록하는 전송.
    /// </summary>
    internal sealed class FakeServerTransport : IServerTransport
    {
        private readonly Queue<ServerResponse> _queuedResponses = new();
        private readonly Queue<UniTaskCompletionSource<ServerResponse>> _heldResponses = new();
        private readonly List<string> _paths = new();
        private readonly List<string> _accessTokens = new();

        /// <summary>순서대로 넣어 둔 응답이 없을 때 돌려줄 응답</summary>
        public ServerResponse NextResponse { get; set; }
        public IReadOnlyList<string> Paths => _paths;
        /// <summary>요청마다 받은 토큰. 토큰 없는 요청은 null이다.</summary>
        public IReadOnlyList<string> AccessTokens => _accessTokens;
        public int RequestCount { get; private set; }
        public string LastPath { get; private set; }
        public string LastJsonBody { get; private set; }
        public int LastTimeoutSeconds { get; private set; }

        public void Enqueue(ServerResponse response)
        {
            _queuedResponses.Enqueue(response);
        }

        /// <summary>다음 요청의 응답을 붙잡아 둔다. 여러 번 부르면 차례로 다음 요청들에 적용된다. 돌려받은 소스로 나중에 응답한다.</summary>
        public UniTaskCompletionSource<ServerResponse> HoldNextResponse()
        {
            var heldResponse = new UniTaskCompletionSource<ServerResponse>();
            _heldResponses.Enqueue(heldResponse);
            return heldResponse;
        }

        private UniTask<ServerResponse> Respond(string path, string accessToken, int timeoutSeconds)
        {
            RequestCount++;
            LastPath = path;
            _paths.Add(path);
            _accessTokens.Add(accessToken);
            LastTimeoutSeconds = timeoutSeconds;
            if (_heldResponses.Count > 0)
            {
                return _heldResponses.Dequeue().Task;
            }

            return UniTask.FromResult(_queuedResponses.Count > 0 ? _queuedResponses.Dequeue() : NextResponse);
        }

        public UniTask<ServerResponse> GetAsync(string path, string accessToken, int timeoutSeconds, CancellationToken cancellationToken)
        {
            return Respond(path, accessToken, timeoutSeconds);
        }

        public UniTask<ServerResponse> PostJsonAsync(string path, string jsonBody, string accessToken, int timeoutSeconds, CancellationToken cancellationToken)
        {
            LastJsonBody = jsonBody;
            return Respond(path, accessToken, timeoutSeconds);
        }
    }
}
