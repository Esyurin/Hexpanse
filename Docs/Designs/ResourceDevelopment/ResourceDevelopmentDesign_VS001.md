# ResourceDevelopment Design — VS-001 자원 타일을 개발해 수입 늘리기

Level 2

공유 구조는 개요 문서 `ResourceDevelopmentDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

돈이 충분할 때 소유한 자원 타일을 클릭하면 한 단계 개발되고, 돈이 줄고, 초당 수입이 늘어난다.

- 요구사항: FR-001~007, FR-011 / EC-001~005, EC-009 / NFR-001, NFR-002
- 완료 조건: AC-001~007, AC-013, AC-014(개발용 수치)
- 시작 조건: 기획 데이터와 유저 데이터를 받아 게임이 시작됨
- 정상 동작: 나무를 얻고 돈 80을 모아 클릭하면 1단계가 되고 초당 수입이 1 늘어난다.
- 제외: 저장과 복원(VS-002). 이 VS까지는 다시 접속하면 모든 자원이 미개발이다. 타일 위의 표시(VS-003)

## 2. 기존 코드 분석 및 변경 범위

기존 구조는 개요 2장과 같다. `GameDesignData`의 생성자를 부르는 곳은 `DesignDataParser`와 `MapBootstrap` 두 곳뿐이다. `TestDesignData`의 응답에는 `resource_levels`가 한 줄만 있어, 표를 읽기 시작하면 기존 테스트가 거부된다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Development/ResourceLevel.cs`](../../../Assets/_Project/01_Scripts/Domain/Development/ResourceLevel.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Development/DevelopmentConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Development/DevelopmentConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Development/ResourceDevelopment.cs`](../../../Assets/_Project/01_Scripts/Domain/Development/ResourceDevelopment.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/GameDesignData.cs`](../../../Assets/_Project/01_Scripts/Network/GameDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Development/ResourceLevelSettings.cs`](../../../Assets/_Project/01_Scripts/Game/Development/ResourceLevelSettings.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/EconomyHudView.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/EconomyHudView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/EconomyTicker.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/EconomyTicker.cs) | 수정(주석만) |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Development/TestDevelopmentConfigs.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Development/TestDevelopmentConfigs.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Development/DevelopmentConfigTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Development/DevelopmentConfigTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Development/ResourceDevelopmentTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Development/ResourceDevelopmentTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/NationEconomyTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/NationEconomyTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/TestDesignData.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/TestDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataParserTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataParserTests.cs) | 수정 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(개발용 단계 표 저장) |

`HexWorld`, `TerritoryExpansion`, 유저 데이터의 형식, 서버는 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant B as MapBootstrap
    participant P as DesignDataParser
    participant D as ResourceDevelopment
    participant E as NationEconomy
    participant H as EconomyHudView
    P->>B: 단계 표가 든 기획 데이터 묶음
    B->>D: 지도·경제·단계 표로 생성
    Note over B: 타일 클릭
    B->>E: 지난 시간의 수입 반영
    B->>D: 개발 요청
    alt 개발할 수 있음
        D->>E: 비용만큼 돈 쓰기
        E-->>H: 돈 바뀜
        D->>E: 개발 수입의 합 전달
        E-->>H: 초당 수입 바뀜
        D-->>D: 개발됨 알림
    else 개발할 수 없음
        B->>E: 인구 증가 요청
        E-->>H: 인구 바뀜, 초당 수입 바뀜
        Note over B,E: 소유 타일이 아니면 확장 요청
    end
```

흐름은 네 구간이며 4장의 단계와 하나씩 대응한다.

1. **단계 표 준비** — 서버 응답이나 씬의 수치를 검증된 단계 표로 바꿔 기획 데이터 묶음에 넣는다.
2. **개발 규칙 만들기** — 게임을 복원할 때 지도, 경제, 단계 표로 개발 규칙을 만든다.
3. **클릭으로 개발** — 개발할 수 있으면 돈을 쓰고 단계와 수입을 올린다. 아니면 기존 클릭 처리로 넘긴다.
4. **수입 표시** — 초당 수입이 바뀔 때마다 HUD를 갱신한다.

책임과 의존성:

- 개발할 수 없는 이유(비소유, 빈 땅, 최고 단계, 돈 부족)는 구별해서 돌려주지 않는다. 호출자는 어느 경우든 다음 처리로 넘긴다.
- 개발 알림은 단계, 돈, 수입이 모두 바뀐 뒤에 온다. 이 VS에는 구독자가 없고 VS-002의 저장과 VS-003의 표시가 쓴다. FR-011의 요구사항이라 지금 만든다.
- HUD는 초당 수입을 "수입 바뀜" 알림 하나로만 갱신한다. 인구가 늘 때도 경제가 이 알림을 함께 보낸다.

## 4. 단계별 구현 가이드

### 4.1 단계 표 준비 (흐름 1)

#### `ResourceLevel` 생성

서버 `resource_levels`의 한 줄이다.

```csharp
namespace Hexpanse.Domain.Development
{
    public sealed class ResourceLevel
    {
        public ResourceLevel(ResourceTier tier, int level, double cost, double income);

        public ResourceTier Tier { get; }
        public int Level { get; }
        public double Cost { get; }
        public double Income { get; }
    }
}
```

`Cost`는 이 단계로 올리는 비용, `Income`은 이 단계의 초당 수입임을 문서 주석으로 남긴다.

`ResourceLevel` 생성자는 잘못된 값을 받으면 그 값을 담은 인자 예외로 거부한다.

1. 등급이 정의된 자원 등급이 아니거나 "자원 없음"이면 거부한다.
2. 단계가 1보다 작으면 거부한다.
3. 비용이 0보다 큰 유한한 수가 아니면 거부한다. NaN은 모든 비교가 거짓이므로 허용 범위 안인지로 판정한다.
4. 수입이 0 이상의 유한한 수가 아니면 같은 방식으로 거부한다.
5. 네 값을 보관한다.

#### `DevelopmentConfig` 생성

```csharp
namespace Hexpanse.Domain.Development
{
    public sealed class DevelopmentConfig
    {
        private readonly Dictionary<ResourceTier, ResourceLevel[]> _levelsByTier = new();

        public DevelopmentConfig(IEnumerable<ResourceLevel> levels);

        public int GetMaxLevel(ResourceTier tier);
        public ResourceLevel GetLevel(ResourceTier tier, int level);
    }
}
```

`DevelopmentConfig` 생성자:

1. 받은 줄을 한 번에 목록으로 모은다.
2. "자원 없음"을 뺀 모든 자원 등급을 차례로 돌며, 그 등급의 줄을 단계 오름차순으로 정렬한다.
3. 줄이 하나도 없으면 등급을 담은 인자 예외로 거부한다.
4. 정렬한 순서대로 단계가 1부터 1씩 늘어나는지 확인한다. 다르면 거부한다. 빠진 단계와 중복된 단계가 함께 걸러진다.
5. 등급별로 보관한다.

`GetMaxLevel`: 그 등급에 보관한 줄의 수를 돌려준다.

`GetLevel`: 그 등급에서 해당 단계의 줄을 돌려준다. 호출자가 1 이상 최고 단계 이하만 넘기는 것이 계약이라 따로 검사하지 않는다.

#### `DesignDataDtos` 수정

```csharp
// DesignTablesDto에 추가
[Preserve, JsonProperty("resource_levels", Required = Required.Always)] public List<ResourceLevelDto> ResourceLevels { get; set; }

[Preserve]
internal sealed class ResourceLevelDto
{
    [Preserve, JsonProperty("tier", Required = Required.Always)] public int Tier { get; set; }
    [Preserve, JsonProperty("level", Required = Required.Always)] public int Level { get; set; }
    [Preserve, JsonProperty("cost", Required = Required.Always)] public double Cost { get; set; }
    [Preserve, JsonProperty("income", Required = Required.Always)] public double Income { get; set; }
}
```

#### `GameDesignData` 수정

```csharp
public GameDesignData(MapConfig map, EconomyConfig economy, ExpansionConfig expansion, DevelopmentConfig development); // 매개변수 추가

public DevelopmentConfig Development { get; }
```

#### `DesignDataParser` 수정

```csharp
private static DevelopmentConfig CreateDevelopmentConfig(IReadOnlyList<ResourceLevelDto> levels);
```

`CreateDevelopmentConfig`: 각 줄을 도메인의 단계로 바꿔(`ResourceLevel` 생성자) 단계 표를 만들어 돌려준다(`DevelopmentConfig` 생성자). 빈 테이블은 단계 표가 거부하므로 따로 검사하지 않는다.

`Convert` 수정:

1. null인 줄이 있는지 보는 기존 검사에 새 테이블을 더한다.
2. 기존 설정들과 함께 단계 표를 만들어(`CreateDevelopmentConfig`) 묶음에 넣는다(`GameDesignData` 생성자).

거부는 기존 읽기 처리가 잡아 이유와 함께 돌려준다. 화면 안내도 기존 것을 그대로 쓴다.

#### `ResourceLevelSettings` 생성

인스펙터에서 편집하는 단계 한 줄이다. `ResourceSpawnRuleSettings`와 같은 역할이다.

```csharp
namespace Hexpanse.Game.Development
{
    [Serializable]
    public sealed class ResourceLevelSettings
    {
        [SerializeField] private ResourceTier _tier;
        [SerializeField, Min(1)] private int _level;
        [SerializeField] private double _cost;
        [SerializeField] private double _income;

        public ResourceLevelSettings(ResourceTier tier, int level, double cost, double income);

        public ResourceLevel ToLevel();
    }
}
```

`ToLevel`: 네 값으로 도메인의 단계를 만들어 돌려준다(`ResourceLevel` 생성자).

#### `MapBootstrap` 수정

확장 수치 필드 뒤에 둔다. 기본값은 Spec 5.1의 9줄이다.

```csharp
[SerializeField, Header("Development")] private List<ResourceLevelSettings> _resourceLevels = new() { /* Spec 5.1의 9줄 */ };

private DevelopmentConfig CreateDevDevelopmentConfig();
```

`CreateDevDevelopmentConfig`: 각 줄을 도메인의 단계로 바꿔(`ResourceLevelSettings.ToLevel`) 단계 표를 만들어 돌려준다(`DevelopmentConfig` 생성자).

`CreateDevDesignData`는 이 표를 묶음에 함께 넣는다(`CreateDevDevelopmentConfig`). 로그인을 생략했을 때만 쓰는 것은 그대로다.

**Unity 에디터 작업:** 컴파일한 뒤 `SampleScene`의 `MapBootstrap`에 9줄이 기본값으로 들어 있는지 확인하고 씬을 저장한다.

#### `TestDesignData` 수정

`resource_levels`를 Spec 5.1의 9줄로 채운다.

### 4.2 개발 규칙 만들기 (흐름 2)

#### `ResourceDevelopment` 생성

```csharp
namespace Hexpanse.Domain.Development
{
    public sealed class ResourceDevelopment
    {
        private readonly HexWorld _world;
        private readonly NationEconomy _economy;
        private readonly DevelopmentConfig _config;
        private readonly Dictionary<HexCoord, int> _levelByCoord = new(); // 1단계 이상만 담는다

        public ResourceDevelopment(HexWorld world, NationEconomy economy, DevelopmentConfig config);

        public int GetLevel(HexCoord coord);
    }
}
```

`ResourceDevelopment` 생성자: 세 값을 보관한다.

`GetLevel`: 기록된 단계를 돌려준다. 기록이 없으면 0이다. 자원이 아닌 타일과 지도 밖도 0이다.

#### `MapBootstrap` 수정

```csharp
private ResourceDevelopment _development;
```

`TryRestore` 수정: 경제를 만든 다음, 지도와 경제와 단계 표로 개발 규칙을 만들어 보관한다(`ResourceDevelopment` 생성자). 지도를 보관하는 줄은 지금처럼 마지막에 둔다. 파괴될 때 구독을 해제할지를 지도의 유무로 판단하기 때문이다.

### 4.3 클릭으로 개발 (흐름 3)

#### `NationEconomy` 수정

```csharp
/// <summary>초당 수입이 바뀐 직후 새 수입을 알린다.</summary>
public event Action<double> IncomeChanged;

/// <summary>개발한 자원 타일의 초당 수입 합.</summary>
public double ResourceIncomePerSecond { get; private set; }

public double IncomePerSecond { get; } // 계산식 변경

public bool TrySpend(double amount);
public void SetResourceIncome(double incomePerSecond);
```

`IncomePerSecond`는 인구 × 인구당 수입에 개발 수입의 합을 더한 계산 프로퍼티가 된다. 시간 반영 처리는 이 값을 쓰므로 바꾸지 않아도 개발 수입이 들어온다.

`TrySpend`:

1. 쓸 금액이 가진 돈보다 많으면 아무것도 바꾸지 않고 거짓을 돌려준다. 같으면 쓸 수 있다(EC-001).
2. 돈을 줄이고 돈이 바뀌었다고 알린다.
3. 참을 돌려준다.

`SetResourceIncome`:

1. 개발 수입의 합을 받은 값으로 바꾼다.
2. 새 초당 수입을 알린다.

바뀌기 전의 수입을 먼저 돈에 더해야 한다는 주석을 남긴다. 인구와 같은 계약이다. 시간 반영 처리와 `EconomyTicker`의 주석도 "인구나 개발 수입이 바뀌기 전"으로 고친다.

`TryClickTile` 수정: 인구가 바뀌었다고 알린 다음 새 초당 수입을 알린다. 나머지는 그대로다.

#### `ResourceDevelopment`에 추가

```csharp
/// <summary>타일이 한 단계 개발된 직후 그 좌표를 알린다. 돈과 수입도 이미 바뀌어 있다.</summary>
public event Action<HexCoord> TileDeveloped;

public bool TryDevelop(HexCoord coord);

private bool TryGetNextLevel(HexCoord coord, out ResourceLevel nextLevel);
private double CalculateIncome();
```

`TryGetNextLevel`:

1. 소유한 타일이 아니면 거짓을 돌려준다. 지도 밖 좌표도 여기서 걸러진다.
2. 지도에서 자원 등급을 조회한다. 자원이 없으면 거짓을 돌려준다. 수도도 여기서 걸러진다.
3. 현재 단계(`GetLevel`)가 그 등급의 최고 단계(`DevelopmentConfig.GetMaxLevel`)에 닿았으면 거짓을 돌려준다.
4. 현재 단계보다 하나 높은 단계를 돌려준다(`DevelopmentConfig.GetLevel`).

`CalculateIncome`: 기록된 타일마다 지도에서 등급을 조회해 현재 단계의 수입(`DevelopmentConfig.GetLevel`)을 더하고 합을 돌려준다.

`TryDevelop`:

1. 다음 단계가 없으면 거짓을 돌려준다(`TryGetNextLevel`).
2. 다음 단계의 비용만큼 돈을 쓴다(`NationEconomy.TrySpend`). 모자라면 거짓을 돌려준다.
3. 이 타일의 단계를 다음 단계로 기록한다.
4. 모든 개발 수입을 다시 합해(`CalculateIncome`) 경제에 넘긴다(`NationEconomy.SetResourceIncome`).
5. 이 타일이 개발됐다고 알리고 참을 돌려준다.

#### `MapBootstrap` 수정

`OnTileClicked`:

1. 지난 시간의 수입을 반영한다. 지금의 첫 줄을 그대로 두되, 개발로 수입이 바뀌기 전이기도 하다는 점을 주석에 더한다.
2. 개발을 요청한다(`ResourceDevelopment.TryDevelop`). 개발됐으면 끝낸다. 이 클릭으로는 인구가 늘지 않는다(FR-006).
3. 이후의 인구 증가와 확장은 그대로다. 확장으로 얻는 타일은 2의 시점에 소유가 아니므로 그 클릭으로 개발되지 않는다(EC-002).

### 4.4 수입 표시 (흐름 4)

#### `EconomyHudView` 수정

```csharp
private void ShowIncome(double incomePerSecond); // 매개변수 추가
```

기존 `OnPopulationChanged`는 없앤다.

`ShowIncome`: 받은 초당 수입을 기존 표기로 쓴다.

`Bind`:

1. 경제를 보관하고 현재 인구, 돈, 초당 수입을 표시한다(`ShowIncome`). 인구와 돈을 표시하는 두 메서드는 바꾸지 않는다.
2. 인구, 돈, 수입의 변경 알림에 각 표시 메서드를 바로 연결한다.

`OnDestroy`는 연결한 세 가지를 해제한다. 경제 없이 파괴될 때의 기존 조건은 그대로다.

### 4.5 EditMode 테스트

`TestDevelopmentConfigs`에 두 가지를 둔다.

```csharp
internal static class TestDevelopmentConfigs
{
    public static DevelopmentConfig Default();   // Spec 5.1의 9줄
    public static MapConfig TierByRing();        // 시작 반지름 4. 링 1은 모두 tier1, 링 2는 tier2, 링 3 이상은 tier3
}
```

등급을 확률 1로 정해 시드와 관계없이 좌표만으로 등급을 알 수 있게 한다. 예: (1, 0)은 나무, (2, 0)은 돌, (3, 0)은 금이다. 빈 땅은 `TestMapConfigs`의 지도에서 찾는다.

5장의 S-02~S-11을 테스트로 만든다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp 또는 `unity command`(컴파일, 테스트, Play, C# 실행, 콘솔, 화면 캡처), `dotnet format`, 로컬 가짜 서버.

- 수치는 Spec 5.1이고, 따로 적지 않으면 인구당 수입 0.02, 클릭당 인구 1이다.
- EditMode의 S-03~S-09는 `TierByRing` 지도를 쓴다. 소유한 빈 땅이 필요한 S-05만 `TestMapConfigs.Default()` 지도를 함께 쓴다.
- Play의 시작값은 편집 모드에서 C# 실행으로 바꾸고 씬은 저장하지 않는다. "클릭"은 `MapPointerInput`의 타일 클릭 알림을 그 좌표로 일으키는 것이다.
- Play에서는 수입이 계속 들어오므로 돈은 허용 범위로 확인한다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4장까지 작성, 씬 저장 | 재컴파일, 형식 검사 | 오류 0, 형식 위반 0. 씬에 단계 표 9줄 | 컴파일 상태, `dotnet format --verify-no-changes`, `git diff` |
| S-02 | 단계 표 | 9줄로 생성 / 한 등급이 없음, 빈 표, 1단계가 없음, 2단계가 빠짐, 1단계 중복 / 한 줄의 등급이 없음·4, 단계 0, 비용 0·음수·NaN·무한대, 수입 음수·NaN·무한대 | 최고 단계가 3, 3, 3이고 각 줄의 비용과 수입이 5.1과 같다 / 모두 `ArgumentException` | EditMode 테스트 |
| S-03 | (1, 0)을 소유, 돈 80 / 79.9 | (1, 0) 개발 | 참, 1단계, 돈 0 / 거짓, 0단계, 돈 79.9(AC-001) | EditMode 테스트 |
| S-04 | 등급마다 새로 시작하고 그 등급의 타일을 소유, 돈은 그 등급의 비용 합(1,680 / 6,720 / 25,200) / 나무, 돈 100,000 | 네 번 개발 | 세 번은 참이고 돈과 개발 수입이 표대로 바뀐다. 나무는 돈 1,600 → 1,280 → 0, 수입 1 → 3 → 9다. 네 번째는 거짓이고 그대로다. 돈이 남아 있어도 네 번째는 거짓이고 돈은 98,320 그대로다(AC-002, FR-003) | EditMode 테스트 |
| S-05 | 돈 100,000 | 수도, 소유한 빈 땅, 소유하지 않은 (1, 0), 지도 밖 (9, 0) 개발 | 모두 거짓이고 돈이 그대로다. 단계는 0이다(AC-003) | EditMode 테스트 |
| S-06 | 인구 100 / 0, 나무 1단계, 돌 2단계 | 초당 수입 조회, 10초 경과 | 15 / 13이고 돈이 130 늘어난다(AC-004) | EditMode 테스트 |
| S-07 | (1, 0)을 소유, 인구 100, 돈 78 | 1초를 반영하고 (1, 0) 개발 → 다시 1초 반영 | 개발 뒤 돈 0, 그다음 돈 3이다. 첫 1초에는 개발 수입이 없다(AC-006, EC-004) | EditMode 테스트 |
| S-08 | (1, 0)을 소유, 돈 80, 개발·인구·돈·수입 알림을 구독 | 개발 성공 → 돈 부족으로 실패 → 수도 클릭 | 성공: 돈·수입·개발 순서로 1회씩, 개발 알림 안에서 조회한 단계·돈·수입이 새 값이다. 실패: 0회. 수도 클릭: 인구·수입 순서로 1회씩(AC-013) | EditMode 테스트 |
| S-09 | 두 단계만 있는 등급, 바꾼 비용과 수입 | 최고 단계까지 개발 | 두 번만 개발되고 바꾼 값대로 계산된다(AC-007) | EditMode 테스트 |
| S-10 | 경제만 있음, 돈 50 | 50.1 쓰기 → 50 쓰기 → 개발 수입 2로 바꾸기 | 거짓과 알림 0회 → 참, 돈 0, 알림 1회 → 초당 수입이 인구 수입 + 2, 수입 알림 1회 | EditMode 테스트 |
| S-11 | 기획 데이터 응답 | 9줄 읽기 / 나무가 2단계까지만 있는 8줄 읽기 / 테이블 없음, 필드가 하나씩 없음, null인 줄, 빈 목록, 등급 4, 단계 0, 비용 0, 수입 −1, 2단계가 빠짐 | 단계 표가 5.1과 같다 / 나무의 최고 단계가 2다 / 모두 거부되고 이유가 있다(AC-007) | EditMode 테스트 |
| S-12 | S-01 통과 | EditMode 전체 실행 | 기존 테스트 409개와 새 테스트가 모두 통과 | `test_run` |
| S-13 | 로그인 생략, 시작 인구 20, 돈 80, 씬의 지도 | C# 실행 한 번 안에서 이웃 나무를 찾아 세 번 클릭하고, 클릭마다 단계, 인구, 돈, HUD의 초당 수입을 기록 | 첫 클릭: 소유, 0단계, 인구 20. 둘째: 1단계, 인구 20, 돈은 0 이상 10 미만(클릭 사이에 들어온 수입). 셋째: 1단계, 인구 21. 콘솔 오류 0, 서버 요청 0회(AC-005, AC-014) | C# 실행, 콘솔, 가짜 서버의 기록 |
| S-14 | S-13의 기록 | 클릭마다의 HUD 초당 수입 비교 | 첫 클릭 뒤 `0.40`, 개발한 둘째 클릭 직후 `1.40`(20 × 0.02 + 1), 셋째 클릭 뒤 `1.42`다. 도메인 값의 표기와 같다(AC-004, FR-005) | C# 실행, 화면 캡처 |
| S-15 | 가짜 서버, 나무 1단계의 비용 5·수입 7. 유저 데이터는 이웃 나무를 소유하고 돈 50 | 로그인한 상태로 시작해 나무를 개발 | 서버의 값대로 돈이 줄고 수입이 7 늘어난다(AC-007) | C# 실행 |
| S-16 | 가짜 서버, `resource_levels`에서 금 3줄을 뺀 응답 | 게임 시작 | 게임 수치를 쓸 수 없다는 기존 안내와 두 버튼이 나오고 `/player` 요청이 0회다. 게임이 시작되지 않는다(AC-007) | C# 실행, 화면 캡처, 가짜 서버의 기록 |
| S-17 | 로그인 생략, 시작 인구 100, 돈 60, 이웃 나무를 소유 | C# 실행 한 번 안에서 현재 돈 M을 읽고, (80 − M) ÷ 2초보다 0.2초 길게 멈춘 뒤 바로 나무를 클릭. M이 80 이상이면 다시 시작 | 1단계가 되고 돈은 0 이상 2 미만이다. 인구는 100이다. 수입을 개발보다 늦게 반영하면 0단계로 남는다(AC-006, EC-004) | C# 실행 |
| S-18 | 구현 완료 | 코드 확인 | `Domain/Development/`에 `UnityEngine`이 없다. `MapBootstrap`과 `EconomyHudView`에 비용 비교와 단계 판정이 없다. 돈을 바꾸는 코드는 `NationEconomy`에만 있다(AC-013) | 코드 검색 |
