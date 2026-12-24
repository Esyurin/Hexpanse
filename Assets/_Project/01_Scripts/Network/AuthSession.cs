using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;

namespace Hexpanse.Network
{
    /// <summary>
    /// 로그인 세션. 토큰을 소유하고 밖으로 내보내지 않는다 (Auth ADR-002).
    /// </summary>
    public sealed class AuthSession
    {
        private const string RegisterPath = "/auth/register";
        private const string LoginPath = "/auth/login";
        private const string RefreshPath = "/auth/refresh";
        // 잠든 서버가 깨어나는 시간을 포함한다.
        private const int CredentialsTimeoutSeconds = 60;
        private const int RequestTimeoutSeconds = 30;

        private readonly IServerTransport _transport;
        private readonly ISessionStore _store;
        private string _accessToken;
        // 저장이 막힌 브라우저에서도 플레이 중에 갱신할 수 있게 메모리에도 둔다.
        private string _refreshToken;
        // 로그인하거나 세션을 지울 때 올린다. 이전 세대의 요청에 온 응답은 버린다 (EC-007).
        private int _generation;
        private UniTaskCompletionSource<AuthFailure> _refreshInProgress;

        public AuthSession(IServerTransport transport, ISessionStore store)
        {
            _transport = transport;
            _store = store;
        }

        /// <summary>플레이 중에 세션이 끝나 다시 로그인해야 한다. 한 세션에 한 번만 알린다 (Auth EC-009).</summary>
        public event Action Expired;

        public bool IsLoggedIn => _accessToken != null;

        /// <summary>다시 접속했을 때 복원할 세션이 있는지. 유효한지는 서버가 정한다.</summary>
        public bool HasStoredSession => !string.IsNullOrEmpty(_store.LoadRefreshToken());

        /// <summary>이 기기에서 마지막에 로그인한 이메일. 없으면 빈 글자다. 로그아웃해도 남는다 (Auth FR-018).</summary>
        public string LastEmail => _store.LoadEmail();

        private static bool TryReadSession(string body, out SessionResponseDto session)
        {
            session = null;
            try
            {
                session = JsonConvert.DeserializeObject<SessionResponseDto>(body);
            }
            catch (JsonException)
            {
                return false;
            }

            return !string.IsNullOrEmpty(session?.AccessToken) && !string.IsNullOrEmpty(session.RefreshToken);
        }

        private void ApplySession(SessionResponseDto session)
        {
            _accessToken = session.AccessToken;
            _refreshToken = session.RefreshToken;
            _store.SaveRefreshToken(session.RefreshToken);
        }

        private void ClearSession()
        {
            _generation++;
            _accessToken = null;
            _refreshToken = null;
            _refreshInProgress = null;
            _store.ClearRefreshToken();
        }

        private void Expire()
        {
            ClearSession();
            Expired?.Invoke();
        }

        private UniTask<ServerResponse> PostCredentialsAsync(string path, string email, string password, CancellationToken cancellationToken)
        {
            string jsonBody = JsonConvert.SerializeObject(new CredentialsRequestDto { Email = email, Password = password });
            return _transport.PostJsonAsync(path, jsonBody, null, CredentialsTimeoutSeconds, cancellationToken);
        }

        /// <summary>한 번만 요청하고 실패 이유를 돌려준다. 자동으로 다시 보내지 않는다 (Auth EC-002).</summary>
        public async UniTask<AuthFailure> LoginAsync(string email, string password, CancellationToken cancellationToken)
        {
            ServerResponse response = await PostCredentialsAsync(LoginPath, email, password, cancellationToken);
            if (!response.IsSuccess)
            {
                return AuthErrorParser.Parse(response);
            }

            if (!TryReadSession(response.Body, out SessionResponseDto session))
            {
                return AuthFailure.Unknown;
            }

            _generation++;
            ApplySession(session);
            _store.SaveEmail(email);
            return AuthFailure.None;
        }

        /// <summary>가입하고 같은 정보로 로그인한다. 각각 한 번만 요청한다 (Auth FR-004, EC-002).</summary>
        public async UniTask<SignUpResult> SignUpAsync(string email, string password, CancellationToken cancellationToken)
        {
            ServerResponse response = await PostCredentialsAsync(RegisterPath, email, password, cancellationToken);
            if (!response.IsSuccess)
            {
                return new SignUpResult(false, AuthErrorParser.Parse(response));
            }

            AuthFailure loginFailure = await LoginAsync(email, password, cancellationToken);
            return new SignUpResult(true, loginFailure);
        }

        private UniTask<ServerResponse> PostRefreshAsync(string refreshToken, int timeoutSeconds, CancellationToken cancellationToken)
        {
            string jsonBody = JsonConvert.SerializeObject(new RefreshRequestDto { RefreshToken = refreshToken });
            return _transport.PostJsonAsync(RefreshPath, jsonBody, null, timeoutSeconds, cancellationToken);
        }

