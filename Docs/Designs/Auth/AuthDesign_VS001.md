# Auth Design — VS-001 로그인해서 게임 시작하기

Level 2

공유 구조는 개요 문서 `AuthDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

기존 계정으로 로그인해야 게임이 시작된다.

- 요구사항: FR-003(로그인 화면), FR-005, FR-006(로그인), FR-014(로그인), FR-015, FR-016, FR-017 / EC-001, EC-002(로그인), EC-010 / NFR-001, NFR-002
- 완료 조건: AC-005, AC-006(틀린 비밀번호), AC-013(로그인), AC-014(로그인), AC-019, AC-020, AC-021(에디터), AC-024
- 시작 조건: 로그인 씬이나 게임 씬에서 Play 시작
- 정상 동작: 이메일과 비밀번호를 넣고 제출하면 "서버 연결 중"이 보이고, 성공하면 지도가 열린다.
- 제외: 회원가입(VS-002), 서버 깨우기와 재시도(VS-003), 세션 저장·로그아웃·Web 빌드 확인(VS-004), 토큰 갱신(VS-005)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실은 개요 2장에 더해 다음과 같다.

- `TMP_InputField`는 Enter를 누르면 제출 이벤트(`onSubmit`)를 보낸다. 선택된 칸은 `EventSystem`의 Submit으로도 같은 이벤트를 보낼 수 있어, 한 번 누를 때 두 번 올 수 있다.
- `TMP_InputField`의 입력 검사 함수는 입력 종류(content type)를 바꿔도 유지된다. 입력 종류를 바꿔도 값은 그대로다.
- UniTask로 기다린 `UnityWebRequest`는 연결 실패와 4xx·5xx 모두 `UnityWebRequestException`을 던진다.
- `NotoSansKR-Bold SDF`는 1024×1024, 글자 크기 90, 여백 9, Static이며 57자를 담고 있다. 4.2의 175자를 메모리에서 담아 보니 1024×1024에는 35자가 빠졌고 1024×2048에는 모두 들어갔다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Network/AuthSession.cs`](../../../Assets/_Project/01_Scripts/Network/AuthSession.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/AuthFailure.cs`](../../../Assets/_Project/01_Scripts/Network/AuthFailure.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/AuthErrorParser.cs`](../../../Assets/_Project/01_Scripts/Network/AuthErrorParser.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/AuthDtos.cs`](../../../Assets/_Project/01_Scripts/Network/AuthDtos.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/CredentialRules.cs`](../../../Assets/_Project/01_Scripts/Network/CredentialRules.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/IServerTransport.cs`](../../../Assets/_Project/01_Scripts/Network/IServerTransport.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/ServerResponse.cs`](../../../Assets/_Project/01_Scripts/Network/ServerResponse.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/UnityWebRequestTransport.cs`](../../../Assets/_Project/01_Scripts/Network/UnityWebRequestTransport.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Auth/DevAuthOptions.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/DevAuthOptions.cs) | 생성(에디터 전용) |
| [`Assets/_Project/01_Scripts/Game/Auth/SceneNames.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/SceneNames.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Auth/AuthMessages.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/AuthMessages.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Auth/LoginScreen.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/LoginScreen.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeServerTransport.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeServerTransport.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/CredentialRulesTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/CredentialRulesTests.cs) | 생성 |
| `Assets/_Project/01_Scripts/Tests/EditMode/Hexpanse.Tests.EditMode.asmdef` | 수정(참조 추가) |
| `Packages/manifest.json`, `Packages/packages-lock.json` | 수정(Newtonsoft 3.2.2) |
| `Assets/_Project/ThirdParty/NotoSansKR/NotoSansKR-Bold SDF.asset` | 수정(크기, 글자) |
| `Assets/_Project/00_Scenes/LoginScene.unity` | 생성 |
| `ProjectSettings/EditorBuildSettings.asset` | 수정(씬 순서) |

`SampleScene`과 도메인 코드는 바꾸지 않는다.

기존 작업에 주는 영향: `SampleScene`을 바로 Play하면 로그인 씬으로 이동한다. 이전처럼 지도부터 시작하려면 에디터 메뉴에서 로그인 생략을 켠다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant L as LoginScreen
    participant A as AuthServices
    participant S as AuthSession
    participant T as IServerTransport
    participant B as MapBootstrap
    L->>A: 게임에 들어갈 수 있는가
    Note over L: 아니면 입력을 받는다
    L->>L: 제출, 입력 확인
    L->>S: 로그인
    S->>T: POST /auth/login
    T-->>S: 상태 코드, 본문
    S-->>L: 실패 이유 또는 성공
    L->>B: 게임 씬 열기
    B->>A: 게임에 들어갈 수 있는가
    Note over B: 맞으면 기존 순서로 시작한다
