# PlayerData Design — VS-001 서버가 준 지도에서 시작하기

Level 2

공유 구조는 개요 문서 `PlayerDataDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

로그인하면 서버가 계정에 발급한 지도에서 게임을 시작한다.

- 요구사항: FR-001, FR-002, FR-004(덮어쓰지 않음), FR-009(불러오기), FR-011, FR-012 / EC-001, EC-004(불러오기) / NFR-001
- 완료 조건: AC-001, AC-002, AC-004, AC-012, AC-016
- 시작 조건: 로그인한 상태로 게임 씬이 열림. 에디터에서는 로그인을 생략하고 열 수도 있음
- 정상 동작: 화면을 가리고 유저 데이터를 불러온 뒤 지도와 경제를 복원하고, 가림막을 걷어 게임을 시작한다.
- 실패: 안내만 보이고 게임은 시작되지 않는다. 서버의 데이터는 바꾸지 않는다.
- 제외: 저장(VS-002), 자동 재시도, 실패 이유별 안내, 「다시 시도」와 「로그아웃」 버튼(VS-003)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- `MapPointerInput`은 켜져 있는 동안 매 프레임 마우스를 읽는다. 컴포넌트를 끄면 클릭, 드래그, 휠이 모두 멈춘다.
- `EconomyTicker`는 경제를 연결한 순간부터 시간을 잰다. 연결하기 전에는 아무 일도 하지 않는다.
- `AuthSession.GetAsync`는 요청마다 30초 안에 응답이 없으면 연결 실패로 본다. 토큰을 갱신하면 요청, 갱신, 재요청까지 최대 세 번 보내므로 전체는 약 90초까지 걸릴 수 있다. 요청한 세션이 끝났으면 401을 돌려준다.
- `AuthServices.CanEnterGame`은 로그인했거나, 에디터에서 로그인 생략을 켰으면 참이다.
- `Hud` 캔버스에는 HUD 문구와 로그아웃 버튼이 있고 `GraphicRaycaster`가 있다.
- 폰트 에셋에는 `데러불오저터`가 없다.
- 서버의 데이터베이스 클라이언트(postgrest 2.34.2)는 응답 오류를 `APIError`로, 연결 문제를 `httpx`의 예외로 낸다. `APIError`의 코드는 PostgREST나 Postgres의 코드이고, 응답이 JSON이 아니면 대개 HTTP 상태 코드다. JSON이지만 `code`가 없으면 상태 코드를 알 수 없고 코드가 비어 있다. 읽기 요청은 503과 네트워크 오류를 스스로 몇 번 재시도한다.
- 서버가 처리하지 않은 500에는 CORS 헤더가 붙지 않아 Web 빌드에서 연결 실패로 보인다(Auth ADR-004).
- 삽입은 "이미 있으면 무시"를, 갱신은 열 값 비교 조건을 지원한다.

클라이언트의 생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerLoadScreen.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerLoadScreen.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/PlayerLoadResult.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerLoadResult.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataLoader.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataLoader.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs) | 생성 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(가림막) |
| `Assets/_Project/ThirdParty/NotoSansKR/NotoSansKR-Bold SDF.asset` | 수정(글자 추가) |

서버(hexpanse-server 저장소)의 생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| `src/core/database_errors.py` | 생성 |
| `src/core/player_data.py` | 생성 |
| `src/main.py` | 수정(`GET`과 `POST /player`) |
| `tests/test_player.py` | 생성 |

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
flowchart TD
    A[게임 씬 시작, 가림막 켜짐·입력 꺼짐] --> B{들어갈 수 있음}
    B -->|아니요| L[로그인 씬]
    B -->|로그인 생략| D[개발용 시작값]
    B -->|로그인됨| R[GET /player]
    R -->|세션 종료| X[기존 만료 처리가 로그인 씬으로 보냄]
    R -->|요청 실패, 읽을 수 없음| F[안내]
    R -->|성공| C{지도와 경제 복원}
    D --> C
    C -->|거부됨| F
    C -->|성공| G[연결, 입력 켜기, 가림막 걷기]
```

1. **진입과 가림막** — 씬은 가려진 상태로 시작하고, 들어갈 수 없으면 로그인 씬으로 간다.
2. **서버의 응답** — 저장 데이터가 없으면 발급하고, 저장된 값을 돌려준다.
3. **불러오기** — 응답을 읽어 성공, 실패, 세션 종료로 나눈다.
4. **복원과 시작** — 복원에 성공하면 뷰를 연결하고 가림막을 걷는다.

