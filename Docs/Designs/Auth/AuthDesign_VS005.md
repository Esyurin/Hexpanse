# Auth Design — VS-005 만료된 토큰을 갱신하고 이어 가기

Level 2

공유 구조는 개요 문서 `AuthDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

플레이 중 토큰이 만료돼도 요청이 이어지고, 이어 갈 수 없으면 다시 로그인하게 한다.

- 요구사항: FR-009, FR-010(플레이 중) / EC-004, EC-005, EC-008, EC-009
- 완료 조건: AC-008, AC-016, AC-022, AC-023
- 시작 조건: 로그인한 상태에서 인증이 필요한 요청을 보냄
- 정상 동작: 401을 받으면 한 번 갱신하고 새 토큰으로 다시 보낸다. 갱신이 거부되면 안내가 있는 로그인 화면이 나온다.
- 제외: `/player` 데이터의 해석과 저장(HEX-4)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- `AuthSession`은 로그인과 갱신에 성공할 때, 세션을 지울 때 모두 세대 번호를 올린다. refresh token은 저장소에만 있다.
- `RestoreAsync`는 시작할 때 재시도 규칙으로 갱신한다. 그때는 게임 씬이 없어 인증이 필요한 요청이 없다.
- `IServerTransport`는 토큰을 보내지 않는다. 서버는 `Authorization: Bearer`를 읽고 CORS로 이 헤더를 허용한다.
- `GET /player`는 토큰이 유효하지 않으면 401 `session_invalid`, 인증 서비스가 불안정하면 503을 준다(VS-002).
- 로그아웃과 세션 거부 뒤에는 연결 화면이 바로 로그인 패널을 켠다(VS-004).
- `UniTask`는 한 번만 기다릴 수 있다. `UniTaskCompletionSource`의 작업은 여러 곳에서 기다릴 수 있다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Network/IServerTransport.cs`](../../../Assets/_Project/01_Scripts/Network/IServerTransport.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/UnityWebRequestTransport.cs`](../../../Assets/_Project/01_Scripts/Network/UnityWebRequestTransport.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/ServerResponse.cs`](../../../Assets/_Project/01_Scripts/Network/ServerResponse.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/ServerWakeUp.cs`](../../../Assets/_Project/01_Scripts/Network/ServerWakeUp.cs) | 수정(인자) |
| [`Assets/_Project/01_Scripts/Network/AuthSession.cs`](../../../Assets/_Project/01_Scripts/Network/AuthSession.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Auth/AuthMessages.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/AuthMessages.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Auth/LoginScreen.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/LoginScreen.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Auth/SessionExpiryHandler.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/SessionExpiryHandler.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeServerTransport.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeServerTransport.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionRequestTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionRequestTests.cs) | 생성 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(세션 만료 처리 추가) |

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
flowchart TD
    A[요청] --> B{응답이 401}
    B -->|아니요| Z[응답을 그대로 돌려줌]
    B -->|예| C{그사이 토큰이 바뀜}
    C -->|예| E[새 토큰으로 한 번 다시 보냄]
    C -->|아니요| D[진행 중인 갱신을 함께 기다림]
    D -->|성공| E
    D -->|401| X[세션 만료]
    D -->|그 밖의 실패| F[연결 실패로 알림, 세션 유지]
    E -->|또 401| X
    E -->|그 밖| Z
    X --> L[안내가 있는 로그인 화면]
```

1. **토큰을 담은 전송** — 전송이 access token을 받아 헤더에 넣는다.
2. **함께 쓰는 갱신** — 동시에 필요해도 갱신은 한 번만 보낸다.
3. **인증이 필요한 요청** — 401이면 갱신하고 한 번 다시 보낸다.
4. **세션 만료** — 한 번 알리고 게임 씬이 로그인 씬으로 이동한다.

설계 결정:

- 세대 번호는 로그인과 세션 삭제에서만 올린다. 갱신은 같은 계정의 토큰만 바꾸므로, 갱신 때문에 다른 요청의 응답을 버리지 않는다. 토큰이 바뀌었는지는 토큰 값으로 비교한다.
- 갱신은 기다리는 요청 하나가 취소돼도 계속한다. 다른 요청이 결과를 쓰고, 서버가 이미 바꾼 refresh token을 놓치지 않기 위해서다.
- refresh token을 메모리에도 둔다. 저장이 막힌 브라우저에서도 플레이 중 갱신이 된다(EC-006, ADR-003).
- 요청을 보낸 세션이 끝났으면 서버의 응답 대신 401을 돌려준다. 이전 계정의 응답이 다음 계정에 적용되지 않는다(EC-007).
- 갱신이 거부 말고 다른 이유로 실패하면 연결 실패로 알린다. 요청한 기능은 잠시 뒤 다시 보내면 되고, 그때 다시 갱신한다(EC-008).
- 로그인하지 않았으면 요청하지 않고 401을 돌려준다. 에디터에서 로그인을 생략했을 때 해당하며, 만료를 알리지 않아 씬을 오가지 않는다.
- 만료 이동은 게임 씬에서만 한다. 로그인 씬에서 요청을 보내게 되면(HEX-4) 호출자가 401을 보고 로그인 화면을 켠다.

## 4. 단계별 구현 가이드

### 4.1 토큰을 담은 전송 (흐름 1)

#### `IServerTransport` 수정

```csharp
UniTask<ServerResponse> GetAsync(string path, string accessToken, int timeoutSeconds, CancellationToken cancellationToken);
UniTask<ServerResponse> PostJsonAsync(string path, string jsonBody, string accessToken, int timeoutSeconds, CancellationToken cancellationToken);
```

토큰이 필요 없는 요청은 null을 넘긴다. 기존 호출(`ServerWakeUp`, `AuthSession`의 로그인·가입·갱신)과 테스트의 `FakeServerTransport`를 함께 고친다. `FakeServerTransport`는 받은 토큰을 모두 기록하고(`AccessTokens`), 붙잡아 둔 응답을 여러 개 만들 수 있게 한다.

#### `UnityWebRequestTransport` 수정

`SendAsync`에 토큰을 추가로 받아, 있으면 `Authorization` 헤더에 `Bearer`로 넣는다.

#### `ServerResponse`에 추가

```csharp
public static readonly ServerResponse Unauthorized; // 401, 빈 본문
public bool IsUnauthorized { get; }
```

### 4.2 함께 쓰는 갱신 (흐름 2)

#### `AuthSession` 수정

```csharp
private const int RequestTimeoutSeconds = 30;

private string _refreshToken;
private UniTaskCompletionSource<AuthFailure> _refreshInProgress;

public event Action Expired;

private void Expire();
private UniTask<ServerResponse> PostRefreshAsync(string refreshToken, int timeoutSeconds, CancellationToken cancellationToken);
private AuthFailure ApplyRefreshResponse(ServerResponse response, int generation);
private async UniTaskVoid RefreshAsync(UniTaskCompletionSource<AuthFailure> refresh);
private UniTask<AuthFailure> RefreshOnceAsync();
```

`ApplySession` 수정: 세대 번호를 올리지 않고 두 토큰을 메모리에 둔 뒤 저장한다. 세대 번호는 `LoginAsync`가 세션을 바꾸기 직전에 올린다.

`ClearSession` 수정: 메모리의 refresh token과 진행 중인 갱신의 참조도 비운다. 다음 계정의 요청이 이전 계정의 갱신을 기다리지 않는다.

`Expire`: 세션을 지우고(`ClearSession`) 만료를 알린다.

`ApplyRefreshResponse`: `RestoreAsync`에 있던 응답 처리를 옮긴 것이다. 세대가 바뀌었으면 세션 거부를 돌려주고 아무것도 바꾸지 않는다. 401이면 세션을 지운다(`ClearSession`). 순서와 결과는 VS-004와 같다.

`RestoreAsync` 수정: 요청을 보내고(`PostRefreshAsync`) 응답을 반영한다(`ApplyRefreshResponse`). 시작할 때의 거부는 만료로 알리지 않는다.

`RefreshAsync`:

1. 지금의 세대 번호를 기억하고 메모리의 refresh token으로 갱신을 한 번 요청한다(`PostRefreshAsync`). 취소하지 않는다.
2. 응답을 받은 직후 세대가 그대로인지 기억한다. 거부를 반영하면 세대가 바뀌어 나중에는 구분할 수 없다.
3. 응답을 반영한다(`ApplyRefreshResponse`).
4. 진행 중인 갱신이 아직 자신이면 참조를 비운다.
5. 2에서 세대가 그대로였고 갱신이 거부됐으면 만료를 알린다.
6. 기다리는 요청에 결과를 알린다.

`RefreshOnceAsync`: 진행 중인 갱신이 있으면 그 작업을 돌려준다. 없으면 새 갱신을 진행 중으로 등록한 뒤 시작하고(`RefreshAsync`), 등록한 갱신의 작업을 돌려준다. 갱신이 바로 끝나면 참조가 이미 비어 있으므로 필드를 다시 읽지 않는다.

### 4.3 인증이 필요한 요청 (흐름 3)

#### `AuthSession`에 추가

```csharp
private async UniTask<ServerResponse> SendAuthorizedAsync(Func<string, UniTask<ServerResponse>> sendWithToken, CancellationToken cancellationToken);
public UniTask<ServerResponse> GetAsync(string path, CancellationToken cancellationToken);
public UniTask<ServerResponse> PostJsonAsync(string path, string jsonBody, CancellationToken cancellationToken);
```

`SendAuthorizedAsync`:

1. 로그인하지 않았으면 요청하지 않고 401을 돌려준다.
2. 세대 번호와 지금의 토큰을 기억하고 요청한다.
3. 세대가 바뀌었으면 응답을 버리고 401을 돌려준다.
4. 401이 아니면 응답을 돌려준다.
5. 토큰이 그대로면 갱신을 함께 기다린다(`RefreshOnceAsync`). 이 요청이 취소되면 기다리기만 멈춘다. 세대가 바뀌었으면 401을, 갱신하지 못했으면 연결 실패를 돌려준다.
6. 새 토큰으로 한 번 다시 보낸다. 세대가 바뀌었으면 401을 돌려준다.
7. 또 401이고 토큰이 그대로면 세션을 만료시킨다(`Expire`).
8. 응답을 돌려준다.

`GetAsync`와 `PostJsonAsync`: 30초 제한으로 토큰을 담은 요청을 맡긴다(`SendAuthorizedAsync`).

#### EditMode 테스트

확인할 내용은 5장 S-01~S-07이다.

### 4.4 세션 만료 (흐름 4)

#### `AuthServices`에 추가

```csharp
private static bool s_hasExpiryNotice;

public static void LeaveExpiryNotice();
public static bool TakeExpiryNotice();
```

`LeaveExpiryNotice`는 로그인 화면에 보여 줄 만료 안내를 남기고, `TakeExpiryNotice`는 남아 있는지 돌려주며 지운다. 안내는 한 번만 보인다(ADR-001). Play를 시작할 때 비운다.

#### `AuthMessages`에 추가

```csharp
public const string SessionExpired = "다시 로그인해 주세요.";
```

#### `LoginScreen` 수정

`Start`에서 안내를 비우던 부분을, 만료 안내가 남아 있으면 표시하도록 바꾼다(`AuthServices.TakeExpiryNotice`).

#### `SessionExpiryHandler` 생성

```csharp
namespace Hexpanse.Game.Auth
{
    public sealed class SessionExpiryHandler : MonoBehaviour
    {
        private static void ReturnToLogin();
        private void OnEnable();
        private void OnDisable();
    }
}
```

`ReturnToLogin`: 만료 안내를 남기고(`AuthServices.LeaveExpiryNotice`) 로그인 씬을 연다.

`OnEnable`, `OnDisable`: 세션의 만료 알림을 구독하고 해제한다. 세션은 씬보다 오래 살아 해제가 필요하다.

#### 게임 씬 수정 (Unity 에디터 작업)

`Map`에 `SessionExpiryHandler`를 추가한다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구와 가짜 서버는 `AuthDesign_VS001.md` 5장과 같다. 가짜 서버는 `GET /player`에도 답하고 `Authorization` 헤더를 기록한다. S-09~S-11은 로컬 서버 사용을 켜고, 게임에 아직 `/player`를 부르는 코드가 없으므로 `script eval`로 요청을 보낸다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 로그인됨, 200 | GET과 POST 요청 | 보낸 토큰이 `access-1`이고 응답과 본문이 그대로다. 제한 시간은 30이다. 로그인·가입·갱신·`/time`은 토큰 없이 보낸다 | EditMode 테스트 |
| S-02 | 401 → 갱신 200 → 200 | 요청 | 갱신 1회, 다시 보낸 토큰이 `access-2`이고 200이다. 저장된 토큰이 새 값이다(AC-008) | EditMode 테스트 |
| S-03 | 요청 3개가 모두 401 | 갱신 응답을 붙잡아 두고 차례로 도착 | 갱신 1회, 세 요청 모두 새 토큰으로 성공한다(AC-016). 갱신이 끝난 뒤 도착한 401은 갱신 없이 다시 보낸다 | EditMode 테스트 |
| S-04 | ① 갱신 401 ② 갱신 200, 다시 보낸 요청도 401. 요청 3개 동시 | 요청 | 저장값이 지워지고 로그인되지 않으며 만료 알림은 1회다. ②의 갱신은 1회다(AC-008, AC-016) | EditMode 테스트 |
| S-05 | 갱신이 ① 연결 실패 ② 503 ③ 429 ④ 읽을 수 없는 200. 이후 200 | 요청 두 번 | 첫 요청은 연결 실패로 끝나고 세션과 저장값이 남으며 알림이 없다. 다음 요청 때 다시 갱신해 성공한다(AC-022) | EditMode 테스트 |
| S-06 | ① 요청 중 ② 갱신 중 ③ 다시 보낸 요청 중에 로그아웃하고 다른 계정으로 로그인 | 늦은 응답이 200과 401로 각각 도착 | 401을 돌려주고 새 계정의 세션과 저장값이 그대로다. 알림이 없다. 새 계정의 401은 새 갱신을 보낸다(EC-007) | EditMode 테스트 |
| S-07 | ① 로그인하지 않음 ② 갱신을 기다리던 요청 하나를 취소 ③ 저장 실패 | 요청 | ① 요청 0회, 401, 알림 없음 ② 취소한 요청만 취소 예외로 끝나고 다른 요청은 성공한다 ③ 갱신이 메모리의 토큰으로 성공한다 | EditMode 테스트 |
| S-08 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 | 오류 0, 위반 0, 전체 통과 | 재컴파일, `dotnet format`, 테스트 실행 |
| S-09 | 게임 화면. 가짜 서버: `/player`가 401 다음 200 | `GET /player` 요청 | `/player`, `/auth/refresh`, `/player` 순서이고 두 번째 `/player`의 토큰이 새 값이다. 씬이 바뀌지 않는다(AC-008) | `script eval`, 요청 기록 |
| S-10 | 게임 화면, 인구 1 이상. 가짜 서버 꺼짐 | `GET /player` 요청 | 연결 실패를 돌려주고 씬과 저장값이 그대로다. 요청 뒤에도 돈이 늘어난다(AC-022). 갱신이 실패하는 경로는 S-05가 확인한다 | `script eval` |
| S-11 | 게임 화면. 가짜 서버: `/player`와 갱신이 401 | `GET /player` 3개를 동시에 요청. 이어서 로그인하고, 로그아웃해 다시 로그인 화면을 연다 | `다시 로그인해 주세요.`가 있는 로그인 화면이 나오고 저장값이 비어 있다. 콘솔 오류가 없다. 두 번째 로그인 화면에는 안내가 없다(AC-023) | `script eval`, 콘솔 조회 |
| S-12 | Web 빌드, 가짜 응답 | 가입 → 새로고침 → 로그아웃 | VS-004의 S-14와 같다 | 브라우저 자동화 |
