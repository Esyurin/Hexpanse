using System.Threading;
using Hexpanse.Network;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class AuthSessionTests
    {
        private const string Email = "player@example.com";
        private const string Password = "pass word";

        private FakeServerTransport _transport;
        private AuthSession _session;

        [SetUp]
        public void SetUp()
        {
            _transport = new FakeServerTransport();
            _session = new AuthSession(_transport);
        }

        private AuthFailure Login()
        {
            return _session.LoginAsync(Email, Password, CancellationToken.None).GetAwaiter().GetResult();
        }

        [Test]
        public void LoginAsync_WithToken_LogsIn()
        {
            _transport.NextResponse = new ServerResponse(200, "{\"email\":\"player@example.com\",\"access_token\":\"access-1\",\"refresh_token\":\"refresh-1\"}");

            Assert.That(_session.IsLoggedIn, Is.False);
            Assert.That(Login(), Is.EqualTo(AuthFailure.None));

            Assert.That(_session.IsLoggedIn, Is.True);
            Assert.That(_transport.RequestCount, Is.EqualTo(1));
            Assert.That(_transport.LastPath, Is.EqualTo("/auth/login"));
            Assert.That(_transport.LastTimeoutSeconds, Is.EqualTo(60));
            Assert.That(_transport.LastJsonBody, Is.EqualTo("{\"email\":\"player@example.com\",\"password\":\"pass word\"}"));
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
        [TestCase("[]")]
        public void LoginAsync_WithUnreadableBody_ReturnsUnknown(string body)
        {
            _transport.NextResponse = new ServerResponse(200, body);

            Assert.That(Login(), Is.EqualTo(AuthFailure.Unknown));
            Assert.That(_session.IsLoggedIn, Is.False);
        }
    }
}