```

흐름은 여섯 구간이며 4장의 단계와 하나씩 대응한다.

1. **진입 판단** — 로그인했거나 에디터에서 생략을 켰으면 게임에 들어갈 수 있다.
2. **입력** — 로그인 화면이 허용한 문자를 받고, 비밀번호 표시와 칸 이동을 처리한다.
3. **제출과 입력 확인** — 틀린 입력은 요청하지 않고 이유를 보여 준다.
4. **요청과 해석** — 세션이 로그인을 요청하고 응답을 성공이나 실패 이유로 바꾼다.
5. **결과 반영** — 화면을 잠그고 기다린 뒤, 성공하면 게임 씬을 열고 실패하면 잠금을 풀어 안내한다.
6. **게임 씬 진입 확인** — 들어갈 수 없으면 도메인을 만들지 않고 로그인 씬으로 보낸다.

책임과 의존성:

- 로그인 화면과 게임 씬은 같은 진입 조건을 쓴다. 조건이 하나라서 두 씬이 서로를 계속 여는 일이 없다.
- 로그인 실패는 정상 결과이므로 예외가 아닌 값으로 돌려준다. 화면이 닫혀 취소된 경우만 취소 예외로 끝난다.
- 이 슬라이스의 로그인 실패는 상태 코드만으로 구분된다. 응답의 `code`는 서버가 보내기 시작하는 VS-002에서 읽는다. 실패 본문을 읽지 않으므로 지금의 문자열 `detail`이나 422의 배열에서도 오류가 나지 않는다.
- 생략 옵션과 로컬 서버 옵션은 에디터 메뉴로 바꾸고 `EditorPrefs`에 저장한다. 코드 전체가 에디터에서만 컴파일되어 빌드에 들어가지 않는다(FR-017).

## 4. 단계별 구현 가이드

### 4.1 진입 판단 (흐름 1)

#### `AuthSession` 생성

```csharp
namespace Hexpanse.Network
{
    public sealed class AuthSession
    {
        private string _accessToken;

        public bool IsLoggedIn { get; }
    }
}
```

`IsLoggedIn`은 토큰이 있으면 참인 계산 프로퍼티다. 토큰은 4.4에서 채운다.

#### `SceneNames` 생성

```csharp
namespace Hexpanse.Game.Auth
{
    public static class SceneNames
    {
        public const string Login = "LoginScene";
        public const string Game = "SampleScene";
    }
}
```

#### `DevAuthOptions` 생성

파일 전체를 `#if UNITY_EDITOR`로 감싼다.

```csharp
namespace Hexpanse.Game.Auth
{
    public static class DevAuthOptions
    {
        private const string SkipLoginMenuPath = "Hexpanse/로그인 생략";
        private const string SkipLoginPrefsKey = "Hexpanse.SkipLogin";

        public static bool ShouldSkipLogin { get; }

        [MenuItem(SkipLoginMenuPath)] private static void ToggleSkipLogin();
        [MenuItem(SkipLoginMenuPath, true)] private static bool ValidateSkipLogin();
    }
}
```

- `ShouldSkipLogin`: 에디터 설정에 저장된 값을 돌려준다. 저장한 적이 없으면 거짓이다.
- `ToggleSkipLogin`: 저장된 값을 반대로 바꿔 저장한다.
- `ValidateSkipLogin`: 메뉴의 체크 표시를 저장된 값에 맞추고 참을 돌려준다. 메뉴는 항상 쓸 수 있다.

#### `AuthServices` 생성

```csharp
namespace Hexpanse.Game.Auth
{
    public static class AuthServices
    {
        private static AuthSession s_session;

        public static AuthSession Session { get; }
        public static bool CanEnterGame { get; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetSession();
    }
}
```

- `Session`: 세션이 없으면 만들어 보관하고 돌려준다. 이후에는 같은 세션을 돌려준다.
- `CanEnterGame`: 에디터에서 로그인 생략이 켜져 있으면 참이다. 아니면 세션의 로그인 여부를 돌려준다. 생략 확인은 `#if UNITY_EDITOR`로 감싼다.
- `ResetSession`: 보관한 세션을 비운다. 도메인을 다시 불러오지 않는 Play 설정으로 바꿔도 이전 실행의 로그인이 남지 않게 하기 위해서다.

### 4.2 입력 (흐름 2)

#### `CredentialRules` 생성

```csharp
namespace Hexpanse.Network
{
    public static class CredentialRules
    {
        public static bool IsAllowedCharacter(char character);
    }
}
```

