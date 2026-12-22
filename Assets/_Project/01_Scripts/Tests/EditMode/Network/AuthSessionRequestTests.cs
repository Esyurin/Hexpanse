using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hexpanse.Network;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class AuthSessionRequestTests
    {
        private const string PlayerPath = "/player";
        private const string RefreshPath = "/auth/refresh";

        private static readonly ServerResponse s_ok = new(200, "{\"data\":{}}");
        private static readonly ServerResponse s_unauthorized = new(401, string.Empty);

        private FakeServerTransport _transport;
        private FakeSessionStore _store;
        private AuthSession _session;
        private int _expiredCount;

        [SetUp]
        public void SetUp()
        {
            _transport = new FakeServerTransport();
            _store = new FakeSessionStore();
            _session = new AuthSession(_transport, _store);
            _expiredCount = 0;
            _session.Expired += () => _expiredCount++;
            LogIn(1);
        }

        private static ServerResponse Tokens(int number)
        {
            return new ServerResponse(200, $"{{\"access_token\":\"access-{number}\",\"refresh_token\":\"refresh-{number}\"}}");
        }

        private void LogIn(int number)
        {
            _transport.Enqueue(Tokens(number));
            _session.LoginAsync("player@example.com", "password", CancellationToken.None).GetAwaiter().GetResult();
        }

        private void EnqueueAll(params ServerResponse[] responses)
        {
            foreach (ServerResponse response in responses)
            {
                _transport.Enqueue(response);
            }
        }

        private UniTask<ServerResponse> StartGet(CancellationToken cancellationToken = default)
        {
            return _session.GetAsync(PlayerPath, 20, cancellationToken);
        }

        private ServerResponse Get()
        {
            return StartGet().GetAwaiter().GetResult();
        }

        private int CountRequests(string path)
        {
            return _transport.Paths.Count(requestPath => requestPath == path);
        }

        [Test]
        public void Request_SendsAccessToken()
        {
            EnqueueAll(s_ok, s_ok);

            Assert.That(Get().Body, Is.EqualTo(s_ok.Body));
            Assert.That(_transport.LastTimeoutSeconds, Is.EqualTo(20));
            _session.PostJsonAsync(PlayerPath, "{\"a\":1}", CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(_transport.LastTimeoutSeconds, Is.EqualTo(30));

            Assert.That(_transport.LastJsonBody, Is.EqualTo("{\"a\":1}"));
            Assert.That(_transport.AccessTokens, Is.EqualTo(new[] { null, "access-1", "access-1" }));
        }

        [Test]
        public void Request_WhenTokenExpired_RefreshesAndResends()
        {
            EnqueueAll(s_unauthorized, Tokens(2), s_ok);

            Assert.That(Get().StatusCode, Is.EqualTo(200));
            Assert.That(_transport.Paths, Is.EqualTo(new[] { "/auth/login", PlayerPath, RefreshPath, PlayerPath }));
            Assert.That(_transport.AccessTokens, Is.EqualTo(new[] { null, "access-1", null, "access-2" }));
            Assert.That(_store.RefreshToken, Is.EqualTo("refresh-2"));
            Assert.That(_expiredCount, Is.Zero);
        }

        [Test]
        public void Requests_WhenAllUnauthorized_ShareOneRefresh()
        {
            UniTaskCompletionSource<ServerResponse>[] held = Enumerable.Range(0, 4).Select(_ => _transport.HoldNextResponse()).ToArray();
            UniTask<ServerResponse>[] requests = Enumerable.Range(0, 3).Select(_ => StartGet()).ToArray();
            _transport.NextResponse = s_ok;

            // 네 번째로 붙잡은 응답은 첫 401이 보낸 갱신이다.
            held[0].TrySetResult(s_unauthorized);
            held[1].TrySetResult(s_unauthorized);
            Assert.That(CountRequests(RefreshPath), Is.EqualTo(1));
            held[3].TrySetResult(Tokens(2));
            // 갱신이 끝난 뒤에 도착한 401은 새 토큰으로 바로 다시 보낸다.
            held[2].TrySetResult(s_unauthorized);

            Assert.That(requests.Select(request => request.GetAwaiter().GetResult().StatusCode), Is.All.EqualTo(200));
            Assert.That(CountRequests(RefreshPath), Is.EqualTo(1));
            Assert.That(_transport.AccessTokens.Count(token => token == "access-2"), Is.EqualTo(3));
        }

        [Test]
        public void Requests_WhenRefreshRejected_ExpireOnce()
        {
            UniTaskCompletionSource<ServerResponse>[] held = Enumerable.Range(0, 3).Select(_ => _transport.HoldNextResponse()).ToArray();
            UniTask<ServerResponse>[] requests = Enumerable.Range(0, 3).Select(_ => StartGet()).ToArray();
            UniTaskCompletionSource<ServerResponse> heldRefresh = _transport.HoldNextResponse();

            foreach (UniTaskCompletionSource<ServerResponse> response in held)
            {
                response.TrySetResult(s_unauthorized);
            }

            heldRefresh.TrySetResult(s_unauthorized);

            Assert.That(requests.Select(request => request.GetAwaiter().GetResult().StatusCode), Is.All.EqualTo(401));
            Assert.That(CountRequests(RefreshPath), Is.EqualTo(1));
            Assert.That(_expiredCount, Is.EqualTo(1));
            Assert.That(_session.IsLoggedIn, Is.False);
            Assert.That(_store.RefreshToken, Is.Empty);
        }

        [Test]
        public void Requests_WhenResentRequestsAreUnauthorized_ExpireOnceWithoutAnotherRefresh()
        {
            UniTaskCompletionSource<ServerResponse>[] held = Enumerable.Range(0, 3).Select(_ => _transport.HoldNextResponse()).ToArray();
            UniTask<ServerResponse>[] requests = Enumerable.Range(0, 3).Select(_ => StartGet()).ToArray();
            UniTaskCompletionSource<ServerResponse> heldRefresh = _transport.HoldNextResponse();
            _transport.NextResponse = s_unauthorized;

            foreach (UniTaskCompletionSource<ServerResponse> response in held)
            {
                response.TrySetResult(s_unauthorized);
            }

            heldRefresh.TrySetResult(Tokens(2));

            Assert.That(requests.Select(request => request.GetAwaiter().GetResult().StatusCode), Is.All.EqualTo(401));
            Assert.That(CountRequests(RefreshPath), Is.EqualTo(1));
            Assert.That(_expiredCount, Is.EqualTo(1));
            Assert.That(_store.RefreshToken, Is.Empty);
        }

        [TestCase(0, "")]
        [TestCase(503, "")]
        [TestCase(429, "")]
        [TestCase(200, "<html>")]
        public void Request_WhenRefreshFailsTemporarily_KeepsSessionAndRefreshesNextTime(int statusCode, string body)
        {
            EnqueueAll(s_unauthorized, new ServerResponse(statusCode, body));

            Assert.That(Get().IsTemporaryFailure, Is.True);
            Assert.That(_session.IsLoggedIn, Is.True);
            Assert.That(_store.RefreshToken, Is.EqualTo("refresh-1"));

            EnqueueAll(s_unauthorized, Tokens(2), s_ok);

            Assert.That(Get().StatusCode, Is.EqualTo(200));
            Assert.That(CountRequests(RefreshPath), Is.EqualTo(2));
            Assert.That(_expiredCount, Is.Zero);
        }

        [TestCase(200)]
        [TestCase(401)]
        public void Request_WhenAccountChangedWhileWaiting_DiscardsResponse(int statusCode)
        {
            UniTaskCompletionSource<ServerResponse> held = _transport.HoldNextResponse();
            UniTask<ServerResponse> request = StartGet();

            _session.LogOut();
            LogIn(9);
            held.TrySetResult(new ServerResponse(statusCode, s_ok.Body));

            Assert.That(request.GetAwaiter().GetResult().StatusCode, Is.EqualTo(401));
            Assert.That(CountRequests(RefreshPath), Is.Zero);
            Assert.That(_session.IsLoggedIn, Is.True);
            Assert.That(_store.RefreshToken, Is.EqualTo("refresh-9"));
            Assert.That(_expiredCount, Is.Zero);
        }

        [TestCase(200)]
        [TestCase(401)]
        public void Request_WhenAccountChangedWhileRefreshing_StartsOwnRefresh(int statusCode)
        {
            UniTaskCompletionSource<ServerResponse> heldRequest = _transport.HoldNextResponse();
            UniTaskCompletionSource<ServerResponse> heldRefresh = _transport.HoldNextResponse();
            UniTask<ServerResponse> oldRequest = StartGet();
            heldRequest.TrySetResult(s_unauthorized);

            _session.LogOut();
            LogIn(9);
            EnqueueAll(s_unauthorized, Tokens(10), s_ok);
            Assert.That(Get().StatusCode, Is.EqualTo(200));
            heldRefresh.TrySetResult(statusCode == 200 ? Tokens(2) : s_unauthorized);

            Assert.That(oldRequest.GetAwaiter().GetResult().StatusCode, Is.EqualTo(401));
            Assert.That(_store.RefreshToken, Is.EqualTo("refresh-10"));
            Assert.That(_session.IsLoggedIn, Is.True);
            Assert.That(_expiredCount, Is.Zero);
        }

        [TestCase(200)]
        [TestCase(401)]
        public void Request_WhenAccountChangedWhileResending_DiscardsResponse(int statusCode)
        {
            UniTaskCompletionSource<ServerResponse>[] held = Enumerable.Range(0, 3).Select(_ => _transport.HoldNextResponse()).ToArray();
            UniTask<ServerResponse> request = StartGet();
            held[0].TrySetResult(s_unauthorized);
            held[1].TrySetResult(Tokens(2));

            _session.LogOut();
            LogIn(9);
            held[2].TrySetResult(new ServerResponse(statusCode, s_ok.Body));

            Assert.That(request.GetAwaiter().GetResult().StatusCode, Is.EqualTo(401));
            Assert.That(_session.IsLoggedIn, Is.True);
            Assert.That(_store.RefreshToken, Is.EqualTo("refresh-9"));
            Assert.That(_expiredCount, Is.Zero);
        }

        [Test]
        public void Request_WhenNotLoggedIn_ReturnsUnauthorizedWithoutSending()
        {
            _session.LogOut();
            int requestCount = _transport.RequestCount;

            Assert.That(Get().StatusCode, Is.EqualTo(401));
            Assert.That(_transport.RequestCount, Is.EqualTo(requestCount));
            Assert.That(_expiredCount, Is.Zero);
        }

        [Test]
        public void Request_WhenCanceledWhileRefreshing_DoesNotStopOthers()
        {
            UniTaskCompletionSource<ServerResponse>[] held = Enumerable.Range(0, 3).Select(_ => _transport.HoldNextResponse()).ToArray();
            using var cancellation = new CancellationTokenSource();
            UniTask<ServerResponse> canceled = StartGet(cancellation.Token);
            UniTask<ServerResponse> other = StartGet();
            _transport.NextResponse = s_ok;
            held[0].TrySetResult(s_unauthorized);
            held[1].TrySetResult(s_unauthorized);

            cancellation.Cancel();
            held[2].TrySetResult(Tokens(2));

            Assert.Catch<OperationCanceledException>(() => canceled.GetAwaiter().GetResult());
            Assert.That(other.GetAwaiter().GetResult().StatusCode, Is.EqualTo(200));
            Assert.That(CountRequests(RefreshPath), Is.EqualTo(1));
        }

        [Test]
        public void Request_WhenStoreCannotSave_RefreshesWithTokenInMemory()
        {
            _session.LogOut();
            _store.CanSave = false;
            LogIn(5);
            EnqueueAll(s_unauthorized, Tokens(6), s_ok);

            Assert.That(Get().StatusCode, Is.EqualTo(200));
            Assert.That(_store.RefreshToken, Is.Empty);
        }
    }
}
