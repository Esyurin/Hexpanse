# PlayerData Design — VS-003 불러오지 못하면 다시 시도하거나 로그아웃하기

Level 2

공유 구조는 개요 문서 `PlayerDataDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

불러오기에 실패해도 유저가 상황을 알고 다음 행동을 고르게 한다.

- 요구사항: FR-003, FR-004 / EC-005(불러오기), EC-009
- 완료 조건: AC-005, AC-006
- 시작 조건: 로그인한 뒤 유저 데이터를 불러오는 중
- 정상 동작: 일시 오류는 약 90초 동안 자동으로 다시 시도한다. 그래도 실패하거나 데이터를 쓸 수 없으면 이유에 맞는 안내와 「다시 시도」, 「로그아웃」 버튼을 보여 준다.
- 제외: 새로 시작하기(만들지 않음), 로그아웃 전 저장(VS-004)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- `PlayerDataLoader`는 한 번만 요청하고, 요청 실패와 읽을 수 없는 데이터를 모두 `Failed`로 돌려준다. `MapBootstrap`은 두 경우와 복원 거부에 같은 안내를 보여 준다.
- `StartupRetry`는 0·502·503·504 응답이면 3초 간격으로 약 90초까지 다시 보낸다. 요청마다 남은 시간에 맞춘 제한 시간(최대 30초)을 넘겨준다.
- `AuthSession.GetAsync`의 제한 시간은 30초로 고정돼 있다. 부르는 곳은 `PlayerDataLoader`와 테스트뿐이다. 토큰을 갱신하지 못하면 연결 실패(0)를 돌려준다.
- 저장 규칙(`PlayerDataSaver`)은 복원에 성공한 뒤에만 만든다. 실패 화면에서는 저장 요청이 나갈 길이 없다.
- `LogoutButton`은 저장하지 않고 세션을 지운 뒤 로그인 씬을 연다. 어느 버튼에 붙여도 동작한다.
- 새 문구의 글자는 폰트에 이미 있다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Network/AuthSession.cs`](../../../Assets/_Project/01_Scripts/Network/AuthSession.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerLoadResult.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerLoadResult.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataLoader.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataLoader.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerLoadScreen.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerLoadScreen.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionRequestTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/AuthSessionRequestTests.cs) | 수정 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(버튼) |

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
flowchart TD
    A[불러오는 중] --> R[요청]
    R -->|일시 오류, 90초 안| R
    R -->|90초 지남, 거부·500| U[불러오지 못했다는 안내]
    R -->|읽을 수 없음| B[읽을 수 없다는 안내]
    R -->|성공| C{복원}
    C -->|거부| B
    C -->|성공| G[게임 시작]
    U --> S{버튼}
    B --> S
    S -->|다시 시도| A
    S -->|로그아웃| L[로그인 화면]
    R -->|세션 종료| L
```

1. **자동 재시도** — 불러오기에 시작할 때의 재시도 규칙을 적용하고, 실패 이유를 나눠 돌려준다.
2. **실패 화면** — 이유에 맞는 안내와 버튼을 보여 준다.
3. **다시 시도** — 처음부터 다시 불러온다.

설계 결정:

- 남은 시간에 맞춘 제한 시간을 요청에 적용한다. 토큰 갱신이 끼어들면 그만큼 늘어날 수 있어 전체 시간은 "약" 90초다.
- 거부 응답과 500은 다시 보내도 같을 가능성이 높으므로 자동으로 재시도하지 않는다. 안내는 일시 오류와 같고, 유저가 직접 다시 시도할 수 있다.
- 토큰 갱신에 실패하면 거부된 경우를 빼고는 원인을 구분하지 않고 일시 오류로 다시 시도한다. `AuthSession`이 갱신 실패를 모두 연결 실패로 돌려주기 때문이다. 갱신이 429나 500이어도 약 90초 동안 다시 시도하는 것은 받아들인다.
- 읽을 수 없는 데이터와 복원이 거부된 데이터는 유저에게 같은 상황이므로 같은 안내를 쓴다.
- 실패 화면의 로그아웃은 저장할 상태가 없으므로 기존 `LogoutButton`을 그대로 쓴다.

## 4. 단계별 구현 가이드

### 4.1 자동 재시도 (흐름 1)

#### `AuthSession` 수정

```csharp
public UniTask<ServerResponse> GetAsync(string path, int timeoutSeconds, CancellationToken cancellationToken); // 수정
```

받은 제한 시간으로 요청한다. 토큰 갱신의 제한 시간과 `PostJsonAsync`는 바꾸지 않는다. 테스트의 호출은 30초를 넘기도록 고친다.

#### `PlayerLoadStatus` 수정

```csharp
public enum PlayerLoadStatus
{
    Loaded,
    Unavailable,
    Unreadable,
    SessionEnded,
}
```

`Failed`를 서버에서 받지 못한 경우(`Unavailable`)와 받았지만 읽을 수 없는 경우(`Unreadable`)로 나눈다.

#### `PlayerDataLoader` 수정

```csharp
private readonly StartupRetry _retry;

public PlayerDataLoader(AuthSession session, StartupRetry retry); // 수정
public async UniTask<PlayerLoadResult> LoadAsync(CancellationToken cancellationToken); // 수정
```

`LoadAsync`:

1. 시작할 때의 재시도 규칙(`AuthServices`가 가진 인스턴스를 받는다)으로 유저 데이터를 요청한다(`AuthSession.GetAsync`).
2. 401이면 세션 종료를, 성공 응답이 아니면 받지 못함을 돌려준다.
3. 본문을 읽지 못하면 읽을 수 없음을, 읽었으면 저장 데이터와 함께 성공을 돌려준다. 읽을 수 없는 본문은 다시 요청하지 않는다.

`MapBootstrap`의 생성 코드와 상태 분기도 이 단계에서 함께 고쳐 컴파일되게 한다. 두 실패의 안내는 4.2에서 나눈다.

#### EditMode 테스트

확인할 내용은 5장 S-01~S-04다.

### 4.2 실패 화면 (흐름 2)

#### `PlayerLoadScreen` 수정

```csharp
private const string UnavailableText = "저장 데이터를 불러오지 못했습니다.";
private const string UnreadableText = "저장 데이터를 읽을 수 없습니다.";

