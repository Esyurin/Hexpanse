# Auth Design — VS-004 자동 로그인과 로그아웃

Level 2

공유 구조는 개요 문서 `AuthDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

다시 접속하면 바로 게임이 시작되고, 로그아웃해서 계정을 바꿀 수 있다.

- 요구사항: FR-007, FR-008, FR-010(시작할 때), FR-011 / EC-006, EC-007, EC-011 / NFR-003
- 완료 조건: AC-007, AC-009, AC-010, AC-017, AC-018, AC-021(빌드)
- 시작 조건: 로그인 씬이 열림, 또는 게임 화면에서 로그아웃 버튼을 누름
- 정상 동작: 저장된 세션이 있으면 로그인 화면 없이 게임이 시작된다. 로그아웃하면 세션이 지워지고 로그인 화면이 나온다.
- 제외: 플레이 중의 401 처리(VS-005), 로그아웃 전 저장(HEX-4)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- `AuthSession`은 로그인 응답에서 access token만 읽어 메모리에 둔다. 서버의 로그인과 갱신은 같은 형식(`email`, `access_token`, `refresh_token`)으로 응답한다.
- `ConnectionScreen`은 서버가 응답하면 로그인 패널을 켠다. `StartupRetry`는 보낼 요청을 밖에서 받는다.
- 갱신이 거부되면 서버는 401 `session_invalid`를, 일시 오류면 503을 준다(VS-002). VS-002의 서버가 배포되기 전에는 인증 서비스가 돌려준 오류를 대부분 401로 주므로, 일시 오류에도 세션이 지워질 수 있다.
- `SampleScene`에는 `EventSystem`이 없고 `Hud` 캔버스에는 `GraphicRaycaster`가 없다. HUD 텍스트의 Raycast Target은 모두 꺼져 있다. `MapPointerInput`은 누르기 시작할 때와 휠에서 포인터가 UI 위인지 확인한다.
- `PlayerPrefs`는 용량을 넘기면 값을 넣을 때 `PlayerPrefsException`을 던진다. Web에서는 `Save`를 불러야 브라우저 저장소에 쓰기 시작하고, 브라우저가 IndexedDB를 막으면 예외 없이 메모리에만 남는다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Network/ISessionStore.cs`](../../../Assets/_Project/01_Scripts/Network/ISessionStore.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/PlayerPrefsSessionStore.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerPrefsSessionStore.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/AuthDtos.cs`](../../../Assets/_Project/01_Scripts/Network/AuthDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/AuthFailure.cs`](../../../Assets/_Project/01_Scripts/Network/AuthFailure.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/AuthSession.cs`](../../../Assets/_Project/01_Scripts/Network/AuthSession.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/ServerWakeUp.cs`](../../../Assets/_Project/01_Scripts/Network/ServerWakeUp.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Auth/ConnectionScreen.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/ConnectionScreen.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Auth/LogoutButton.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/LogoutButton.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeServerTransport.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeServerTransport.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeSessionStore.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeSessionStore.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionRestoreTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionRestoreTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/ServerWakeUpTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/ServerWakeUpTests.cs) | 수정 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(로그아웃 버튼, `EventSystem`, `GraphicRaycaster`) |

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
flowchart TD
    A[로그인 씬] --> W{서버가 응답한 적 있음}
    W -->|아니요| K[서버 깨우기]
    K -->|실패| R[다시 시도 버튼]
    K -->|응답| S
    W -->|예| S{저장된 세션}
    S -->|없음| L[로그인 화면]
    S -->|있음| F[재시도하며 갱신]
    F -->|성공| G[게임]
    F -->|401| L
    F -->|그 밖의 실패| R
    R -->|버튼| W
    G -->|로그아웃| A