설계 결정:

- 서버는 저장한 뒤 다시 읽은 값을 돌려준다. 동시에 온 요청이 서로 다른 시드를 만들어도 응답은 같다(ADR-003).
- 503은 잠시 뒤 다시 보내면 성공할 수 있는 데이터베이스 오류에만 쓴다. 테이블 누락 같은 서버 결함은 500과 `database_error`로 응답한다. 약속한 형식으로 응답해야 CORS 헤더가 붙어 Web 빌드도 연결 실패와 구분한다.
- 코드가 없는 데이터베이스 오류는 원인을 알 수 없으므로 기존 인증 오류처럼 503으로 본다. API 키 오류 같은 설정 문제도 503이 될 수 있어, 원래 오류를 서버 로그에 남긴다.
- 복원에 필요한 필드(`save_version`, `population`, `money`, `map`, `owned_tiles`)가 없으면 거부한다. `resources`, `facilities`, `settings`는 아직 복원에 쓰지 않으므로 검사하지 않는다.
- 개발용 시작값도 서버 데이터와 같은 복원 경로를 쓴다. 시작 반지름이 1이면 도메인의 복원 규칙에 따라 반지름 2로 시작한다. 현재 값인 4에서는 새 게임과 같다.
- 저장된 반지름이 지나치게 크면 지도를 만드는 데 오래 걸려 화면이 멈춘다. 데이터베이스를 직접 고친 경우에만 생기므로 상한을 두지 않는다.
- 가림막은 화면 전체를 덮고 UI 입력도 받는다. 로그아웃 버튼도 가려지므로, VS-003 전까지 실패하면 새로고침해야 한다.
- 씬을 떠나면 불러오기를 취소하고, 계정이 바뀌면 `AuthSession`이 이전 응답을 버린다(EC-004).

## 4. 단계별 구현 가이드

### 4.1 진입과 가림막 (흐름 1)

#### `PlayerLoadScreen` 생성

```csharp
namespace Hexpanse.Game.PlayerData
{
    public sealed class PlayerLoadScreen : MonoBehaviour
    {
        private const string LoadingText = "저장 데이터를 불러오는 중";
        private const string FailureText = "저장 데이터를 불러오지 못했습니다.";

        [SerializeField] private TMP_Text _statusText;

        public void ShowLoading();
        public void ShowFailure();
        public void Hide();
    }
}
```

`ShowLoading`과 `ShowFailure`는 해당 문구를 표시한다. 가림막은 씬에서 이미 켜져 있다. `Hide`는 자신의 게임 오브젝트를 끈다.

#### `AuthServices` 수정

```csharp
public static bool IsLoginSkipped { get; } // 추가
public static bool CanEnterGame { get; }   // 수정
```

`IsLoginSkipped`는 에디터에서 로그인 생략 옵션이 켜져 있으면 참이고, 빌드에서는 항상 거짓이다. `CanEnterGame`은 로그인을 생략했거나 로그인된 상태면 참이다. 판단 결과는 지금과 같다.

#### `MapBootstrap` 수정

```csharp
[SerializeField] private PlayerLoadScreen _loadScreen;

private void Start(); // 수정
```

`Start`:

1. 지도 입력을 끈다.
2. 게임에 들어갈 수 없으면 로그인 씬을 열고 종료한다. 가림막은 켜진 채로 둔다.
3. 지금의 시작 코드를 이어서 실행한다. 지도나 경제가 거부되면 안내를 표시하고(`PlayerLoadScreen.ShowFailure`) 종료한다.
4. 모든 연결이 끝나면 지도 입력을 켜고 가림막을 걷는다(`PlayerLoadScreen.Hide`).

실패할 때마다 입력을 끄던 기존 처리는 1로 대신한다.

#### 폰트와 게임 씬 수정 (Unity 에디터 작업)

