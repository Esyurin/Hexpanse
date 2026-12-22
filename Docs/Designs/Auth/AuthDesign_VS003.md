# Auth Design — VS-003 서버가 깨어날 때까지 기다리기

Level 2

공유 구조는 개요 문서 `AuthDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

서버가 잠들어 있거나 연결되지 않을 때 유저가 상황을 알고 다시 시도할 수 있다.

- 요구사항: FR-001, FR-002
- 완료 조건: AC-001, AC-002
- 시작 조건: 로그인 씬이 열림
- 정상 동작: "서버 연결 중"이 보이고, 서버가 응답하면 로그인 화면이 나온다. 약 90초 동안 연결되지 않으면 안내와 "다시 시도" 버튼이 나온다.
- 제외: 서버 시각의 사용, 플레이 중 재시도, 저장된 세션의 갱신(VS-004)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- 빌드의 첫 씬은 `LoginScene`이고 `LoginCanvas`에 `Form`, `Message`, `LoginScreen`이 있다. `LoginScreen.Start`가 게임에 들어갈 수 있으면 게임 씬을 연다.
- `IServerTransport`에는 POST만 있다. 연결 실패와 시간 초과는 상태 코드 0으로 온다.
- `GET /time`은 인증 없이 200과 `now`를 준다. 이 VS는 상태 코드만 쓴다.
- 서버는 무료 플랜이라 잠들어 있으면 첫 요청의 응답이 늦다. 배포 서버가 깨어 있을 때의 응답은 약 0.4초였다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Network/IServerTransport.cs`](../../../Assets/_Project/01_Scripts/Network/IServerTransport.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/UnityWebRequestTransport.cs`](../../../Assets/_Project/01_Scripts/Network/UnityWebRequestTransport.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/ServerResponse.cs`](../../../Assets/_Project/01_Scripts/Network/ServerResponse.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/AuthErrorParser.cs`](../../../Assets/_Project/01_Scripts/Network/AuthErrorParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/IClock.cs`](../../../Assets/_Project/01_Scripts/Network/IClock.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/RealtimeClock.cs`](../../../Assets/_Project/01_Scripts/Network/RealtimeClock.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/StartupRetry.cs`](../../../Assets/_Project/01_Scripts/Network/StartupRetry.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/ServerWakeUp.cs`](../../../Assets/_Project/01_Scripts/Network/ServerWakeUp.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Auth/ConnectionScreen.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/ConnectionScreen.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Auth/LoginScreen.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/LoginScreen.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeServerTransport.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeServerTransport.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeClock.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/FakeClock.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/StartupRetryTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/StartupRetryTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/ServerWakeUpTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/ServerWakeUpTests.cs) | 생성 |
| `Assets/_Project/00_Scenes/LoginScene.unity` | 수정(연결 패널, 로그인 패널) |

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant C as ConnectionScreen
    participant W as ServerWakeUp
    participant R as StartupRetry
    participant T as IServerTransport
    C->>C: 게임에 들어갈 수 있으면 게임 씬
    C->>W: 깨어날 때까지 기다리기
    W->>R: GET /time을 재시도 규칙으로
    loop 일시 오류이고 90초 안
        R->>T: GET /time
        T-->>R: 응답
        R->>R: 3초 대기
    end
    R-->>C: 마지막 응답의 성공 여부
    Note over C: 성공하면 로그인 패널, 실패하면 다시 시도 버튼
```

1. **GET 요청** — 전송이 본문 없는 GET을 보낸다.
2. **재시도 규칙** — 일시 오류만 다시 시도하고 약 90초에서 멈춘다.
3. **서버 깨우기** — `GET /time`에 재시도 규칙을 적용한다.
4. **연결 화면** — 결과에 따라 로그인 화면이나 다시 시도 버튼을 보여 준다.

설계 결정:

- 재시도 규칙은 요청의 종류를 모른다. 보낼 요청을 밖에서 받아 VS-004의 토큰 갱신에도 쓸 수 있다(Spec 5.4).
- 시간과 대기는 인터페이스로 받아 테스트가 실제로 기다리지 않는다(ADR-002).
- 한 요청은 30초까지 기다리고, 남은 시간이 더 짧으면 그만큼만 기다린다. 응답 없는 연결 하나가 90초를 모두 쓰지 않고 전체 시간도 지킨다.
- 로그인 화면은 별도 패널에 두고 연결된 뒤에 켠다. `LoginScreen`의 시작 처리가 그때 실행되므로, 기다리는 동안 키 입력이 폼으로 가지 않는다.

## 4. 단계별 구현 가이드

### 4.1 GET 요청 (흐름 1)

#### `IServerTransport`에 추가

```csharp
UniTask<ServerResponse> GetAsync(string path, int timeoutSeconds, CancellationToken cancellationToken);
```

#### `UnityWebRequestTransport` 수정

```csharp
private static async UniTask<ServerResponse> SendAsync(UnityWebRequest request, int timeoutSeconds, CancellationToken cancellationToken);
public UniTask<ServerResponse> GetAsync(string path, int timeoutSeconds, CancellationToken cancellationToken);
```

`SendAsync`: 기존 `PostJsonAsync`에서 요청을 보내고 응답으로 바꾸는 부분을 옮긴다. 요청의 해제도 여기서 한다.

`GetAsync`와 `PostJsonAsync`: 각자의 요청을 만들어 맡긴다(`SendAsync`).

테스트의 `FakeServerTransport`에도 GET을 추가한다. 인터페이스를 구현하므로 같은 단계에서 고쳐야 컴파일된다.

### 4.2 재시도 규칙 (흐름 2)

#### `ServerResponse`에 추가

```csharp
public bool IsTemporaryFailure { get; }
```

연결 실패(0), 502, 503, 504면 참이다(Spec 5.2). `AuthErrorParser.Parse`의 같은 조건도 이 값으로 바꾼다.

#### `IClock`, `RealtimeClock` 생성

```csharp
public interface IClock
{
    double NowSeconds { get; }
    UniTask DelayAsync(double seconds, CancellationToken cancellationToken);
}

public sealed class RealtimeClock : IClock
```

`RealtimeClock`은 게임의 시간 배율과 무관한 실제 시간을 쓴다.

#### `StartupRetry` 생성

```csharp
public sealed class StartupRetry
{
    private const double TimeLimitSeconds = 90d;
    private const double RetryIntervalSeconds = 3d;
    private const int MinRequestTimeoutSeconds = 1;
    private const int MaxRequestTimeoutSeconds = 30;

    private readonly IClock _clock;

    public StartupRetry(IClock clock);

    public async UniTask<ServerResponse> SendAsync(Func<int, CancellationToken, UniTask<ServerResponse>> sendRequest, CancellationToken cancellationToken);
}
```

`SendAsync`: 요청 함수는 제한 시간(초)과 취소 토큰을 받는다.

1. 끝낼 시각을 지금부터 90초 뒤로 정한다.
2. 남은 시간과 30초 중 짧은 쪽을 올림해 제한 시간으로 요청한다. 최소 1초다. Web에서 탭이 숨겨지면 대기가 끝낼 시각을 넘길 수 있고, `UnityWebRequest`는 제한 시간이 0이면 무제한으로 기다리기 때문이다.
3. 일시 오류가 아니면 응답을 그대로 돌려준다. 성공과 거부가 모두 여기에 해당한다.
4. 간격만큼 기다리면 끝낼 시각에 닿거나 넘으면 마지막 응답을 돌려준다.
5. 3초를 기다리고 2번으로 돌아간다.

취소되면 요청이나 대기에서 취소 예외로 끝난다.

### 4.3 서버 깨우기 (흐름 3)

#### `ServerWakeUp` 생성

```csharp
public sealed class ServerWakeUp
{
    private const string TimePath = "/time";

    private readonly IServerTransport _transport;
    private readonly StartupRetry _retry;

    public ServerWakeUp(IServerTransport transport, StartupRetry retry);

    public async UniTask<bool> WaitUntilAwakeAsync(CancellationToken cancellationToken);
}
```

`WaitUntilAwakeAsync`: 서버 시각을 재시도 규칙으로 요청하고(`StartupRetry.SendAsync`, `IServerTransport.GetAsync`), 마지막 응답이 성공이면 참을 돌려준다. 500이나 404처럼 재시도하지 않는 실패도 거짓이다. 유저가 할 수 있는 일은 같으므로 화면은 구분하지 않는다.

#### `AuthServices` 수정

```csharp
private static IServerTransport s_transport;
private static ServerWakeUp s_wakeUp;

private static IServerTransport Transport { get; }
public static ServerWakeUp WakeUp { get; }
```

세션과 서버 깨우기가 같은 전송을 쓴다. 처음 쓸 때 만들고, Play를 시작할 때 모두 비운다. 비우는 메서드는 `ResetServices`로 이름을 바꾼다.

#### EditMode 테스트

`FakeClock`은 대기하면 시간을 바로 앞당기고 대기한 시간을 기록한다. 취소된 토큰이면 취소로 끝나고, 대기가 요청보다 길어지는 상황을 만들 수 있다. 확인할 내용은 5장 S-01~S-04다.

### 4.4 연결 화면 (흐름 4)

#### `ConnectionScreen` 생성

```csharp
namespace Hexpanse.Game.Auth
{
    public sealed class ConnectionScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _connectionPanel;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private Button _retryButton;
        [SerializeField] private GameObject _loginPanel;

        private async UniTaskVoid ConnectAsync();
        private void Start();
    }
}
```

`ConnectAsync`:

1. 다시 시도 버튼을 숨기고 서버 연결 중 문구를 표시한다.
2. 서버가 깨어날 때까지 기다린다(`ServerWakeUp.WaitUntilAwakeAsync`). 컴포넌트가 파괴되면 취소된다.
3. 실패하면 연결 실패 문구(`AuthMessages.For`)와 다시 시도 버튼을 보여 주고 종료한다.
4. 연결 패널을 끄고 로그인 패널을 켠다.

`Start`:

1. 게임에 들어갈 수 있으면 게임 씬을 열고 종료한다.
2. 다시 시도 버튼에 연결을 등록하고 연결을 시작한다(`ConnectAsync`).

버튼은 연결하는 동안 숨겨져 있어 연결이 겹치지 않는다.

#### `AuthMessages`

문구를 추가하지 않는다. 버튼의 `다시 시도`는 씬에 둔다.

#### `LoginScreen` 수정

`Start`의 게임 진입 판단을 지운다. 연결 화면이 먼저 판단한다.

#### 로그인 씬 수정 (Unity 에디터 작업)

1. `LoginCanvas` 아래에 화면 전체 크기의 `LoginPanel`을 만들고 `Form`, `Message`, `LoginScreen`을 옮긴다. 연결된 필드를 유지하고 패널은 꺼 둔다.
2. 화면 전체 크기의 `ConnectionPanel`을 만들고 가운데에 `Status`, 그 아래에 `RetryButton`(글자 `다시 시도`, Navigation None)을 둔다. 버튼은 꺼 두고 `Status`의 처음 글자는 `서버 연결 중`이다.
3. `LoginCanvas`에 `ConnectionScreen`을 추가하고 필드 4개를 연결한다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구와 가짜 서버는 `AuthDesign_VS001.md` 5장과 같다. 가짜 서버는 `GET /time`에도 답한다. S-06~S-09와 S-12는 로컬 서버 사용을 켠다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 가짜 시간, 0·502·503·504 다음 200 | 재시도 규칙으로 요청 | 요청 5회, 대기는 3초씩 4번, 결과 200 | EditMode 테스트 |
| S-02 | 항상 연결 실패. ① 바로 실패 ② 요청마다 제한 시간을 모두 씀 ③ 대기가 200초 걸림 | 재시도 규칙으로 요청 | 결과는 연결 실패다. 끝난 시각이 ① 84~90초 ② 90초 이하(제한 시간 올림 1초 이내)다. ②의 제한 시간은 30, 30, 남은 시간 순이다. ③ 대기가 길어져 끝낼 시각을 넘기면 제한 시간 1초로 한 번 더 요청하고 끝난다 | EditMode 테스트 |
| S-03 | 400, 401, 404, 429, 500 | 재시도 규칙으로 요청 | 요청 1회, 대기 0번 | EditMode 테스트 |
| S-04 | ① 요청 중 취소되고 일시 오류가 옴 ② `/time`이 503 다음 200 ③ 500 | ① 재시도 규칙 ②③ 서버 깨우기 | ① 대기에서 취소 예외로 끝나고 요청은 1회다 ② 참, `/time` 2회 ③ 거짓, 1회 | EditMode 테스트 |
| S-05 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 | 오류 0, 위반 0, 전체 통과 | 재컴파일, `dotnet format`, 테스트 실행 |
| S-06 | 가짜 서버: `/time`이 3초 뒤 200 | `LoginScene`에서 Play 시작 | 응답할 때까지 `서버 연결 중`만 보이고 로그인 패널은 꺼져 있다. 응답하면 로그인 패널이 켜지고 이메일 칸에 포커스가 있다(AC-001) | `script eval` |
| S-07 | 가짜 서버 꺼짐 | Play를 시작해 기다린 뒤, 가짜 서버를 켜고 버튼 클릭 | 약 90초 뒤 연결 실패 문구와 버튼이 나온다. 클릭하면 버튼이 사라지고 로그인 패널이 나온다(AC-002) | `script eval`, 경과 시간 측정 |
| S-08 | 가짜 서버: `/time`이 503 두 번 뒤 200 | Play 시작 | `/time` 3회 뒤 로그인 패널이 나온다 | `script eval`, 요청 기록 |
| S-09 | S-08에 이어서 | 틀린 비밀번호로 로그인한 뒤 가입 | VS-001, VS-002와 같이 안내가 나오고 `SampleScene`이 열린다 | `script eval` |
| S-10 | 로그인 생략 켜짐, 가짜 서버 꺼짐 | `LoginScene`에서 Play 시작 | 요청 없이 `SampleScene`이 열린다(AC-021) | `script eval` |
| S-11 | 1920×1080 | 연결 중과 실패 화면 표시 | 겹치거나 잘리는 글자와 네모가 없다 | Game 뷰 캡처 |
| S-12 | 가짜 서버: `/time` 첫 요청은 45초 동안 응답하지 않고 두 번째는 바로 200 | Play 시작 | 약 33초 뒤 로그인 패널이 나오고 `/time`은 2회다 | `script eval`, 요청 기록 |
