using System.Threading;
using Hexpanse.Network;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class ServerWakeUpTests
    {
        private FakeServerTransport _transport;
        private ServerWakeUp _wakeUp;

        [SetUp]
        public void SetUp()
        {
            _transport = new FakeServerTransport();
            _wakeUp = new ServerWakeUp(_transport, new StartupRetry(new FakeClock()));
        }

        private bool WaitUntilAwake()
        {
            return _wakeUp.WaitUntilAwakeAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        [Test]
        public void WaitUntilAwakeAsync_WhenServerRecovers_ReturnsTrue()
        {
            _transport.Enqueue(new ServerResponse(503, string.Empty));
            _transport.Enqueue(new ServerResponse(200, "{\"now\":\"2026-12-22T00:00:00+09:00\"}"));

            Assert.That(WaitUntilAwake(), Is.True);
            Assert.That(_transport.Paths, Is.EqualTo(new[] { "/time", "/time" }));
        }

        [Test]
        public void WaitUntilAwakeAsync_AfterServerResponded_DoesNotRequestAgain()
        {
            _transport.NextResponse = new ServerResponse(200, string.Empty);

            Assert.That(WaitUntilAwake(), Is.True);
            Assert.That(WaitUntilAwake(), Is.True);
            Assert.That(_transport.RequestCount, Is.EqualTo(1));
        }

        [Test]
        public void WaitUntilAwakeAsync_WhenServerErrors_ReturnsFalse()
        {
            _transport.NextResponse = new ServerResponse(500, string.Empty);

            Assert.That(WaitUntilAwake(), Is.False);
            Assert.That(_transport.RequestCount, Is.EqualTo(1));
            Assert.That(WaitUntilAwake(), Is.False);
            Assert.That(_transport.RequestCount, Is.EqualTo(2));
        }
    }
}