- `NotoSansKR-Bold SDF`에 `데러불오저터`를 추가한다. 기존 글자와 정적(Static) 설정은 유지한다.
- `Hud`의 마지막 자식으로 `PlayerLoadScreen` 오브젝트를 만든다. 화면 전체로 늘리고, 불투명한 `Image`(Raycast Target 켬)와 `PlayerLoadScreen`을 붙인다.
- 그 아래에 가운데 정렬한 문구 `StatusText`를 만들고 `_statusText`에 연결한다. 처음 문구는 비워 둔다. 폰트와 크기는 HUD 문구와 같게 한다.
- 오브젝트는 켜진 상태로 저장하고 `MapBootstrap`의 `_loadScreen`에 연결한다.

### 4.2 서버의 응답 (흐름 2)

#### `src/core/database_errors.py` 생성

```python
def is_temporary(error: APIError) -> bool: ...
def execute_query(query): ...
```

`is_temporary`는 오류 코드가 없거나 다음 중 하나면 참이다.

| 코드 | 뜻 |
| --- | --- |
| `08`로 시작하는 다섯 자리 | 데이터베이스 연결 문제 |
| `53`으로 시작하는 다섯 자리 | 자원 부족 |
| `57P`로 시작 | 종료되거나 시작하는 중 |
| `57014` | 실행 시간 초과 |
| `PGRST000`~`PGRST003` | PostgREST가 데이터베이스에 연결하지 못함 |
| `502`, `503`, `504`, `520`~`524` | 중간 서버의 오류 응답 |

`execute_query`:

1. 받은 쿼리를 실행하고 결과를 돌려준다.
2. 연결 실패나 시간 초과(`httpx.TransportError`), `APIError`가 나면 원래 오류를 서버 로그에 남긴다. 토큰과 저장 데이터는 남기지 않는다.
3. 연결 실패, 시간 초과, 일시 오류(`is_temporary`)는 503과 `database_unavailable`로 바꿔 낸다.
4. 그 밖의 `APIError`는 500과 `database_error`로 바꿔 낸다.

두 응답은 기존 `error_detail`의 형식과 한국어 안내를 쓰고, 원래 오류 내용을 넣지 않는다.

#### `src/core/player_data.py` 생성

```python
START_RADIUS = 4

def create_initial_data() -> dict: ...
def fetch_player_row(client, user_id: str) -> dict | None: ...
def load_or_create_player_row(client, user_id: str) -> dict: ...
```

`create_initial_data`: int32 전체 범위에서 시드를 하나 뽑아 Spec 5.2의 모든 필드를 채운다. `save_version`은 1, 인구와 돈은 0, 반지름은 4, 소유 타일은 `{"q": 0, "r": 0}` 하나, `resources`와 `facilities`는 빈 목록, `settings`의 두 값은 거짓이다. 시작 반지름은 클라이언트와 같아야 한다.

`fetch_player_row`: 유저의 `data`와 `updated_at`을 읽는다(`execute_query`). 줄이 없으면 없음을 돌려준다.

`load_or_create_player_row`:

1. 유저의 줄을 읽는다(`fetch_player_row`). 내용이 `{}`가 아니면 그대로 돌려준다.
2. 초기 데이터를 만든다(`create_initial_data`).
3. 줄이 없었으면 "이미 있으면 무시"로 넣는다(`execute_query`).
4. 줄은 있지만 내용이 `{}`였으면, 아직 `{}`일 때만 초기 데이터와 지금 시각으로 바꾼다(`execute_query`).
5. 다시 읽은 줄을 돌려준다(`fetch_player_row`). 자신이 만든 값을 돌려주지 않는다.

#### `src/main.py` 수정

`get_player`: 유저의 줄을 가져오고(`load_or_create_player_row`) 지금처럼 경과 초를 계산해 돌려준다. 빈 데이터를 돌려주던 분기는 없앤다. 응답의 키는 바꾸지 않는다.

`save_player`: 지금의 저장 쿼리를 `execute_query`로 실행한다. 저장 내용과 응답은 바꾸지 않는다.

#### 서버 테스트와 배포

확인할 내용은 5장 S-01~S-05다. 데이터베이스는 메모리에 한 줄을 담는 가짜로 바꾼다. 사용자의 승인을 받은 뒤 `main`에 push한다. push하면 바로 배포된다. 배포가 끝나면 S-15를 확인한다.

### 4.3 불러오기 (흐름 3)

#### `PlayerSaveData` 생성