`IsAllowedCharacter`: 공백(U+0020)부터 물결표(U+007E)까지의 문자면 참이다. 비밀번호의 공백을 그대로 보내야 하므로 공백도 허용한다(Spec 5.3).

#### `AuthMessages` 생성

```csharp
namespace Hexpanse.Game.Auth
{
    public static class AuthMessages
    {
        public const string ShowPassword = "표시";
        public const string HidePassword = "숨김";
    }
}
```

문구를 바꾸면 정적 폰트에도 글자를 추가해야 한다는 주석을 단다(Economy ADR-003).

#### `LoginScreen` 생성

```csharp
namespace Hexpanse.Game.Auth
{
    public sealed class LoginScreen : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _formGroup;
        [SerializeField] private TMP_InputField _emailInput;
        [SerializeField] private TMP_InputField _passwordInput;
        [SerializeField] private Button _passwordVisibilityButton;
        [SerializeField] private TMP_Text _passwordVisibilityLabel;
        [SerializeField] private Button _loginButton;
        [SerializeField] private TMP_Text _messageText;

        private static char FilterCharacter(string text, int characterIndex, char addedCharacter);
        private void TogglePasswordVisibility();
        private void Start();
        private void Update();
    }
}
```

`FilterCharacter`:

1. 허용한 문자면 그대로 돌려준다(`CredentialRules.IsAllowedCharacter`).
2. 아니면 빈 문자를 돌려줘 입력을 버린다.

`TogglePasswordVisibility`:

1. 지금 가려져 있으면 일반 입력으로, 아니면 비밀번호 입력으로 바꾼다.
2. 버튼 글자를 다음에 할 동작(숨김 또는 표시)으로 바꾼다.
3. 입력 칸의 글자를 다시 그린다. 값은 바꾸지 않는다.

`Start`:

1. 게임에 들어갈 수 있으면 게임 씬을 열고 종료한다.
2. 두 입력 칸에 문자 검사를 연결한다(`FilterCharacter`).
3. 비밀번호 표시 버튼에 표시 전환을 연결한다(`TogglePasswordVisibility`).
4. 안내를 비우고 이메일 칸에 포커스를 둔다.

버튼과 입력 칸은 이 컴포넌트와 같은 씬에서 함께 파괴되므로 구독을 따로 해제하지 않는다.

`Update`:

1. 키보드가 없거나 이번 프레임에 Tab을 누르지 않았으면 종료한다.
2. 이메일 칸에 포커스가 있으면 비밀번호 칸으로 옮긴다.
3. 아니고 비밀번호 칸에 포커스가 있으면 이메일 칸으로 옮긴다.

#### 폰트에 글자 추가 (Unity 에디터 작업)

HEX-15 전체에서 쓰는 문구를 한 번에 담는다. 기존 에셋을 그 자리에서 고쳐 참조를 유지한다.

담을 글자: U+0020~U+007E 전체, 기존 57자, 아래 문구의 글자. 중복을 빼면 175자다.

| 쓰는 곳 | 문구 |
| --- | --- |
| 화면 | `이메일`, `비밀번호`, `표시`, `숨김`, `로그인`, `회원가입`, `로그아웃`, `다시 시도` |
| 진행 | `서버 연결 중`, `서버에 연결하지 못했습니다. 다시 시도해 주세요.` |
| 로그인 | `이메일 또는 비밀번호가 올바르지 않습니다.`, `다시 로그인해 주세요.` |
| 입력 확인 | `이메일을 입력해 주세요.`, `비밀번호를 입력해 주세요.`, `이메일 형식이 올바르지 않습니다.`, `비밀번호는 6자 이상이어야 합니다.` |
| 가입 | `이미 가입한 이메일입니다.`, `가입은 완료됐습니다. 로그인해 주세요.` |
| 오류 | `요청이 너무 많습니다. 잠시 뒤 다시 시도해 주세요.`, `문제가 생겼습니다. 잠시 뒤 다시 시도해 주세요.` |

`Docs/Designs/Expansion/ExpansionDesign_VS002.md` 4.2의 폰트 절차 1~5번을 모두 따르되, 담을 글자는 위의 175자로 바꾸고 다음 두 작업을 추가한다.

- 절차 1번에서 글자를 비우기 전: 직렬화 필드 `m_AtlasHeight`를 2048로 바꾼다. 비울 때 아틀라스 텍스처가 새 크기로 바뀐다.
- 절차 5번에서 저장하기 전: 폰트 머티리얼의 `_TextureHeight`를 2048로 맞추고 머티리얼도 변경됨으로 표시한다. TMP는 이 값을 자동으로 바꾸지 않으며, 맞지 않으면 글자 가장자리가 잘못 그려진다.

#### 로그인 씬 구성 (Unity 에디터 작업)

