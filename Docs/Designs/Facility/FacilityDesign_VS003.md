# Facility Design — VS-003 다시 접속해도 시설 유지하기

Level 2

공유 구조는 개요 문서 `FacilityDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

놓은 시설을 바로 저장하고, 다시 시작하면 효과와 다음 비용까지 그대로 복원한다.

- 요구사항: FR-014, FR-015의 시설 부분, FR-017 / EC-010~012 / NFR-004
- 완료 조건: AC-014~016의 시설 부분, AC-018, AC-021
- 정상 동작: 시설을 놓으면 바로 저장 요청이 나간다. 다시 접속하면 같은 자리에 이름이 보이고 인구와 수입이 같은 속도로 늘어난다.
- 제외: 자동 배치 설정의 저장(VS-004). 서버는 바꾸지 않는다.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (VS-002 구현 뒤의 코드):

- 저장 형식의 `facilities`는 빈 목록을 쓰기만 하고 읽을 때 무시한다. 기존 계정에는 모두 `[]`가 들어 있다.
- `ResourceDevelopment`가 같은 방식(기록 목록을 생성자에 넘겨 복원, 배열로 담기)을 이미 쓴다. 시설도 그 방식을 따른다.
- `PlayerAutoSave`는 타일 획득과 개발에서 즉시 저장을 요청한다. 실패한 뒤의 재시도는 `PlayerDataSaver`가 맡는다.
- `FacilityLabelsView`는 연결된 뒤에 놓인 시설만 표시한다.
- 저장 데이터가 도메인에서 거부되면 `MapBootstrap`이 게임을 시작하지 않고, 저장도 연결하지 않는다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Facilities/PlacedFacility.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/PlacedFacility.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/FacilityIds.cs`](../../../Assets/_Project/01_Scripts/Network/FacilityIds.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityLabelsView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityLabelsView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/NationFacilitiesTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/NationFacilitiesTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityPlacementTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityPlacementTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs) | 수정 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(개발용 입력 추가) |

## 3. 전체 실행 흐름 및 설계 구조

1. **도메인 복원** — 시설 기록으로 배치 규칙을 만들고, 효과를 한 번 계산해 경제에 넘긴다. 지금의 기록을 배열로 내준다.
2. **저장 형식** — 기록을 서버의 키로 쓰고 읽는다. 형식과 모르는 종류는 여기서, 좌표의 규칙은 도메인에서 거부한다.
3. **게임 연결** — 복원할 때 기록을 넘기고, 이미 있는 시설의 이름을 표시하고, 배치되면 바로 저장한다.

복원 순서는 지도 → 경제 → 개발 → 시설이다. 시장과 광산의 효과가 개발 단계를 보기 때문이다. 복원할 때는 돈을 쓰지 않고 배치 알림도 내지 않는다.

## 4. 단계별 구현 가이드

### 4.1 도메인 복원 (흐름 1)

#### `PlacedFacility` 생성

```csharp
namespace Hexpanse.Domain.Facilities
{
    /// <summary>놓인 시설 하나의 기록. 저장된 값이 규칙에 맞는지는 NationFacilities가 판정한다.</summary>
    public readonly struct PlacedFacility
    {
        public PlacedFacility(HexCoord coord, FacilityKind kind);

        public HexCoord Coord { get; }
        public FacilityKind Kind { get; }
    }
}
```

#### `NationFacilities` 수정

```csharp
public NationFacilities(HexWorld world, NationEconomy economy, ResourceDevelopment development, FacilityConfig config, IEnumerable<PlacedFacility> placedFacilities); // 매개변수 추가

/// <summary>놓인 시설의 기록. 나중에 더 놓아도 돌려준 값은 그대로다.</summary>
public PlacedFacility[] GetPlacedFacilities();

private void Restore(IEnumerable<PlacedFacility> placedFacilities);
```

`Restore`: 기록마다 다음을 순서대로 한다. 잘못된 기록은 좌표를 담은 인자 예외로 거부한다.

1. 정의되지 않은 종류면 거부한다. 개발용 입력에서만 생길 수 있다.
2. 소유하지 않은 타일이거나 수도면 거부한다.
3. 같은 좌표의 기록이 앞에 있었으면 거부한다. 버린 기록과의 중복도 센다.
4. 지금은 자원인 타일이면 그 기록만 버린다. 기획 데이터의 변경으로 계정을 막지 않는다(Spec 5.7).
5. 그 좌표의 시설로 기록한다.

생성자: 값을 보관하고 기록을 복원한 다음(`Restore`), 모든 효과를 경제에 넘기고 개발 알림을 구독한다.

`GetPlacedFacilities`: 기록을 새 배열로 만들어 돌려준다(`PlacedFacility` 생성자).

### 4.2 저장 형식 (흐름 2)

#### `FacilityIds` 수정

```csharp
public static string GetId(FacilityKind kind);
```

`GetId`: 종류를 서버의 키로 바꾼다. `TryGetKind`의 반대다.

#### `PlayerDataDtos` 수정

```csharp
// PlayerDataDto의 쓰기 전용 facilities를 대신한다
[Preserve, JsonProperty("facilities", Required = Required.Always)] public List<PlacedFacilityDto> Facilities { get; set; }

[Preserve]
internal sealed class PlacedFacilityDto
{
    [Preserve, JsonProperty("type", Required = Required.Always)] public string Type { get; set; }
    [Preserve, JsonProperty("q", Required = Required.Always)] public int Q { get; set; }
    [Preserve, JsonProperty("r", Required = Required.Always)] public int R { get; set; }
}
```

