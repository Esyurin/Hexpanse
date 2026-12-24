using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Hexpanse.Network
{
    /// <summary>
    /// 언제 저장하고 언제 다시 시도할지 정한다. 요청은 한 번에 하나만 보낸다 (PlayerData ADR-002, Spec 5.3).
    /// </summary>
    public sealed class PlayerDataSaver
    {
        private const string PlayerPath = "/player";
        private const string ResetPath = "/player/reset";
        private const double SaveIntervalSeconds = 30d;
        private const double RetryIntervalSeconds = 10d;
        private const double FinalSaveTimeLimitSeconds = 10d;

        private readonly AuthSession _session;
        private readonly IClock _clock;
        private readonly Func<PlayerSaveData> _captureState;
        private readonly CancellationTokenSource _stopSource = new();
        private bool _hasUnsavedChanges;
        private bool _shouldSaveImmediately;
        private bool _isSaving;
        private double _nextSaveSeconds;
        // 기다리는 마지막 저장이 있을 때만 값이 있다.
        private UniTaskCompletionSource<bool> _finalSave;
        private double _finalSaveDeadlineSeconds;
        // 처음부터 다시 시작하는 요청이 끝나지 않았을 때만 값이 있다.
        private UniTaskCompletionSource<bool> _reset;
        private bool _isResetSent;

        /// <param name="captureState">요청을 보내는 순간의 게임 상태를 담는 함수</param>
        public PlayerDataSaver(AuthSession session, IClock clock, Func<PlayerSaveData> captureState)
        {
            _session = session;
            _clock = clock;
            _captureState = captureState;
            _nextSaveSeconds = clock.NowSeconds + SaveIntervalSeconds;
        }

        /// <summary>저장에 실패한 상태가 되거나 풀렸음을 알린다.</summary>
        public event Action FailureChanged;

        public bool HasFailed { get; private set; }

        public void MarkChanged()
        {
            _hasUnsavedChanges = true;
        }

        /// <summary>30초를 기다리지 않고 저장하게 한다. 실패한 뒤라면 다음 재시도에 함께 저장한다.</summary>
        public void RequestImmediateSave()
        {
            _hasUnsavedChanges = true;
            _shouldSaveImmediately = true;
        }

        /// <summary>진행 중인 요청을 취소하고 더 저장하지 않는다.</summary>
        public void Stop()
        {
            _stopSource.Cancel();
            _finalSave?.TrySetCanceled();
            _reset?.TrySetCanceled();
        }

        private void CompleteFinalSave(bool isSaved)
        {
            // 결과를 받은 쪽이 바로 다시 요청할 수 있으므로 먼저 비운다.
            UniTaskCompletionSource<bool> finalSave = _finalSave;
            _finalSave = null;
            finalSave.TrySetResult(isSaved);
        }

        private void SetFailed(bool hasFailed)
        {
            if (HasFailed == hasFailed)
            {
                return;
            }

            HasFailed = hasFailed;
            FailureChanged?.Invoke();
        }

        private void ApplyResponse(ServerResponse response, double capturedAtSeconds)
        {
            if (response.IsUnauthorized)
            {
                // 세션이 끝났다. 로그인 화면으로 보내는 일은 세션 만료 처리가 한다.
                Stop();
                return;
            }

            if (response.IsSuccess)
            {
                _nextSaveSeconds = capturedAtSeconds + SaveIntervalSeconds;
                SetFailed(false);
                return;
            }

            _hasUnsavedChanges = true;
            _nextSaveSeconds = _clock.NowSeconds + RetryIntervalSeconds;
            SetFailed(true);
        }

        private async UniTaskVoid SaveAsync()
        {
            _isSaving = true;
            double capturedAtSeconds = _clock.NowSeconds;
            string jsonBody = PlayerDataSerializer.Write(_captureState());
            _hasUnsavedChanges = false;
            _shouldSaveImmediately = false;
            UniTaskCompletionSource<bool> requestedFinalSave = _finalSave;

            ServerResponse response = await _session.PostJsonAsync(PlayerPath, jsonBody, _stopSource.Token);
            _isSaving = false;
            if (_stopSource.IsCancellationRequested)
            {
                return;
            }

            ApplyResponse(response, capturedAtSeconds);

            // 앞서 보낸 자동 저장이나 시간이 지난 마지막 저장의 응답으로 지금 기다리는 것을 끝내지 않는다.
            if (requestedFinalSave != null && requestedFinalSave == _finalSave)
            {
                CompleteFinalSave(response.IsSuccess);
            }
        }

        private async UniTaskVoid SendResetAsync()
        {
            _isResetSent = true;
            ServerResponse response = await _session.PostJsonAsync(ResetPath, "{}", _stopSource.Token);
            if (_stopSource.IsCancellationRequested)
            {
                return;
            }

            if (response.IsUnauthorized)
            {
                Stop();
                return;
            }

            UniTaskCompletionSource<bool> reset = _reset;
            _reset = null;
            _isResetSent = false;
            if (response.IsSuccess)
            {
                // 지금의 진행을 다시 저장하면 초기화한 데이터를 덮어쓴다.
                Stop();
            }

            reset.TrySetResult(response.IsSuccess);
        }

        /// <summary>
        /// 서버의 진행을 지우고 처음 상태로 되돌린다. 진행 중인 저장이 끝난 뒤에 보내고, 그동안 새로 저장하지 않는다.
        /// 성공하면 더 저장하지 않으며, 실패하면 저장을 이어 가고 false를 돌려준다. 세션이 끝나거나 멈추면 취소된다.
        /// </summary>
        public UniTask<bool> ResetProgressAsync()
        {
            _reset = new UniTaskCompletionSource<bool>();
            return _reset.Task;
        }

        /// <summary>
        /// 로그아웃하기 전에 최신 상태를 저장한다. 진행 중인 요청을 기다리는 시간까지 합쳐 10초 안에 저장하지 못하면
        /// false를 돌려준다 (PlayerData FR-008). 세션이 끝나거나 멈추면 취소된다.
        /// </summary>
        public UniTask<bool> SaveFinalAsync()
        {
            if (!_hasUnsavedChanges && !_isSaving)
            {
                return UniTask.FromResult(true);
            }

            _finalSave = new UniTaskCompletionSource<bool>();
            _finalSaveDeadlineSeconds = _clock.NowSeconds + FinalSaveTimeLimitSeconds;
            return _finalSave.Task;
        }

        /// <summary>지금 저장할 때인지 판단한다. 매 프레임 부른다.</summary>
        public void Tick()
        {
            if (_stopSource.IsCancellationRequested)
            {
                return;
            }

            if (_finalSave != null && _clock.NowSeconds >= _finalSaveDeadlineSeconds)
            {
                CompleteFinalSave(false);
            }

            if (_isSaving)
            {
                return;
            }

            if (_reset != null)
            {
                if (!_isResetSent)
                {
                    SendResetAsync().Forget();
                }

                return;
            }

            if (!_hasUnsavedChanges)
            {
                if (_finalSave != null)
                {
                    CompleteFinalSave(true);
                }

                return;
            }

            bool canSkipWait = _finalSave != null || (_shouldSaveImmediately && !HasFailed);
            if (canSkipWait || _clock.NowSeconds >= _nextSaveSeconds)
            {
                SaveAsync().Forget();
            }
        }
    }
}