1. `Assets/_Project/00_Scenes/LoginScene.unity`를 만들고 단색 배경의 `Main Camera`를 둔다.
2. `EventSystem`과 `InputSystemUIInputModule`을 추가하고 기본 UI 액션을 연결한다. 프로젝트가 Input System만 쓰므로 `StandaloneInputModule`은 쓰지 않는다.
3. `LoginCanvas`를 Screen Space - Overlay로 만든다. 기준 해상도는 `Hud`와 같은 1920×1080, 너비·높이 반영 비율 0.5이고 `GraphicRaycaster`를 둔다.
4. `LoginCanvas` 아래에 `Form`(`CanvasGroup`)을 화면 가운데에 두고, 이메일 라벨과 입력 칸, 비밀번호 라벨과 입력 칸, 표시 버튼, 로그인 버튼을 넣는다.
5. 안내 문구 `Message`는 `Form` 밖에 둔다. 입력을 잠가도 흐려지지 않게 하기 위해서다. 가장 긴 문구가 한 줄에 들어가는 폭으로 하고 Raycast Target을 끈다.
6. 두 입력 칸은 Single Line이다. 이메일은 Standard, 비밀번호는 Password로 시작한다. 표시 버튼의 글자는 `표시`다. 라벨이 따로 있으므로 기본으로 생기는 Placeholder는 제거한다. 두 칸의 Rich Text와 내부 텍스트의 Parse Escape Characters를 꺼서, 비밀번호에 `<b>`나 `\n`이 있어도 입력한 그대로 보이게 한다.
7. 모든 글자는 `NotoSansKR-Bold SDF`를 쓴다. 스타일은 단색 배경과 글자만 쓴다.
8. 두 입력 칸과 버튼의 자동 이동(Navigation)은 None으로 둔다. Tab 이동은 화면 코드가 맡는다.
9. `LoginCanvas`에 `LoginScreen`을 추가하고 필드 7개를 연결한다.
10. 빌드 씬 목록을 `LoginScene`, `SampleScene` 순서로 바꾼다.

### 4.3 제출과 입력 확인 (흐름 3)

#### `CredentialRules`에 추가

```csharp
public enum CredentialIssue
{
    None,
    EmailMissing,
    EmailMalformed,
    PasswordMissing,
}

public static string NormalizeEmail(string email);
private static bool IsEmailFormat(string email);
public static CredentialIssue CheckLogin(string email, string password);
```

`CredentialIssue`는 같은 파일의 네임스페이스에 둔다.

- `NormalizeEmail`: 앞뒤 공백을 뺀 이메일을 돌려준다.
- `IsEmailFormat`: 공백이 없고 `@`가 정확히 하나이며 그 앞이 비어 있지 않고, 뒤쪽 도메인에 점이 있으며 점으로 시작하거나 끝나지 않으면 참이다. 정확한 판정은 서버가 한다.

`CheckLogin`은 앞뒤 공백을 뺀 이메일을 받는다.

1. 이메일이 비어 있으면 이메일 없음을 돌려준다.
2. 이메일 형식이 아니면 형식 오류를 돌려준다(`IsEmailFormat`).
3. 비밀번호가 비어 있으면 비밀번호 없음을 돌려준다. 공백만 있는 비밀번호는 비어 있지 않은 것으로 본다.
4. 문제 없음을 돌려준다.

#### `AuthMessages`에 추가

```csharp
public static string For(CredentialIssue issue);
```

이메일 없음, 형식 오류, 비밀번호 없음을 4.2 표의 입력 확인 문구로 바꾼다. 문제 없음은 빈 글자다.

#### `LoginScreen`에 추가

```csharp
private void Submit();
```

`Submit`:

1. 이메일의 앞뒤 공백을 뺀다(`CredentialRules.NormalizeEmail`).
2. 입력을 확인한다(`CredentialRules.CheckLogin`).
3. 문제가 있으면 이유를 표시하고(`AuthMessages.For`), 비밀번호가 없는 경우는 비밀번호 칸을, 이메일 문제면 이메일 칸을 다시 활성화한 뒤 종료한다. `TMP_InputField`는 Enter로 제출하면 비활성화되고, 선택만 해서는 다시 입력을 받지 않는다. 활성화 요청은 다음 `LateUpdate`에서 처리되므로 제출 직후의 비활성화에 지워지지 않는다.

`Start` 수정: 표시 버튼을 연결한 뒤, 로그인 버튼 클릭과 두 입력 칸의 제출 이벤트에 제출을 연결한다(`Submit`).

#### EditMode 테스트

`Hexpanse.Tests.EditMode.asmdef`에 `Hexpanse.Network`와 `UniTask` 참조를 추가하고, `CredentialRulesTests`에 5장의 S-02를 작성한다.