```csharp
namespace Hexpanse.Network
{
    public sealed class PlayerSaveData
    {
        public PlayerSaveData(int seed, int radius, IReadOnlyList<HexCoord> ownedTiles, double population, double money);

        public int Seed { get; }
        public int Radius { get; }
        public IReadOnlyList<HexCoord> OwnedTiles { get; }
        public double Population { get; }
        public double Money { get; }
    }
}
```

받은 값을 그대로 담는다. 게임 규칙에 맞는지는 복원할 때 도메인이 판정한다.

#### `PlayerDataDtos` 생성

```csharp
namespace Hexpanse.Network
{
    [Preserve]
    internal sealed class PlayerResponseDto
    {
        [Preserve, JsonProperty("data", Required = Required.Always)] public PlayerDataDto Data { get; set; }
    }

    [Preserve]
    internal sealed class PlayerDataDto
    {
        [Preserve, JsonProperty("save_version", Required = Required.Always)] public int SaveVersion { get; set; }
        [Preserve, JsonProperty("population", Required = Required.Always)] public double Population { get; set; }
        [Preserve, JsonProperty("money", Required = Required.Always)] public double Money { get; set; }
        [Preserve, JsonProperty("map", Required = Required.Always)] public PlayerMapDto Map { get; set; }
        [Preserve, JsonProperty("owned_tiles", Required = Required.Always)] public List<TileCoordDto> OwnedTiles { get; set; }
    }

    [Preserve]
    internal sealed class PlayerMapDto
    {
        [Preserve, JsonProperty("seed", Required = Required.Always)] public int Seed { get; set; }
        [Preserve, JsonProperty("radius", Required = Required.Always)] public int Radius { get; set; }
    }

    [Preserve]
    internal sealed class TileCoordDto
    {
        [Preserve, JsonProperty("q", Required = Required.Always)] public int Q { get; set; }
        [Preserve, JsonProperty("r", Required = Required.Always)] public int R { get; set; }
    }
}
```

필수로 표시한 필드가 없거나 null이면 역직렬화가 `JsonException`으로 실패한다. 오프라인 경과 초는 이번에 쓰지 않으므로 선언하지 않는다.

#### `PlayerDataSerializer` 생성

```csharp
namespace Hexpanse.Network
{
    public static class PlayerDataSerializer
    {
        private const int CurrentSaveVersion = 1;

        public static bool TryRead(string responseBody, out PlayerSaveData saveData);
    }
}
```

`TryRead`:

1. 본문을 응답 형식으로 읽는다. 읽을 수 없거나 내용이 없으면 실패를 돌려준다.
2. 저장 버전이 1이 아니면 실패를 돌려준다.
3. 소유 타일을 좌표로 옮긴다. 목록 안에 null이 있으면 실패를 돌려준다.
4. 저장 데이터를 만들어(`PlayerSaveData` 생성자) 성공을 돌려준다.

#### `PlayerLoadResult` 생성

```csharp
namespace Hexpanse.Network
{
    public enum PlayerLoadStatus
    {
        Loaded,
        Failed,
        SessionEnded,
    }

    public readonly struct PlayerLoadResult
    {
        public PlayerLoadResult(PlayerLoadStatus status, PlayerSaveData saveData);

        public PlayerLoadStatus Status { get; }
        public PlayerSaveData SaveData { get; }
    }
}
```

저장 데이터는 성공했을 때만 있고 나머지는 null이다.

#### `PlayerDataLoader` 생성

```csharp
namespace Hexpanse.Network
{
    public sealed class PlayerDataLoader
    {
        private const string PlayerPath = "/player";

        private readonly AuthSession _session;

        public PlayerDataLoader(AuthSession session);

        public async UniTask<PlayerLoadResult> LoadAsync(CancellationToken cancellationToken);
    }
}
```

`LoadAsync`:

1. 토큰을 담아 유저 데이터를 한 번 요청한다.
2. 401이면 세션 종료를 돌려준다.
3. 성공 응답이 아니면 실패를 돌려준다.
4. 본문을 읽는다(`PlayerDataSerializer.TryRead`). 읽을 수 없으면 실패를, 읽었으면 저장 데이터와 함께 성공을 돌려준다.

#### EditMode 테스트

확인할 내용은 5장 S-06~S-08이다. `FakeServerTransport`와 `FakeSessionStore`를 그대로 쓴다.

### 4.4 복원과 시작 (흐름 4)

#### `MapBootstrap` 수정