#### `PlayerSaveData` 수정

```csharp
public PlayerSaveData(int seed, int radius, IReadOnlyList<HexCoord> ownedTiles, double population, double money, IReadOnlyList<DevelopedTile> developedTiles, IReadOnlyList<PlacedFacility> placedFacilities); // 매개변수 추가

public IReadOnlyList<PlacedFacility> PlacedFacilities { get; }

public static PlayerSaveData Capture(HexWorld world, NationEconomy economy, ResourceDevelopment development, NationFacilities facilities); // 매개변수 추가
```

`Capture`: 시설의 기록(`NationFacilities.GetPlacedFacilities`)을 함께 담는다.

#### `PlayerDataSerializer` 수정

`TryRead`: 개발 기록 다음에 시설 기록을 읽는다. null인 원소가 있거나 종류를 모르면(`FacilityIds.TryGetKind`) 거짓을 돌려준다.

`Write`: 시설마다 종류의 키(`FacilityIds.GetId`)와 좌표를 쓴다. 형식 버전은 1 그대로다.

### 4.3 게임 연결 (흐름 3)

#### `FacilityLabelsView` 수정

`Bind`: 알림을 연결하기 전에 이미 있는 시설마다 이름을 만든다(`NationFacilities.GetPlacedFacilities`, `CreateLabel`).

#### `PlayerAutoSave` 수정

```csharp
private NationFacilities _facilities;

public void Bind(HexWorld world, NationEconomy economy, ResourceDevelopment development, NationFacilities facilities, PlayerDataSaver saver); // 매개변수 추가
```

`Bind`: 배치됨 알림도 즉시 저장을 요청하는 처리(`OnTileProgressed`)에 연결하고, 파괴될 때 해제한다.

#### `MapBootstrap` 수정

```csharp
[SerializeField] private List<Vector3Int> _savedFacilities = new(); // x = q, y = r, z = FacilityKind
```

개발용 저장 데이터를 만들 때 시설 기록을 함께 넣는다. 복원할 때 저장된 시설 기록을 배치 규칙에 넘긴다. 저장 규칙과 자동 저장에 시설을 함께 넘긴다.

**Unity 에디터 작업:** 컴파일한 뒤 씬을 저장해 빈 개발용 입력이 들어가게 한다.

## 5. 검증 기준 및 테스트 시나리오

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 실행 | 오류 0, 형식 위반 0, 모두 통과 | 컴파일 상태, `dotnet format`, `test run` |
| S-02 | 시설 4종과 1단계 나무가 있는 게임 | 담아서 쓰고 읽어 복원 | 시설, 돈, 초당 수입, 클릭당 인구, 네 종류의 다음 비용이 같다. 1초 뒤의 인구도 같다. 담은 뒤에 더 놓아도 담은 값은 그대로다(AC-014) | EditMode 테스트 |
| S-03 | 돈 0인 저장 기록 | 농장 1개를 복원 | 돈이 0 그대로고 배치 알림이 없다 | EditMode 테스트 |
| S-04 | 소유하지 않은 좌표, 수도, 같은 좌표 두 번(자원 타일 포함), 정의되지 않은 종류 | 각각 복원 | 모두 `ArgumentException`(AC-015) | EditMode 테스트 |
| S-05 | 소유했지만 자원인 좌표와 빈 타일의 기록 | 복원 | 자원인 좌표의 기록만 사라지고 나머지는 남는다. 돈은 그대로다(AC-015) | EditMode 테스트 |
| S-06 | 저장 형식 | `facilities` 없음, null, 문자열, null인 원소, 각 필드 없음, 모르는 `type` / `[]` | 모두 읽기 실패 / 시설 없이 읽힘(AC-015, EC-011) | EditMode 테스트 |
| S-07 | 가짜 서버, 빈 타일을 소유하고 돈 1,000 | 30초 저장을 기다리지 않고 농장을 놓고 2초 대기 → 씬을 다시 불러오기 | `POST /player`가 1회이고 본문에 새 시설과 줄어든 돈이 있다. 다시 시작하면 그 타일에 `농장`이 보이고 버튼이 `농장 150`이다(AC-016, AC-018) | C# 실행, 가짜 서버의 기록, 화면 캡처 |
| S-08 | 가짜 서버가 저장에 500으로 응답 | 농장 놓기 → 서버를 정상으로 바꾸고 11초 대기 | 시설이 그대로 있고, 재시도한 저장에 담긴다(EC-010) | C# 실행, 가짜 서버의 기록 |
| S-09 | 가짜 서버, 수도에 시설이 있는 유저 데이터 | 게임 시작 | 저장 데이터를 쓸 수 없다는 기존 안내가 나오고 `POST /player`가 0회다(AC-015) | C# 실행, 가짜 서버의 기록 |
| S-10 | 로그인 생략, 개발용 입력에 농장 1개 | 게임 시작 | 이름이 보이고 인구가 늘어난다. 서버 요청 0회(AC-021) | C# 실행 |

Web 빌드에서의 저장과 복원(NFR-004)은 VS-004까지 구현한 뒤 한 번에 확인한다.
