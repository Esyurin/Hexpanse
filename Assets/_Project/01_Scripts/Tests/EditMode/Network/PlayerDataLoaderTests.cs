using System;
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
            "{\"data\":{\"save_version\":1,\"population\":1,\"money\":2,\"map\":{\"seed\":7,\"radius\":4},\"owned_tiles\":[{\"q\":0,\"r\":0}],\"resources\":[],\"facilities\":[],\"settings\":{\"auto_expand\":false,\"auto_place\":false}},\"offline_seconds\":10}";

        private FakeServerTransport _transport;
        private AuthSession _session;
        private FakeClock _clock;
        private PlayerDataLoader _loader;

        [SetUp]
        public void SetUp()
        {
            _transport = new FakeServerTransport();
            _session = new AuthSession(_transport, new FakeSessionStore());
            _clock = new FakeClock();
            _loader = new PlayerDataLoader(_session, new StartupRetry(_clock));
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
            Assert.That(result.OfflineSeconds, Is.EqualTo(10));
            Assert.That(_transport.AccessTokens.Last(), Is.EqualTo("access-1"));
            Assert.That(CountPlayerRequests(), Is.EqualTo(1));
        }

        [Test]
        public void LoadAsync_WithTemporaryFailures_RetriesUntilSuccess()
        {
            _transport.Enqueue(new ServerResponse(503, string.Empty));
            _transport.Enqueue(ServerResponse.ConnectionFailure);
            _transport.NextResponse = new ServerResponse(200, ValidBody);

            Assert.That(Load().Status, Is.EqualTo(PlayerLoadStatus.Loaded));
            Assert.That(CountPlayerRequests(), Is.EqualTo(3));
            Assert.That(_clock.Delays, Is.EqualTo(new[] { 3d, 3d }));
        }

        [Test]
        public void LoadAsync_WhenAlwaysUnavailable_GivesUpNearTimeLimit()
        {
            _transport.NextResponse = new ServerResponse(503, string.Empty);
            double start = _clock.NowSeconds;

            Assert.That(Load().Status, Is.EqualTo(PlayerLoadStatus.Unavailable));
            Assert.That(_clock.NowSeconds - start, Is.InRange(84d, 90d));
            // 마지막 요청은 87초에 나가므로 남은 3초만 기다린다.
            Assert.That(_transport.LastTimeoutSeconds, Is.EqualTo(3));
        }

        [Test]
        public void LoadAsync_WhenRefreshSucceedsAfterRetry_ReturnsLoaded()
        {
            _transport.Enqueue(ServerResponse.Unauthorized);
            _transport.Enqueue(new ServerResponse(503, string.Empty));
            _transport.Enqueue(ServerResponse.Unauthorized);
            _transport.Enqueue(new ServerResponse(200, "{\"access_token\":\"access-2\",\"refresh_token\":\"refresh-2\"}"));
            _transport.NextResponse = new ServerResponse(200, ValidBody);

            Assert.That(Load().Status, Is.EqualTo(PlayerLoadStatus.Loaded));
            Assert.That(CountPlayerRequests(), Is.EqualTo(3));
            Assert.That(_transport.AccessTokens.Last(), Is.EqualTo("access-2"));
        }

        [Test]
        public void LoadAsync_WhenSessionRejectedAfterRetry_ReturnsSessionEnded()
        {
            _transport.Enqueue(new ServerResponse(503, string.Empty));
            _transport.NextResponse = ServerResponse.Unauthorized;

            Assert.That(Load().Status, Is.EqualTo(PlayerLoadStatus.SessionEnded));
            Assert.That(CountPlayerRequests(), Is.EqualTo(2));
        }

        [Test]
        public void LoadAsync_WhenCanceled_StopsRetrying()
        {
            using var cancellation = new CancellationTokenSource();
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            UniTask<PlayerLoadResult> load = _loader.LoadAsync(cancellation.Token);

            cancellation.Cancel();
            heldResponse.TrySetResult(new ServerResponse(503, string.Empty));

            Assert.Catch<OperationCanceledException>(() => load.GetAwaiter().GetResult());
            Assert.That(CountPlayerRequests(), Is.EqualTo(1));
        }

        [TestCase(200, "{\"data\":{}}", PlayerLoadStatus.Unreadable)]
        [TestCase(200, "{\"data\":{\"save_version\":2}}", PlayerLoadStatus.Unreadable)]
        [TestCase(200, "<html></html>", PlayerLoadStatus.Unreadable)]
        [TestCase(400, "", PlayerLoadStatus.Unavailable)]
        [TestCase(500, "", PlayerLoadStatus.Unavailable)]
        public void LoadAsync_WithPermanentFailure_DoesNotRetry(int statusCode, string body, PlayerLoadStatus expected)
        {
            _transport.NextResponse = new ServerResponse(statusCode, body);

            PlayerLoadResult result = Load();

            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.SaveData, Is.Null);
            Assert.That(result.OfflineSeconds, Is.Zero);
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
