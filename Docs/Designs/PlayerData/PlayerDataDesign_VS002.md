# PlayerData Design — VS-002 진행을 저장하고 이어서 플레이하기

Level 2

공유 구조는 개요 문서 `PlayerDataDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

플레이한 내용을 자동으로 저장하고, 다시 접속하면 이어지게 한다.

- 요구사항: FR-005, FR-006, FR-007, FR-009, FR-010 / EC-002~007 / NFR-001
- 완료 조건: AC-003, AC-007, AC-008, AC-009, AC-011, AC-013, AC-014, AC-015
- 시작 조건: 유저 데이터를 복원해 게임이 시작됨
- 정상 동작: 바뀐 내용이 있으면 30초마다, 영토를 넓히면 바로 저장한다. 실패하면 구석에 안내를 띄우고 10초마다 다시 저장한다.
- 종료 조건: 게임 씬이 끝나거나 세션이 만료됨
- 제외: 로그아웃 전 저장(VS-004). 그 전까지 로그아웃하면 마지막 저장 뒤의 진행은 사라진다.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- `MapBootstrap.BeginGame`은 복원한 도메인에 뷰를 연결한다. 로그인을 생략해도 같은 메서드를 지난다.
- `NationEconomy`는 인구와 돈이 바뀔 때마다 알린다. 수입이 있으면 돈은 매 프레임 바뀐다.
- `HexWorld.TryClaim`은 타일 획득을 먼저 알리고, 그 뒤에 링을 늘린다. 획득 알림을 받은 순간의 반지름은 아직 이전 값일 수 있다.
- `EconomyTicker`는 `Update`에서 지난 실제 시간만큼 수입을 반영한다.
- `AuthSession.PostJsonAsync`는 세션이 끝났거나 계정이 바뀌면 401을 돌려준다. 만료되면 `SessionExpiryHandler`가 로그인 씬으로 보낸다.
- `PlayerDataDto`에는 `resources`, `facilities`, `settings`가 없다. 서버는 받은 JSON을 그대로 저장한다.
- 이번 안내 문구의 글자는 폰트에 이미 있다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSaver.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSaver.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs) | 생성 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(자동 저장, 안내) |

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
stateDiagram-v2
    [*] --> 대기
    대기 --> 요청중: 바뀐 내용이 있고 30초가 지남, 또는 확장
    요청중 --> 대기: 성공(안내 끔)
    요청중 --> 재시도대기: 실패(안내 켬)
    재시도대기 --> 요청중: 10초 지남
    요청중 --> 중지: 401, 씬 종료
    대기 --> 중지: 씬 종료
    재시도대기 --> 중지: 씬 종료
```

1. **상태 담기** — 지금의 도메인 상태를 저장 데이터로 옮기고 저장 형식의 JSON으로 쓴다.
2. **저장 규칙** — 매 프레임 지금 저장할 때인지 판단하고, 한 번에 하나만 보낸다.
3. **게임과 연결** — 도메인의 알림을 저장 규칙에 전하고 실패 안내를 표시한다.

설계 결정:

- 저장 규칙은 매 프레임 불리고 시각만 `IClock`에서 읽는다. 따로 대기하지 않으므로 탭이 멈췄다 돌아와도 한 번만 저장하고(EC-007), 씬이 끝나면 남는 작업이 없다.
- 영토를 넓힌 순간에는 저장을 예약만 한다. 실제 상태는 요청을 보낼 때 읽으므로 링이 늘어난 뒤의 값이 담긴다.
- 30초는 마지막으로 성공한 저장의 상태를 읽은 시각부터 센다. 처음에는 게임을 시작한 시각부터 센다.
- 요청 중에 인구나 돈만 바뀌면 바로 이어서 저장하지 않고 30초 규칙을 따른다. 수입은 매 프레임 생겨 요청이 끊이지 않기 때문이다. 요청 중에 영토를 넓히면 끝난 뒤 바로 한 번 더 저장한다.
- 저장 요청은 수입 반영이 끝난 뒤(`LateUpdate`)에 판단한다. 탭으로 돌아온 프레임에도 밀린 수입까지 저장한다.
- 401은 세션이 끝난 것이므로 실패로 표시하지 않고 멈춘다. 그 밖의 실패는 거부와 500도 모두 재시도한다(FR-007).
- 로그인을 생략하면 저장 규칙을 만들지 않는다. 저장 요청이 나갈 길이 없다(FR-011).