```

1. **세션 저장** — 로그인과 갱신에 성공할 때마다 refresh token을 새 값으로 바꾼다.
2. **세션 복원** — 저장된 토큰으로 갱신하고 결과를 구분한다.
3. **시작 흐름 연결** — 연결 화면이 복원 결과에 따라 게임, 로그인, 다시 시도로 나눈다.
4. **로그아웃** — 세션을 지우고 로그인 씬을 연다.

설계 결정:

- 저장소는 실패를 밖으로 던지지 않는다고 약속한다. 저장에 실패해도 메모리의 세션으로 진행하고, 세션은 저장 결과를 신경 쓰지 않는다(EC-006).
- 깨진 저장값은 따로 검사하지 않는다. 서버가 401로 거부하면 지워지고 로그인 화면이 나온다. 빈 값만 세션이 없는 것으로 본다.
- 복원을 기다리는 동안 세션이 바뀌면 그 응답은 버린다. 세션이 바뀔 때마다 세대 번호를 올려 구분한다(ADR-002, EC-007).
- 갱신이 429나 500으로 실패해도 세션을 지우지 않고 이유와 다시 시도 버튼을 보여 준다(Spec 5.2).
- 한 번 응답한 서버는 앱이 켜져 있는 동안 다시 깨우지 않는다. 로그아웃하면 바로 로그인 화면이 나온다(Spec 5.1). 그사이 서버가 다시 잠들어도 로그인 요청이 60초까지 기다린다.
- 에디터에서 로그인 생략을 켠 채 로그아웃하면 게임이 새로 시작된다. 생략 옵션의 뜻과 맞아 따로 처리하지 않는다.

## 4. 단계별 구현 가이드

### 4.1 세션 저장 (흐름 1)

#### `ISessionStore`, `PlayerPrefsSessionStore` 생성

```csharp
public interface ISessionStore
{
    string LoadRefreshToken();
    void SaveRefreshToken(string refreshToken);
    void Clear();
}

public sealed class PlayerPrefsSessionStore : ISessionStore
{
    private const string RefreshTokenKey = "Hexpanse.RefreshToken";
}
```

- `LoadRefreshToken`: 저장된 값을, 없으면 빈 글자를 돌려준다.
- `SaveRefreshToken`: 값을 넣고 바로 저장을 요청한다. 저장할 수 없다는 예외는 삼킨다. 토큰은 로그에 남기지 않는다. 이때 이전 토큰이 남아 있을 수 있고, 다음 접속에서 서버가 거부하면 로그인 화면이 나온다.
- `Clear`: 값을 지우고 바로 저장을 요청한다.

#### `AuthDtos` 수정

`SessionResponseDto`에 `refresh_token`을 추가한다.

#### `AuthSession` 수정

```csharp
private readonly ISessionStore _store;
private int _generation;

public AuthSession(IServerTransport transport, ISessionStore store);

private static bool TryReadSession(string body, out SessionResponseDto session); // TryReadAccessToken을 대신한다
private void ApplySession(SessionResponseDto session);
```

`TryReadSession`: 본문을 읽을 수 있고 두 토큰이 모두 비어 있지 않으면 참이다.

`ApplySession`:

1. 세대 번호를 올린다.
2. access token을 메모리에 두고 refresh token을 저장한다(`ISessionStore.SaveRefreshToken`).

`LoginAsync` 수정: 응답을 읽고(`TryReadSession`) 세션을 바꾼다(`ApplySession`).

테스트의 `FakeSessionStore`도 이 단계에서 만들고 `AuthSessionTests`의 생성자 호출을 고친다. 저장된 값을 보여 주고, 저장하지 못하는 상태를 흉내 낸다. S-01을 여기서 확인한다.

#### `AuthServices` 수정

세션을 만들 때 `PlayerPrefsSessionStore`를 넘긴다.

### 4.2 세션 복원 (흐름 2)

#### `AuthFailure`에 추가

```csharp
SessionRejected,
```

#### `AuthDtos`에 추가

```csharp
internal sealed class RefreshRequestDto // refresh_token
```

다른 DTO처럼 `[Preserve]`를 붙여 IL2CPP 빌드에서 지워지지 않게 한다.

#### `AuthSession`에 추가

```csharp
private const string RefreshPath = "/auth/refresh";

public bool HasStoredSession { get; }

private void ClearSession();
public async UniTask<AuthFailure> RestoreAsync(StartupRetry retry, CancellationToken cancellationToken);
public void LogOut();
```

`HasStoredSession`: 저장된 refresh token이 비어 있지 않으면 참이다.

`ClearSession`: 세대 번호를 올리고 메모리의 토큰과 저장된 토큰을 지운다(`ISessionStore.Clear`).

`RestoreAsync`:

1. 저장된 refresh token과 지금의 세대 번호를 기억한다.
2. 재시도 규칙으로 갱신을 요청한다(`StartupRetry.SendAsync`).
3. 기다리는 동안 세대가 바뀌었으면 응답을 버리고 세션 거부를 돌려준다. 저장소는 건드리지 않는다.
4. 401이면 세션을 지우고(`ClearSession`) 세션 거부를 돌려준다.
5. 그 밖의 실패면 세션을 남기고 이유를 돌려준다(`AuthErrorParser.Parse`).
6. 응답을 읽을 수 없으면 세션을 남기고 알 수 없음을 돌려준다(`TryReadSession`).
7. 새 세션으로 바꾸고(`ApplySession`) 실패 없음을 돌려준다.

`LogOut`: 세션을 지운다(`ClearSession`). 서버의 토큰은 무효화하지 않는다(FR-011).

#### EditMode 테스트

`FakeServerTransport`는 응답을 붙잡아 두었다가 나중에 줄 수 있게 한다(`HoldNextResponse`). 확인할 내용은 5장 S-02~S-05다.

### 4.3 시작 흐름 연결 (흐름 3)

#### `AuthServices` 수정

```csharp
private static StartupRetry s_startupRetry;

