using System.Threading;
using Cysharp.Threading.Tasks;
using Hexpanse.Network;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class AuthSessionRestoreTests
    {
        private FakeServerTransport _transport;
        private FakeSessionStore _store;
        private AuthSession _session;
        private StartupRetry _retry;

        [SetUp]
        public void SetUp()
        {
            _transport = new FakeServerTransport();
            _store = new FakeSessionStore { RefreshToken = "refresh-1" };
            _session = new AuthSession(_transport, _store);
            _retry = new StartupRetry(new FakeClock());
        }

        private static ServerResponse Success(int number)
        {
            return new ServerResponse(200, $"{{\"email\":\"a@b.c\",\"access_token\":\"access-{number}\",\"refresh_token\":\"refresh-{number}\"}}");
        }

        private AuthFailure Restore()
        {
            return _session.RestoreAsync(_retry, CancellationToken.None).GetAwaiter().GetResult();
        }

        [Test]
        public void HasStoredSession_FollowsStoredToken()
        {
            Assert.That(_session.HasStoredSession, Is.True);

            _session.LogOut();

            Assert.That(_session.HasStoredSession, Is.False);
        }

        [Test]
        public void RestoreAsync_ReplacesStoredTokenEveryTime()
        {
            _transport.Enqueue(Success(2));
            _transport.Enqueue(Success(3));

            Assert.That(Restore(), Is.EqualTo(AuthFailure.None));
            Assert.That(_session.IsLoggedIn, Is.True);
            Assert.That(_transport.LastPath, Is.EqualTo("/auth/refresh"));
            Assert.That(_transport.LastJsonBody, Is.EqualTo("{\"refresh_token\":\"refresh-1\"}"));
            Assert.That(_store.RefreshToken, Is.EqualTo("refresh-2"));

            Assert.That(Restore(), Is.EqualTo(AuthFailure.None));
            Assert.That(_transport.LastJsonBody, Is.EqualTo("{\"refresh_token\":\"refresh-2\"}"));
            Assert.That(_store.RefreshToken, Is.EqualTo("refresh-3"));
        }

        [Test]
        public void RestoreAsync_WhenRejected_ClearsSession()
        {
            _transport.NextResponse = new ServerResponse(401, string.Empty);

            Assert.That(Restore(), Is.EqualTo(AuthFailure.SessionRejected));
            Assert.That(_session.IsLoggedIn, Is.False);
            Assert.That(_store.RefreshToken, Is.Empty);
            Assert.That(_transport.RequestCount, Is.EqualTo(1));
        }

        [Test]
        public void RestoreAsync_WhenServerRecovers_LogsIn()
        {
            _transport.Enqueue(ServerResponse.ConnectionFailure);
            _transport.Enqueue(new ServerResponse(503, string.Empty));
            _transport.Enqueue(Success(2));

            Assert.That(Restore(), Is.EqualTo(AuthFailure.None));
            Assert.That(_session.IsLoggedIn, Is.True);
        }

        [Test]
        public void RestoreAsync_WhenServerStaysDown_KeepsStoredSession()
        {
            _transport.NextResponse = new ServerResponse(503, string.Empty);

            Assert.That(Restore(), Is.EqualTo(AuthFailure.ConnectionFailed));
            Assert.That(_session.IsLoggedIn, Is.False);
            Assert.That(_store.RefreshToken, Is.EqualTo("refresh-1"));
        }

        [TestCase(429, "", AuthFailure.RateLimited)]
        [TestCase(500, "", AuthFailure.Unknown)]
        [TestCase(200, "<html>", AuthFailure.Unknown)]
        public void RestoreAsync_WithOtherFailure_KeepsStoredSessionWithoutRetry(int statusCode, string body, AuthFailure expected)
        {
            _transport.NextResponse = new ServerResponse(statusCode, body);

            Assert.That(Restore(), Is.EqualTo(expected));
            Assert.That(_store.RefreshToken, Is.EqualTo("refresh-1"));
            Assert.That(_transport.RequestCount, Is.EqualTo(1));
        }

        [TestCase(200)]
        [TestCase(401)]
        public void RestoreAsync_WhenLoggedOutWhileWaiting_DiscardsResponse(int statusCode)
        {
            UniTaskCompletionSource<ServerResponse> held = _transport.HoldNextResponse();
            UniTask<AuthFailure> restore = _session.RestoreAsync(_retry, CancellationToken.None);

            _session.LogOut();
            held.TrySetResult(statusCode == 200 ? Success(2) : new ServerResponse(statusCode, string.Empty));

            Assert.That(restore.GetAwaiter().GetResult(), Is.EqualTo(AuthFailure.SessionRejected));
            Assert.That(_session.IsLoggedIn, Is.False);
            Assert.That(_store.RefreshToken, Is.Empty);
        }

        [TestCase(200)]
        [TestCase(401)]
        public void RestoreAsync_WhenAnotherAccountLoggedInWhileWaiting_KeepsNewSession(int statusCode)
        {
            UniTaskCompletionSource<ServerResponse> held = _transport.HoldNextResponse();
            UniTask<AuthFailure> restore = _session.RestoreAsync(_retry, CancellationToken.None);

            _session.LogOut();
            _transport.NextResponse = Success(9);
            _session.LoginAsync("other@example.com", "password", CancellationToken.None).GetAwaiter().GetResult();
            held.TrySetResult(statusCode == 200 ? Success(2) : new ServerResponse(statusCode, string.Empty));

            Assert.That(restore.GetAwaiter().GetResult(), Is.EqualTo(AuthFailure.SessionRejected));
            Assert.That(_session.IsLoggedIn, Is.True);
            Assert.That(_store.RefreshToken, Is.EqualTo("refresh-9"));
        }
    }
}
