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
        private readonly List<string> _paths = new();

        /// <summary>순서대로 넣어 둔 응답이 없을 때 돌려줄 응답</summary>
        public ServerResponse NextResponse { get; set; }
        public IReadOnlyList<string> Paths => _paths;
        public int RequestCount { get; private set; }
        public string LastPath { get; private set; }
        public string LastJsonBody { get; private set; }
        public int LastTimeoutSeconds { get; private set; }

        public void Enqueue(ServerResponse response)
        {
            _queuedResponses.Enqueue(response);
        }

        private UniTask<ServerResponse> Respond(string path, int timeoutSeconds)
        {
            RequestCount++;
            LastPath = path;
            _paths.Add(path);
            LastTimeoutSeconds = timeoutSeconds;
            return UniTask.FromResult(_queuedResponses.Count > 0 ? _queuedResponses.Dequeue() : NextResponse);
        }

        public UniTask<ServerResponse> GetAsync(string path, int timeoutSeconds, CancellationToken cancellationToken)
        {
            return Respond(path, timeoutSeconds);
        }

        public UniTask<ServerResponse> PostJsonAsync(string path, string jsonBody, int timeoutSeconds, CancellationToken cancellationToken)
        {
            LastJsonBody = jsonBody;
            return Respond(path, timeoutSeconds);
        }
    }
}