public static StartupRetry StartupRetry { get; }
```

서버 깨우기와 세션 복원이 같은 규칙을 쓴다. Play를 시작할 때 함께 비운다.

#### `ServerWakeUp`에 추가

```csharp
private bool _isAwake;
```

`WaitUntilAwakeAsync` 수정: 이미 응답한 적이 있으면 요청하지 않고 참을 돌려준다. 성공하면 기억한다. S-15를 확인한다.

#### `ConnectionScreen` 수정

```csharp
private void ShowFailure(AuthFailure failure);
private void ShowLogin();
```

`ShowFailure`: 이유(`AuthMessages.For`)와 다시 시도 버튼을 보여 준다.

`ShowLogin`: 연결 패널을 끄고 로그인 패널을 켠다.

`ConnectAsync` 수정:

1. 다시 시도 버튼을 숨기고 서버 연결 중 문구를 표시한다.
2. 서버가 깨어날 때까지 기다린다(`ServerWakeUp.WaitUntilAwakeAsync`). 실패하면 연결 실패를 보여 주고 종료한다(`ShowFailure`).
3. 저장된 세션이 없으면 로그인 화면을 보여 주고 종료한다(`ShowLogin`).
4. 세션을 복원한다(`AuthSession.RestoreAsync`).
5. 성공하면 게임 씬을 열고, 거부됐으면 로그인 화면을 보여 준다(`ShowLogin`). 그 밖에는 이유를 보여 준다(`ShowFailure`).

자동 로그인하는 동안 로그인 패널은 켜지지 않는다.

### 4.4 로그아웃 (흐름 4)

#### `LogoutButton` 생성

```csharp
namespace Hexpanse.Game.Auth
{
    [RequireComponent(typeof(Button))]
    public sealed class LogoutButton : MonoBehaviour
    {
        private static void LogOut();
        private void Awake();
    }
}
```

`LogOut`: 로그아웃하고(`AuthSession.LogOut`) 로그인 씬을 연다. 지도와 경제의 상태는 게임 씬과 함께 사라진다(ADR-001).

`Awake`: 버튼 클릭에 로그아웃을 연결한다(`LogOut`).

#### 게임 씬 수정 (Unity 에디터 작업)

1. `EventSystem`과 `InputSystemUIInputModule`을 추가하고 기본 UI 액션을 연결한다.
2. `Hud`에 `GraphicRaycaster`를 추가한다. 텍스트는 Raycast Target이 꺼져 있어 지도 클릭을 막지 않는다.
3. `Hud`의 오른쪽 아래에 `LogoutButton`(글자 `로그아웃`, Navigation None)을 두고 컴포넌트를 추가한다. 위쪽은 확장 문구가 길어지면 겹친다. 라벨의 Raycast Target은 끈다.

### 4.5 Web 빌드 확인

배포 서버에 계정을 만들지 않도록, 빌드를 로컬에서 열고 브라우저 자동화로 배포 서버의 응답을 가짜로 바꾼다. 빌드 자체는 배포용과 같다. 로그인 생략 옵션을 켠 채로 빌드해 옵션이 빌드에 영향을 주지 않는지도 함께 본다. 도구와 가짜 응답은 저장소 밖에 둔다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구와 가짜 서버는 `AuthDesign_VS001.md` 5장과 같다. 가짜 서버는 `/auth/refresh`에도 답한다. S-07~S-13은 로컬 서버 사용을 켠다. 시작하기 전에 저장된 refresh token을 비우고, 끝나면 다시 비운다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 로그인 200. ① 저장 가능 ② 저장 실패 | 로그인 | ① refresh token만 저장된다 ② 예외 없이 로그인된다(AC-017) | EditMode 테스트 |
| S-02 | 저장값 `refresh-1`, 갱신 200(`refresh-2`) | 복원을 두 번 | 로그인됨, 저장값이 새 값으로 바뀐다. 두 번째 요청의 본문은 `refresh-2`다(FR-008) | EditMode 테스트 |
| S-03 | 갱신이 401 | 복원 | 세션 거부, 저장값이 지워지고 로그인되지 않는다. 요청 1회 | EditMode 테스트 |
| S-04 | 갱신이 ① 계속 503 ② 연결 실패 뒤 200 ③ 429 ④ 500 ⑤ 200에 읽을 수 없는 본문 | 복원 | ②는 성공한다. 나머지는 이유를 돌려주고 저장값이 남는다. ③④⑤는 요청 1회다(AC-009) | EditMode 테스트 |
| S-05 | 갱신 응답을 붙잡아 둠 | 복원 시작 → 로그아웃 → ① 200 ② 401 도착. 로그아웃 뒤 다른 계정으로 로그인한 경우도 확인 | 저장값이 비어 있고 로그인되지 않는다. 다른 계정의 세션은 그대로다(AC-018) | EditMode 테스트 |
| S-06 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 | 오류 0, 위반 0, 전체 통과 | 재컴파일, `dotnet format`, 테스트 실행 |
| S-07 | 저장된 세션 없음 | 로그인 → Play 재시작을 두 번 | 두 번 모두 로그인 패널이 켜지지 않고 `SampleScene`이 열린다. 갱신 요청의 토큰이 매번 직전 응답의 값이다. 저장된 값은 refresh token뿐이다(AC-007) | `script eval`, 요청 기록 |
| S-08 | S-07에 이어서 | 수도를 클릭해 인구를 늘린다. 카메라를 옮겨 로그아웃 버튼 아래에 타일이 오게 하고, 그 좌표에서 타일이 잡히는지 확인한 뒤 버튼을 가상 마우스로 클릭 | 지도의 타일 클릭 알림이 0회다. 로그인 화면이 나오고 `/time`과 `/auth/refresh`를 요청하지 않는다. 저장값이 비어 있다. 다른 이메일로 로그인하면 인구 0, 타일 1이다(AC-010) | `script eval`(가상 마우스), 요청 기록 |
| S-09 | S-08에서 로그아웃한 뒤 | Play 재시작 | 로그인 패널이 켜진다(AC-010) | `script eval` |
| S-10 | 저장값이 깨진 글자, 갱신 401 | Play 시작 | 로그인 패널이 켜지고 콘솔 오류가 없다. 저장값이 비어 있다(AC-017) | `script eval`, 콘솔 조회 |
| S-11 | 저장값 있음. 가짜 서버: 갱신이 ① 503 두 번 뒤 200 ② 429 | Play 시작 | ① `서버 연결 중`이 이어지다 게임이 열린다 ② 한도 초과 문구와 버튼이 나오고 저장값이 남는다. 서버를 정상으로 바꾸고 버튼을 누르면 게임이 열린다(AC-009) | `script eval` |
| S-12 | 게임 화면 | 드래그, 휠, HUD 텍스트와 겹친 타일 클릭 | 카메라가 움직이고 줌이 바뀐다. 겹친 타일을 클릭하면 타일 클릭 알림이 1회 온다 | `script eval`(가상 마우스) |
| S-13 | 1920×1080 | 게임 화면 표시 | 로그아웃 버튼이 보이고 HUD와 겹치지 않는다 | Game 뷰 캡처 |
| S-14 | 로그인 생략을 켠 채 만든 Web 빌드, 가짜 응답 | 브라우저에서 열기 → 가입 → 새로고침 두 번 → 로그아웃 → 새로고침 | 처음에 로그인 화면이 나온다(AC-021). 가입하면 게임이 열린다. 새로고침하면 직전 응답의 refresh token을 담은 갱신 요청이 가고 로그인 화면 없이 게임이 열린다. 로그아웃 뒤에는 로그인 화면이다(NFR-003). 브라우저 콘솔에 비밀번호와 토큰이 없다 | 브라우저 자동화의 요청 기록과 화면 캡처 |
| S-15 | `/time`이 ① 200 ② 500 | 서버 깨우기를 두 번 | ① 두 번 모두 참이고 요청은 1회다 ② 두 번 모두 요청한다 | EditMode 테스트 |
| S-16 | S-14의 빌드, 브라우저의 IndexedDB를 막음 | 로그인 → 새로고침 | 게임이 열린다. 새로고침하면 로그인 화면이 나온다(AC-017) | 브라우저 자동화 |

수동 확인:

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| M-01 [수동 확인] | 서버 배포(T-013)를 마친 뒤 itch.io에 올린 Web 빌드, 실제 계정 | 로그인 → 새로고침 → 로그아웃. 두 브라우저에서 같은 계정으로 로그인 | 새로고침하면 바로 게임이 열리고, 두 브라우저 모두 게임이 시작된다(NFR-003, AC-024) | 직접 조작 |
