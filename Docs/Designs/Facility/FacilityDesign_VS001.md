# Facility Design — VS-001 농장을 사서 놓고 인구를 자동으로 늘리기

Level 2

공유 구조는 개요 문서 `FacilityDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

농장 버튼을 누르면 배치 모드가 되고, 강조된 타일을 클릭하면 돈이 줄고 인구가 저절로 늘어난다.

- 요구사항: FR-001~005, FR-009, FR-013, FR-016~018 / EC-001, EC-002, EC-004~007, EC-009, EC-012 / NFR-001~003
- 완료 조건: AC-001~003, AC-007~010, AC-013, AC-017~022 (AC-018의 복원된 시설은 VS-003)
- 시작 조건: 기획 데이터와 유저 데이터를 받아 게임이 시작됨
- 정상 동작: 돈 100으로 농장 버튼을 누르고 소유한 빈 타일을 클릭하면 돈이 100 줄고 인구가 초당 1씩 늘어난다. 이웃한 농장은 서로 25%씩 늘어난다.
- 제외: 신전, 시장, 광산의 효과와 버튼(VS-002). 저장과 복원(VS-003). 그 전까지 다시 접속하면 농장이 사라진다. 자동 배치(VS-004), 미리보기(VS-005)

수치는 4종을 모두 읽고 검증한다. 하나라도 없으면 게임을 시작하지 않는 규칙(FR-013) 때문이다. 살 수 있는 것은 버튼이 있는 농장뿐이다.

## 2. 기존 코드 분석 및 변경 범위

기존 구조는 개요 2장과 같다. 이 VS에 필요한 사실만 더한다.

- `GameDesignData`의 생성자를 부르는 곳은 `DesignDataParser`와 `MapBootstrap`뿐이다.
- `TestDesignData`의 응답에는 `facilities`가 농장 한 줄만 있어, 표를 읽기 시작하면 기존 테스트가 거부된다.
- `Hud` 캔버스의 자식 순서는 상단 텍스트 → 로그아웃 버튼 → 저장 실패 안내 → 로그아웃 저장 화면 → 불러오기 화면이다. 뒤의 두 화면은 전체를 덮는다. 기준 해상도는 1920×1080이다.
- 저장 실패 안내는 왼쪽 아래(x 40~740, y 30~94), 로그아웃 버튼은 오른쪽 아래에 있다.
- 화면을 덮어도 선택된 버튼은 Enter 키로 눌린다(`SaveAndLogoutButton`의 기존 주석).

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityKind.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityKind.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Economy/FacilityEffects.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/FacilityEffects.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityPlacement.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityPlacement.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TerritoryExpansion.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TerritoryExpansion.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/FacilityIds.cs`](../../../Assets/_Project/01_Scripts/Network/FacilityIds.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/DesignDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/GameDesignData.cs`](../../../Assets/_Project/01_Scripts/Network/GameDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilitySettings.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilitySettings.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityNames.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityNames.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityPlacementPanel.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityPlacementPanel.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityLabelsView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityLabelsView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/TestFacilityConfigs.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/TestFacilityConfigs.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityConfigTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityConfigTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/NationFacilitiesTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/NationFacilitiesTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityPlacementTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityPlacementTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/NationEconomyTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/NationEconomyTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Expansion/TerritoryExpansionTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Expansion/TerritoryExpansionTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/TestDesignData.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/TestDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataParserTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataParserTests.cs) | 수정 |
| `Assets/_Project/ThirdParty/NotoSansKR/NotoSansKR-Bold SDF.asset` | 수정(글자 12개 추가) |
| `Assets/_Project/03_Art/Materials/Map/TilePlaceable.mat` | 생성 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정 |

유저 데이터의 형식, `PlayerAutoSave`, `MapPointerInput`, 서버는 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant U as FacilityBuyButton
    participant P as FacilityPlacement
    participant M as HexMapView
    participant B as MapBootstrap
    participant F as NationFacilities
    participant E as NationEconomy
    U->>P: 농장 놓기 시작
    P-->>M: 바뀜 → 놓을 수 있는 타일 강조
    Note over B: 타일 클릭
    B->>E: 지난 시간 반영
    B->>P: 그 타일에 놓기
    P->>F: 배치
    F->>E: 비용만큼 돈 쓰기
    F->>E: 시설 효과 전달
    F-->>F: 배치됨 알림
    P-->>M: 바뀜 → 원래 강조로
```

흐름은 여섯 구간이며 4장의 단계와 하나씩 대응한다.

1. **수치 준비** — 서버 응답이나 씬의 수치를 검증된 시설 수치로 바꿔 기획 데이터 묶음에 넣는다.
2. **시간 반영** — 경제가 시설 효과를 받아 지난 시간의 인구와 돈을 계산한다.
3. **배치 규칙 만들기** — 게임을 복원할 때 배치 규칙을 만든다.
4. **배치 진행** — 구매로 시작하고, 타일 클릭이나 취소로 끝난다.
5. **지도 표시** — 모드에 맞는 타일을 강조하고, 시설 이름을 보인다.
6. **구매 화면** — 버튼과 배치 안내를 도메인의 상태에 맞춘다.

책임과 의존성:

- 놓을 수 없는 이유는 구별해서 돌려주지 않는다. 배치 모드에서는 어느 경우든 아무 일도 일어나지 않는다.
- 배치됨 알림은 시설, 돈, 효과가 모두 바뀐 뒤에 온다. 배치 진행의 바뀜 알림은 그보다 뒤에 온다.
- 경제는 농장이 아니라 "초당 인구"만 안다. 효과 묶음은 VS-002에서 값이 늘어난다.

## 4. 단계별 구현 가이드

### 4.1 수치 준비 (흐름 1)

#### `FacilityKind`, `FacilityStats` 생성

```csharp
namespace Hexpanse.Domain.Facilities
{
    public enum FacilityKind
    {
        Farm,
        Temple,
        Market,
        Mine,
    }

    public sealed class FacilityStats
    {
        public FacilityStats(FacilityKind kind, double baseCost, double costRate, double effect, double adjacencyBonus);

        public FacilityKind Kind { get; }
        public double BaseCost { get; }
        public double CostRate { get; }
        public double Effect { get; }
        public double AdjacencyBonus { get; }
    }
}
```

`FacilityStats`는 서버 `facilities`의 한 줄이다. 효과와 보너스의 의미가 종류마다 다르다는 점과 `FacilitySpec.md` 5.1을 문서 주석으로 남긴다.

`FacilityStats` 생성자는 잘못된 값을 그 값을 담은 인자 예외로 거부한다. NaN은 모든 비교가 거짓이므로 허용 범위 안인지로 판정한다.

1. 정의되지 않은 종류면 거부한다.
2. 기본 비용이 0보다 큰 유한한 수가 아니면 거부한다.
3. 증가율이 1 이상의 유한한 수가 아니면 거부한다.
4. 효과와 보너스가 각각 0 이상의 유한한 수가 아니면 거부한다.
5. 값을 보관한다.

#### `FacilityConfig` 생성

```csharp
namespace Hexpanse.Domain.Facilities
{
    public sealed class FacilityConfig
    {
        private readonly Dictionary<FacilityKind, FacilityStats> _statsByKind = new();

        public FacilityConfig(IEnumerable<FacilityStats> stats);

        public FacilityStats GetStats(FacilityKind kind);
    }
}
```

`FacilityConfig` 생성자:

1. 받은 줄을 종류별로 보관한다. 이미 있는 종류면 인자 예외로 거부한다.
2. 정의된 모든 종류가 있는지 확인하고, 없으면 그 종류를 담은 인자 예외로 거부한다.

`GetStats`: 그 종류의 수치를 돌려준다.

#### `FacilityIds` 생성

```csharp
namespace Hexpanse.Network
{
    internal static class FacilityIds
    {
        public static bool TryGetKind(string id, out FacilityKind kind);
    }
}
```

`TryGetKind`: 서버의 키 `farm`, `temple`, `market`, `mine`을 종류로 바꾼다. 그 밖의 키는 거짓이다. 유저 데이터의 `type`도 같은 키를 쓰므로 VS-003이 함께 쓴다는 주석을 남긴다.

#### `DesignDataDtos` 수정

```csharp
// DesignTablesDto에 추가
[Preserve, JsonProperty("facilities", Required = Required.Always)] public List<FacilityStatsDto> Facilities { get; set; }

[Preserve]
internal sealed class FacilityStatsDto
{
    [Preserve, JsonProperty("id", Required = Required.Always)] public string Id { get; set; }
    [Preserve, JsonProperty("base_cost", Required = Required.Always)] public double BaseCost { get; set; }
    [Preserve, JsonProperty("cost_rate", Required = Required.Always)] public double CostRate { get; set; }
    [Preserve, JsonProperty("effect_value", Required = Required.Always)] public double EffectValue { get; set; }
    [Preserve, JsonProperty("adj_value", Required = Required.Always)] public double AdjacencyValue { get; set; }
}
```

#### `GameDesignData` 수정

```csharp
public GameDesignData(MapConfig map, EconomyConfig economy, ExpansionConfig expansion, DevelopmentConfig development, FacilityConfig facilities); // 매개변수 추가

public FacilityConfig Facilities { get; }
```

#### `DesignDataParser` 수정

```csharp
private static FacilityStats ToFacilityStats(FacilityStatsDto row);
private static FacilityConfig CreateFacilityConfig(IReadOnlyList<FacilityStatsDto> rows);
```

`ToFacilityStats`: 키를 종류로 바꾸고(`FacilityIds.TryGetKind`), 모르는 키면 인자 예외로 거부한다. 도메인의 수치 한 줄을 만들어 돌려준다(`FacilityStats` 생성자).

`CreateFacilityConfig`: 각 줄을 바꿔(`ToFacilityStats`) 시설 수치를 만들어 돌려준다(`FacilityConfig` 생성자). 빈 테이블과 빠진 종류는 도메인이 거부한다.

`Convert` 수정: null인 줄이 있는지 보는 기존 검사에 새 테이블을 더하고, 묶음에 시설 수치를 넣는다(`CreateFacilityConfig`, `GameDesignData` 생성자).

#### `FacilitySettings` 생성

```csharp
namespace Hexpanse.Game.Facilities
{
    [Serializable]
    public sealed class FacilitySettings
    {
        [SerializeField] private FacilityKind _kind;
        [SerializeField] private double _baseCost;
        [SerializeField] private double _costRate;
        [SerializeField] private double _effect;
        [SerializeField] private double _adjacencyBonus;

        public FacilitySettings(FacilityKind kind, double baseCost, double costRate, double effect, double adjacencyBonus);

        public FacilityStats ToStats();
    }
}
```

`ToStats`: 다섯 값으로 도메인의 수치를 만들어 돌려준다(`FacilityStats` 생성자).

#### `MapBootstrap` 수정

개발 단계 필드 뒤에 둔다. 기본값은 Spec 5.1의 4줄이다.

```csharp
[SerializeField, Header("Facilities")] private List<FacilitySettings> _facilitySettings = new() { /* Spec 5.1의 4줄 */ };
```

`CreateDevDesignData` 수정: 각 줄을 도메인의 수치로 바꿔(`FacilitySettings.ToStats`) 만든 시설 수치(`FacilityConfig` 생성자)를 묶음에 함께 넣는다.

**Unity 에디터 작업:** 컴파일한 뒤 `SampleScene`의 `MapBootstrap`에 4줄이 들어 있는지 확인하고 씬을 저장한다.

### 4.2 시간 반영 (흐름 2)

#### `FacilityEffects` 생성

```csharp
namespace Hexpanse.Domain.Economy
{
    /// <summary>모든 시설의 효과를 합한 값. 경제는 시설 종류와 이웃을 모른다 (Facility ADR-001).</summary>
    public readonly struct FacilityEffects
    {
        public FacilityEffects(double populationPerSecond);

        public double PopulationPerSecond { get; }
    }
}
```

경제가 `Facilities` 네임스페이스를 참조하지 않도록 경제 쪽에 둔다.

#### `NationEconomy` 수정

```csharp
private FacilityEffects _facilityEffects;

public void SetFacilityEffects(FacilityEffects effects);
public void Advance(double elapsedSeconds); // 처리 변경
```

`SetFacilityEffects`: 받은 효과로 바꾼다. 바뀌기 전의 시간을 먼저 반영한 뒤에 불러야 한다는 주석을 남긴다. 농장은 배치하는 순간의 초당 수입을 바꾸지 않으므로 이 VS에서는 알리지 않는다.

`Advance`:

1. 지난 시간이 0 이하면 끝낸다.
2. 그동안 늘어날 인구를 초당 인구 × 지난 시간으로 구한다.
3. 그동안의 평균 인구(지금 인구 + 늘어날 인구의 절반)로 인구 수입을 구하고 개발 수입을 더해, 지난 시간을 곱한다. 인구가 일정하게 늘어 평균으로 정확히 계산된다는 주석을 남긴다.
4. 인구와 돈을 모두 바꾼다. 알림을 받은 쪽이 어느 값을 조회해도 새 값이 되도록 알림보다 먼저 한다.
5. 들어온 돈이 0이 아니면 돈이 바뀌었다고 알린다.
6. 늘어난 인구가 0이 아니면 인구와 초당 수입이 바뀌었다고 차례로 알린다.

농장이 없으면 늘어날 인구가 0이라 지금과 같은 값과 알림이 된다. 메서드 위의 주석은 "인구, 개발 수입, 시설 효과가 바뀌기 전"으로 고친다.

### 4.3 배치 규칙 만들기 (흐름 3)

#### `NationFacilities` 생성

```csharp
namespace Hexpanse.Domain.Facilities
{
    public sealed class NationFacilities
    {
        private readonly HexWorld _world;
        private readonly NationEconomy _economy;
        private readonly FacilityConfig _config;
        private readonly Dictionary<HexCoord, FacilityKind> _kindByCoord = new();

        public NationFacilities(HexWorld world, NationEconomy economy, FacilityConfig config);

        /// <summary>시설이 놓인 직후 그 좌표를 알린다. 돈과 효과도 이미 바뀌어 있다.</summary>
        public event Action<HexCoord> FacilityPlaced;

        public bool TryGetFacility(HexCoord coord, out FacilityKind kind);
        public double GetNextCost(FacilityKind kind);
        public bool CanPlaceAt(HexCoord coord);
        public IReadOnlyCollection<HexCoord> GetPlaceableTiles();
        public bool CanPurchase(FacilityKind kind);
        public bool TryPlace(FacilityKind kind, HexCoord coord);

        private double CalculateFarmOutput(HexCoord coord);
        private FacilityEffects CalculateEffects();
    }
}
```

`NationFacilities` 생성자: 세 값을 보관한다. 시설이 없으므로 경제에 넘길 효과가 없다.

`TryGetFacility`: 그 좌표의 시설 종류를 돌려준다. 없으면 거짓이다.

`GetNextCost`: 그 종류의 기본 비용에 증가율을 보유 수만큼 거듭제곱해 곱한 값을 돌려준다(`FacilityConfig.GetStats`). 보유 수는 기록에서 센다.

`CanPlaceAt`: 다음을 모두 만족하면 참이다.

1. 소유한 타일이다. 지도 밖도 여기서 걸러진다.
2. 수도가 아니다. 수도의 등급은 "자원 없음"이라 등급만으로는 걸러지지 않는다.
3. 자원 타일이 아니다.
4. 시설이 없다.

`GetPlaceableTiles`: 소유한 타일 중 놓을 수 있는 타일(`CanPlaceAt`)을 모아 돌려준다.

`CanPurchase`: 다음 비용을 쓸 수 있고(`GetNextCost`, `NationEconomy.CanSpend`), 소유한 타일 중 놓을 수 있는 타일이 하나라도 있으면(`CanPlaceAt`) 참이다. 돈을 먼저 본다. 매 프레임 불리므로 돈이 모자랄 때 타일을 훑지 않기 위해서다.

`CalculateFarmOutput`: 여섯 이웃 가운데 농장의 수를 센다. 효과 × (1 + 보너스 × 이웃 농장 수)를 돌려준다(`FacilityConfig.GetStats`).

`CalculateEffects`: 기록된 농장마다 초당 인구(`CalculateFarmOutput`)를 더해 효과 묶음을 만들어 돌려준다(`FacilityEffects` 생성자).

`TryPlace`:

1. 놓을 수 없는 타일이면 거짓을 돌려준다(`CanPlaceAt`).
2. 다음 비용만큼 돈을 쓴다(`GetNextCost`, `NationEconomy.TrySpend`). 모자라면 거짓을 돌려준다.
3. 이 타일의 시설을 기록한다.
4. 모든 효과를 다시 계산해(`CalculateEffects`) 경제에 넘긴다(`NationEconomy.SetFacilityEffects`).
5. 배치됐다고 알리고 참을 돌려준다.

#### `MapBootstrap` 수정

```csharp
private NationFacilities _facilities;
```

`TryRestore` 수정: 개발 규칙을 만든 다음 지도, 경제, 시설 수치로 배치 규칙을 만든다(`NationFacilities` 생성자). 지도를 보관하는 줄은 지금처럼 마지막에 둔다.

### 4.4 배치 진행 (흐름 4)

#### `FacilityPlacement` 생성

```csharp
namespace Hexpanse.Domain.Facilities
{
    /// <summary>놓을 시설을 고르고 타일을 정할 때까지의 진행. 저장하지 않는다 (Facility ADR-002).</summary>
    public sealed class FacilityPlacement
    {
        private readonly NationFacilities _facilities;

        public FacilityPlacement(NationFacilities facilities);

        /// <summary>놓으려는 시설이 바뀌어 다시 조회해야 함을 알린다.</summary>
        public event Action Changed;

        /// <summary>놓으려는 시설. 배치 모드가 아니면 null이다.</summary>
        public FacilityKind? SelectedKind { get; private set; }

        public bool TryBegin(FacilityKind kind);
        public bool TryPlace(HexCoord coord);
        public void Cancel();

        private void SetSelectedKind(FacilityKind? kind);
    }
}
```

`SetSelectedKind`: 지금과 같은 값이면 끝낸다. 다르면 바꾸고 알린다.

`TryBegin`: 지금 살 수 없는 시설이면(`NationFacilities.CanPurchase`) 거짓을 돌려준다. 살 수 있으면 놓으려는 시설로 정하고(`SetSelectedKind`) 참을 돌려준다. 다른 시설을 놓으려던 중이면 새 시설로 바뀐다.

`TryPlace`:

1. 놓으려는 시설이 없으면 거짓을 돌려준다.
2. 그 타일에 놓는다(`NationFacilities.TryPlace`). 놓지 못하면 거짓을 돌려주고 모드를 유지한다.
3. 놓으려는 시설을 비우고(`SetSelectedKind`) 참을 돌려준다.

`Cancel`: 놓으려는 시설을 비운다(`SetSelectedKind`).

#### `MapBootstrap` 수정

```csharp
private FacilityPlacement _placement;
```

`BeginGame` 수정: 확장 규칙을 만든 다음 배치 진행을 만든다(`FacilityPlacement` 생성자).

`OnTileClicked` 수정:

1. 지난 시간을 반영하는 지금의 첫 줄은 그대로다. 주석에 시설 효과를 더한다.
2. 놓으려는 시설이 있으면 그 타일에 놓기를 요청하고(`FacilityPlacement.TryPlace`) 결과와 관계없이 끝낸다. 놓지 못한 클릭도 개발, 인구, 확장으로 넘어가지 않는다(Spec 5.3).
3. 이후의 개발, 인구, 확장은 그대로다.

### 4.5 지도 표시 (흐름 5)

#### `TerritoryExpansion` 수정

```csharp
/// <summary>얻을 수 있는 타일이 바뀌었음을 알린다. 인구만 늘고 조건이 그대로면 오지 않는다 (Facility ADR-003).</summary>
public event Action ClaimableTilesChanged;

private bool _couldExpand; // 마지막으로 확인한 확장 조건. 알림을 낼지 정하는 데만 쓴다
```

생성자 수정: 구독하기 전에 지금의 조건을 기억한다.

`OnPopulationChanged` 수정: 지금처럼 바뀜을 알린 다음, 조건이 기억한 값과 같으면 끝낸다. 다르면 새 값을 기억하고 얻을 수 있는 타일이 바뀌었다고 알린다.

`OnTileClaimed` 수정: 지금처럼 바뀜을 알린 다음, 지금의 조건을 기억하고 얻을 수 있는 타일이 바뀌었다고 항상 알린다.

#### `HexMapView` 수정

```csharp
[SerializeField] private Material _placeableMaterial;

private readonly HashSet<HexCoord> _highlighted = new(); // _claimable을 대신한다
private NationFacilities _facilities;
private FacilityPlacement _placement;

public void Bind(HexWorld world, TerritoryExpansion expansion, NationFacilities facilities, FacilityPlacement placement); // 매개변수 추가

private IReadOnlyCollection<HexCoord> GetTilesToHighlight();
private void RefreshHighlights(); // RefreshClaimable을 대신한다
private Material GetBaseMaterial(HexCoord coord); // 처리 변경
```

`GetTilesToHighlight`: 배치 모드면 놓을 수 있는 타일(`NationFacilities.GetPlaceableTiles`)을, 아니면 지금 얻을 수 있는 타일을 돌려준다.

`GetBaseMaterial`: 소유한 타일이면 강조 중일 때 배치 가능 머티리얼, 아니면 소유 머티리얼을 돌려준다. 소유하지 않은 타일은 강조 중일 때 확장 가능 머티리얼, 아니면 기본 머티리얼이다. 두 강조는 동시에 켜지지 않고, 놓을 수 있는 타일은 항상 소유 타일이다.

`RefreshHighlights`: `RefreshClaimable`의 처리를 그대로 쓰되 강조할 타일을 `GetTilesToHighlight`에서 받는다.

`Bind`: 받은 도메인을 보관하고 처음 강조할 타일을 `GetTilesToHighlight`에서 받는다. `RefreshHighlights`를 확장의 바뀜 알림 대신 얻을 수 있는 타일의 알림(`ClaimableTilesChanged`)과 배치 진행의 바뀜 알림에 연결한다. 나머지는 그대로다. `OnDestroy`에서 둘 다 해제한다. 새 링을 처리하는 곳의 호출도 새 이름으로 바꾼다.

**Unity 에디터 작업:** `TileOwned` 머티리얼을 복사해 `TilePlaceable`을 만들고 소유 타일, 확장 가능 타일과 구별되는 밝은 초록 계열로 바꾼다. `HexMapView`에 연결한다.

#### `FacilityNames` 생성

```csharp
namespace Hexpanse.Game.Facilities
{
    internal static class FacilityNames
    {
        public static string GetName(FacilityKind kind);
    }
}
```

`GetName`: 농장이면 `농장`이다. 나머지는 VS-002에서 더하며 지금은 빈 문자열이다. 글자를 바꾸면 폰트에도 추가해야 한다는 주석을 둔다.

#### `FacilityLabelsView` 생성

```csharp
namespace Hexpanse.Game.Facilities
{
    public sealed class FacilityLabelsView : MonoBehaviour
    {
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private TMP_Text _labelPrefab;
        [SerializeField] private Vector3 _labelOffset = new(0f, 0.75f, -0.25f);

        private NationFacilities _facilities;

        public void Bind(NationFacilities facilities);
        private void CreateLabel(HexCoord coord);
        private void OnDestroy();
    }
}
```

`CreateLabel`: 타일 위치에서 정한 만큼 띄운 곳에 카메라와 같은 각도로 글자 오브젝트를 만들고, 그 타일 시설의 이름을 쓴다(`NationFacilities.TryGetFacility`, `FacilityNames.GetName`). 시설은 바뀌거나 사라지지 않으므로 만든 글자를 보관하지 않는다.

`Bind`: 도메인을 보관하고 배치됨 알림에 `CreateLabel`을 연결한다. 카메라 각도를 읽으므로 카메라를 맞춘 뒤에 부른다. `OnDestroy`는 연결되었을 때만 해제한다.

#### `MapBootstrap` 수정

```csharp
[SerializeField] private FacilityLabelsView _facilityLabels;
```

`BeginGame` 수정: 지도 뷰에 배치 규칙과 배치 진행을 함께 넘긴다(`HexMapView.Bind`). 개발 표시 다음에 시설 표시를 연결한다(`FacilityLabelsView.Bind`).

**Unity 에디터 작업:**

- 정적 폰트에 이 기능의 모든 VS가 쓰는 글자 `농배치취소신전광산동클릭`을 한 번에 추가한다(Economy ADR-003의 절차). 폰트 에셋을 VS마다 다시 만들지 않기 위해서다. `장`은 이미 있다.
- `SampleScene`의 원점에 `FacilityLabels` 오브젝트를 만들어 지도 뷰, 카메라, 기존 `ResourceLabel` 프리팹을 연결하고 시작 담당에 넣는다. 시설은 자원 타일에 놓이지 않으므로 개발 표시와 겹치지 않는다.

### 4.6 구매 화면 (흐름 6)

#### `FacilityBuyButton` 생성

```csharp
namespace Hexpanse.Game.Facilities
{
    [RequireComponent(typeof(Button))]
    public sealed class FacilityBuyButton : MonoBehaviour
    {
        [SerializeField] private FacilityKind _kind;
        [SerializeField] private TMP_Text _label;

        private Button _button;
        private HexWorld _world;
        private NationEconomy _economy;
        private NationFacilities _facilities;
        private FacilityPlacement _placement;

        public void Bind(HexWorld world, NationEconomy economy, NationFacilities facilities, FacilityPlacement placement);
        private void Awake();
        private void OnClicked();
        private void RefreshInteractable();
        private void RefreshLabel();
        private void OnMoneyChanged(double money);
        private void OnTileClaimed(HexCoord coord);
        private void OnFacilityPlaced(HexCoord coord);
        private void OnDestroy();
    }
}
```

`OnClicked`: 이 종류의 배치를 시작한다(`FacilityPlacement.TryBegin`).

`Awake`: 버튼을 찾아 보관하고 누름에 `OnClicked`를 연결한다.

`RefreshInteractable`: 지금 살 수 있는지(`NationFacilities.CanPurchase`)에 따라 누를 수 있게 한다.

`RefreshLabel`: 이름(`FacilityNames.GetName`)과 정수로 올린 다음 비용(`NationFacilities.GetNextCost`)을 기존 표기로 쓴다.

`OnMoneyChanged`, `OnTileClaimed`: 누를 수 있는지를 갱신한다(`RefreshInteractable`). 빈 타일을 새로 얻으면 다시 살 수 있게 된다(EC-004).

`OnFacilityPlaced`: 비용과 누를 수 있는지를 갱신한다(`RefreshLabel`, `RefreshInteractable`).

`Bind`: 도메인을 보관하고 처음 상태를 표시한 다음(`RefreshLabel`, `RefreshInteractable`), 돈 바뀜, 타일 획득, 배치됨 알림에 연결한다. `OnDestroy`는 연결되었을 때만 해제한다.

#### `FacilityPlacementPanel` 생성

```csharp
namespace Hexpanse.Game.Facilities
{
    public sealed class FacilityPlacementPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _selectedText;
        [SerializeField] private Button _cancelButton;

        private FacilityPlacement _placement;

        public void Bind(FacilityPlacement placement);
        private void ShowPlacement();
        private void OnDestroy();
    }
}
```

`ShowPlacement`: 놓으려는 시설이 없으면 내용을 숨기고 끝낸다. 있으면 이름(`FacilityNames.GetName`) 뒤에 ` 배치`를 붙여 쓰고 내용을 보인다.

`Bind`: 배치 진행을 보관하고 취소 버튼에 취소(`FacilityPlacement.Cancel`)를 연결한다. 현재 상태를 표시하고(`ShowPlacement`) 바뀜 알림에 연결한다. `OnDestroy`는 연결되었을 때만 해제한다.

#### `MapBootstrap` 수정

```csharp
[SerializeField] private List<FacilityBuyButton> _facilityBuyButtons;
[SerializeField] private FacilityPlacementPanel _placementPanel;
```

`BeginGame` 수정: 다른 HUD와 함께 구매 버튼들과 배치 안내를 연결한다(`FacilityBuyButton.Bind`, `FacilityPlacementPanel.Bind`).

**Unity 에디터 작업:** `Hud` 캔버스의 저장 실패 안내와 로그아웃 저장 화면 사이에 만든다. 전체를 덮는 두 화면보다 앞에 있어야 불러오는 동안과 로그아웃 저장 중에 가려져 눌리지 않는다(EC-009).

- `FarmBuyButton`: 로그아웃 버튼과 같은 모양, 크기 220×64. 앵커와 피벗을 모두 아래쪽 가운데(0.5, 0)로 두고 위치는 (−360, 110)이다. 버튼 4개가 20 간격으로 놓일 자리의 첫 칸이고, 저장 실패 안내보다 위다. 종류는 농장이다. 연결되기 전에는 누를 수 없도록 처음 상태를 꺼 둔다.
- `FacilityPlacementPanel`: 앵커와 피벗은 구매 버튼과 같고 위치는 (0, 190)이다. 항상 켜진 루트에 스크립트를 두고, 자식 `Content` 아래에 텍스트와 `취소` 버튼을 둔다. 텍스트는 입력을 막지 않게 한다. `Content`는 꺼 둔다.
- 두 버튼의 내비게이션을 없음으로 한다. 클릭해도 선택되지 않아 저장 화면이 덮인 뒤 Enter 키로 눌리지 않는다.
- 시작 담당에 버튼 목록과 배치 안내를 연결하고 씬을 저장한다.

### 4.7 EditMode 테스트

`TestDesignData`의 `facilities`를 Spec 5.1의 4줄로 채운다. `TestFacilityConfigs`에 두 가지를 둔다.

```csharp
internal static class TestFacilityConfigs
{
    public static FacilityConfig Default();   // Spec 5.1의 4줄
    public static MapConfig BlankMap();       // 시작 반지름 4, 자원 등장 규칙 없음
}
```

자원이 있는 타일이 필요하면 `TestDevelopmentConfigs.TierByRing()`을 쓴다. 5장의 S-02~S-12를 테스트로 만든다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp 또는 `unity command`(컴파일, 테스트, Play, C# 실행, 콘솔, 화면 캡처), `dotnet format`, 로컬 가짜 서버.

- 수치는 Spec 5.1이고, 따로 적지 않으면 인구당 수입 0.02, 클릭당 인구 1, 확장 계수 20과 지수 1.9다.
- EditMode의 S-03~S-10은 `BlankMap`을 쓴다. 자원 타일이 필요한 S-04만 `TierByRing`을 함께 쓴다.
- Play의 시작값은 편집 모드에서 C# 실행으로 바꾸고 씬은 저장하지 않는다. "타일 클릭"은 `MapPointerInput`의 타일 클릭 알림을 그 좌표로 일으키는 것이고, "버튼 누름"은 버튼의 누름 이벤트를 일으키는 것이다.
- 소유 타일을 시작값으로 넣을 때는 저장 반지름도 4로 넣는다. 0이면 복원이 거부된다. 시드 12345에서 쓸 빈 타일과 자원 타일은 도메인을 조회해 고른다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4장까지 작성, 씬 저장 | 재컴파일, 형식 검사 | 오류 0, 형식 위반 0. 씬에 시설 수치 4줄 | 컴파일 상태, `dotnet format --verify-no-changes`, `git diff` |
| S-02 | 시설 수치 | 4줄로 생성 / 한 종류 없음, 빈 표, 농장 두 줄 / 정의되지 않은 종류, 기본 비용 0·음수·NaN·무한대, 증가율 0.9·NaN·무한대, 효과와 보너스 각각 −1·NaN·무한대 | 종류마다 5.1의 값 / 모두 `ArgumentException` | EditMode 테스트 |
| S-03 | 빈 타일 (1, 0), (0, 1)을 소유, 돈 250 / 돈 99.9 | 농장을 두 곳에 차례로 놓기 / 한 곳에 놓기 | 참, 참. 돈 150 → 0. 농장의 다음 비용 150 → 225, 신전은 200 그대로 / 거짓이고 돈과 시설이 그대로(AC-001) | EditMode 테스트 |
| S-04 | 돈 100,000 | 소유하지 않은 타일, 수도, 소유한 자원 타일(미개발 / 1단계), 농장이 있는 타일, 지도 밖 (9, 0)에 놓기 | 모두 거짓, 돈이 그대로. 놓을 수 있는 타일 목록에도 없다(AC-002) | EditMode 테스트 |
| S-05 | 농장 2개가 떨어짐 / 이웃함 / 3개가 서로 이웃함 | 1초 반영 | 인구가 2 / 2.5 / 4.5 늘어난다(AC-003) | EditMode 테스트 |
| S-06 | 인구 0, 돈 0, 농장 1개 | 100초를 한 번에 / 1,000번 나눠 반영 | 인구 100, 돈 100. 두 결과의 상대 오차 1e-9 이내(AC-007) | EditMode 테스트 |
| S-07 | 인구 100, 돈 98 | 1초 반영하고 농장 놓기 → 다시 1초 반영 | 놓은 뒤 돈 0, 인구 100 → 인구 101, 돈 2.01(AC-008) | EditMode 테스트 |
| S-08 | 돈 100, 배치·돈 알림 구독 | 놓기 성공 → 같은 타일에 실패 | 돈·배치 순서로 1회씩, 배치 알림 안에서 조회한 시설·돈·다음 비용이 새 값이다. 실패는 0회(AC-019) | EditMode 테스트 |
| S-09 | 경제에 초당 인구 1 / 0을 전달, 알림 구독 | 1초 반영, 0초 반영 | 1: 돈·인구·수입이 1회씩이고 어느 알림 안에서도 인구와 돈이 새 값이다. 0: 인구 알림 0회로 기존 동작과 같다. 0초는 알림 0회 | EditMode 테스트 |
| S-10 | 배치 진행. 돈 99 / 돈 100, 빈 타일 있음 / 돈 100, 빈 타일 없음 | 시작 → 놓을 수 없는 타일에 놓기 → 놓을 수 있는 타일에 놓기 / 시작 → 취소 | 99와 빈 타일 없음: 시작이 거짓. 100: 시작 참, 실패한 놓기 뒤에도 모드 유지, 성공 뒤 모드 끝. 취소하면 돈 그대로. 바뀜 알림은 시작과 끝에 1회씩(AC-009) | EditMode 테스트 |
| S-11 | 인구 0, 1타일, 초당 인구 1, 확장 알림 구독 | 1초씩 25번 반영 → 타일 획득 | 얻을 수 있는 타일의 알림이 인구 20에서 1회, 획득에서 1회. 바뀜 알림은 반영마다 온다. 반영만으로 영토가 넓어지지 않는다(AC-020, EC-006) | EditMode 테스트 |
| S-12 | 기획 데이터 응답 | 4줄 읽기 / 농장 비용 50, 효과 3으로 바꿔 읽기 / 테이블 없음, 필드가 하나씩 없음, null인 줄, 빈 목록, 모르는 `id`, 농장 두 줄, 광산 없음, 비용 0, 증가율 0.5, 효과 −1 | 수치가 5.1과 같다 / 바꾼 값이다 / 모두 거부되고 이유가 있다(AC-013) | EditMode 테스트 |
| S-13 | S-01 통과 | EditMode 전체 실행 | 기존 테스트와 새 테스트가 모두 통과 | `test_run` |
| S-14 | 로그인 생략. 수도, 빈 타일 2칸, 자원 타일 1칸을 소유, 인구 1,000, 돈 1,000 | C# 실행 한 번 안에서 농장 버튼 누름 → 자원 타일, 확장 가능 타일, 수도를 클릭 → 빈 타일 클릭 → 수도 클릭 | 앞의 세 클릭: 단계, 영토, 인구가 그대로이고 배치 안내가 보인다. 빈 타일: 농장이 놓이고 안내가 사라진다. 마지막 클릭: 인구가 1 이상 1.1 미만으로 늘어난다(농장의 증가분 포함). 콘솔 오류 0, 서버 요청 0회(AC-009, AC-021) | C# 실행, 콘솔, 가짜 서버의 기록 |
| S-15 | S-14와 같은 시작 | 시작 → 버튼 누름 → 취소 버튼 누름마다 타일 머티리얼을 조회 | 배치 모드: 배치 가능 머티리얼인 타일이 도메인의 놓을 수 있는 타일과 같고 확장 강조는 0개. 취소 뒤: 확장 강조가 도메인의 얻을 수 있는 타일과 같고 배치 강조는 0개. 돈은 줄지 않는다(AC-010) | C# 실행, 화면 캡처 |
| S-16 | S-14와 같은 시작 | 농장을 놓고 화면 확인 | 그 타일에만 `농장` 글자가 있고 버튼이 `농장 150`이다. 네모로 깨진 글자가 없다(AC-017, AC-018) | C# 실행, 화면 캡처 |
| S-17 | 로그인 생략. (가) 수도와 빈 타일 1칸 소유, 인구 10, 돈 99 / (나) 수도만 소유, 인구 1,000, 돈 1,000, 이웃에 빈 타일 있음 | (가) 돈이 100을 넘을 때까지 진행(초당 0.2, 약 5초) / (나) 이웃한 빈 타일을 클릭해 획득 | 두 경우 모두 버튼이 처음에는 누를 수 없고, 행동 뒤에 누를 수 있다(AC-017, EC-004) | C# 실행 |
| S-18 | 로그인 생략. 수도와 이웃한 빈 타일 1칸 소유, 인구 70, 돈 100 | 농장을 놓고, 얻을 수 있는 타일의 알림 수를 세며 Play로 10초 진행 | 2타일의 기준 인구 74.64를 약 5초 뒤 넘는다. 알림 1회, HUD가 `확장 가능`으로 바뀌고 이웃 8칸이 강조된다. 보유 타일 수는 2 그대로다. `HexMapView`는 확장의 바뀜 알림을 구독하지 않는다(AC-020, NFR-003) | C# 실행, 코드 검색, 화면 캡처 |
| S-19 | 가짜 서버, 농장 비용 50·효과 3. 유저 데이터는 빈 타일을 소유하고 돈 60 | 로그인한 상태로 시작해 농장을 놓기 | 돈이 50 줄고 인구가 초당 3 늘어난다(AC-013) | C# 실행 |
| S-20 | 가짜 서버, `facilities`에서 광산을 뺀 응답 | 게임 시작 | 게임 수치를 쓸 수 없다는 기존 안내와 두 버튼이 나오고 `/player` 요청이 0회다(AC-013) | C# 실행, 화면 캡처, 가짜 서버의 기록 |
| S-21 | 가짜 서버, 저장 응답을 5초 지연(마지막 저장의 제한 시간은 10초). 유저 데이터는 빈 타일을 소유하고 인구 100, 돈 200 | 농장 버튼을 누른 뒤 로그아웃 버튼을 누르고, 저장 화면이 떠 있는 동안 화면의 농장 버튼과 타일 위치를 포인터로 클릭, Enter 키 입력 | 저장 화면이 버튼과 지도보다 먼저 입력을 받는다. 시설 수와 돈 쓰기가 0회이고 로그아웃된다(AC-022) | 포인터·키 시뮬레이션, C# 실행 |
| S-22 | 구현 완료 | 코드 확인 | `Domain/Facilities/`에 `UnityEngine`이 없다. `Game/`에 비용 비교, 배치 가능 판정, 효과 계산이 없다. 인구와 돈을 바꾸는 코드는 `NationEconomy`에만 있다(AC-019). `OnTileClicked`에서 지난 시간의 반영이 배치 요청보다 앞에 있다(EC-005) | 코드 검색 |
