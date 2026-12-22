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
        public ServerResponse NextResponse { get; set; }
        public int RequestCount { get; private set; }
        public string LastPath { get; private set; }
        public string LastJsonBody { get; private set; }
        public int LastTimeoutSeconds { get; private set; }

        public UniTask<ServerResponse> PostJsonAsync(string path, string jsonBody, int timeoutSeconds, CancellationToken cancellationToken)
        {
            RequestCount++;
            LastPath = path;
            LastJsonBody = jsonBody;
            LastTimeoutSeconds = timeoutSeconds;
            return UniTask.FromResult(NextResponse);
        }
    }
}