### 4.4 요청과 해석 (흐름 4)

#### 패키지

`Packages/manifest.json`에 `com.unity.nuget.newtonsoft-json` 3.2.2를 추가한다. 패키지의 DLL은 자동 참조되므로 `Hexpanse.Network.asmdef`는 바꾸지 않는다.

#### `ServerResponse`, `IServerTransport` 생성

```csharp
namespace Hexpanse.Network
{
    public readonly struct ServerResponse
    {
        public static readonly ServerResponse ConnectionFailure;

        public ServerResponse(long statusCode, string body);

        public long StatusCode { get; }
        public string Body { get; }
        public bool IsSuccess { get; }
    }

    public interface IServerTransport
    {
        UniTask<ServerResponse> PostJsonAsync(string path, string jsonBody, int timeoutSeconds, CancellationToken cancellationToken);
    }
}
```

- `ConnectionFailure`는 상태 코드 0과 빈 본문이다. 서버에 닿지 못한 경우와 시간 초과를 뜻한다.
- `IsSuccess`는 상태 코드가 200 이상 300 미만이면 참이다.
- 두 타입은 각각의 파일에 둔다.

#### `UnityWebRequestTransport` 생성

```csharp
namespace Hexpanse.Network
{
    public sealed class UnityWebRequestTransport : IServerTransport
    {
        private readonly string _baseUrl;

        public UnityWebRequestTransport(string baseUrl);

        public UniTask<ServerResponse> PostJsonAsync(string path, string jsonBody, int timeoutSeconds, CancellationToken cancellationToken);
    }
}
```

주소는 끝에 `/`가 없는 형태로 받는다. `PostJsonAsync`는 비동기 메서드로 구현한다.

1. 주소와 경로를 붙여 JSON 본문의 POST 요청을 만들고 제한 시간을 정한다. 요청은 메서드가 끝나면 해제한다.
2. 보내고 끝날 때까지 기다린다. 취소되면 취소 예외가 그대로 나간다.
3. 요청 실패 예외는 여기서 잡고 진행한다. 4xx와 5xx도 이 예외로 오기 때문이다.
4. 결과가 연결 오류나 데이터 처리 오류면 연결 실패를 돌려준다.
5. 상태 코드와 본문을 돌려준다.

본문에 비밀번호와 토큰이 있으므로 요청과 응답을 로그에 남기지 않는다(NFR-001).

#### `AuthDtos` 생성

```csharp
namespace Hexpanse.Network
{
    [Preserve]
    internal sealed class LoginRequestDto
    {
        [Preserve, JsonProperty("email")] public string Email { get; set; }
        [Preserve, JsonProperty("password")] public string Password { get; set; }
    }

    [Preserve]
    internal sealed class SessionResponseDto
    {
        [Preserve, JsonProperty("access_token")] public string AccessToken { get; set; }
    }
}
```

`[Preserve]`는 IL2CPP 빌드에서 리플렉션으로만 쓰는 멤버가 제거되지 않게 한다. `refresh_token`은 VS-004에서 추가한다.

#### `AuthFailure`, `AuthErrorParser` 생성

```csharp
namespace Hexpanse.Network
{
    public enum AuthFailure
    {
        None,
        InvalidCredentials,
        ConnectionFailed,
        RateLimited,
        Unknown,
    }

    public static class AuthErrorParser
    {
        public static AuthFailure ParseLoginFailure(ServerResponse response);
    }
}
```

`ParseLoginFailure`는 성공이 아닌 응답만 받으며 상태 코드로 정한다(Spec 5.2).

| 상태 코드 | 결과 |
| --- | --- |
| 0, 502, 503, 504 | 연결 실패 |
| 401 | 틀린 로그인 정보 |
| 429 | 요청 한도 초과 |
| 그 밖 | 알 수 없음 |

#### `AuthSession`에 추가

```csharp
private const string LoginPath = "/auth/login";
private const int LoginTimeoutSeconds = 60;

private readonly IServerTransport _transport;

public AuthSession(IServerTransport transport);
private static bool TryReadAccessToken(string body, out string accessToken);
public UniTask<AuthFailure> LoginAsync(string email, string password, CancellationToken cancellationToken);
```

`TryReadAccessToken`:

1. 본문을 세션 응답으로 읽는다. JSON이 아니어서 실패하면 거짓을 돌려준다.
2. 읽은 결과가 없거나 토큰이 비어 있으면 거짓을 돌려준다.
3. 토큰을 넘기고 참을 돌려준다.

`LoginAsync`는 비동기 메서드로 구현한다.

