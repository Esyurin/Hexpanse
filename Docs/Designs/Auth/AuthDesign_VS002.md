# Auth Design — VS-002 가입하고 바로 플레이하기

Level 2

공유 구조는 개요 문서 `AuthDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

새 이메일로 가입하면 추가 입력 없이 게임이 시작되고, 거부되면 이유를 알 수 있다.

- 요구사항: FR-003(화면 전환), FR-004, FR-006, FR-012, FR-013, FR-014(가입) / EC-002(가입), EC-003
- 완료 조건: AC-003, AC-004, AC-006, AC-011, AC-012, AC-013(가입), AC-014(가입), AC-015
- 시작 조건: 로그인 화면에서 회원가입으로 전환
- 정상 동작: 이메일과 6자 이상의 비밀번호를 제출하면 가입과 로그인이 이어지고 지도가 열린다.
- 제외: 세션 저장(VS-004), 시작할 때의 서버 깨우기(VS-003)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- `LoginScreen`은 제출할 때 입력을 확인하고 `AuthSession.LoginAsync`를 부른다. 실패하면 문구를 표시하고 비밀번호 칸을 다시 활성화한다.
- `AuthErrorParser`는 상태 코드만 읽는다.
- 서버의 `/auth/register`는 이미 가입한 이메일만 400으로 바꾸고 나머지 인증 오류는 500이 된다. `/auth/refresh`는 모든 `AuthApiError`를 401로 바꾼다.
- 서버의 인증 라이브러리(`supabase_auth`)는 약한 비밀번호를 `AuthWeakPasswordError`로, 연결 실패와 502~504를 `AuthRetryableError`로, 해석할 수 없는 응답을 `AuthUnknownError`로 던진다. 셋 다 `AuthApiError`가 아니지만 모두 `AuthError`다. 한도 초과는 상태 429인 `AuthApiError`다.
- 인증 서비스가 거부한 `AuthApiError`에는 `code`가 있다. API 키가 틀려 앞단에서 거부되면 `code`가 없다.
- 폰트에는 이 화면의 글자가 이미 있다(VS-001).

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| hexpanse-server `src/core/auth_errors.py` | 생성 |
| hexpanse-server `src/main.py` | 수정 |
| hexpanse-server `tests/test_auth.py` | 생성 |
| hexpanse-server `pyproject.toml`, `uv.lock` | 수정(pytest, httpx 개발용 의존성, pytest가 `src`를 찾을 경로) |
| [`Assets/_Project/01_Scripts/Network/AuthFailure.cs`](../../../Assets/_Project/01_Scripts/Network/AuthFailure.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/AuthErrorParser.cs`](../../../Assets/_Project/01_Scripts/Network/AuthErrorParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/AuthDtos.cs`](../../../Assets/_Project/01_Scripts/Network/AuthDtos.cs) | 수정(이름 변경) |
| [`Assets/_Project/01_Scripts/Network/AuthSession.cs`](../../../Assets/_Project/01_Scripts/Network/AuthSession.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/SignUpResult.cs`](../../../Assets/_Project/01_Scripts/Network/SignUpResult.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/CredentialRules.cs`](../../../Assets/_Project/01_Scripts/Network/CredentialRules.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Auth/AuthMessages.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/AuthMessages.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Auth/LoginScreen.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/LoginScreen.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeServerTransport.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeServerTransport.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/CredentialRulesTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/CredentialRulesTests.cs) | 수정 |
| `Assets/_Project/00_Scenes/LoginScene.unity` | 수정(제목, 전환 버튼) |

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant L as LoginScreen
    participant S as AuthSession
    participant R as 서버
    L->>L: 회원가입으로 전환, 입력 확인
    L->>S: 가입
    S->>R: POST /auth/register
    R-->>S: 성공 또는 code
    S->>R: POST /auth/login
    R-->>S: 토큰 또는 실패
    S-->>L: 가입 여부, 실패 이유
    L->>L: 게임 씬 / 안내 / 로그인 화면으로 전환
```

1. **서버의 거부 응답** — 인증 오류를 한곳에서 상태 코드와 `code`로 바꾼다.
2. **화면 전환과 입력 확인** — 한 화면이 로그인과 회원가입을 오가고, 가입은 비밀번호 길이도 확인한다.
3. **가입 요청과 해석** — 가입한 뒤 같은 정보로 로그인하고, 어디까지 성공했는지 알린다.
4. **결과 반영** — 성공은 게임, 가입 거부는 안내, 가입 뒤 로그인 실패는 로그인 화면으로 간다.

설계 결정:

- 두 화면은 칸이 같으므로 `LoginScreen` 하나가 방식만 바꾼다. 이메일과 비밀번호 입력이 그대로 유지된다(FR-003).
- 오류 응답(ADR-004)의 `code` 목록:

| 상태 | `code` | 의미 | 화면 문구 |
| --- | --- | --- | --- |
| 400 | `email_taken` | 이미 가입한 이메일 | `이미 가입한 이메일입니다.` |
| 400 | `email_invalid` | 인증 서비스가 거부한 이메일 | `이메일 형식이 올바르지 않습니다.` |
| 400 | `password_weak` | 약한 비밀번호 | `비밀번호는 6자 이상이어야 합니다.` |
| 400 | `request_rejected` | 그 밖의 거부 | 일반 오류 |
| 401 | `invalid_credentials` | 틀린 로그인 정보 | `이메일 또는 비밀번호가 올바르지 않습니다.` |
| 401 | `session_invalid` | 유효하지 않은 토큰 | VS-004, VS-005에서 다룬다 |
| 429 | `rate_limited` | 한도 초과 | `요청이 너무 많습니다. 잠시 뒤 다시 시도해 주세요.` |
| 503 | `auth_unavailable` | 인증 서비스의 일시 오류 | `서버에 연결하지 못했습니다. 다시 시도해 주세요.` |

- 클라이언트는 400일 때만 `code`를 읽는다. 나머지는 상태 코드로 충분하다. 그래서 새 응답 형식이 배포되기 전의 서버에서도 로그인은 그대로 동작한다.
- 연결이 끊긴 가입은 다시 보내지 않는다(EC-002). 유저가 다시 제출해 이미 가입한 이메일이라는 안내를 받으면 로그인하면 된다. 재사용한 연결이 끊겼을 때 HTTP 계층이 다시 보내는 경우도 결과가 같다.

## 4. 단계별 구현 가이드

### 4.1 서버의 거부 응답 (흐름 1)

#### `src/core/auth_errors.py` 생성

```python
def error_detail(code: str, message: str) -> dict[str, str]
def to_http_exception(error: AuthError, rejection: HTTPException) -> HTTPException

def signup_rejection(error: AuthError) -> HTTPException
def login_rejection(error: AuthError) -> HTTPException
def session_rejection() -> HTTPException
```

`error_detail`: `code`와 `message`를 담은 `detail` 값을 만든다.

`to_http_exception`: 두 번째 값은 인증 서비스가 요청을 거부한 경우에 쓸 응답이다.

1. 한도 초과(상태 429)면 429 `rate_limited`를 돌려준다.
2. 다시 시도할 수 있는 오류, 해석할 수 없는 오류, 상태가 500 이상인 오류, 갱신이 한꺼번에 몰린 충돌(`conflict`), `code` 없는 `AuthApiError`면 503 `auth_unavailable`을 돌려준다. `code`가 없는 거부는 유저가 아니라 서버 설정의 문제이므로 세션을 지우게 하지 않는다.
3. 그 밖에는 받은 거부 응답을 돌려준다.

`signup_rejection`: 이미 있는 계정(`user_already_exists`, `email_exists`)은 `email_taken`, 잘못된 이메일(`email_address_invalid`, 문구가 이메일을 가리키는 `validation_failed`)은 `email_invalid`, 약한 비밀번호(`weak_password`)는 `password_weak`, 나머지는 `request_rejected`인 400을 만든다. `validation_failed`는 72자를 넘는 비밀번호에도 오므로 문구로 가린다.

`login_rejection`: 틀린 정보(`invalid_credentials`)면 401을, 아니면 400 `request_rejected`를 만든다.

`session_rejection`: 401 `session_invalid`를 만든다.

모든 `message`는 한국어다. 원래 오류의 문구는 응답에 넣지 않는다.

#### `src/main.py` 수정

- 가입, 로그인, 갱신, 토큰 확인이 `AuthError`를 잡아 각자의 거부 응답과 함께 변환한다(`to_http_exception`). 갱신과 토큰 확인은 세션 거부를 쓴다.
- 헤더에 토큰이 없을 때도 세션 거부(`session_rejection`)를 쓴다.
- 성공 응답의 키는 바꾸지 않는다.

#### `tests/test_auth.py` 생성

`TestClient`로 앱을 부르고 `src.main.make_supabase_client`를 가짜로 바꾼다. 설정은 가짜 환경 변수로 채워 `.env`와 실제 Supabase를 쓰지 않는다. 확인할 내용은 5장 S-01이다.

배포는 사용자 승인을 받은 뒤 `main`에 push한다.

### 4.2 화면 전환과 입력 확인 (흐름 2)

#### `CredentialRules`에 추가

```csharp
// CredentialIssue의 마지막 값
PasswordTooShort,

private const int MinPasswordLength = 6;
public static CredentialIssue CheckSignUp(string email, string password);
```

`CheckSignUp`:

1. 로그인과 같은 확인을 하고 문제가 있으면 돌려준다(`CheckLogin`).
2. 비밀번호가 최소 길이보다 짧으면 짧은 비밀번호를, 아니면 문제 없음을 돌려준다.

최소 길이는 Supabase 설정과 같은 값이며, 인증 규칙이라 기획 데이터가 아니다.

#### `AuthMessages`에 추가

```csharp
public const string Login = "로그인";
public const string SignUp = "회원가입";
```

입력 확인 문구에 짧은 비밀번호(`비밀번호는 6자 이상이어야 합니다.`)를 추가한다.

#### `LoginScreen`에 추가

```csharp
[SerializeField] private TMP_Text _titleText;
[SerializeField] private TMP_Text _submitLabel;
[SerializeField] private Button _switchModeButton;
[SerializeField] private TMP_Text _switchModeLabel;

private bool _isSignUpMode;

private void SetSignUpMode(bool isSignUpMode);
private void SwitchMode();
```

`_loginButton`은 두 방식의 제출 버튼이 되므로 `_submitButton`으로 바꾸고, `[FormerlySerializedAs("_loginButton")]`로 씬의 연결을 유지한다.

`SetSignUpMode`:

1. 방식을 바꾼다.
2. 제목과 제출 버튼은 지금 방식의 이름으로, 전환 버튼은 반대 방식의 이름으로 바꾼다.

입력 칸은 건드리지 않는다.

`SwitchMode`:

1. 반대 방식으로 바꾼다(`SetSignUpMode`).
2. 안내를 비우고 이메일 칸을 활성화한다.

`Submit` 수정: 입력 확인을 지금 방식에 맞춰 고른다(`CredentialRules.CheckLogin` 또는 `CredentialRules.CheckSignUp`). 문제가 이메일이면 이메일 칸을, 아니면 비밀번호 칸을 다시 활성화한다.

`Start` 수정: 전환 버튼에 전환을 연결한다(`SwitchMode`).

#### 로그인 씬 수정 (Unity 에디터 작업)

1. `Form`의 이메일 라벨 위에 제목 `Title`을 둔다. 처음 글자는 `로그인`이다.
2. 제출 버튼 아래에 전환 버튼 `SwitchModeButton`을 둔다. 처음 글자는 `회원가입`이고 Navigation은 None이다.
3. `Form`을 화면 가운데에 맞추고 `Message`가 전환 버튼과 겹치지 않게 내린다.
4. `LoginScreen`의 새 필드 4개를 연결하고 저장한다.

### 4.3 가입 요청과 해석 (흐름 3)

#### `AuthFailure`에 추가

```csharp
EmailTaken,
EmailRejected,
PasswordRejected,
```

#### `AuthDtos` 수정

로그인과 가입의 본문이 같으므로 `LoginRequestDto`를 `CredentialsRequestDto`로 바꾼다.

#### `AuthErrorParser` 수정

```csharp
private static bool TryReadCode(string body, out string code);
private static AuthFailure ParseRejection(string body);
public static AuthFailure Parse(ServerResponse response);
```

`ParseLoginFailure`를 가입과 함께 쓰므로 `Parse`로 바꾼다.

`TryReadCode`: 본문이 JSON 객체이고 `detail`이 객체이며 `code`가 문자열이면 그 값을 준다. JSON이 아니거나 `detail`이 문자열·배열이면 예외 없이 거짓이다.

`ParseRejection`:

1. `code`를 읽을 수 없으면 알 수 없음이다(`TryReadCode`).
2. 3장 표의 이메일 중복, 이메일 거부, 약한 비밀번호를 각각의 실패 이유로 바꾸고, 나머지는 알 수 없음이다.

`Parse`: 기존 상태 코드 구분에 400을 더해 거부 이유를 읽는다(`ParseRejection`).

#### `SignUpResult` 생성

```csharp
public readonly struct SignUpResult
{
    public SignUpResult(bool isRegistered, AuthFailure failure);

    public bool IsRegistered { get; }
    public AuthFailure Failure { get; }
}
```

가입 거부(거짓, 이유), 가입 뒤 로그인 실패(참, 이유), 모두 성공(참, 없음)을 구분한다.

#### `AuthSession` 수정

```csharp
private const string RegisterPath = "/auth/register";
private const int CredentialsTimeoutSeconds = 60; // LoginTimeoutSeconds에서 이름 변경

private UniTask<ServerResponse> PostCredentialsAsync(string path, string email, string password, CancellationToken cancellationToken);
public async UniTask<SignUpResult> SignUpAsync(string email, string password, CancellationToken cancellationToken);
```

`PostCredentialsAsync`: 이메일과 비밀번호를 본문에 담아 60초 제한으로 한 번 보낸다.

`LoginAsync` 수정: 본문을 만들어 보내던 부분을 위 메서드에 맡긴다(`PostCredentialsAsync`).

`SignUpAsync`:

1. 가입을 한 번 요청한다(`PostCredentialsAsync`).
2. 실패하면 가입되지 않음과 이유를 돌려준다(`AuthErrorParser.Parse`). 로그인은 요청하지 않는다.
3. 같은 정보로 로그인하고(`LoginAsync`), 가입됨과 로그인 결과를 돌려준다.

#### EditMode 테스트

`FakeServerTransport`는 응답을 순서대로 돌려줄 수 있게 하고(`Enqueue`), 받은 경로를 모두 기록한다(`Paths`). 확인할 내용은 5장 S-02~S-05다.

### 4.4 결과 반영 (흐름 4)

#### `AuthMessages`에 추가

```csharp
public const string RegisteredButNotLoggedIn = "가입은 완료됐습니다. 로그인해 주세요.";
```

실패 이유 문구에 3장 표의 이메일 중복, 이메일 거부, 약한 비밀번호를 추가한다.

#### `LoginScreen`에 추가

```csharp
private void ShowFailure(string message);
private async UniTaskVoid SignUpAsync(string email, string password);
```

`ShowFailure`: 화면의 잠금을 풀고(`SetSubmitting`), 문구를 표시하고, 비밀번호 칸을 활성화한다. `LoginAsync`의 같은 처리를 옮긴 것이다.

`SignUpAsync`:

1. 화면을 잠그고(`SetSubmitting`) 서버 연결 중 문구를 표시한다.
2. 가입을 요청하고 기다린다(`AuthSession.SignUpAsync`). 컴포넌트가 파괴되면 취소된다.
3. 실패가 없으면 게임 씬을 열고 종료한다.
4. 가입은 됐으면 로그인 방식으로 바꾸고(`SetSignUpMode`), 가입 완료 안내를 표시한다(`ShowFailure`). 입력은 그대로라 바로 다시 로그인할 수 있다(EC-003).
5. 가입되지 않았으면 이유를 표시한다(`AuthMessages.For`, `ShowFailure`).

`LoginAsync` 수정: 실패 처리를 옮긴 메서드로 바꾼다(`ShowFailure`).

`Submit` 수정: 입력에 문제가 없으면 방식에 따라 가입이나 로그인을 시작한다(`SignUpAsync`, `LoginAsync`).

## 5. 검증 기준 및 테스트 시나리오

확인 도구와 가짜 서버는 `AuthDesign_VS001.md` 5장과 같다. 가짜 서버는 `/auth/register`에도 답한다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 서버 저장소, 가짜 인증 클라이언트 | 가입·로그인·갱신·토큰 확인에 약한 비밀번호, 잘못된 이메일, 중복 이메일, 틀린 정보, 429, 다시 시도할 수 있는 오류, 해석할 수 없는 오류, 상태 500, 충돌, `code` 없는 401, 유효하지 않은 refresh token과 access token을 각각 발생시킴. 토큰 없이 `GET /player` 요청 | 3장 표의 상태와 `code`가 온다. 429부터 `code` 없는 401까지는 네 곳에서 모두 같다. 유효하지 않거나 없는 토큰은 401 `session_invalid`다. `message`에 한글이 있고 원래 오류 문구가 없다. 성공 응답의 키가 그대로다(AC-011, AC-012) | `uv run pytest` |
| S-02 | 가입 200, 로그인 200 | 가입 | 가입됨, 실패 없음, 로그인됨. 경로는 `/auth/register`, `/auth/login` 순서다 | EditMode 테스트 |
| S-03 | 가입이 400(`code` 3종, 모르는 `code`, `detail`이 문자열·배열, `<html>`), 429, 503, 연결 실패 | 각각 가입 | 표의 이유, 읽을 수 없는 본문은 알 수 없음. 가입되지 않음이고 요청은 1회다(EC-002) | EditMode 테스트 |
| S-04 | 가입 200, 로그인 503 | 가입 | 가입됨, 연결 실패, 로그인되지 않음(EC-003) | EditMode 테스트 |
| S-05 | - | `a@b.c`와 5자·6자 비밀번호, 빈 비밀번호, `a`로 가입 확인 | 짧은 비밀번호 / 문제 없음 / 비밀번호 없음 / 형식 오류 | EditMode 테스트 |
| S-06 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 | 오류 0, 위반 0, 전체 통과 | 재컴파일, `dotnet format`, 테스트 실행 |
| S-07 | `LoginScene` | 이메일 입력 → 전환 → 다시 전환 | 제목과 제출·전환 버튼 글자가 바뀌었다 돌아오고 이메일이 남는다(AC-003) | `script eval` |
| S-08 | 가짜 서버: 둘 다 1초 뒤 200, 회원가입 방식 | 제출 버튼을 3번 클릭 | 요청 중 잠기고, 가입 1회와 로그인 1회 뒤 `SampleScene`이 열린다(AC-004, AC-014) | `script eval`, 요청 기록 |
| S-09 | 회원가입 방식 | 5자 비밀번호로 제출 | `비밀번호는 6자 이상이어야 합니다.`, 요청 0회(AC-013) | `script eval`, 요청 기록 |
| S-10 | 가짜 서버: 400 `email_taken`, `email_invalid`, `password_weak`, 새 연결 끊김 | 각각 제출 | 표의 문구(끊김은 연결 실패 문구). 가입 요청은 1회이고 이메일이 남고 회원가입 방식 그대로다(AC-006, AC-014) | `script eval` |
| S-11 | 가짜 서버: 가입 200, 로그인 503 | 제출. 이어서 가짜 서버의 로그인을 200으로 바꾸고 다시 제출 | 로그인 방식으로 바뀌고 이메일이 남아 있으며 `가입은 완료됐습니다. 로그인해 주세요.`가 보인다(AC-015). 다시 제출하면 `/auth/login`만 1회 가고 `SampleScene`이 열린다 | `script eval` |
| S-12 | 1920×1080 | 두 방식에 가장 긴 안내 문구를 표시 | 겹치거나 잘리는 글자와 네모가 없다 | Game 뷰 캡처 |
| S-13 | 서버를 배포하고 Supabase의 비밀번호 최소 길이가 6인지 확인한 뒤 | 배포 주소에 ① 맞는 이메일과 5자 비밀번호 ② 형식이 틀린 이메일과 6자 비밀번호로 각각 가입 요청 | 400과 함께 ①은 `password_weak`, ②는 `email_invalid`가 온다. 계정은 만들어지지 않는다(AC-011) | HTTP 요청 |
| S-14 | 가짜 서버: 새 형식의 401 `invalid_credentials`, 로그인 방식 | 제출 | `이메일 또는 비밀번호가 올바르지 않습니다.`가 보이고 이메일이 남으며 다시 제출할 수 있다(AC-006) | `script eval` |

수동 확인:

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| M-01 [수동 확인] | 배포 서버, Supabase의 "Confirm email" 꺼짐, 비밀번호 최소 길이 6 | 새 이메일로 가입 | 추가 입력 없이 게임이 시작된다(AC-004) | 직접 조작. 계정은 사용자가 준비하고 정리한다 |