```csharp
private PlayerSaveData CreateDevSaveData();
private bool TryRestore(PlayerSaveData saveData);
private void BeginGame();
private async UniTaskVoid LoadAndBeginAsync(CancellationToken cancellationToken);
private void Start(); // 수정
```

기존의 `TryCreateWorld`와 `TryCreateEconomy`는 없앤다. 직렬화 필드의 이름은 바꾸지 않아 씬에 저장된 값이 유지된다.

`CreateDevSaveData`: 씬의 고정 시드와 개발용 입력으로 저장 데이터를 만든다(`PlayerSaveData` 생성자). 반지름과 소유 타일 입력이 모두 비어 있으면 시작 반지름과 수도 한 칸을 쓴다. 한쪽만 채운 입력은 그대로 넘겨 도메인이 거부하게 한다. 인구와 돈은 개발용 입력을 쓴다.

`TryRestore`:

1. 기획 수치로 지도와 경제의 설정을 만든다. 여기서 난 오류는 저장 데이터의 문제가 아니므로 거부로 처리하지 않는다.
2. 저장 데이터와 설정으로 지도와 경제를 복원한다. 도메인이 `ArgumentException`으로 거부하거나 좌표가 계산 범위를 넘어 `OverflowException`이 나면 이유를 콘솔에 오류로 남기고 실패를 돌려준다. 새 게임으로 대신 시작하지 않는다.
3. 성공하면 지도와 경제를 필드에 보관한다.

`BeginGame`:

1. 확장 도메인을 만든다.
2. 지금의 `Start`와 같은 순서로 지도 뷰, 카메라, HUD, 수입 계산을 연결하고 링 추가와 타일 클릭을 구독한다.
3. 지도 입력을 켜고 가림막을 걷는다(`PlayerLoadScreen.Hide`).

`LoadAndBeginAsync`:

1. 로그인을 생략했으면 개발용 데이터를 만들고(`CreateDevSaveData`) 4로 간다. 서버에 요청하지 않는다.
2. 불러오는 중임을 표시하고(`PlayerLoadScreen.ShowLoading`) 유저 데이터를 불러온다(`PlayerDataLoader.LoadAsync`).
3. 세션이 끝났으면 그대로 종료한다. 씬 이동은 기존 만료 처리가 한다. 실패했으면 안내를 표시하고(`PlayerLoadScreen.ShowFailure`) 종료한다.
4. 지도와 경제를 복원한다(`TryRestore`). 거부되면 안내를 표시하고(`PlayerLoadScreen.ShowFailure`) 종료한다.
5. 게임을 시작한다(`BeginGame`).

`Start` 수정: 4.1의 1, 2 다음에, 씬이 끝나면 취소되는 불러오기를 시작한다(`LoadAndBeginAsync`). 로그인을 생략하면 기다리는 곳이 없어 같은 프레임에 게임이 시작된다.

`OnDestroy`는 바꾸지 않는다. 도메인 없이 파괴되는 경우를 이미 처리한다.

클래스와 `CreateConfig` 등의 주석에서 "서버 연동 전 고정 시드"와 "HEX-4에서 바꾼다"는 설명을 지금 동작에 맞게 고친다.

## 5. 검증 기준 및 테스트 시나리오

