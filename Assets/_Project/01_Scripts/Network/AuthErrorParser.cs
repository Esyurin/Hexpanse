using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Hexpanse.Network
{
    /// <summary>
    /// 실패한 응답을 실패 이유로 바꾼다 (Auth Spec 5.2). code의 목록은 서버의 src/core/auth_errors.py와 같다.
    /// </summary>
    public static class AuthErrorParser
    {
        // detail은 문자열이거나 배열일 수도 있다.
        private static bool TryReadCode(string body, out string code)
        {
            code = null;
            try
            {
                if (JToken.Parse(body) is JObject error && error["detail"] is JObject detail && detail["code"] is JValue { Type: JTokenType.String } value)
                {
                    code = (string)value;
                }
            }
            catch (JsonException)
            {
                return false;
            }

            return code != null;
        }

        private static AuthFailure ParseRejection(string body)
        {
            if (!TryReadCode(body, out string code))
            {
                return AuthFailure.Unknown;
            }

            return code switch
            {
                "email_taken" => AuthFailure.EmailTaken,
                "email_invalid" => AuthFailure.EmailRejected,
                "password_weak" => AuthFailure.PasswordRejected,
                _ => AuthFailure.Unknown,
            };
        }

        public static AuthFailure Parse(ServerResponse response)
        {
            if (response.IsTemporaryFailure)
            {
                return AuthFailure.ConnectionFailed;
            }

            return response.StatusCode switch
            {
                400 => ParseRejection(response.Body),
                401 => AuthFailure.InvalidCredentials,
                429 => AuthFailure.RateLimited,
                _ => AuthFailure.Unknown,
            };
        }
    }
}