1. 이메일과 비밀번호를 JSON으로 바꾼다.
2. 로그인 경로로 한 번만 보낸다(`IServerTransport.PostJsonAsync`). 제한 시간은 60초이고 다시 보내지 않는다(EC-002).
3. 성공 응답이 아니면 실패 이유를 돌려준다(`AuthErrorParser.ParseLoginFailure`).
4. 본문에서 토큰을 읽는다(`TryReadAccessToken`). 읽지 못하면 알 수 없음을 돌려준다.
5. 토큰을 메모리에 두고 실패 없음을 돌려준다.

#### `DevAuthOptions`에 추가

```csharp
private const string UseLocalServerMenuPath = "Hexpanse/로컬 서버 사용";
private const string UseLocalServerPrefsKey = "Hexpanse.UseLocalServer";

public static bool ShouldUseLocalServer { get; }

[MenuItem(UseLocalServerMenuPath)] private static void ToggleUseLocalServer();
[MenuItem(UseLocalServerMenuPath, true)] private static bool ValidateUseLocalServer();
```

4.1의 로그인 생략과 같은 방식이고 기본값도 거짓이다.

#### `AuthServices` 수정

```csharp
private const string DeployedServerUrl = "https://hexpanse-server.onrender.com";
private const string LocalServerUrl = "http://127.0.0.1:8000";

private static string GetServerUrl();
```

- `LocalServerUrl`은 `#if UNITY_EDITOR`로 감싼다.
- `GetServerUrl`: 에디터에서 로컬 서버를 쓰도록 켜져 있으면 로컬 주소를, 아니면 배포 주소를 돌려준다.
- `Session` 수정: 세션을 만들 때 서버 주소로 전송을 만들어 넘긴다(`GetServerUrl`, `UnityWebRequestTransport` 생성자, `AuthSession` 생성자). 서버 옵션은 Play를 시작한 뒤 세션을 처음 쓸 때의 값으로 정해진다.

#### EditMode 테스트

```csharp
namespace Hexpanse.Tests.EditMode.Network
{
    internal sealed class FakeServerTransport : IServerTransport
    {
        public ServerResponse NextResponse { get; set; }
        public int RequestCount { get; private set; }
        public string LastPath { get; private set; }
        public string LastJsonBody { get; private set; }
        public int LastTimeoutSeconds { get; private set; }

        public UniTask<ServerResponse> PostJsonAsync(string path, string jsonBody, int timeoutSeconds, CancellationToken cancellationToken);
    }
}
```

받은 값을 기록하고 정해 둔 응답을 바로 돌려준다. 비동기 결과가 바로 끝나므로 테스트는 일반 메서드에서 결과를 꺼낸다. `AuthSessionTests`에 S-03~S-05를 작성한다.

### 4.5 결과 반영 (흐름 5)

#### `AuthMessages`에 추가

```csharp
public const string Connecting = "서버 연결 중";

public static string For(AuthFailure failure);
```

틀린 로그인 정보, 연결 실패, 요청 한도 초과, 알 수 없음을 4.2 표의 문구로 바꾼다. 실패 없음은 빈 글자다.

#### `LoginScreen`에 추가

```csharp
private bool _isSubmitting;

private void SetSubmitting(bool isSubmitting);
private async UniTaskVoid LoginAsync(string email, string password);
```

`SetSubmitting`:

1. 요청 중 상태를 바꾼다.
2. 요청 중이면 입력 양식을 쓸 수 없게 하고, 아니면 다시 쓸 수 있게 한다.
3. 요청 중이면 선택된 UI를 해제해 키보드 입력도 막는다.

`LoginAsync`:

1. 화면을 잠근다(`SetSubmitting`).
2. 서버 연결 중 문구를 표시한다.
3. 로그인을 요청하고 결과를 기다린다(`AuthSession.LoginAsync`). 이 컴포넌트가 파괴되면 취소되고 이후 처리는 하지 않는다.
4. 실패가 없으면 잠근 채로 게임 씬을 열고 종료한다.
5. 화면의 잠금을 푼다(`SetSubmitting`).
6. 실패 이유를 표시한다(`AuthMessages.For`).
7. 비밀번호 칸에 포커스를 둔다. 입력한 이메일과 비밀번호는 그대로 둔다.

`Submit` 수정:

1. 맨 앞에서 요청 중이면 종료한다. Enter 한 번에 제출이 두 번 와도 요청은 한 번이다(EC-001).
2. 입력에 문제가 없으면 마지막에 로그인을 시작한다(`LoginAsync`).

### 4.6 게임 씬 진입 확인 (흐름 6)

#### `MapBootstrap` 수정

`Hexpanse.Game.Auth`와 `UnityEngine.SceneManagement`를 추가로 쓴다. 새 멤버는 없다.

