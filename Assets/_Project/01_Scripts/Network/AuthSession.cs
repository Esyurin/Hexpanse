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

        private readonly IServerTransport _transport;
        private readonly ISessionStore _store;
        private string _accessToken;
        // 세션이 바뀔 때마다 올린다. 이전 세대의 요청에 온 응답은 버린다 (EC-007).
        private int _generation;

        public AuthSession(IServerTransport transport, ISessionStore store)
        {
            _transport = transport;
            _store = store;
        }

        public bool IsLoggedIn => _accessToken != null;

        /// <summary>다시 접속했을 때 복원할 세션이 있는지. 유효한지는 서버가 정한다.</summary>
        public bool HasStoredSession => !string.IsNullOrEmpty(_store.LoadRefreshToken());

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
            _generation++;
            _accessToken = session.AccessToken;
            _store.SaveRefreshToken(session.RefreshToken);
        }

        private void ClearSession()
        {
            _generation++;
            _accessToken = null;
            _store.Clear();
        }

        private UniTask<ServerResponse> PostCredentialsAsync(string path, string email, string password, CancellationToken cancellationToken)
        {
            string jsonBody = JsonConvert.SerializeObject(new CredentialsRequestDto { Email = email, Password = password });
            return _transport.PostJsonAsync(path, jsonBody, CredentialsTimeoutSeconds, cancellationToken);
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

            ApplySession(session);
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

        /// <summary>
        /// 저장된 세션으로 자동 로그인한다. 서버가 거부할 때만 세션을 지우고, 그 밖의 실패에는 남긴다 (Auth FR-007, FR-010).
        /// </summary>
        public async UniTask<AuthFailure> RestoreAsync(StartupRetry retry, CancellationToken cancellationToken)
        {
            string jsonBody = JsonConvert.SerializeObject(new RefreshRequestDto { RefreshToken = _store.LoadRefreshToken() });
            int generation = _generation;
            ServerResponse response = await retry.SendAsync((timeoutSeconds, token) => _transport.PostJsonAsync(RefreshPath, jsonBody, timeoutSeconds, token), cancellationToken);

            if (generation != _generation)
            {
                return AuthFailure.SessionRejected;
            }

            if (response.StatusCode == 401)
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

        /// <summary>이 기기의 세션만 지운다. 서버의 토큰은 무효화하지 않는다 (Auth FR-011).</summary>
        public void LogOut()
        {
            ClearSession();
        }
    }
}
