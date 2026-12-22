using Hexpanse.Network;

namespace Hexpanse.Game.Auth
{
    /// <summary>
    /// 인증 화면의 문구. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class AuthMessages
    {
        public const string ShowPassword = "표시";
        public const string HidePassword = "숨김";
        public const string Login = "로그인";
        public const string SignUp = "회원가입";
        public const string Connecting = "서버 연결 중";
        public const string SessionExpired = "다시 로그인해 주세요.";
        public const string RegisteredButNotLoggedIn = "가입은 완료됐습니다. 로그인해 주세요.";

        private const string EmailMalformed = "이메일 형식이 올바르지 않습니다.";
        private const string PasswordTooShort = "비밀번호는 6자 이상이어야 합니다.";

        public static string For(CredentialIssue issue)
        {
            return issue switch
            {
                CredentialIssue.EmailMissing => "이메일을 입력해 주세요.",
                CredentialIssue.EmailMalformed => EmailMalformed,
                CredentialIssue.PasswordMissing => "비밀번호를 입력해 주세요.",
                CredentialIssue.PasswordTooShort => PasswordTooShort,
                _ => string.Empty,
            };
        }

        public static string For(AuthFailure failure)
        {
            return failure switch
            {
                AuthFailure.None => string.Empty,
                AuthFailure.InvalidCredentials => "이메일 또는 비밀번호가 올바르지 않습니다.",
                AuthFailure.EmailTaken => "이미 가입한 이메일입니다.",
                AuthFailure.EmailRejected => EmailMalformed,
                AuthFailure.PasswordRejected => PasswordTooShort,
                AuthFailure.ConnectionFailed => "서버에 연결하지 못했습니다. 다시 시도해 주세요.",
                AuthFailure.RateLimited => "요청이 너무 많습니다. 잠시 뒤 다시 시도해 주세요.",
                _ => "문제가 생겼습니다. 잠시 뒤 다시 시도해 주세요.",
            };
        }
    }
}