## 4. 단계별 구현 가이드

### 4.1 상태 담기 (흐름 1)

#### `PlayerSaveData`에 추가

```csharp
public static PlayerSaveData Capture(HexWorld world, NationEconomy economy);
```

지금의 시드, 반지름, 소유 타일, 인구, 돈을 옮긴다. 소유 타일은 복사해, 나중에 영토가 바뀌어도 담은 값이 그대로다.

#### `PlayerDataDtos` 수정

`PlayerDataDto`에 추가한다.

```csharp
[Preserve, JsonProperty("resources")] public object[] Resources { get; } // 항상 빈 목록
[Preserve, JsonProperty("facilities")] public object[] Facilities { get; } // 항상 빈 목록
[Preserve, JsonProperty("settings")] public PlayerSettingsDto Settings { get; } // 항상 기본값
```

```csharp
[Preserve]
internal sealed class PlayerSettingsDto
{
    [Preserve, JsonProperty("auto_expand")] public bool AutoExpand { get; } // 항상 거짓
    [Preserve, JsonProperty("auto_place")] public bool AutoPlace { get; } // 항상 거짓
}
```

아직 게임에 없는 상태라 쓰기만 한다. 값을 넣을 수 없는 프로퍼티이므로 읽을 때는 내용을 무시한다(VS-001의 결정).

#### `PlayerDataSerializer`에 추가

```csharp
public static string Write(PlayerSaveData saveData);
```

저장 버전 1과 함께 Spec 5.2의 모든 필드를 담은 JSON을 돌려준다. 응답과 달리 `data`로 감싸지 않는다.

### 4.2 저장 규칙 (흐름 2)

#### `PlayerDataSaver` 생성

```csharp
namespace Hexpanse.Network
{
    public sealed class PlayerDataSaver
    {
        private const string PlayerPath = "/player";
        private const double SaveIntervalSeconds = 30d;
        private const double RetryIntervalSeconds = 10d;

        private readonly AuthSession _session;
        private readonly IClock _clock;
        private readonly Func<PlayerSaveData> _captureState;
        private readonly CancellationTokenSource _stopSource;
        private bool _hasUnsavedChanges;
        private bool _shouldSaveImmediately;
        private bool _isSaving;
        private double _nextSaveSeconds;

        public PlayerDataSaver(AuthSession session, IClock clock, Func<PlayerSaveData> captureState);

        public event Action FailureChanged;

        public bool HasFailed { get; private set; }

        public void MarkChanged();
        public void RequestImmediateSave();
        public void Stop();
        private void SetFailed(bool hasFailed);
        private void ApplyResponse(ServerResponse response, double capturedAtSeconds);
        private async UniTaskVoid SaveAsync();
        public void Tick();
    }
}
```

생성자는 다음 저장 시각을 지금부터 30초 뒤로 정한다.

`MarkChanged`는 저장하지 않은 내용이 있다고 표시한다. `RequestImmediateSave`는 거기에 더해 30초를 기다리지 않도록 표시한다.

`Stop`: 진행 중인 요청을 취소하고 이후의 저장을 막는다. 여러 번 불러도 된다.

`SetFailed`: 값이 그대로면 아무것도 하지 않는다. 바뀌면 기록하고 알린다.

`ApplyResponse`:

