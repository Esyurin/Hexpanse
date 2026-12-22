# Facility Design — VS-002 신전, 시장, 광산으로 클릭과 수입 늘리기

Level 2

공유 구조는 개요 문서 `FacilityDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

나머지 3종을 살 수 있게 하고, 이웃에 따라 달라지는 효과를 클릭과 수입에 반영한다.

- 요구사항: FR-001, FR-006~008, FR-016 / EC-008
- 완료 조건: AC-004~006, AC-017
- 정상 동작: 신전을 놓으면 클릭 한 번에 늘어나는 인구가 커진다. 시장은 돈 수입 전체를, 광산은 이웃한 자원의 수입을 늘린다. 이웃한 자원을 나중에 개발해도 바로 반영된다.
- 제외: 저장과 복원(VS-003), 자동 배치(VS-004), 미리보기(VS-005)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (VS-001 구현 뒤의 코드):

- `NationFacilities`는 농장의 효과만 계산하고 개발을 참조하지 않는다. 생성자를 부르는 곳은 `MapBootstrap`과 테스트 두 곳(`NationFacilitiesTests`, `FacilityPlacementTests`)이다.
- `ResourceDevelopment`에는 타일별 단계 조회가 있고 타일별 수입 조회가 없다. 개발하면 개발 수입을 경제에 넘긴 뒤 알린다.
- `NationEconomy`는 시설 효과를 받을 때 초당 수입을 알리지 않는다. 농장은 놓는 순간의 수입을 바꾸지 않았기 때문이다.
- 시설 4종의 수치와 폰트 글자는 이미 있다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Economy/FacilityEffects.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/FacilityEffects.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Development/ResourceDevelopment.cs`](../../../Assets/_Project/01_Scripts/Domain/Development/ResourceDevelopment.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityNames.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityNames.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/NationFacilitiesTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/NationFacilitiesTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityPlacementTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityPlacementTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/NationEconomyTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/NationEconomyTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Expansion/TerritoryExpansionTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Expansion/TerritoryExpansionTests.cs) | 수정 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정 |

## 3. 전체 실행 흐름 및 설계 구조

1. **경제** — 네 값의 효과 묶음을 받아 클릭당 인구와 초당 수입을 계산한다.
2. **효과 계산** — 배치하거나 타일이 개발될 때마다 모든 시설의 효과를 다시 합해 경제에 넘긴다.
3. **구매 화면** — 버튼 3개를 더한다.

타일을 개발하면 개발 수입이 먼저, 시설 효과가 그다음에 경제에 전달되어 초당 수입 알림이 두 번 올 수 있다. 같은 호출 안에서 끝나 화면에는 마지막 값만 보인다(ADR-001). 시설은 도메인을 만드는 동안 개발 알림을 구독하므로 화면보다 먼저 받는다.

## 4. 단계별 구현 가이드

### 4.1 경제 (흐름 1)

#### `FacilityEffects` 수정

```csharp
public FacilityEffects(double populationPerSecond, double populationPerClick, double incomeRate, double resourceIncomePerSecond); // 매개변수 추가

/// <summary>기본 클릭당 인구에 더하는 값.</summary>
public double PopulationPerClick { get; }

/// <summary>돈 수입 전체에 더하는 비율. 0.25면 25% 늘어난다.</summary>
public double IncomeRate { get; }

/// <summary>개발 수입에 더하는 초당 수입. 비율을 곱하기 전이다.</summary>
public double ResourceIncomePerSecond { get; }
```

#### `NationEconomy` 수정

```csharp
public double PopulationPerClick { get; }  // 기본값 + 시설 효과
public double IncomePerSecond { get; }     // 계산 변경

private double CalculateIncomePerSecond(double population);
```

`CalculateIncomePerSecond`: 받은 인구의 수입, 개발 수입, 시설이 더한 자원 수입을 합하고 (1 + 비율)을 곱해 돌려준다. 초당 수입의 조회도 지금 인구로 이 계산을 쓴다.

`TryClickTile`: 늘리는 인구를 기본값에서 시설 효과를 더한 값으로 바꾼다.

`SetFacilityEffects`: 바꾸기 전의 초당 수입을 기억하고 효과를 바꾼 뒤, 초당 수입이 달라졌으면 알린다.

`Advance`: 평균 인구의 수입을 구하는 부분만 새 계산(`CalculateIncomePerSecond`)으로 바꾼다.

### 4.2 효과 계산 (흐름 2)

#### `ResourceDevelopment` 수정

```csharp
/// <summary>타일의 지금 초당 수입. 개발하지 않았으면 0이다. 시설 효과는 들어 있지 않다.</summary>
public double GetIncome(HexCoord coord);
```

`GetIncome`: 단계가 0이면 0을, 아니면 그 타일의 등급과 단계의 수입을 돌려준다. 합계 계산도 이 조회를 쓴다.

#### `NationFacilities` 수정

