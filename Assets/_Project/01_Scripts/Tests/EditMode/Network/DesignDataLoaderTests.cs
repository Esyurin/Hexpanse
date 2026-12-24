using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hexpanse.Network;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class DesignDataLoaderTests
    {
        private FakeServerTransport _transport;
        private FakeClock _clock;
        private DesignDataLoader _loader;

        [SetUp]
        public void SetUp()
        {
            _transport = new FakeServerTransport();
            _clock = new FakeClock();
            _loader = new DesignDataLoader(_transport, new StartupRetry(_clock));
        }

        private DesignLoadResult Load()
        {
            return _loader.LoadAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        [Test]
        public void LoadAsync_WithTemporaryFailure_RetriesWithoutToken()
        {
            _transport.Enqueue(new ServerResponse(503, string.Empty));
            _transport.NextResponse = new ServerResponse(200, TestDesignData.ValidBody);

            DesignLoadResult result = Load();

            Assert.That(result.Status, Is.EqualTo(DesignLoadStatus.Loaded));
            Assert.That(result.Data.Map.StartRadius, Is.EqualTo(4));
            Assert.That(result.Error, Is.Null);
            Assert.That(_transport.Paths, Is.EqualTo(new[] { "/tables?schema=4", "/tables?schema=4" }));
            Assert.That(_transport.AccessTokens, Is.All.Null);
        }

        [Test]
        public void LoadAsync_WhenAlwaysUnavailable_GivesUpNearTimeLimit()
        {
            _transport.NextResponse = new ServerResponse(503, string.Empty);
            double start = _clock.NowSeconds;

            Assert.That(Load().Status, Is.EqualTo(DesignLoadStatus.Unavailable));
            Assert.That(_clock.NowSeconds - start, Is.InRange(84d, 90d));
            Assert.That(_transport.LastTimeoutSeconds, Is.EqualTo(3));
        }

        [TestCase(500, "", DesignLoadStatus.Unavailable)]
        [TestCase(404, "", DesignLoadStatus.Unavailable)]
        [TestCase(200, "{\"version\":1,\"tables\":{}}", DesignLoadStatus.Unreadable)]
        public void LoadAsync_WithPermanentFailure_DoesNotRetry(int statusCode, string body, DesignLoadStatus expected)
        {
            _transport.NextResponse = new ServerResponse(statusCode, body);

            DesignLoadResult result = Load();

            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Data, Is.Null);
            Assert.That(string.IsNullOrEmpty(result.Error), Is.EqualTo(expected != DesignLoadStatus.Unreadable));
            Assert.That(_transport.RequestCount, Is.EqualTo(1));
        }

        [Test]
        public void LoadAsync_WhenCanceled_StopsRetrying()
        {
            using var cancellation = new CancellationTokenSource();
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            UniTask<DesignLoadResult> load = _loader.LoadAsync(cancellation.Token);

            cancellation.Cancel();
            heldResponse.TrySetResult(new ServerResponse(503, string.Empty));

            Assert.Catch<OperationCanceledException>(() => load.GetAwaiter().GetResult());
            Assert.That(_transport.RequestCount, Is.EqualTo(1));
        }
    }
}