1. 401이면 저장을 멈춘다(`Stop`).
2. 성공이면 다음 저장 시각을 상태를 읽은 시각의 30초 뒤로 정하고 실패 상태를 푼다(`SetFailed`).
3. 그 밖에는 저장하지 않은 내용이 있다고 되돌리고, 다음 저장 시각을 지금부터 10초 뒤로 정한 뒤 실패 상태로 바꾼다(`SetFailed`).

`SaveAsync`:

1. 요청 중으로 표시하고 지금의 시각과 상태를 읽어 JSON으로 쓴다(`PlayerDataSerializer.Write`).
2. 저장하지 않은 내용과 즉시 저장 표시를 지운다.
3. 멈추면 취소되는 저장 요청을 보내고 기다린다.
4. 요청 중 표시를 지우고, 그사이 멈췄으면 응답을 버린다.
5. 응답을 반영한다(`ApplyResponse`).

`Tick`:

1. 멈췄거나, 요청 중이거나, 저장하지 않은 내용이 없으면 종료한다.
2. 즉시 저장이 필요하고 실패 상태가 아니면 바로 저장한다(`SaveAsync`).
3. 아니면 다음 저장 시각이 됐을 때만 저장한다(`SaveAsync`). 실패 상태에서는 영토를 넓혀도 재시도 시각을 기다린다.

#### EditMode 테스트

확인할 내용은 5장 S-01~S-08이다.

### 4.3 게임과 연결 (흐름 3)

#### `PlayerAutoSave` 생성

```csharp
namespace Hexpanse.Game.PlayerData
{
    public sealed class PlayerAutoSave : MonoBehaviour
    {
        [SerializeField] private GameObject _failureNotice;

        private HexWorld _world;
        private NationEconomy _economy;
        private PlayerDataSaver _saver;

        private void OnAmountChanged(double amount);
        private void OnTileClaimed(HexCoord coord);
        private void ShowFailure();
        public void Bind(HexWorld world, NationEconomy economy, PlayerDataSaver saver);
        private void LateUpdate();
        private void OnDestroy();
    }
}
```

`OnAmountChanged`는 바뀐 내용이 있다고 알리고(`PlayerDataSaver.MarkChanged`), `OnTileClaimed`는 즉시 저장을 예약한다(`PlayerDataSaver.RequestImmediateSave`). `ShowFailure`는 저장에 실패한 동안만 안내 오브젝트를 켠다.

`Bind`: 받은 대상을 보관하고 인구, 돈, 타일 획득, 실패 상태의 알림을 구독한다.

`LateUpdate`: 연결됐으면 저장할 때인지 판단하게 한다(`PlayerDataSaver.Tick`).

`OnDestroy`: 연결됐으면 구독을 해제하고 저장을 멈춘다(`PlayerDataSaver.Stop`).

#### `MapBootstrap` 수정

```csharp
[SerializeField] private PlayerAutoSave _autoSave;

private void BeginGame(); // 수정
```

`BeginGame`에서 뷰를 연결한 뒤, 로그인을 생략하지 않았으면 지금의 도메인을 담는 저장 규칙을 만들어(`PlayerDataSaver` 생성자, `PlayerSaveData.Capture`) 자동 저장에 연결한다(`PlayerAutoSave.Bind`). 그다음 지도 입력을 켜고 가림막을 걷는다.

#### 게임 씬 수정 (Unity 에디터 작업)