`Start` 수정: 맨 앞에 다음을 추가하고, 그 뒤의 기존 순서는 바꾸지 않는다.

1. 게임에 들어갈 수 없으면 지도 입력을 끄고 로그인 씬을 연 뒤 종료한다. 씬은 이번 프레임이 끝난 뒤에 바뀌므로 그 사이의 입력을 막는다.

도메인이 없는 채로 파괴되는 경로는 저장 데이터가 거부될 때와 같아 파괴 처리는 바꾸지 않는다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp 또는 같은 명령을 부르는 `unity command`(`script eval`, Play 제어, 콘솔 조회, 키 입력 시뮬레이션, 테스트 실행, Game 뷰 캡처), `dotnet format`, 가짜 서버.

- **가짜 서버:** `127.0.0.1:8000`에서 `POST /auth/login`에 정해 둔 상태 코드, 본문, 지연으로 답하고 요청 횟수를 세는 임시 Python 스크립트다. 저장소 밖에 두고 커밋하지 않는다. S-07~S-12는 로컬 서버 사용을 켜고 이 서버로 확인한다. 실제 계정이 필요 없다.
- 옵션은 시나리오를 시작할 때 정하고, 끝나면 원래 값으로 되돌린다. 따로 적지 않으면 로그인 생략은 꺼져 있다.
- Play 시작과 정지는 비동기다. 에디터 상태가 바뀐 것을 확인하고 이어 간다.
- 테스트용 이메일과 비밀번호는 실제 계정이 아닌 값을 쓴다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4장까지 작성, 씬 저장 | 재컴파일, 형식 검사, 변경 파일 확인 | 컴파일 오류 0, 형식 위반 0. Newtonsoft가 직접 의존성 3.2.2다. `SampleScene`은 바뀌지 않았다 | 재컴파일, `dotnet format Hexpanse.sln --verify-no-changes --severity warn --include Assets/_Project/01_Scripts/`, `git diff` |
| S-02 | - | 빈 이메일, `a`, `a@b`, `a@@b.c`, `@b.c`, `a@.c`, `a@b.`, `a b@c.d`, `a@b.c`와 빈 비밀번호, `a@b.c`와 공백 비밀번호 확인. `" a@b.c "` 정리. 공백, `~`, `가`, U+007F의 허용 여부 | 이메일 없음 / 형식 오류 7건 / 비밀번호 없음 / 문제 없음. 정리한 값은 `a@b.c`. 참, 참, 거짓, 거짓 | EditMode 테스트 |
| S-03 | 토큰이 있는 200 응답 | 로그인 | 실패 없음, 로그인됨. 요청 1회, 경로 `/auth/login`, 제한 시간 60, 본문에 `email`과 `password` | EditMode 테스트 |
| S-04 | 상태 코드 0, 400, 401, 422(배열 `detail`), 429, 500, 502, 503, 504 | 각각 로그인 | 연결 실패 / 알 수 없음 / 틀린 정보 / 알 수 없음 / 한도 초과 / 알 수 없음 / 연결 실패 3건. 모두 로그인되지 않고 요청은 1회다 | EditMode 테스트 |
| S-05 | 200에 빈 본문, `<html>`, `{}`, `[]` | 각각 로그인 | 알 수 없음, 로그인되지 않음, 예외 없음 | EditMode 테스트 |
| S-06 | S-01 통과 | EditMode 전체 실행 | 기존 테스트와 새 테스트 전체 통과 | 테스트 실행 |
| S-07 | 가짜 서버: 2초 뒤 200, `LoginScene` | Play 시작 → 이메일과 비밀번호 입력 → 로그인 버튼 클릭 | 요청 중 문구가 `서버 연결 중`이고 양식이 잠긴다. 이후 활성 씬이 `SampleScene`이고 보유 타일 1, 인구 0이다. 수도를 클릭하면 인구가 1이 되고 돈이 늘기 시작한다. 확장 문구가 `다음 확장까지 20`에서 `19`로 바뀐다. 가상 마우스의 드래그로 카메라가 이동하고 휠로 줌이 바뀐다. 콘솔에 비밀번호와 토큰이 없다(AC-005) | `script eval`(Input System 가상 마우스), 콘솔 조회 |
| S-08 | 가짜 서버: 401 | 입력하고 제출 | 문구가 `이메일 또는 비밀번호가 올바르지 않습니다.`이고 이메일이 남아 있다. 양식을 다시 쓸 수 있다(AC-006) | `script eval` |
| S-09 | 가짜 서버: 2초 뒤 401 | 로그인 버튼 클릭을 3번 보내고, 입력 칸의 제출 이벤트도 2번 보냄 | 서버가 받은 요청은 1회다(AC-014) | `script eval`, 가짜 서버의 횟수 |
| S-10 | ① 가짜 서버를 끔 ② 가짜 서버가 요청을 받은 뒤 응답 없이 연결을 끊음 | 각각 입력하고 제출 | 문구가 `서버에 연결하지 못했습니다. 다시 시도해 주세요.`이고 양식을 다시 쓸 수 있다. ②에서 5초를 기다려도 서버가 받은 요청은 1회다(EC-002, AC-014). 새 연결 기준이다. 재사용한 연결이 끊기면 Unity의 HTTP 계층이 한 번 다시 보낼 수 있다 | `script eval`, 가짜 서버의 횟수 |
| S-11 | 가짜 서버 켜짐 | 빈 이메일, `a`, 빈 비밀번호로 각각 제출 | 이유가 표시되고 서버가 받은 요청은 0회다(AC-013). 다음 프레임 뒤 앞의 두 경우는 이메일 칸, 마지막은 비밀번호 칸에 포커스가 있다 | `script eval`, 가짜 서버의 횟수 |
| S-12 | `LoginScene`, Game 뷰에 포커스 | 표시 버튼을 두 번 클릭. 이메일 칸에서 Tab, 비밀번호 칸에서 Enter 입력 | 처음은 Password이고 클릭마다 바뀌며 값은 그대로다. 글자는 `숨김`, `표시` 순서다. Tab 뒤 비밀번호 칸에 포커스가 있고, Enter로 요청이 1회 간다(AC-019, AC-020). 두 칸의 문자 검사가 연결돼 있어 `가`는 버리고 `a`는 통과시킨다. 표시 상태에서 `a<b>c\n`이 그대로 보인다 | `script eval`, 키 입력 시뮬레이션. 시뮬레이션한 Enter는 `EventSystem`의 Submit 경로만 확인하며, 실제 키보드 경로는 M-02에서 확인한다 |
| S-13 | 로그인 생략 꺼짐 | 콘솔을 비우고 `SampleScene`에서 Play 시작 | 활성 씬이 `LoginScene`이 되고 콘솔 오류가 0건이다 | `script eval`, 콘솔 조회 |
| S-14 | 로그인 생략 켜짐, 가짜 서버 꺼짐 | `LoginScene`과 `SampleScene`에서 각각 Play 시작 | 둘 다 `SampleScene`에서 게임이 시작된다. HUD는 `0`과 `다음 확장까지 20`이다(AC-021) | `script eval` |
| S-15 | 폰트 저장 뒤 | 폰트를 디스크에서 다시 가져온 뒤 조회 | Static, 1024×2048 아틀라스 1장, 읽기 불가. 4.2의 175자가 모두 있고 머티리얼의 `_TextureHeight`가 2048이다. 폰트 GUID와 기존 HUD 텍스트의 참조가 유지된다 | `script eval`, `git diff` |
| S-16 | 1920×1080 | 로그인 화면에 가장 긴 문구 표시, 로그인 생략으로 게임 화면 표시 | 문구가 한 줄로 화면 안에 있고 네모가 없다. 기존 HUD 글자의 폭이 작업 전과 같다 | Game 뷰 캡처, `script eval` |
| S-17 | 구현 완료 | 코드 확인 | `Network/`와 `Game/Auth/`에 `Debug.Log`가 없다. `UnityEditor`와 `DevAuthOptions` 사용이 모두 `#if UNITY_EDITOR` 안에 있다(NFR-001, FR-017). `MapBootstrap.Start`의 진입 확인이 지도와 경제를 만드는 코드보다 앞에 있고 바로 종료한다(FR-005) | 코드 검색 |

수동 확인 (사용자 결정에 따라 포함):

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| M-01 [수동 확인] | 배포 서버, 실제 계정 | 로그인한 뒤 Play를 다시 시작해 같은 계정으로 또 로그인한다. 이전 로그인은 로그아웃하지 않은 상태다 | 두 번 모두 게임이 시작된다(AC-024). 두 브라우저에서 동시에 하는 확인은 Web 빌드가 있는 VS-004에서 한다 | 직접 조작. 계정은 사용자가 준비한다 |
| M-02 [수동 확인] | `LoginScene` | 한글 입력기를 켠 채로 두 칸에 입력한다. Tab과 Enter로만 로그인해 본다 | 한글이 값에 남지 않는다. Enter를 한 번 누르면 로그인 요청이 한 번 간다. 입력이 틀려 막힌 뒤에도 클릭 없이 이어서 입력할 수 있다. 화면이 읽기 쉽고 조작이 막히지 않는다 | Game 뷰 관찰 |