```csharp
private readonly ResourceDevelopment _development;

public NationFacilities(HexWorld world, NationEconomy economy, ResourceDevelopment development, FacilityConfig config); // 매개변수 추가

private double CalculateTempleOutput(HexCoord coord);
private double CalculateMarketOutput(HexCoord coord);
private double CalculateMineOutput(HexCoord coord);
private double CalculateOutput(FacilityKind kind, HexCoord coord);
private void OnTileDeveloped(HexCoord coord);
private FacilityEffects CalculateEffects(); // 처리 변경
```

`CalculateTempleOutput`: 수도의 이웃이면 효과 × 보너스, 아니면 효과를 돌려준다.

`CalculateMarketOutput`: 이웃 가운데 1단계 이상인 타일의 수를 센다. 효과 + 보너스 × 그 수를 돌려준다. 단계가 높아도 1개로 센다.

`CalculateMineOutput`: 여섯 이웃의 지금 수입을 합해(`ResourceDevelopment.GetIncome`) 효과를 곱한 값을 돌려준다. 광산마다 따로 더하므로 한 자원에 이웃한 광산이 여럿이면 효과가 더해진다(Spec 5.2).

`CalculateOutput`: 종류에 맞는 계산을 골라 돌려준다(`CalculateFarmOutput`, `CalculateTempleOutput`, `CalculateMarketOutput`, `CalculateMineOutput`).

`CalculateEffects`: 종류마다 시설의 효과(`CalculateOutput`)를 합해 네 값의 묶음을 만든다(`FacilityEffects` 생성자).

`OnTileDeveloped`: 모든 효과를 다시 계산해(`CalculateEffects`) 경제에 넘긴다(`NationEconomy.SetFacilityEffects`).

생성자: 개발을 보관하고 타일의 개발 알림에 `OnTileDeveloped`를 연결한다. 도메인 객체는 함께 버리므로 해제하지 않는다.

#### `MapBootstrap` 수정

`TryRestore`: 배치 규칙을 만들 때 개발도 넘긴다.

### 4.3 구매 화면 (흐름 3)

`FacilityNames.GetName`: `신전`, `시장`, `광산`을 더한다.

**Unity 에디터 작업:** `FarmBuyButton`을 복제해 `TempleBuyButton`, `MarketBuyButton`, `MineBuyButton`을 만든다. 위치는 (−120, 110), (120, 110), (360, 110)이고 종류를 각각 신전, 시장, 광산으로 바꾼다. 농장 버튼 바로 뒤에 두고 시작 담당의 버튼 목록에 넣는다.

### 4.4 EditMode 테스트

기존 테스트의 생성자 호출을 고치고 5장의 S-02~S-06을 만든다. 자원이 필요한 테스트는 나무와 빈 타일이 섞인 지도를 쓴다. `TestFacilityConfigs`가 아니라 테스트 안에서, 기본 등장 규칙과 시드 12345로 만든 지도의 실제 등급을 조회해 자리를 고른다.

## 5. 검증 기준 및 테스트 시나리오

수치는 Spec 5.1, 인구당 수입은 0.02, 기본 클릭당 인구는 1이다. 시드 12345의 지도에서 (2, 0)이 나무이고, 그 이웃인 (1, 0), (2, −1), (3, 0)은 빈 타일이다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 실행 | 오류 0, 형식 위반 0, 기존 테스트와 새 테스트가 모두 통과 | 컴파일 상태, `dotnet format`, `test run` |
| S-02 | 빈 지도 | 신전을 수도에서 두 칸 떨어진 타일 / 수도의 이웃 / 두 곳 모두에 놓고 수도 클릭 | 클릭 한 번에 인구가 2 / 3 / 4 늘어난다(AC-004) | EditMode 테스트 |
| S-03 | 인구 100, 1단계 나무 1개 | 나무의 이웃에 광산과 시장을 놓기 / 광산을 하나 더 놓기 | 초당 수입 4.55 / 5.2(AC-005) | EditMode 테스트 |
| S-04 | 인구 100, 미개발 나무의 이웃에 광산과 시장 | 놓은 직후 / 나무를 1단계로 / 2단계로 개발 | 초당 수입 2 × 1.25 = 2.5 / 4.55 / (2 + 3 × 1.5) × 1.3 = 8.45(AC-006, EC-008) | EditMode 테스트 |
| S-05 | S-03의 광산과 시장, 농장 1개 | 100초를 한 번에 / 1,000번 나눠 반영 | 인구와 돈이 상대 오차 1e-9 이내로 같다 | EditMode 테스트 |
| S-06 | 수입 알림 구독 | 시장 놓기 / 신전 놓기 | 1회이고 알림 안에서 조회한 수입이 새 값이다 / 0회 | EditMode 테스트 |
| S-07 | 로그인 생략, 수도와 이웃한 빈 타일 3칸, 나무 1칸 소유, 인구 100, 돈 5,000 | 버튼으로 신전, 시장, 광산을 놓고 나무를 개발한 뒤 수도 클릭 | 버튼의 이름과 비용이 도메인과 같고 놓은 종류만 비싸진다. HUD의 초당 수입이 도메인 값의 표기와 같다. 이름 글자가 깨지지 않는다. 콘솔 오류 0(AC-017) | C# 실행, 화면 캡처 |
