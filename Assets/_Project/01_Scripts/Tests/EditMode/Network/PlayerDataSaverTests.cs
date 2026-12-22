using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hexpanse.Domain.Map;
using Hexpanse.Network;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class PlayerDataSaverTests
    {
        private const string PlayerPath = "/player";

        private static readonly ServerResponse s_ok = new(200, "{\"result\":true}");

        private FakeServerTransport _transport;
        private AuthSession _session;
        private FakeClock _clock;
        private List<HexCoord> _ownedTiles;
        private double _population;
        private PlayerDataSaver _saver;
        private List<bool> _failureStates;

        private int SaveCount => _transport.Paths.Count(path => path == PlayerPath);

        [SetUp]
        public void SetUp()
        {
            _transport = new FakeServerTransport();
            _session = new AuthSession(_transport, new FakeSessionStore());
            LogIn(1);
            _transport.NextResponse = s_ok;
            _clock = new FakeClock();
            _ownedTiles = new List<HexCoord> { HexCoord.Zero };
            _population = 0d;
            _saver = new PlayerDataSaver(_session, _clock, CaptureState);
            _failureStates = new List<bool>();
            _saver.FailureChanged += () => _failureStates.Add(_saver.HasFailed);
        }

        private PlayerSaveData CaptureState()
        {
            return new PlayerSaveData(7, 4, _ownedTiles.ToArray(), _population, 0d);
        }

        private void LogIn(int number)
        {
            _transport.Enqueue(new ServerResponse(200, $"{{\"access_token\":\"access-{number}\",\"refresh_token\":\"refresh-{number}\"}}"));
            _session.LoginAsync("player@example.com", "password", CancellationToken.None).GetAwaiter().GetResult();
        }

        private void ChangePopulation(double population)
        {
            _population = population;
            _saver.MarkChanged();
        }

        private void Expand(int q)
        {
            _ownedTiles.Add(new HexCoord(q, 0));
            _saver.RequestImmediateSave();
        }

        private void TickAfter(double seconds)
        {
            _clock.Advance(seconds);
            _saver.Tick();
        }

        private void AssertLastSaved(double population, int tileCount)
        {
            Assert.That(PlayerDataSerializer.TryRead($"{{\"data\":{_transport.LastJsonBody}}}", out PlayerSaveData saved), Is.True);
            Assert.That(saved.Population, Is.EqualTo(population));
            Assert.That(saved.OwnedTiles, Has.Count.EqualTo(tileCount));
        }

        [Test]
        public void Tick_WithChange_SavesOnceAfterInterval()
        {
            ChangePopulation(3d);

            TickAfter(29d);
            Assert.That(SaveCount, Is.Zero);

            TickAfter(1d);
            Assert.That(SaveCount, Is.EqualTo(1));
            AssertLastSaved(3d, 1);

            TickAfter(100d);
            Assert.That(SaveCount, Is.EqualTo(1));
        }

        [Test]
        public void Tick_WithoutChange_DoesNotSave()
        {
            TickAfter(100d);

            Assert.That(SaveCount, Is.Zero);
        }

        [Test]
        public void Tick_AfterSave_WaitsForIntervalAgain()
        {
            ChangePopulation(1d);
            TickAfter(30d);
            ChangePopulation(2d);

            TickAfter(29d);
            Assert.That(SaveCount, Is.EqualTo(1));

            TickAfter(1d);
            Assert.That(SaveCount, Is.EqualTo(2));
        }

        [Test]
        public void Tick_AfterExpansion_SavesWithoutWaiting()
        {
            Expand(1);

            _saver.Tick();

            Assert.That(SaveCount, Is.EqualTo(1));
            AssertLastSaved(0d, 2);
        }

        [Test]
        public void Tick_WhenExpandedDuringRequest_SavesLatestStateOnceAfterResponse()
        {
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            Expand(1);
            _saver.Tick();
            Expand(2);
            _saver.Tick();
            Expand(3);
            TickAfter(40d);
            Assert.That(SaveCount, Is.EqualTo(1));

            heldResponse.TrySetResult(s_ok);
            _saver.Tick();
            _saver.Tick();

            Assert.That(SaveCount, Is.EqualTo(2));
            AssertLastSaved(0d, 4);
        }

        [Test]
        public void Tick_WhenOnlyAmountChangedDuringRequest_WaitsForInterval()
        {
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            Expand(1);
            _saver.Tick();
            ChangePopulation(5d);
            _clock.Advance(4d);
            heldResponse.TrySetResult(s_ok);

            TickAfter(25d);
            Assert.That(SaveCount, Is.EqualTo(1));

            TickAfter(1d);
            Assert.That(SaveCount, Is.EqualTo(2));
            AssertLastSaved(5d, 2);
        }

        [TestCase(0)]
        [TestCase(400)]
        [TestCase(500)]
        [TestCase(503)]
        public void Tick_WhenSaveFails_RetriesLatestStateAfterRetryInterval(int statusCode)
        {
            _transport.NextResponse = new ServerResponse(statusCode, string.Empty);
            Expand(1);
            _saver.Tick();
            Assert.That(_failureStates, Is.EqualTo(new[] { true }));

            Expand(2);
            ChangePopulation(9d);
            TickAfter(9d);
            Assert.That(SaveCount, Is.EqualTo(1));

            TickAfter(1d);
            Assert.That(SaveCount, Is.EqualTo(2));
            Assert.That(_failureStates, Is.EqualTo(new[] { true }));

            _transport.NextResponse = s_ok;
            TickAfter(10d);
            Assert.That(SaveCount, Is.EqualTo(3));
            AssertLastSaved(9d, 3);
            Assert.That(_failureStates, Is.EqualTo(new[] { true, false }));

            TickAfter(100d);
            Assert.That(SaveCount, Is.EqualTo(3));
        }

        [Test]
        public void Tick_WhenExpandedDuringFailingRequest_WaitsForRetryInterval()
        {
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            Expand(1);
            _saver.Tick();
            Expand(2);
            heldResponse.TrySetResult(ServerResponse.ConnectionFailure);

            TickAfter(9d);
            Assert.That(SaveCount, Is.EqualTo(1));

            TickAfter(1d);
            Assert.That(SaveCount, Is.EqualTo(2));
            AssertLastSaved(0d, 3);
        }

        [Test]
        public void Tick_WhenSaveFailsWithoutFurtherChange_StillRetries()
        {
            _transport.NextResponse = ServerResponse.ConnectionFailure;
            ChangePopulation(1d);
            TickAfter(30d);

            TickAfter(10d);

            Assert.That(SaveCount, Is.EqualTo(2));
        }

        [Test]
        public void Tick_WhenSessionRejected_StopsWithoutFailure()
        {
            _transport.NextResponse = ServerResponse.Unauthorized;
            Expand(1);
            _saver.Tick();
            int saveCount = SaveCount;

            Expand(2);
            TickAfter(100d);

            Assert.That(SaveCount, Is.EqualTo(saveCount));
            Assert.That(_failureStates, Is.Empty);
        }

        [Test]
        public void Tick_AfterLongPause_SavesOnce()
        {
            ChangePopulation(1d);

            TickAfter(300d);
            _saver.Tick();
            _saver.Tick();

            Assert.That(SaveCount, Is.EqualTo(1));
        }

        [TestCase(200)]
        [TestCase(503)]
        public void Stop_DuringRequest_IgnoresLateResponse(int statusCode)
        {
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            Expand(1);
            _saver.Tick();

            _saver.Stop();
            heldResponse.TrySetResult(new ServerResponse(statusCode, string.Empty));
            Expand(2);
            TickAfter(100d);

            Assert.That(SaveCount, Is.EqualTo(1));
            Assert.That(_failureStates, Is.Empty);
        }

        [TestCase(200)]
        [TestCase(503)]
        public void Tick_WhenAccountChangedDuringRequest_StopsWithoutFailure(int statusCode)
        {
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            Expand(1);
            _saver.Tick();

            _session.LogOut();
            LogIn(2);
            heldResponse.TrySetResult(new ServerResponse(statusCode, string.Empty));
            Expand(2);
            TickAfter(100d);

            Assert.That(SaveCount, Is.EqualTo(1));
            Assert.That(_failureStates, Is.Empty);
        }
    }
}
