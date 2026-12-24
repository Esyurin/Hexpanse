using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hexpanse.Domain.Achievements;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Domain.Rivals;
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
            return new PlayerSaveData(7, 4, _ownedTiles.ToArray(), _population, 0d, Array.Empty<MaterialAmount>(), 1, Array.Empty<DevelopedTile>(), Array.Empty<PlacedFacility>(), Array.Empty<TileInfluence>(), Array.Empty<RivalTerritory>(), Array.Empty<HexCoord>(), default, Array.Empty<AchievementRecord>(), false, false, false, false);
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
            Assert.That(PlayerDataSerializer.TryRead($"{{\"data\":{_transport.LastJsonBody},\"offline_seconds\":0}}", out PlayerSaveData saved, out _), Is.True);
            Assert.That(saved.Population, Is.EqualTo(population));
            Assert.That(saved.OwnedTiles, Has.Count.EqualTo(tileCount));
        }

        private static bool ResultOf(UniTask<bool> task)
        {
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            return task.GetAwaiter().GetResult();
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

        [Test]
        public void SaveFinal_WithoutChange_SucceedsWithoutRequest()
        {
            Assert.That(ResultOf(_saver.SaveFinalAsync()), Is.True);
            Assert.That(SaveCount, Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SaveFinal_WithChange_SavesOnceWithoutWaiting(bool hasFailedBefore)
        {
            ChangePopulation(1d);
            if (hasFailedBefore)
            {
                _transport.Enqueue(ServerResponse.ConnectionFailure);
                TickAfter(30d);
            }

            int saveCount = SaveCount;
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            UniTask<bool> finalSave = _saver.SaveFinalAsync();
            _saver.Tick();
            AssertLastSaved(1d, 1);

            // 응답을 기다리는 동안 생긴 수입은 다시 저장하지 않는다.
            ChangePopulation(2d);
            _saver.Tick();
            Assert.That(finalSave.Status, Is.EqualTo(UniTaskStatus.Pending));
            heldResponse.TrySetResult(s_ok);

            Assert.That(ResultOf(finalSave), Is.True);
            Assert.That(SaveCount, Is.EqualTo(saveCount + 1));
        }

        [TestCase(200)]
        [TestCase(503)]
        public void SaveFinal_WhenChangedDuringRequest_SavesLatestStateAfterResponse(int statusCode)
        {
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            Expand(1);
            _saver.Tick();
            ChangePopulation(5d);

            UniTask<bool> finalSave = _saver.SaveFinalAsync();
            _saver.Tick();
            Assert.That(SaveCount, Is.EqualTo(1));
            heldResponse.TrySetResult(new ServerResponse(statusCode, string.Empty));
            Assert.That(finalSave.Status, Is.EqualTo(UniTaskStatus.Pending));
            _saver.Tick();

            Assert.That(ResultOf(finalSave), Is.True);
            Assert.That(SaveCount, Is.EqualTo(2));
            AssertLastSaved(5d, 2);
        }

        [Test]
        public void SaveFinal_WhenRequestHoldsLatestState_SucceedsWithoutAnotherRequest()
        {
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            Expand(1);
            _saver.Tick();

            UniTask<bool> finalSave = _saver.SaveFinalAsync();
            heldResponse.TrySetResult(s_ok);
            _saver.Tick();

            Assert.That(ResultOf(finalSave), Is.True);
            Assert.That(SaveCount, Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(400)]
        [TestCase(503)]
        public void SaveFinal_WhenSaveFails_ReturnsFalseAndCanRetryAtOnce(int statusCode)
        {
            ChangePopulation(1d);
            _transport.NextResponse = new ServerResponse(statusCode, string.Empty);
            UniTask<bool> firstSave = _saver.SaveFinalAsync();
            _saver.Tick();
            Assert.That(ResultOf(firstSave), Is.False);

            _transport.NextResponse = s_ok;
            UniTask<bool> secondSave = _saver.SaveFinalAsync();
            _saver.Tick();

            Assert.That(ResultOf(secondSave), Is.True);
            Assert.That(SaveCount, Is.EqualTo(2));
        }

        [Test]
        public void SaveFinal_WhenPreviousRequestTakesTime_FailsAtSharedTimeLimit()
        {
            UniTaskCompletionSource<ServerResponse> heldAutoSave = _transport.HoldNextResponse();
            _transport.HoldNextResponse();
            Expand(1);
            _saver.Tick();
            ChangePopulation(5d);

            UniTask<bool> finalSave = _saver.SaveFinalAsync();
            _clock.Advance(6d);
            heldAutoSave.TrySetResult(s_ok);
            _saver.Tick();
            Assert.That(SaveCount, Is.EqualTo(2));

            TickAfter(3.9d);
            Assert.That(finalSave.Status, Is.EqualTo(UniTaskStatus.Pending));

            TickAfter(0.1d);
            Assert.That(ResultOf(finalSave), Is.False);
        }

        [Test]
        public void SaveFinal_WhenRetriedAfterTimeLimit_IgnoresLateResponseAndSavesLatestState()
        {
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            ChangePopulation(1d);
            UniTask<bool> firstSave = _saver.SaveFinalAsync();
            _saver.Tick();
            TickAfter(10d);
            Assert.That(ResultOf(firstSave), Is.False);

            ChangePopulation(2d);
            UniTask<bool> secondSave = _saver.SaveFinalAsync();
            heldResponse.TrySetResult(s_ok);
            Assert.That(secondSave.Status, Is.EqualTo(UniTaskStatus.Pending));
            _saver.Tick();

            Assert.That(ResultOf(secondSave), Is.True);
            Assert.That(SaveCount, Is.EqualTo(2));
            AssertLastSaved(2d, 1);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SaveFinal_WhenSessionEndsOrStopped_IsCanceledWithoutFailure(bool isSessionRejected)
        {
            UniTaskCompletionSource<ServerResponse> heldResponse = _transport.HoldNextResponse();
            ChangePopulation(1d);
            UniTask<bool> finalSave = _saver.SaveFinalAsync();
            _saver.Tick();

            if (isSessionRejected)
            {
                _transport.NextResponse = ServerResponse.Unauthorized;
                heldResponse.TrySetResult(ServerResponse.Unauthorized);
            }
            else
            {
                _saver.Stop();
                heldResponse.TrySetResult(s_ok);
            }

            TickAfter(20d);
            Assert.That(finalSave.Status, Is.EqualTo(UniTaskStatus.Canceled));
            Assert.That(_failureStates, Is.Empty);
        }

        [Test]
        public void ResetProgressAsync_WhenSucceeded_StopsSaving()
        {
            ChangePopulation(5d);
            UniTask<bool> reset = _saver.ResetProgressAsync();

            _saver.Tick();
            ChangePopulation(6d);
            TickAfter(60d);

            Assert.That(reset.GetAwaiter().GetResult(), Is.True);
            Assert.That(_transport.LastPath, Is.EqualTo("/player/reset"));
            Assert.That(SaveCount, Is.Zero);
        }

        [Test]
        public void ResetProgressAsync_WhileSaving_WaitsAndBlocksNewSaves()
        {
            UniTaskCompletionSource<ServerResponse> heldSave = _transport.HoldNextResponse();
            Expand(1);
            _saver.Tick();
            UniTaskCompletionSource<ServerResponse> heldReset = _transport.HoldNextResponse();
            UniTask<bool> reset = _saver.ResetProgressAsync();

            TickAfter(60d);
            Assert.That(_transport.LastPath, Is.EqualTo(PlayerPath));

            heldSave.TrySetResult(s_ok);
            Expand(2);
            _saver.Tick();
            TickAfter(60d);
            Assert.That(_transport.LastPath, Is.EqualTo("/player/reset"));
            Assert.That(_transport.Paths.Count(path => path == "/player/reset"), Is.EqualTo(1));
            Assert.That(SaveCount, Is.EqualTo(1));

            heldReset.TrySetResult(s_ok);
            Assert.That(reset.GetAwaiter().GetResult(), Is.True);
        }

        [Test]
        public void ResetProgressAsync_WhenFailed_ResumesSavingAndCanRetry()
        {
            _transport.Enqueue(new ServerResponse(503, string.Empty));
            UniTask<bool> failed = _saver.ResetProgressAsync();
            _saver.Tick();
            Assert.That(failed.GetAwaiter().GetResult(), Is.False);

            Expand(1);
            _saver.Tick();
            Assert.That(SaveCount, Is.EqualTo(1));

            UniTask<bool> retried = _saver.ResetProgressAsync();
            _saver.Tick();
            Assert.That(retried.GetAwaiter().GetResult(), Is.True);
        }

        [Test]
        public void ResetProgressAsync_WhenStopped_IsCanceled()
        {
            _transport.HoldNextResponse();
            UniTask<bool> reset = _saver.ResetProgressAsync();
            _saver.Tick();

            _saver.Stop();

            Assert.That(reset.Status, Is.EqualTo(UniTaskStatus.Canceled));
        }
    }
}