        // 서버가 거부할 때만 세션을 지우고, 그 밖의 실패에는 남긴다 (Auth FR-010).
        private AuthFailure ApplyRefreshResponse(ServerResponse response, int generation)
        {
            if (generation != _generation)
            {
                return AuthFailure.SessionRejected;
            }

            if (response.IsUnauthorized)
            {
                ClearSession();
                return AuthFailure.SessionRejected;
            }

            if (!response.IsSuccess)
            {
                return AuthErrorParser.Parse(response);
            }

            if (!TryReadSession(response.Body, out SessionResponseDto session))
            {
                return AuthFailure.Unknown;
            }

            ApplySession(session);
            return AuthFailure.None;
        }

        /// <summary>저장된 세션으로 자동 로그인한다. 일시 오류면 재시도 규칙을 따른다 (Auth FR-007, FR-010).</summary>
        public async UniTask<AuthFailure> RestoreAsync(StartupRetry retry, CancellationToken cancellationToken)
        {
            string refreshToken = _store.LoadRefreshToken();
            int generation = _generation;
            ServerResponse response = await retry.SendAsync((timeoutSeconds, token) => PostRefreshAsync(refreshToken, timeoutSeconds, token), cancellationToken);
            return ApplyRefreshResponse(response, generation);
        }

        // 여러 요청이 결과를 함께 쓰므로 요청 하나가 취소돼도 멈추지 않는다.
        private async UniTaskVoid RefreshAsync(UniTaskCompletionSource<AuthFailure> refresh)
        {
            int generation = _generation;
            ServerResponse response = await PostRefreshAsync(_refreshToken, RequestTimeoutSeconds, CancellationToken.None);
            bool isSameSession = generation == _generation;
            AuthFailure failure = ApplyRefreshResponse(response, generation);

            if (_refreshInProgress == refresh)
            {
                _refreshInProgress = null;
            }

            if (isSameSession && failure == AuthFailure.SessionRejected)
            {
                Expired?.Invoke();
            }

            refresh.TrySetResult(failure);
        }

        // 동시에 여러 요청이 401을 받아도 갱신은 한 번만 보낸다 (EC-004).
        private UniTask<AuthFailure> RefreshOnceAsync()
        {
            if (_refreshInProgress != null)
            {
                return _refreshInProgress.Task;
            }

            var refresh = new UniTaskCompletionSource<AuthFailure>();
            _refreshInProgress = refresh;
            RefreshAsync(refresh).Forget();
            return refresh.Task;
        }

        private async UniTask<ServerResponse> SendAuthorizedAsync(Func<string, UniTask<ServerResponse>> sendWithToken, CancellationToken cancellationToken)
        {
            if (!IsLoggedIn)
            {
                return ServerResponse.Unauthorized;
            }

            int generation = _generation;
            string accessToken = _accessToken;
            ServerResponse response = await sendWithToken(accessToken);
            if (generation != _generation)
            {
                return ServerResponse.Unauthorized;
            }

            if (!response.IsUnauthorized)
            {
                return response;
            }

            // 기다리는 동안 다른 요청이 토큰을 바꿨으면 갱신하지 않고 새 토큰을 쓴다.
            if (accessToken == _accessToken)
            {
                AuthFailure refreshFailure = await RefreshOnceAsync().AttachExternalCancellation(cancellationToken);
                if (generation != _generation)
                {
                    return ServerResponse.Unauthorized;
                }

                if (refreshFailure != AuthFailure.None)
                {
                    return ServerResponse.ConnectionFailure;
                }
            }

            accessToken = _accessToken;
            response = await sendWithToken(accessToken);
            if (generation != _generation)
            {
                return ServerResponse.Unauthorized;
            }

            if (response.IsUnauthorized && accessToken == _accessToken)
            {
                Expire();
            }

            return response;
        }

        /// <summary>
        /// 토큰을 담아 요청한다. 토큰이 만료됐으면 갱신하고 한 번 다시 보낸다 (Auth FR-009).
        /// 세션이 끝났으면 401을, 갱신하지 못했으면 연결 실패를 돌려준다.
        /// </summary>
        /// <param name="timeoutSeconds">요청 한 번의 제한 시간. 토큰을 갱신하는 시간은 따로 걸린다.</param>
        public UniTask<ServerResponse> GetAsync(string path, int timeoutSeconds, CancellationToken cancellationToken)
        {
            return SendAuthorizedAsync(token => _transport.GetAsync(path, token, timeoutSeconds, cancellationToken), cancellationToken);
        }

        /// <summary>토큰을 담아 JSON을 보낸다. 토큰과 실패의 처리는 <see cref="GetAsync"/>와 같다.</summary>
        public UniTask<ServerResponse> PostJsonAsync(string path, string jsonBody, CancellationToken cancellationToken)
        {
            return SendAuthorizedAsync(token => _transport.PostJsonAsync(path, jsonBody, token, RequestTimeoutSeconds, cancellationToken), cancellationToken);
        }

        /// <summary>이 기기의 세션만 지운다. 서버의 토큰은 무효화하지 않는다 (Auth FR-011).</summary>
        public void LogOut()
        {
            ClearSession();
        }
    }
}
