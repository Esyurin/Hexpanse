namespace Hexpanse.Network
{
    public enum CredentialIssue
    {
        None,
        EmailMissing,
        EmailMalformed,
        PasswordMissing,
    }

    /// <summary>
    /// 요청을 보내기 전에 입력을 확인한다. 최종 판정은 서버가 한다 (Auth Spec 5.3).
    /// </summary>
    public static class CredentialRules
    {
        /// <summary>영문, 숫자, 기호와 공백만 허용한다. 비밀번호의 공백은 그대로 보낸다.</summary>
        public static bool IsAllowedCharacter(char character)
        {
            return character is >= ' ' and <= '~';
        }

        public static string NormalizeEmail(string email)
        {
            return email.Trim();
        }

        private static bool IsEmailFormat(string email)
        {
            int atIndex = email.IndexOf('@');
            if (atIndex <= 0 || atIndex != email.LastIndexOf('@') || email.Contains(' '))
            {
                return false;
            }

            string domain = email[(atIndex + 1)..];
            return domain.Contains('.') && !domain.StartsWith('.') && !domain.EndsWith('.');
        }

        /// <param name="email">앞뒤 공백을 뺀 이메일</param>
        public static CredentialIssue CheckLogin(string email, string password)
        {
            if (email.Length == 0)
            {
                return CredentialIssue.EmailMissing;
            }

            if (!IsEmailFormat(email))
            {
                return CredentialIssue.EmailMalformed;
            }

            return password.Length == 0 ? CredentialIssue.PasswordMissing : CredentialIssue.None;
        }
    }
}