[SerializeField] private GameObject _failureButtons;
[SerializeField] private Button _retryButton;

public event Action RetryRequested;

private void ShowFailure(string message); // 수정
public void ShowLoading(); // 수정
public void ShowUnavailable();
public void ShowUnreadable();
private void Awake();
```

기존의 `FailureText`와 공개된 `ShowFailure`는 없앤다.

`ShowFailure`는 받은 안내를 표시하고 버튼을 켠다. `ShowUnavailable`과 `ShowUnreadable`은 각자의 문구로 실패를 표시한다(`ShowFailure`).

`ShowLoading`은 불러오는 중임을 표시하고 버튼을 끈다. 다시 시도를 연달아 눌러도 한 번만 시작된다.

`Awake`: 「다시 시도」를 누르면 요청을 알리게 한다.

#### `MapBootstrap.LoadAndBeginAsync` 수정

받지 못했으면 불러오지 못했다는 안내를(`PlayerLoadScreen.ShowUnavailable`), 읽을 수 없거나 복원이 거부되면 읽을 수 없다는 안내를 표시한다(`PlayerLoadScreen.ShowUnreadable`). 어느 경우에도 저장 규칙을 만들지 않는다.

#### 게임 씬 수정 (Unity 에디터 작업)

- `PlayerLoadScreen` 아래에 화면 가운데의 `FailureButtons`를 만들고 꺼 둔다. 안내 문구보다 아래에 둔다.
- 그 아래에 `RetryLoadButton`(「다시 시도」)과 `LoadScreenLogoutButton`(「로그아웃」)을 나란히 만든다. 색과 글꼴은 기존 로그아웃 버튼과 같게 한다. 로그아웃 쪽에는 기존 `LogoutButton`을 붙인다.
- `_failureButtons`와 `_retryButton`을 연결한다.

### 4.3 다시 시도 (흐름 3)

#### `MapBootstrap` 수정

```csharp
private void BeginLoading();
private void Start(); // 수정
private void OnDestroy(); // 수정
```

`BeginLoading`은 씬이 끝나면 취소되는 불러오기를 시작한다(`LoadAndBeginAsync`).

`Start`: 게임에 들어갈 수 있으면 다시 시도 요청을 구독하고 불러오기를 시작한다(`BeginLoading`).

`OnDestroy`: 다시 시도 요청의 구독도 해제한다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구는 `PlayerDataDesign_VS001.md` 5장과 같다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | ① 503, 연결 실패 다음 200 ② 401, 갱신 503, 401, 갱신 성공, 200 | 불러오기 | ① 요청 3회 뒤 성공한다. 대기는 3초씩이다 ② 새 토큰으로 성공한다 | EditMode 테스트 |
| S-02 | 계속 503 | 불러오기 | 약 90초(84~90초) 뒤 받지 못함을 돌려준다. 마지막 요청의 제한 시간은 남은 시간인 3초다 | EditMode 테스트 |
| S-03 | ① 읽을 수 없는 200 ② `save_version` 2 ③ 400, 500 | 불러오기 | ①② 읽을 수 없음 ③ 받지 못함. 요청은 모두 1회다(AC-006) | EditMode 테스트 |
| S-04 | ① 503 다음 401과 갱신 거부 ② 요청 중 취소한 뒤 503이 도착 | 불러오기 | ① 세션 종료 ② 취소 예외로 끝나고 요청이 더 없다 | EditMode 테스트 |
| S-05 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 | 오류 0, 위반 0, 전체 통과 | 재컴파일, `dotnet format`, 테스트 실행 |
| S-06 | 로그인됨. `/player`가 계속 503 | 기다림. 이어서 서버를 정상으로 바꾸고 「다시 시도」 | 약 90초 동안 불러오는 중이고 버튼이 없다. 그 뒤 「저장 데이터를 불러오지 못했습니다.」와 두 버튼이 보인다. 누르면 버튼이 사라지고 게임이 시작된다(AC-005) | `script eval`, 화면 캡처 |
| S-07 | `/player`가 ① 수도 없는 영토 ② `save_version` 2 ③ JSON이 아닌 본문 | 게임 씬 열기 | 3초 안에 「저장 데이터를 읽을 수 없습니다.」와 두 버튼이 보인다. `GET /player`는 1회, `POST /player`는 0회다(AC-006) | `script eval`, 요청 기록 |
| S-08 | `/player`가 500 | 가상 마우스로 「다시 시도」를 연달아 두 번 클릭, 이어서 「로그아웃」 | 버튼이 사라져 요청은 1회만 늘고, 받지 못했다는 안내가 다시 나온다. 로그아웃하면 로그인 화면이 나오고 저장된 토큰이 없다(AC-005) | `script eval`, 요청 기록 |
| S-09 | `/player`가 503 다음 401, 갱신이 401 | 게임 씬 열기 | 만료 안내가 있는 로그인 화면이 나온다(EC-005) | `script eval` |
| S-10 | 로그인 생략 | ① 새 게임 ② 수도 없는 개발용 입력으로 게임 씬 열기 | ① 정상 시작 ② 읽을 수 없다는 안내와 두 버튼. `/player` 요청은 0회다 | `script eval`, 요청 기록 |
