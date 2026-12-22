using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hexpanse.Network;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class PlayerDataLoaderTests
    {
        private const string PlayerPath = "/player";
        private const string ValidBody =
            "{\"data\":{\"save_version\":1,\"population\":1,\"money\":2,\"map\":{\"seed\":7,\"radius\":4},\"owned_tiles\":[{\"q\":0,\"r\":0}]}}";

        private FakeServerTransport _transport;
        private AuthSession _session;
        private PlayerDataLoader _loader;

        [SetUp]
        public void SetUp()
        {
            _transport = new FakeServerTransport();
            _session = new AuthSession(_transport, new FakeSessionStore());
            _loader = new PlayerDataLoader(_session);
            _transport.Enqueue(new ServerResponse(200, "{\"access_token\":\"access-1\",\"refresh_token\":\"refresh-1\"}"));
            _session.LoginAsync("player@example.com", "password", CancellationToken.None).GetAwaiter().GetResult();
        }

        private PlayerLoadResult Load()
        {
            return _loader.LoadAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private int CountPlayerRequests()
        {
            return _transport.Paths.Count(path => path == PlayerPath);
        }

        [Test]
        public void LoadAsync_WithValidResponse_ReturnsSaveData()
        {
            _transport.NextResponse = new ServerResponse(200, ValidBody);

            PlayerLoadResult result = Load();

            Assert.That(result.Status, Is.EqualTo(PlayerLoadStatus.Loaded));
            Assert.That(result.SaveData.Seed, Is.EqualTo(7));
            Assert.That(_transport.AccessTokens.Last(), Is.EqualTo("access-1"));
            Assert.That(CountPlayerRequests(), Is.EqualTo(1));
        }

        [TestCase(200, "{\"data\":{}}")]
        [TestCase(0, "")]
        [TestCase(500, "")]
        [TestCase(503, "")]
        public void LoadAsync_WhenDataUnavailable_ReturnsFailed(int statusCode, string body)
        {
            _transport.NextResponse = new ServerResponse(statusCode, body);

            PlayerLoadResult result = Load();

            Assert.That(result.Status, Is.EqualTo(PlayerLoadStatus.Failed));
            Assert.That(result.SaveData, Is.Null);
            Assert.That(CountPlayerRequests(), Is.EqualTo(1));
        }

        [Test]
        public void LoadAsync_WhenSessionRejected_ReturnsSessionEnded()
        {
            _transport.NextResponse = ServerResponse.Unauthorized;

            Assert.That(Load().Status, Is.EqualTo(PlayerLoadStatus.SessionEnded));
        }

        [Test]
        public void LoadAsync_WhenLoggedOutBeforeResponse_DiscardsResponse()
        {
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            UniTask<PlayerLoadResult> load = _loader.LoadAsync(CancellationToken.None);

            _session.LogOut();
            heldResponse.TrySetResult(new ServerResponse(200, ValidBody));

            PlayerLoadResult result = load.GetAwaiter().GetResult();
            Assert.That(result.Status, Is.EqualTo(PlayerLoadStatus.SessionEnded));
            Assert.That(result.SaveData, Is.Null);
            Assert.That(CountPlayerRequests(), Is.EqualTo(1));
        }
    }
}
