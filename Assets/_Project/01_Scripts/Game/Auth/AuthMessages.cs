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
        public const string Connecting = "서버 연결 중";

        public static string For(CredentialIssue issue)
        {
            return issue switch
            {
                CredentialIssue.EmailMissing => "이메일을 입력해 주세요.",
                CredentialIssue.EmailMalformed => "이메일 형식이 올바르지 않습니다.",
                CredentialIssue.PasswordMissing => "비밀번호를 입력해 주세요.",
                _ => string.Empty,
            };
        }

        public static string For(AuthFailure failure)
        {
            return failure switch
            {
                AuthFailure.None => string.Empty,
                AuthFailure.InvalidCredentials => "이메일 또는 비밀번호가 올바르지 않습니다.",
                AuthFailure.ConnectionFailed => "서버에 연결하지 못했습니다. 다시 시도해 주세요.",
                AuthFailure.RateLimited => "요청이 너무 많습니다. 잠시 뒤 다시 시도해 주세요.",
                _ => "문제가 생겼습니다. 잠시 뒤 다시 시도해 주세요.",
            };
        }
    }
}
