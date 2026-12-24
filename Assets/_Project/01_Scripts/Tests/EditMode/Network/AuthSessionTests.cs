using System.Threading;
using Hexpanse.Network;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class AuthSessionTests
    {
        private const string Email = "player@example.com";
        private const string Password = "pass word";
        private const string SessionBody = "{\"email\":\"player@example.com\",\"access_token\":\"access-1\",\"refresh_token\":\"refresh-1\"}";

        private FakeServerTransport _transport;
        private FakeSessionStore _store;
        private AuthSession _session;

        [SetUp]
        public void SetUp()
        {
            _transport = new FakeServerTransport();
            _store = new FakeSessionStore();
            _session = new AuthSession(_transport, _store);
        }

        private AuthFailure Login()
        {
            return _session.LoginAsync(Email, Password, CancellationToken.None).GetAwaiter().GetResult();
        }

        private SignUpResult SignUp()
        {
            return _session.SignUpAsync(Email, Password, CancellationToken.None).GetAwaiter().GetResult();
        }

        [Test]
        public void LoginAsync_WithToken_LogsIn()
        {
            _transport.NextResponse = new ServerResponse(200, SessionBody);

            Assert.That(_session.IsLoggedIn, Is.False);
            Assert.That(Login(), Is.EqualTo(AuthFailure.None));

            Assert.That(_session.IsLoggedIn, Is.True);
            Assert.That(_store.RefreshToken, Is.EqualTo("refresh-1"));
            Assert.That(_transport.RequestCount, Is.EqualTo(1));
            Assert.That(_transport.LastPath, Is.EqualTo("/auth/login"));
            Assert.That(_transport.LastTimeoutSeconds, Is.EqualTo(60));
            Assert.That(_transport.LastJsonBody, Is.EqualTo("{\"email\":\"player@example.com\",\"password\":\"pass word\"}"));
        }

        [Test]
        public void LoginAsync_WhenSucceeded_RemembersEmailAfterLogOut()
        {
            _transport.NextResponse = new ServerResponse(200, SessionBody);
            Login();

            _session.LogOut();

            Assert.That(_session.LastEmail, Is.EqualTo(Email));
            Assert.That(_session.HasStoredSession, Is.False);
        }

        [Test]
        public void LoginAsync_WhenRejected_KeepsPreviousEmail()
        {
            _store.Email = "before@example.com";
            _transport.NextResponse = new ServerResponse(401, "{}");

            Login();

            Assert.That(_session.LastEmail, Is.EqualTo("before@example.com"));
        }

        [Test]
        public void LoginAsync_WhenStoreCannotSave_StillLogsIn()
        {
            _store.CanSave = false;
            _transport.NextResponse = new ServerResponse(200, SessionBody);

            Assert.That(Login(), Is.EqualTo(AuthFailure.None));
            Assert.That(_session.IsLoggedIn, Is.True);
            Assert.That(_session.HasStoredSession, Is.False);
        }

        [TestCase(0, AuthFailure.ConnectionFailed)]
        [TestCase(400, AuthFailure.Unknown)]
        [TestCase(401, AuthFailure.InvalidCredentials)]
        [TestCase(422, AuthFailure.Unknown)]
        [TestCase(429, AuthFailure.RateLimited)]
        [TestCase(500, AuthFailure.Unknown)]
        [TestCase(502, AuthFailure.ConnectionFailed)]
        [TestCase(503, AuthFailure.ConnectionFailed)]
        [TestCase(504, AuthFailure.ConnectionFailed)]
        public void LoginAsync_WithFailureStatus_ReturnsReasonWithoutRetry(int statusCode, AuthFailure expected)
        {
            _transport.NextResponse = new ServerResponse(statusCode, "{\"detail\":[{\"msg\":\"error\"}]}");

            Assert.That(Login(), Is.EqualTo(expected));
            Assert.That(_session.IsLoggedIn, Is.False);
            Assert.That(_transport.RequestCount, Is.EqualTo(1));
        }

        [TestCase("")]
        [TestCase("<html>")]
        [TestCase("{}")]
        [TestCase("{\"access_token\":\"access-1\"}")]
        [TestCase("[]")]
        public void LoginAsync_WithUnreadableBody_ReturnsUnknown(string body)
        {
            _transport.NextResponse = new ServerResponse(200, body);

            Assert.That(Login(), Is.EqualTo(AuthFailure.Unknown));
            Assert.That(_session.IsLoggedIn, Is.False);
        }

        [Test]
        public void SignUpAsync_WhenRegistered_LogsInWithSameCredentials()
        {
            _transport.Enqueue(new ServerResponse(200, "{\"result\":true}"));
            _transport.Enqueue(new ServerResponse(200, SessionBody));

            SignUpResult result = SignUp();

            Assert.That(result.IsRegistered, Is.True);
            Assert.That(result.Failure, Is.EqualTo(AuthFailure.None));
            Assert.That(_session.IsLoggedIn, Is.True);
            Assert.That(_transport.Paths, Is.EqualTo(new[] { "/auth/register", "/auth/login" }));
            Assert.That(_transport.LastJsonBody, Is.EqualTo("{\"email\":\"player@example.com\",\"password\":\"pass word\"}"));
        }

        [TestCase(400, "{\"detail\":{\"code\":\"email_taken\",\"message\":\"m\"}}", AuthFailure.EmailTaken)]
        [TestCase(400, "{\"detail\":{\"code\":\"email_invalid\",\"message\":\"m\"}}", AuthFailure.EmailRejected)]
        [TestCase(400, "{\"detail\":{\"code\":\"password_weak\",\"message\":\"m\"}}", AuthFailure.PasswordRejected)]
        [TestCase(400, "{\"detail\":{\"code\":\"request_rejected\",\"message\":\"m\"}}", AuthFailure.Unknown)]
        [TestCase(400, "{\"detail\":{\"code\":1}}", AuthFailure.Unknown)]
        [TestCase(400, "{\"detail\":\"text\"}", AuthFailure.Unknown)]
        [TestCase(400, "{\"detail\":[{\"msg\":\"error\"}]}", AuthFailure.Unknown)]
        [TestCase(400, "[]", AuthFailure.Unknown)]
        [TestCase(400, "<html>", AuthFailure.Unknown)]
        [TestCase(400, "", AuthFailure.Unknown)]
        [TestCase(429, "", AuthFailure.RateLimited)]
        [TestCase(503, "", AuthFailure.ConnectionFailed)]
        [TestCase(0, "", AuthFailure.ConnectionFailed)]
        public void SignUpAsync_WhenRejected_ReturnsReasonWithoutLoginOrRetry(int statusCode, string body, AuthFailure expected)
        {
            _transport.NextResponse = new ServerResponse(statusCode, body);

            SignUpResult result = SignUp();

            Assert.That(result.IsRegistered, Is.False);
            Assert.That(result.Failure, Is.EqualTo(expected));
            Assert.That(_transport.Paths, Is.EqualTo(new[] { "/auth/register" }));
        }

        [Test]
        public void SignUpAsync_WhenLoginFails_ReportsRegistered()
        {
            _transport.Enqueue(new ServerResponse(200, "{\"result\":true}"));
            _transport.Enqueue(new ServerResponse(503, string.Empty));

            SignUpResult result = SignUp();

            Assert.That(result.IsRegistered, Is.True);
            Assert.That(result.Failure, Is.EqualTo(AuthFailure.ConnectionFailed));
            Assert.That(_session.IsLoggedIn, Is.False);
        }
    }
}
