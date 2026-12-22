# DesignData Design — VS-001 서버가 준 수치로 게임 시작하기

Level 2

공유 구조와 기존 코드 분석은 개요 문서 `DesignDataDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

서버의 기획 데이터로 지도, 경제, 확장 수치를 정하고 게임을 시작한다.

- 요구사항: FR-001~003, FR-004(자동 재시도), FR-005, FR-006, FR-008, FR-010 / EC-001, EC-002, EC-005 / NFR-001, NFR-002
- 완료 조건: AC-001, AC-002, AC-004, AC-006, AC-008, AC-009
- 시작 조건: 로그인한 뒤 게임 씬이 열림
- 정상 동작: `/tables`를 받아 도메인 설정으로 바꾼 뒤 `/player`를 불러와 게임을 시작한다.
- 제외: 실패 문구의 구분(VS-002), 새 계정의 시작 반지름(VS-003). 이 VS에서는 실패하면 저장 데이터의 안내를 그대로 보여 준다.

## 2. 변경 범위

클라이언트:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Network/GameDesignData.cs`](../../../Assets/_Project/01_Scripts/Network/GameDesignData.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/DesignDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataDtos.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/DesignLoadResult.cs`](../../../Assets/_Project/01_Scripts/Network/DesignLoadResult.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/DesignDataLoader.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataLoader.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/AuthServices.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataParserTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataParserTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataLoaderTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataLoaderTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/TestDesignData.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/TestDesignData.cs) | 생성 |
| `Assets/_Project/01_Scripts/Tests/EditMode/Hexpanse.Tests.EditMode.asmdef` | 수정(Newtonsoft 참조) |

서버(hexpanse-server 저장소):

| 파일 | 구분 |
| --- | --- |
| `sql/002_create_design_tables.sql` | 생성 |
| `src/core/design_tables.py` | 생성 |
| `src/main.py` | 수정 |
| `tests/test_tables.py` | 생성 |
| `CLAUDE.md` | 수정(테이블을 고칠 때의 순서) |

씬과 프리팹은 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant B as MapBootstrap
    participant L as DesignDataLoader
    participant S as 서버
    participant P as PlayerDataLoader
    B->>L: 기획 데이터 받기
    L->>S: GET /tables (일시 오류면 재시도)
    S-->>L: 테이블 네 개
    L->>L: 도메인 설정으로 변환
    L-->>B: 결과
    alt 성공
        B->>P: 유저 데이터 불러오기
        P-->>B: 저장 데이터
        B->>B: 복원하고 게임 시작
    else 실패
        B->>B: 안내와 버튼
    end
```

1. **서버 응답** — 테이블을 만들고 `/tables`로 돌려준다.
2. **변환** — 응답을 읽어 도메인 설정 묶음을 만든다.
3. **받기** — 재시도 규칙을 적용하고 실패 이유를 나눈다.
4. **게임 시작** — 받은 수치로 복원하고 시작한다.

설계 결정:

- 일부 수치만 잘못돼도 전체를 쓰지 않는다. 어떤 수치가 서버 값인지 모르는 게임이 시작되는 일을 막는다.
- 쓸 수 없는 이유는 콘솔에 남긴다. 기획 데이터에는 개인 정보가 없고, 수치를 고친 사람이 원인을 찾아야 하기 때문이다.
- 응답 순서는 서버가 기본 키로 정한다. 변환 결과가 데이터베이스의 반환 순서에 기대지 않는다.
- `version`은 클라이언트가 읽지 않는다. 캐시가 없어 비교할 대상이 없다.

## 4. 단계별 구현 가이드

### 4.1 서버 응답 (흐름 1)

#### `sql/002_create_design_tables.sql` 생성

한 트랜잭션에서 테이블이 없으면 만들고, 네 테이블의 줄을 모두 지운 뒤 Spec 5.2의 값을 넣는다. 다시 실행하면 Supabase에서 따로 더하거나 고친 줄도 사라지고 파일의 값으로 돌아온다.

| 테이블 | 열 | 기본 키 |
| --- | --- | --- |
| `public.constants` | `key text`, `value double precision` | `key` |
| `public.facilities` | `id text`, `base_cost`, `cost_rate`, `effect_value`, `adj_value` (모두 `double precision`) | `id` |
| `public.resource_levels` | `tier integer`, `level integer`, `cost double precision`, `income double precision` | `tier`, `level` |
| `public.resource_spawns` | `min_ring integer`, `max_ring integer`(null 허용), `tier integer`, `chance double precision`, `guaranteed integer` | `min_ring`, `tier` |

`max_ring`만 null을 허용한다. 네 테이블 모두 RLS를 켜고 정책을 두지 않는다. 서버가 쓰는 `service_role`에 네 테이블의 `select` 권한을 명시적으로 준다. RLS를 우회하는 것과 테이블 권한은 별개라서, 권한이 없으면 `42501`로 실패한다.

#### `src/core/design_tables.py` 생성

```python
# 기획 데이터를 바꾸면 올린다
DESIGN_TABLES_VERSION = 2

# 테이블 이름(응답 키와 같다) → 정렬할 열
DESIGN_TABLE_SORT_COLUMNS: dict[str, tuple[str, ...]]

def fetch_design_tables(client) -> dict[str, list[dict]]: ...
```

`DESIGN_TABLE_SORT_COLUMNS`에는 네 테이블과 각 기본 키를 적는다.

`fetch_design_tables`: 테이블마다 모든 열을 기본 키 순서로 읽는다. 기존의 `execute_query`로 실행해 데이터베이스 오류를 약속한 응답으로 바꾼다. 테이블 이름을 키로 모아 돌려준다.

#### `src/main.py` 수정

`tables`는 비밀 키 클라이언트로 읽은 결과(`fetch_design_tables`)와 버전을 돌려준다. RLS를 켰기 때문에 공개 키로는 빈 목록이 온다. 이 파일에 있던 테이블 목록과 버전 상수는 새 파일로 옮긴다. 응답의 키(`version`, `tables`)는 바꾸지 않는다.

#### 테스트와 배포

확인할 내용은 5장 S-01, S-02다. 배포는 다음 순서를 지킨다.

1. 사용자가 Supabase SQL Editor에서 SQL을 실행하고, 이어서 S-15의 조회로 RLS와 권한을 확인한다.
2. 사용자의 승인을 받아 `main`에 push한다.
3. S-13을 확인한다.
4. 새 클라이언트는 S-13을 통과한 뒤에 공개한다. 지금 서버의 빈 응답을 새 클라이언트는 쓸 수 없는 데이터로 보기 때문이다.

클라이언트 구현은 가짜 서버로 진행할 수 있어 배포를 기다리지 않는다.

#### 서버 `CLAUDE.md` 수정

수치를 고치는 순서를 적는다: 「경제·성장 밸런스 설계서」 → `sql/002_create_design_tables.sql`의 값과 `DESIGN_TABLES_VERSION` → Supabase의 테이블 → 배포. SQL 파일을 함께 고치지 않으면 다시 실행할 때 옛 값으로 돌아간다. 게임에는 Supabase의 값이 바로 적용되고, 버전은 기록용이라 배포가 늦어도 동작에 영향이 없다. 심사가 시작된 뒤에는 `resource_spawns`를 바꾸지 않는다(Spec EC-003).

### 4.2 변환 (흐름 2)

#### `GameDesignData` 생성

```csharp
public sealed class GameDesignData
{
    public GameDesignData(MapConfig map, EconomyConfig economy, ExpansionConfig expansion);

    public MapConfig Map { get; }
    public EconomyConfig Economy { get; }
    public ExpansionConfig Expansion { get; }
}
```

이미 검증된 설정을 묶기만 한다.

#### `DesignDataDtos.cs` 생성

기존 `PlayerDataDtos.cs`처럼 모든 타입과 속성에 `[Preserve]`를 붙인다. 이번에 쓰는 테이블만 선언한다.

```csharp
internal sealed class DesignResponseDto
{
    [Preserve, JsonProperty("tables", Required = Required.Always)] public DesignTablesDto Tables { get; set; }
}

internal sealed class DesignTablesDto
{
    [Preserve, JsonProperty("constants", Required = Required.Always)] public List<DesignConstantDto> Constants { get; set; }
    [Preserve, JsonProperty("resource_spawns", Required = Required.Always)] public List<ResourceSpawnDto> ResourceSpawns { get; set; }
}

internal sealed class DesignConstantDto
{
    [Preserve, JsonProperty("key", Required = Required.Always)] public string Key { get; set; }
    [Preserve, JsonProperty("value", Required = Required.Always)] public double Value { get; set; }
}

internal sealed class ResourceSpawnDto
{
    [Preserve, JsonProperty("min_ring", Required = Required.Always)] public int MinRing { get; set; }
    [Preserve, JsonProperty("max_ring", Required = Required.AllowNull)] public int? MaxRing { get; set; }
    [Preserve, JsonProperty("tier", Required = Required.Always)] public int Tier { get; set; }
    [Preserve, JsonProperty("chance", Required = Required.Always)] public double Chance { get; set; }
    [Preserve, JsonProperty("guaranteed", Required = Required.Always)] public int Guaranteed { get; set; }
}
```

`max_ring`은 null이면 상한이 없다는 뜻이지만, 필드 자체가 없으면 형식 오류다.

#### `DesignDataParser` 생성

```csharp
public static class DesignDataParser
{
    private static double GetConstant(IReadOnlyDictionary<string, double> valueByKey, string key);
    private static MapConfig CreateMapConfig(IReadOnlyDictionary<string, double> valueByKey, IReadOnlyList<ResourceSpawnDto> spawns);
    private static GameDesignData Convert(DesignTablesDto tables);
    public static bool TryRead(string responseBody, out GameDesignData designData, out string error);
}
```

`GetConstant`: 키의 값을 돌려준다. 없으면 키 이름을 담은 `ArgumentException`을 던진다.

`CreateMapConfig`:

1. 시작 반지름을 꺼낸다(`GetConstant`). 정수가 아니면 `ArgumentException`을 던진다.
2. 등장 규칙이 하나도 없으면 `ArgumentException`을 던진다. 도메인은 빈 규칙을 허용하지만 서버의 빈 테이블은 설정 실수다.
3. 줄마다 도메인 규칙을 만들어 지도 설정을 돌려준다. 범위 검증은 도메인이 한다.

`Convert`:

1. 두 목록에 null인 줄이 있으면 `ArgumentException`을 던진다. 필수 표시는 목록의 원소까지 검사하지 않는다.
2. 상수를 키로 찾을 수 있게 모은다.
3. 지도(`CreateMapConfig`), 경제, 확장 설정을 만들어 묶는다. 경제와 확장 수치는 Spec 5.2의 키로 꺼낸다(`GetConstant`).

`TryRead`:

1. 본문을 JSON으로 읽는다. 읽은 결과가 없으면(빈 본문, `null`) 비어 있다는 이유를 담아 거짓을 돌려준다.
2. 도메인 설정으로 바꾼다(`Convert`).
3. 읽기나 변환이 `JsonException` 또는 `ArgumentException`으로 실패하면 그 메시지를 담아 거짓을 돌려준다. 다른 예외는 잡지 않는다.

### 4.3 받기 (흐름 3)

#### `DesignLoadResult.cs` 생성

```csharp
public enum DesignLoadStatus
{
    Loaded,
    Unavailable,
    Unreadable,
}

public readonly struct DesignLoadResult
{
    public DesignLoadResult(DesignLoadStatus status, GameDesignData data, string error);

    public DesignLoadStatus Status { get; }
    public GameDesignData Data { get; }
    public string Error { get; }
}
```

`Data`는 성공했을 때만, `Error`는 쓸 수 없을 때만 값이 있다.

#### `DesignDataLoader` 생성

```csharp
public sealed class DesignDataLoader
{
    private const string TablesPath = "/tables";

    private readonly IServerTransport _transport;
    private readonly StartupRetry _retry;

    public DesignDataLoader(IServerTransport transport, StartupRetry retry);
    public async UniTask<DesignLoadResult> LoadAsync(CancellationToken cancellationToken);
}
```

`LoadAsync`:

1. 시작할 때의 재시도 규칙으로 토큰 없이 요청한다. 규칙이 정한 제한 시간을 요청에 적용한다.
2. 성공 응답이 아니면 받지 못함을 돌려준다.
3. 본문을 변환한다(`DesignDataParser.TryRead`). 실패하면 이유와 함께 쓸 수 없음을, 아니면 데이터와 함께 성공을 돌려준다.

#### `AuthServices` 수정

```csharp
private static DesignDataLoader s_designDataLoader;
public static DesignDataLoader DesignDataLoader { get; }
private static void ResetServices(); // 수정
```

`DesignDataLoader`는 `WakeUp`과 같은 방식으로, 처음 쓸 때 앱의 전송 객체와 재시도 규칙으로 한 번 만든다. `ResetServices`에서 함께 비운다.

#### EditMode 테스트

확인할 내용은 5장 S-03~S-06이다.

### 4.4 게임 시작 (흐름 4)

#### `MapBootstrap` 수정

```csharp
private GameDesignData _designData;

private MapConfig CreateDevMapConfig(); // CreateConfig에서 이름 변경
private GameDesignData CreateDevDesignData();
private bool TryRestore(PlayerSaveData saveData); // 수정
private void BeginGame(); // 수정
private async UniTaskVoid LoadAndBeginAsync(CancellationToken cancellationToken); // 수정
```

`CreateDevDesignData`: 씬의 값으로 지도(`CreateDevMapConfig`), 경제, 확장 설정을 만들어 묶는다. 경제와 확장 설정을 따로 만들던 메서드는 부르는 곳이 여기뿐이라 없앤다. 클래스 설명에서도 기획 데이터 연동 전이라는 말을 뺀다.

`TryRestore`: 설정을 직접 만들지 않고 보관한 기획 데이터의 지도와 경제 설정을 쓴다. 나머지는 바꾸지 않는다.

`BeginGame`: 확장 설정도 보관한 기획 데이터에서 꺼낸다.

`LoadAndBeginAsync`:

1. 로그인을 생략했으면 개발용 수치를 보관하고(`CreateDevDesignData`) 개발용 저장 데이터를 만든 뒤 5로 간다.
2. 불러오는 중임을 표시하고 기획 데이터를 받는다(`DesignDataLoader.LoadAsync`).
3. 받지 못했으면 받지 못했다는 안내를 표시하고 끝낸다. 쓸 수 없으면 이유를 오류 로그로 남기고 읽을 수 없다는 안내를 표시하고 끝낸다. 성공이면 보관한다.
4. 유저 데이터를 불러온다. 결과 처리는 바꾸지 않는다.
5. 복원하고(`TryRestore`) 게임을 시작한다(`BeginGame`). 복원에 실패했을 때의 안내는 바꾸지 않는다.

「다시 시도」는 이 메서드를 처음부터 다시 실행하므로 기획 데이터부터 다시 받는다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구는 `Docs/Designs/PlayerData/PlayerDataDesign_VS001.md` 5장과 같다. 가짜 서버가 `/tables`에도 응답하게 한다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 네 테이블에 줄이 있는 가짜 데이터베이스 | 토큰 없이 `GET /tables` | 200이고 `version`과 네 테이블이 있다. 비밀 키 클라이언트로 읽고, 정렬 열이 기본 키다 | `uv run pytest` |
| S-02 | 데이터베이스가 ① 연결 실패, `57014`, `PGRST000` ② `PGRST205`, `42501` | `GET /tables` | ① 503 `database_unavailable` ② 500 `database_error`. 원래 메시지가 없고 CORS 헤더가 있다(AC-008) | `uv run pytest` |
| S-03 | Spec 5.2와 같은 응답. 쓰지 않는 테이블과 키도 들어 있음 | 변환 | 세 설정의 값이 5.2와 같다. 고정 시드의 지도가 `TestMapConfigs.Default()`로 만든 지도와 같다 | EditMode 테스트 |
| S-04 | 5.2와 다른 수치(반지름 5, 다른 확률과 경제·확장 수치) | 변환 | 세 설정이 모두 바뀐 값이다(AC-002) | EditMode 테스트 |
| S-05 | ① 빈 본문, HTML, `{"tables":{}}` ② 쓰는 키 5개를 하나씩 뺌 ③ `resource_spawns`가 빈 목록 ④ 반지름 4.5, 0 ⑤ 확률 합 1 초과, 등급 4 ⑥ 클릭당 인구 0, 지수 -1 ⑦ 두 테이블을 하나씩 뺌 ⑧ 두 테이블의 줄에서 필드를 하나씩 뺌(`max_ring` 포함) ⑨ 목록에 null인 줄 | 변환 | 모두 예외 없이 거짓이고 이유가 비어 있지 않다(AC-004) | EditMode 테스트 |
| S-06 | ① 503 다음 200 ② 계속 503 ③ 500 ④ 쓸 수 없는 200 ⑤ 요청 중 취소 | 받기 | ① 2회 요청 뒤 성공, 토큰 없음 ② 약 90초(84~90초) 뒤 받지 못함, 마지막 제한 시간 3초 ③ 1회, 받지 못함 ④ 1회, 쓸 수 없음 ⑤ 취소 예외, 추가 요청 없음 | EditMode 테스트 |
| S-07 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 | 오류 0, 위반 0, 전체 통과 | 재컴파일, `dotnet format`, 테스트 실행 |
| S-08 | 로그인됨. `/player`는 새 계정(인구 0, 수도 한 칸, 반지름 4). 5.2와 다른 수치(반지름 5, 클릭당 인구 3, 인구당 수입 1, 확장 계수 6, 지수 1) | 게임 씬 열기, 수도 두 번 클릭, 확장 | 요청 순서가 `/tables`, `/player`다. 지도 반지름 5, 인구 6, 초당 수입 6이고 그 인구로 확장된다. 확장 뒤 다음 기준 인구는 12다(AC-002) | `script eval`, 요청 기록 |
| S-09 | 반지름 4, 소유 타일 3개로 저장된 계정. 시작 반지름 5 | 게임 씬 열기 | 지도 반지름이 5고 소유 타일이 같다(AC-009) | `script eval` |
| S-10 | `/tables`가 ① 500 ② `{"tables":{}}` | 게임 씬 열기, 이어서 정상으로 바꾸고 「다시 시도」 | 안내와 두 버튼이 나오고 `/player` 요청은 0회다. ②는 이유가 콘솔에 남는다. 다시 시도하면 게임이 시작된다(AC-004) | `script eval`, 요청 기록, 콘솔 |
| S-11 | `/tables` 응답을 2초 늦춤 | 기다리는 동안 지도 위치를 클릭하고 휠을 돌림 | 지도와 경제가 없고 카메라가 움직이지 않는다. 응답 뒤 게임이 시작된다 | `script eval` |
| S-12 | 로그인 생략 | 게임 씬 열기 | 씬의 수치로 시작하고 서버 요청이 0회다(AC-006) | `script eval`, 요청 기록 |
| S-13 | SQL 실행과 서버 배포가 끝남 | 토큰 없이 배포된 `GET /tables` | 200이고 네 테이블의 줄 수(10, 4, 9, 6)와 모든 값이 Spec 5.2와 같다(AC-001) | `curl`과 비교 스크립트 |
| S-14 | Web 빌드. 가로챈 요청 | 로그인 | `/tables`, `/player` 순서로 요청하고 게임이 시작된다(NFR-002) | 브라우저 자동화, 화면 캡처 |
| S-15 | SQL을 실행한 직후 | SQL Editor에서 네 테이블의 `pg_class.relrowsecurity`, `pg_policies`, `has_table_privilege('service_role', …, 'select')`를 조회. `player_data`의 `select`, `insert`, `update` 권한도 함께 조회 | RLS가 모두 켜져 있고 정책이 0개이며 권한이 모두 참이다 | 사용자가 실행한 조회 결과를 대조 |
| S-16 | `[수동 확인]` 서버 배포 뒤 실제 계정 | 로그인 | 이전 진행으로 게임이 시작된다 | 사용자가 확인 |
