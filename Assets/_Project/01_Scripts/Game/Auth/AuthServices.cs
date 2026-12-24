using Hexpanse.Network;
using UnityEngine;

namespace Hexpanse.Game.Auth
{
    /// <summary>
    /// 앱에서 하나뿐인 로그인 세션과 서버 연결을 만들고 씬이 바뀌어도 유지한다 (Auth ADR-001).
    /// </summary>
    public static class AuthServices
    {
        private const string DeployedServerUrl = "https://hexpanse-server.onrender.com";
#if UNITY_EDITOR
        private const string LocalServerUrl = "http://127.0.0.1:8000";
#endif

        private static IServerTransport s_transport;
        private static StartupRetry s_startupRetry;
        private static ServerWakeUp s_wakeUp;
        private static DesignDataLoader s_designDataLoader;
        private static AuthSession s_session;
        private static bool s_hasExpiryNotice;

        private static IServerTransport Transport => s_transport ??= new UnityWebRequestTransport(GetServerUrl());

        public static StartupRetry StartupRetry => s_startupRetry ??= new StartupRetry(new RealtimeClock());
        public static ServerWakeUp WakeUp => s_wakeUp ??= new ServerWakeUp(Transport, StartupRetry);
        public static DesignDataLoader DesignDataLoader => s_designDataLoader ??= new DesignDataLoader(Transport, StartupRetry);
        public static AuthSession Session => s_session ??= new AuthSession(Transport, new PlayerPrefsSessionStore());

        /// <summary>에디터에서 로그인을 생략했는지. 빌드에서는 항상 거짓이다.</summary>
        public static bool IsLoginSkipped
        {
            get
            {
#if UNITY_EDITOR
                return DevAuthOptions.ShouldSkipLogin;
#else
                return false;
#endif
            }
        }

        /// <summary>게임 씬에 들어갈 수 있는지. 로그인 씬과 게임 씬이 같은 조건을 쓴다.</summary>
        public static bool CanEnterGame => IsLoginSkipped || Session.IsLoggedIn;

        /// <summary>아직 보여 주지 않은 만료 안내가 있는지.</summary>
        public static bool HasExpiryNotice => s_hasExpiryNotice;

        /// <summary>다음 로그인 화면에 세션 만료 안내를 남긴다.</summary>
        public static void LeaveExpiryNotice()
        {
            s_hasExpiryNotice = true;
        }

        /// <summary>남아 있는 만료 안내를 꺼낸다. 한 번만 참이다.</summary>
        public static bool TakeExpiryNotice()
        {
            bool hasExpiryNotice = s_hasExpiryNotice;
            s_hasExpiryNotice = false;
            return hasExpiryNotice;
        }

        private static string GetServerUrl()
        {
#if UNITY_EDITOR
            if (DevAuthOptions.ShouldUseLocalServer)
            {
                return LocalServerUrl;
            }
#endif
            return DeployedServerUrl;
        }

        // 도메인을 다시 불러오지 않는 Play 설정에서도 이전 실행의 로그인이 남지 않게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetServices()
        {
            s_transport = null;
            s_startupRetry = null;
            s_wakeUp = null;
            s_designDataLoader = null;
            s_session = null;
            s_hasExpiryNotice = false;
        }
    }
}
