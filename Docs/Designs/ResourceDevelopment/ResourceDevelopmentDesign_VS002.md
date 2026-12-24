# ResourceDevelopment Design — VS-002 다시 접속해도 개발 상태 유지하기

Level 2

공유 구조는 개요 문서 `ResourceDevelopmentDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

개발한 자원 타일을 유저 데이터에 저장하고, 다시 시작하면 같은 단계와 수입으로 이어 간다.

- 요구사항: FR-008, FR-009 / EC-006~009 / NFR-003
- 완료 조건: AC-008~010, AC-014(개발용 저장 입력)
- 시작 조건: 기획 데이터와 유저 데이터를 받음
- 정상 동작: 개발하면 바로 저장되고, 새로 고치면 단계, 돈, 초당 수입이 이어진다.
- 제외: 서버 변경, 저장 재시도 규칙 변경, 타일 위의 표시(VS-003)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- VS-001의 `ResourceDevelopment`는 단계를 비운 채 시작한다. 만드는 곳은 `MapBootstrap.TryRestore`와 테스트뿐이다.
- `MapBootstrap.TryRestore`는 도메인을 만들다 인자 예외가 나면 복원할 수 없는 데이터로 다룬다. 이때 자동 저장은 연결되지 않아 서버의 데이터를 덮어쓰지 않는다.
- `PlayerDataDto`의 `resources`는 항상 빈 배열을 쓰고, 읽을 때 무시한다. 클라이언트는 지금까지 모든 저장에 이 키를 썼고, 서버의 초기 데이터에도 있다. 그래서 필수로 읽어도 기존 계정이 막히지 않는다.
- `PlayerDataSaver`는 즉시 저장 요청, 실패 뒤의 재시도, 진행 중 요청과 겹칠 때의 처리를 이미 갖고 있다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Development/DevelopedTile.cs`](../../../Assets/_Project/01_Scripts/Domain/Development/DevelopedTile.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Development/ResourceDevelopment.cs`](../../../Assets/_Project/01_Scripts/Domain/Development/ResourceDevelopment.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Development/ResourceDevelopmentTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Development/ResourceDevelopmentTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs) | 수정(응답에 `resources` 추가) |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs) | 수정(생성자) |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(개발용 저장 입력) |

## 3. 전체 실행 흐름 및 설계 구조

1. **복원** — 저장된 단계를 검증해 개발 규칙을 만들고, 그 수입을 경제에 넘긴다.
2. **저장 형식** — 지금의 단계를 저장 데이터에 담아 JSON으로 쓰고, 받은 JSON을 다시 저장 데이터로 읽는다.
3. **시작과 저장 연결** — 읽은 단계로 게임을 시작하고, 개발할 때마다 바로 저장하게 한다.

책임과 의존성:

- 형식이 틀린 것(키 없음, null, 정수가 아님)은 Network가 거부한다. 게임 규칙에 맞는지는 도메인이 판정한다. 기존 저장 데이터와 같은 경계다.
- 저장된 기록이 소유한 타일인지 보려면 지도가, 단계를 낮추려면 단계 표가 필요하다. 그래서 지도와 경제를 만든 뒤 개발 규칙의 생성자에서 검증한다.
- 저장된 단계는 생성자의 필수 인자다. 기본값을 두면 넘기는 것을 잊었을 때 개발 상태를 잃은 채 저장된다.

## 4. 단계별 구현 가이드

### 4.1 복원 (흐름 1)

#### `DevelopedTile` 생성

```csharp
namespace Hexpanse.Domain.Development
{
    public readonly struct DevelopedTile
    {
        public DevelopedTile(HexCoord coord, int level);

        public HexCoord Coord { get; }
        public int Level { get; }
    }
}
```

개발한 타일 하나의 기록이다. 값을 검증하지 않는다. 저장된 값이 규칙에 맞는지는 개발 규칙이 판정한다.

#### `ResourceDevelopment` 수정

```csharp
public ResourceDevelopment(HexWorld world, NationEconomy economy, DevelopmentConfig config, IEnumerable<DevelopedTile> developedTiles); // 매개변수 추가

/// <summary>1단계 이상인 타일의 기록. 나중에 개발해도 돌려준 값은 그대로다.</summary>
public DevelopedTile[] GetDevelopedTiles();

private void Restore(IEnumerable<DevelopedTile> developedTiles);
```

`GetDevelopedTiles`: 기록된 타일마다 좌표와 단계를 담은 새 배열을 돌려준다.

`Restore`: 저장된 기록을 차례로 처리한다.

1. 단계가 1보다 작으면 인자 예외로 거부한다.
2. 소유한 좌표가 아니면 거부한다.
3. 앞에서 나온 좌표면 거부한다. 뒤에서 버리는 기록도 나온 좌표로 센다.
4. 지금은 자원이 아닌 좌표면 이 기록만 버리고 다음으로 넘어간다(EC-006).
5. 단계가 그 등급의 최고 단계(`DevelopmentConfig.GetMaxLevel`)보다 높으면 최고 단계로 낮춰 기록한다.

생성자:

1. 지도, 경제, 단계 표를 보관한다.
2. 저장된 단계를 복원한다(`Restore`).
3. 개발 수입의 합을 경제에 넘긴다(`CalculateIncome`, `NationEconomy.SetResourceIncome`). 돈은 쓰지 않고 개발 알림도 내지 않는다.

이 단계에서 `MapBootstrap`과 테스트의 생성자 호출은 빈 목록을 넘기도록 고쳐 컴파일되게 한다.

### 4.2 저장 형식 (흐름 2)

#### `PlayerSaveData` 수정

```csharp
public PlayerSaveData(int seed, int radius, IReadOnlyList<HexCoord> ownedTiles, double population, double money, IReadOnlyList<DevelopedTile> developedTiles); // 매개변수 추가

public IReadOnlyList<DevelopedTile> DevelopedTiles { get; }

public static PlayerSaveData Capture(HexWorld world, NationEconomy economy, ResourceDevelopment development); // 매개변수 추가
```

`Capture`는 기존 값과 함께 지금의 개발 기록(`ResourceDevelopment.GetDevelopedTiles`)을 담는다.

#### `PlayerDataDtos` 수정

```csharp
// PlayerDataDto의 기존 Resources를 바꾼다. 선언 위치는 그대로 두어 JSON의 키 순서를 유지한다.
[Preserve, JsonProperty("resources", Required = Required.Always)] public List<DevelopedTileDto> Resources { get; set; }

[Preserve]
internal sealed class DevelopedTileDto
{
    [Preserve, JsonProperty("q", Required = Required.Always)] public int Q { get; set; }
    [Preserve, JsonProperty("r", Required = Required.Always)] public int R { get; set; }
    [Preserve, JsonProperty("level", Required = Required.Always)] public int Level { get; set; }
}
```

#### `PlayerDataSerializer` 수정

`TryRead`: 소유 타일을 옮긴 다음, 같은 방식으로 개발 기록을 옮긴다. null인 원소가 있으면 읽을 수 없는 데이터다.

`Write`: 개발 기록마다 좌표와 단계를 쓴다.

### 4.3 시작과 저장 연결 (흐름 3)

#### `PlayerAutoSave` 수정

```csharp
private ResourceDevelopment _development;

public void Bind(HexWorld world, NationEconomy economy, ResourceDevelopment development, PlayerDataSaver saver); // 매개변수 추가
```

기존 `OnTileClaimed`는 이름을 `OnTileProgressed`로 바꾸고 타일 획득과 개발이 함께 쓴다. 하는 일은 그대로 즉시 저장 요청이다. `Bind`에서 개발 알림을 더 구독하고 `OnDestroy`에서 해제한다.

개발 알림은 단계, 돈, 수입이 모두 바뀐 뒤에 오고 저장할 내용은 요청을 보내는 순간에 담으므로, 새 단계와 줄어든 돈이 함께 저장된다.

#### `MapBootstrap` 수정

```csharp
[SerializeField] private List<Vector3Int> _savedDeveloped = new(); // x = q, y = r, z = 단계. 개발용 저장 입력의 맨 뒤
```

- `CreateDevSaveData`: 개발용 입력을 개발 기록으로 바꿔 두 경우 모두 저장 데이터에 넣는다. 새 게임인데 기록이 있으면 도메인이 거부한다.
- `TryRestore`: 저장 데이터의 개발 기록으로 개발 규칙을 만든다(`ResourceDevelopment` 생성자). 거부되면 기존 처리대로 안내가 나온다.
- `BeginGame`: 저장할 상태를 담을 때 개발 규칙도 넘기고(`PlayerSaveData.Capture`), 자동 저장에도 연결한다(`PlayerAutoSave.Bind`).

**Unity 에디터 작업:** `SampleScene`에서 개발용 저장 입력이 비어 있는지 확인하고 저장한다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구와 "클릭"의 뜻은 VS-001 5장과 같다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4장까지 작성, 씬 저장 | 재컴파일, 형식 검사, EditMode 전체 실행 | 오류 0, 형식 위반 0, 모두 통과 | 컴파일 상태, `dotnet format --verify-no-changes`, `test_run` |
| S-02 | 나무 2단계, 돌 1단계 기록, 인구 100, 돈 1,285 | 복원한 뒤 나무를 개발 | 복원하면 단계가 같고 돈 1,285, 초당 수입 9다(2 + 3 + 4). 개발하면 나무는 3단계, 돈은 5가 된다(AC-008) | EditMode 테스트 |
| S-03 | 단계 0 / 단계 −1 / 소유하지 않은 (0, 1) / 지도 밖 / 같은 좌표 두 번 / 빈 땅의 기록이 두 번 | 각각 복원 | 모두 `ArgumentException`(AC-009) | EditMode 테스트 |
| S-04 | 수도와 소유한 빈 땅의 기록 + 나무 1단계 / 나무 4단계 | 각각 복원 | 나무만 남고 수입 1 / 3단계로 낮아지고 수입 9. 기록을 다시 조회해도 같다(AC-009, EC-006) | EditMode 테스트 |
| S-05 | 저장 데이터에 두 기록 | JSON으로 쓰기 | `resources`가 `[{"q":1,"r":0,"level":2},…]`이고 나머지 키와 순서는 그대로다 | EditMode 테스트 |
| S-06 | 여러 타일을 개발한 게임 | 담기 → 쓰기 → 읽기 → 복원 | 단계, 돈, 초당 수입이 같다. 담은 뒤에 더 개발해도 담은 값은 그대로다(AC-008) | EditMode 테스트 |
| S-07 | `resources`가 없음, null, 원소가 null, `q`·`r`·`level`이 하나씩 없음, 단계가 1.5 / `[]` | 읽기 | 모두 거짓 / 참이고 기록 0개(AC-009, EC-007) | EditMode 테스트 |
| S-08 | 가짜 서버, 나무를 소유하고 돈 200 | 로그인 → 나무 클릭 → 1초 기다림 | `POST /player`가 1회이고 `resources`가 그 나무 1단계, 돈이 120 이상 130 미만이다(AC-010) | C# 실행, 가짜 서버의 기록 |
| S-09 | S-08에 이어서 | 게임 씬을 다시 불러옴 | 1단계와 초당 수입이 같다(AC-008) | C# 실행 |
| S-10 | 가짜 서버가 `POST /player`에 503 | 개발 → 서버 복구 → 최대 12초 기다림 | 실패 안내가 켜지고 단계는 그대로다. 복구 뒤 재시도에 새 단계가 담기고 안내가 꺼진다(AC-010, EC-008) | C# 실행 |
| S-11 | 가짜 서버의 유저 데이터가 소유하지 않은 타일의 기록 / 같은 좌표 두 번 / `resources` 없음 | 각각 게임 시작 | 저장 데이터를 읽을 수 없다는 안내가 나오고 `POST /player`가 0회다(AC-009) | C# 실행 |
| S-12 | 로그인 생략, 개발용 입력에 나무 2단계 | Play 시작 | 2단계로 시작하고 요청이 0회다(AC-014, EC-009) | C# 실행, 가짜 서버의 기록 |
| S-13 | Web 빌드, 요청을 가로챈 가짜 응답 | 로그인 → 나무 클릭 → 새로 고침 → 다시 클릭 | 첫 저장에 1단계가 담긴다. 새로 고친 뒤의 저장에 2단계가 담긴다(NFR-003) | 브라우저 자동화 |