- `Hud`의 왼쪽 아래에 `SaveFailureNotice` 문구를 만든다. 내용은 `저장하지 못했습니다. 다시 시도하는 중`, 크기 32, Raycast Target 끔, 꺼진 상태다. 가림막보다 앞 순서에 두어 가림막이 덮게 한다.
- `Map`에 `PlayerAutoSave`를 추가하고 `_failureNotice`와 `MapBootstrap`의 `_autoSave`를 연결한다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구는 `PlayerDataDesign_VS001.md` 5장과 같다. 가짜 서버는 저장된 데이터를 기억해 다음 불러오기에 돌려준다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 영토와 반지름이 늘고 소수 인구와 돈이 있는 도메인 | 담기 → 쓰기 → 읽기 → 복원 | 시드, 반지름, 타일, 인구, 돈이 같다. JSON의 나머지 필드는 Spec 5.2와 같다. `resources` 등에 내용이 있는 데이터도 읽는다 | EditMode 테스트 |
| S-02 | 저장 규칙 생성 직후 | 바뀐 뒤 29초, 30초. 이어서 바뀐 내용 없이 100초 | 29초에 0회, 30초에 1회, 그 뒤 추가 요청 없음(AC-007) | EditMode 테스트 |
| S-03 | 마지막 저장 직후 | 영토 확장 | 기다리지 않고 1회, 새 타일과 늘어난 반지름이 들어 있다(AC-008) | EditMode 테스트 |
| S-04 | 요청 중 | 영토를 두 번 확장, 이어서 응답 | 응답 전까지 요청 1개, 뒤에 최신 상태로 1회 더(AC-011). 인구만 바뀌고 4초 뒤 성공 응답이 오면, 상태를 읽은 지 29초에 0회, 30초에 1회다 | EditMode 테스트 |
| S-05 | 응답이 연결 실패, 503, 400, 500 | ① 재시도를 기다리는 중 확장 ② 실패 뒤 아무것도 바꾸지 않음 ③ 요청 중에 확장했는데 그 요청이 실패. 이어서 두 번째도 실패하고 세 번째는 성공 | 모두 10초 전에는 보내지 않고 10초 뒤 최신 상태로 보낸다. 실패 상태는 처음 1회, 풀린 것은 성공 때 1회만 알린다(AC-009) | EditMode 테스트 |
| S-06 | 요청과 갱신이 401 | 저장 | 실패로 알리지 않고 이후 요청이 없다(AC-014) | EditMode 테스트 |
| S-07 | 바뀐 내용이 있고 300초 멈춤 | 판단을 여러 번 | 요청 1회(AC-015) | EditMode 테스트 |
| S-08 | 요청 중 ① 멈춤 ② 로그아웃하고 다른 계정으로 로그인 | 늦은 성공·실패 응답 | 알림이 없고 이후 요청이 없다(AC-013) | EditMode 테스트 |
| S-09 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 | 오류 0, 위반 0, 전체 통과 | 재컴파일, `dotnet format`, 테스트 실행 |
| S-10 | 로그인됨, 인구 200 | 확장한 뒤 게임 씬을 다시 열기 | `POST /player`가 바로 1회 나가고, 다시 열면 영토, 반지름, 인구가 같다. 돈은 저장된 값부터 이어진다(AC-003) | `script eval`, 요청 기록 |
| S-11 | 게임 중, 인구 200 이상. 저장이 503 | 확장하고 클릭 | 안내가 보이고 클릭으로 인구가 늘며 안내 위에서도 지도를 클릭할 수 있다. 서버가 돌아오면 10초 안팎에 안내가 사라진다(AC-009) | `script eval`, 화면 캡처 |
| S-12 | 게임 중, 인구 200 이상. `/player`와 갱신이 401 | 확장 | 만료 안내가 있는 로그인 화면이 나오고 저장 요청이 더 나가지 않는다(AC-014) | `script eval`, 요청 기록 |
| S-13 | 로그인 생략 | 수도를 20번 넘게 클릭한 뒤 확장 | 타일이 2개가 되고 요청 0회, 안내 없음(AC-012) | `script eval`, 요청 기록 |
| S-14 | 로그인됨, 인구와 돈이 0 | 확장 없이 수도를 한 번 클릭하고 기다림. 저장된 뒤 클릭 없이 다시 기다림 | 시작 30초 뒤 1회 나가고 본문의 인구가 1이다. 그 30초 뒤 수입만으로 1회 더 나간다(FR-005) | `script eval`, 요청 기록 |
