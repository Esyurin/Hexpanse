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
        // 잠든 서버가 깨어나는 시간을 포함한다.
        private const int CredentialsTimeoutSeconds = 60;

        private readonly IServerTransport _transport;
        private string _accessToken;

        public AuthSession(IServerTransport transport)
        {
            _transport = transport;
        }

        public bool IsLoggedIn => _accessToken != null;

        private static bool TryReadAccessToken(string body, out string accessToken)
        {
            accessToken = null;
            SessionResponseDto session;
            try
            {
                session = JsonConvert.DeserializeObject<SessionResponseDto>(body);
            }
            catch (JsonException)
            {
                return false;
            }

            if (string.IsNullOrEmpty(session?.AccessToken))
            {
                return false;
            }

            accessToken = session.AccessToken;
            return true;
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

            if (!TryReadAccessToken(response.Body, out string accessToken))
            {
                return AuthFailure.Unknown;
            }

            _accessToken = accessToken;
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
    }
}
