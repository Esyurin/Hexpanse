using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hexpanse.Network;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class StartupRetryTests
    {
        private FakeClock _clock;
        private StartupRetry _retry;
        private List<int> _timeouts;

        [SetUp]
        public void SetUp()
        {
            _clock = new FakeClock();
            _retry = new StartupRetry(_clock);
            _timeouts = new List<int>();
        }

        private ServerResponse Send(Func<int, ServerResponse> respond, CancellationToken cancellationToken = default)
        {
            return _retry.SendAsync((timeoutSeconds, _) =>
            {
                _timeouts.Add(timeoutSeconds);
                return UniTask.FromResult(respond(timeoutSeconds));
            }, cancellationToken).GetAwaiter().GetResult();
        }

        [Test]
        public void SendAsync_WithTemporaryFailures_RetriesUntilSuccess()
        {
            var statusCodes = new Queue<int>(new[] { 0, 502, 503, 504, 200 });

            ServerResponse response = Send(_ => new ServerResponse(statusCodes.Dequeue(), string.Empty));

            Assert.That(response.StatusCode, Is.EqualTo(200));
            Assert.That(_timeouts, Has.Count.EqualTo(5));
            Assert.That(_clock.Delays, Is.EqualTo(new[] { 3d, 3d, 3d, 3d }));
        }

        [Test]
        public void SendAsync_WhenAlwaysFailingFast_StopsNearTimeLimit()
        {
            double start = _clock.NowSeconds;

            ServerResponse response = Send(_ => ServerResponse.ConnectionFailure);

            Assert.That(response.IsTemporaryFailure, Is.True);
            Assert.That(_clock.NowSeconds - start, Is.InRange(84d, 90d));
        }

        [Test]
        public void SendAsync_WhenRequestsTimeOut_LimitsLastRequestToRemainingTime()
        {
            double start = _clock.NowSeconds;

            Send(timeoutSeconds =>
            {
                _clock.Advance(timeoutSeconds);
                return ServerResponse.ConnectionFailure;
            });

            Assert.That(_timeouts, Is.EqualTo(new[] { 30, 30, 24 }));
            Assert.That(_clock.NowSeconds - start, Is.EqualTo(90d));
        }

        [Test]
        public void SendAsync_WhenDelayPassesTimeLimit_SendsOnceMoreWithMinimumTimeout()
        {
            _clock.ExtraDelaySeconds = 200d;

            Send(_ => ServerResponse.ConnectionFailure);

            Assert.That(_timeouts, Is.EqualTo(new[] { 30, 1 }));
        }

        [TestCase(400)]
        [TestCase(401)]
        [TestCase(404)]
        [TestCase(429)]
        [TestCase(500)]
        public void SendAsync_WithOtherFailure_DoesNotRetry(int statusCode)
        {
            ServerResponse response = Send(_ => new ServerResponse(statusCode, string.Empty));

            Assert.That(response.StatusCode, Is.EqualTo(statusCode));
            Assert.That(_timeouts, Has.Count.EqualTo(1));
            Assert.That(_clock.Delays, Is.Empty);
        }

        [Test]
        public void SendAsync_WhenCanceled_StopsRetrying()
        {
            using var cancellation = new CancellationTokenSource();

            Assert.Catch<OperationCanceledException>(() => Send(_ =>
            {
                cancellation.Cancel();
                return ServerResponse.ConnectionFailure;
            }, cancellation.Token));
            Assert.That(_timeouts, Has.Count.EqualTo(1));
        }
    }
}