클라이언트 확인에는 Unity CLI(`script recompile`, `test run`, `script eval`, `console get`, `capture game_view`)를 쓴다. Play 모드의 S-10~S-13은 로컬 서버 사용을 켜고, `127.0.0.1:8000`에서 정해 둔 응답을 주고 요청을 기록하는 가짜 서버로 확인한다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | ① 줄이 없음 ② 줄의 내용이 `{}` | `GET /player` 두 번 | 두 응답의 데이터가 같다. 시드가 int32 범위이고 나머지는 Spec 5.2의 초기 데이터와 같다. 저장된 값도 같다(AC-001) | 서버 pytest |
| S-02 | ① 줄이 없음 ② 내용이 `{}`. 첫 읽기와 쓰기 사이에 다른 요청이 먼저 저장함 | `GET /player` | 먼저 저장된 시드를 돌려주고 저장된 값이 바뀌지 않는다(AC-002) | 서버 pytest |
| S-03 | 저장된 데이터가 있음 | `GET /player` | 저장된 데이터를 그대로 주고, 읽기 1회, 쓰기 0회다. 응답 키는 `data`와 `offline_seconds`다 | 서버 pytest |
| S-04 | 데이터베이스가 연결 실패, 시간 초과, 코드 없는 오류, `is_temporary` 표의 각 코드로 실패 | `GET`과 `POST /player` | 503, `database_unavailable`, 한국어 안내. 원래 오류 문구가 없다(AC-016) | 서버 pytest |
| S-05 | 데이터베이스가 `PGRST205`(테이블 없음)로 실패 | `GET`과 `POST /player` | 500, `database_error`, 한국어 안내, CORS 헤더가 있다. 원래 오류 문구가 없다 | 서버 pytest |
| S-06 | 올바른 응답. 시드는 int32 최솟값과 최댓값, 타일은 음수 좌표 포함 | 본문 읽기 | 시드, 반지름, 타일, 인구, 돈이 그대로다. `resources` 등이 없어도 읽는다 | EditMode 테스트 |
| S-07 | 필수 필드가 하나씩 없음 또는 null, `save_version` 2, 시드가 int32 밖, 타일 목록에 null, `data`가 `{}`, JSON이 아님, 빈 본문 | 본문 읽기 | 예외 없이 실패를 돌려준다 | EditMode 테스트 |
| S-08 | ① 200 ② 읽을 수 없는 200 ③ 연결 실패, 500, 503 ④ 401과 갱신 거부 ⑤ 요청 중 로그아웃 | 불러오기 | ① 성공 ②③ 실패 ④⑤ 세션 종료. ①~③, ⑤의 `/player` 요청은 1회다 | EditMode 테스트 |
| S-09 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 | 오류 0, 위반 0, 전체 통과 | 재컴파일, `dotnet format`, 테스트 실행 |
| S-10 | 로그인됨, `/player` 응답을 5초 늦춤. 데이터: 반지름 5, 소유 타일 3개, 인구 100, 돈 50 | 기다리는 동안 수도 위치를 클릭하고 휠을 굴린 뒤 응답을 기다림 | 기다리는 동안 「저장 데이터를 불러오는 중」이 보이고 지도, 경제, 카메라가 바뀌지 않는다(AC-004). 응답 뒤 시드, 반지름, 타일, 인구가 응답과 같고 돈은 50부터 늘어난다. 클릭하면 인구가 늘고 휠로 카메라가 움직인다 | `script eval`, 화면 캡처 |
| S-11 | 로그인됨. `/player`가 ① 500 ② 연결 끊김 ③ 수도 없는 영토 ④ `save_version` 2 ⑤ 소유 타일에 int32 최솟값 좌표 | 게임 씬 열기 | 「저장 데이터를 불러오지 못했습니다.」가 보이고 지도가 없다. `POST /player` 요청이 0회다 | `script eval`, 화면 캡처, 요청 기록 |
| S-12 | 로그인됨. `/player`와 갱신이 401 | 게임 씬 열기 | 만료 안내가 있는 로그인 화면이 나온다. 콘솔 오류가 없다 | `script eval`, 콘솔 조회 |
| S-13 | 로그인 생략을 켬 | ① 그대로 ② 개발용 입력에 반지름 5와 타일 2개 ③ 수도 없는 타일 입력. 입력은 Play 중 시작 전에 메모리에서만 바꾼다 | ① 시드 12345, 반지름 4, 수도 한 칸 ② 입력한 상태 ③ 안내와 콘솔 오류 1개. 모두 `/player` 요청이 0회다(AC-012) | `script eval`, 요청 기록 |
| S-14 | S-10 뒤 게임이 시작됨 | 영토 확장, 드래그, 로그아웃 | 기존처럼 동작하고 콘솔 오류가 없다 | `script eval`, 콘솔 조회 |
| S-15 | 서버 `main` push 뒤 배포가 끝남 | 배포 주소에 `GET /time`, 토큰 없이 `GET /player` | 각각 200, 401 `session_invalid`다(T-003) | `curl` |
| S-16 `[수동 확인]` | 서버 배포 뒤. 에디터 Play 모드에서 로컬 서버 사용과 로그인 생략을 끄고 실제 계정 사용 | 로그인하고 Play를 다시 시작. 다른 계정으로도 로그인 | 같은 계정의 지도는 같고, 두 계정의 지도는 다르다 | 사용자가 화면으로 확인 |
