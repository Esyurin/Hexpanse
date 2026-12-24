# Expansion Design — VS-001 인구를 채워야 영토 넓히기

Level 2

공유 구조는 개요 문서 `ExpansionDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

인구가 기준에 닿았을 때만 이웃 타일이 강조되고, 클릭해 얻을 수 있다. 인구와 관계없이 타일을 얻던 임시 연결을 대체한다.

- 요구사항: FR-001~007, FR-009(강조) / EC-001~006, EC-008 / NFR-001, NFR-002
- 완료 조건: AC-001~007, AC-010·AC-011·AC-014(강조와 시작), AC-013
- 시작 조건: Play 시작
- 정상 동작: 수도를 20번 클릭하면 이웃 6칸이 강조된다. 하나를 얻으면 기준이 약 74.6으로 올라 강조가 꺼진다.
- 제외: 남은 인구 표시(VS-002), 연출, 자동 확장

## 2. 기존 코드 분석 및 변경 범위

기존 구조는 개요 2장과 같다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Expansion/ExpansionConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/ExpansionConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TerritoryExpansion.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TerritoryExpansion.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Expansion/ExpansionConfigTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Expansion/ExpansionConfigTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Expansion/TerritoryExpansionTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Expansion/TerritoryExpansionTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(계수 20, 지수 1.9 저장) |

`HexWorld`, `NationEconomy`, `HexTileView`, 머티리얼은 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant B as MapBootstrap
    participant E as NationEconomy
    participant X as TerritoryExpansion
    participant W as HexWorld
    participant V as HexMapView
    B->>X: 지도·경제·수치로 생성
    B->>V: Bind(지도, 확장 규칙)
    V->>X: 얻을 수 있는 타일 조회
    alt 내 영토 클릭
        B->>E: 클릭 처리
        E-->>X: 인구 바뀜
        X-->>V: 확장 상태 바뀜
        V->>X: 얻을 수 있는 타일 다시 조회
    else 이웃 타일 클릭
        B->>X: 확장 요청
        X->>W: 조건을 채웠을 때만 획득 요청
        W-->>X: 타일 획득됨
        X-->>V: 확장 상태 바뀜
        W-->>V: 타일 획득됨, 링 추가됨
    end
```

흐름은 세 구간이며 4장의 단계와 하나씩 대응한다.

1. **확장 규칙 만들기** — 수치를 검증하고, 지도와 경제를 참조하는 확장 규칙을 만든다.
2. **조건에 따라 강조** — 시작할 때와 확장 상태가 바뀔 때 얻을 수 있는 타일을 조회해 강조를 맞춘다.
3. **클릭으로 확장** — 소유 타일이 아닌 클릭을 확장 규칙에 넘기고, 조건을 채웠을 때만 타일을 얻는다.

책임과 의존성:

- 강조할 타일은 도메인이 정한다. 조건을 못 채웠으면 빈 목록을 주므로 뷰는 인구와 기준을 보지 않는다(FR-009).
- 확장 상태 알림에는 값을 싣지 않는다. 구독자는 필요한 값을 다시 조회한다.
- 획득 한 번에 "타일 획득됨"이 확장 규칙과 뷰에 모두 간다. 확장 규칙은 값을 저장하지 않으므로 어느 쪽이 먼저 받아도 결과가 같다.
- 링이 추가될 때는 "타일 획득됨" 처리 시점에 새 링이 아직 지도에 없어, 강조 조회에 새 링 타일이 섞이지 않는다. 새 링 타일을 만든 뒤 한 번 더 조회한다.

## 4. 단계별 구현 가이드

### 4.1 확장 규칙 만들기 (흐름 1)

#### `ExpansionConfig` 생성

```csharp
namespace Hexpanse.Domain.Expansion
{
    public sealed class ExpansionConfig
    {
        public ExpansionConfig(double populationBase, double populationExponent);

        public double PopulationBase { get; }
        public double PopulationExponent { get; }
    }
}
```

`ExpansionConfig` 생성자:

1. 계수가 0보다 큰 유한한 수가 아니면, 받은 값을 담은 인자 예외로 거부한다. NaN은 모든 비교가 거짓이므로 허용 범위 안인지로 판정한다(EC-005).
2. 지수도 같은 조건으로 거부한다.
3. 두 값을 보관한다.

#### `TerritoryExpansion` 생성

```csharp
namespace Hexpanse.Domain.Expansion
{
    public sealed class TerritoryExpansion
    {
        private readonly HexWorld _world;
        private readonly NationEconomy _economy;
        private readonly ExpansionConfig _config;

        public TerritoryExpansion(HexWorld world, NationEconomy economy, ExpansionConfig config);

        public event Action Changed;

        public double RequiredPopulation { get; }
        public bool CanExpand { get; }

        public IReadOnlyCollection<HexCoord> GetClaimableTiles();

        private void OnPopulationChanged(double population);
        private void OnTileClaimed(HexCoord coord);
    }
}
```

두 프로퍼티는 값을 저장하지 않는 계산 프로퍼티다.

- 기준 인구: 계수 × (현재 보유 타일 수 ^ 지수). 반올림하지 않는다.
- 조건: 현재 인구가 기준 인구 이상인지 여부. 같으면 채운 것이다(EC-001).

`GetClaimableTiles`:

1. 조건을 채우지 못했으면 빈 모음을 돌려준다.
2. 지도의 확장 가능 타일을 돌려준다.

`OnPopulationChanged`, `OnTileClaimed`: 확장 상태가 바뀌었다고 알린다. 받은 값은 쓰지 않는다.

`TerritoryExpansion` 생성자:

1. 지도, 경제, 수치를 보관한다.
2. 경제의 인구 변경과 지도의 타일 획득을 구독한다(`OnPopulationChanged`, `OnTileClaimed`). 생성 중에는 알리지 않는다.

세 도메인 객체는 수명이 같아 구독을 해제하지 않는다.

### 4.2 조건에 따라 강조 (흐름 2)

#### `HexMapView` 수정

`Hexpanse.Domain.Expansion`을 추가로 쓴다. `Bind`의 매개변수가 늘고, 필드와 핸들러가 하나씩 추가된다. `_expandable`은 이제 확장 가능 타일 전체가 아니라 지금 얻을 수 있는 타일이므로 이름을 바꾼다. `RefreshExpandable`도 같은 이유로 이름을 바꾼다.

```csharp
private readonly HashSet<HexCoord> _claimable = new(); // 기존 _expandable
private TerritoryExpansion _expansion;                 // 새 필드

public void Bind(HexWorld world, TerritoryExpansion expansion); // 매개변수 추가
private void RefreshClaimable();                       // 기존 RefreshExpandable
```

`RefreshClaimable`:

1. 확장 규칙에서 지금 얻을 수 있는 타일을 조회한다(`TerritoryExpansion.GetClaimableTiles`).
2. 이전 강조 집합과 비교해 한쪽에만 있는 타일을 구한다.
3. 강조 집합을 조회한 결과로 바꾼다. 타일의 바닥을 고르는 처리가 이 집합을 읽으므로 4보다 먼저 한다.
4. 2에서 구한 타일의 바닥만 다시 정한다.

`Bind`:

1. 지도와 확장 규칙을 보관하고 공유 타일 메시를 만든다.
2. 강조 집합을 비우고 지금 얻을 수 있는 타일로 채운다(`TerritoryExpansion.GetClaimableTiles`). 복원된 데이터로 시작해도 첫 화면부터 맞다(EC-003).
3. 지도 안의 모든 타일을 만든다.
4. 확장 상태가 바뀌면 강조를 다시 맞추도록 구독한다(`RefreshClaimable`). 지도의 타일 획득과 링 추가는 지금처럼 기존 핸들러로 구독한다.

기존 `OnTileClaimed`는 강조 갱신을 빼고 획득한 타일의 바닥만 다시 정한다. 강조는 같은 획득에서 오는 확장 상태 알림이 맡는다. 기존 `OnRingAdded`는 새 링의 타일을 만든 뒤 강조를 다시 맞춘다(`RefreshClaimable`).

`OnDestroy`는 확장 규칙이 연결돼 있으면 확장 상태 구독도 해제한다. 지도와 확장 규칙은 항상 함께 연결되므로 기존 지도 확인 안에서 함께 처리한다.

바닥 머티리얼 필드 `_expandableMaterial`은 씬에 저장된 참조라 이름을 유지한다.

#### `MapBootstrap` 수정

`Hexpanse.Domain.Expansion`을 추가로 쓴다. 새 필드는 경제 수치 필드 뒤에 둔다.

```csharp
[SerializeField, Header("Expansion")] private double _expansionBase = 20d;
[SerializeField] private double _expansionExponent = 1.9d;

private TerritoryExpansion _expansion;

private ExpansionConfig CreateExpansionConfig();
```

`CreateExpansionConfig`: 두 설정값으로 확장 수치를 만들어 돌려준다(`ExpansionConfig` 생성자). 기획 데이터 연동 때 이 메서드만 바꾼다는 주석을 남긴다.

`Start` 수정: 경제를 만든 뒤 지도 뷰를 연결하기 전에 다음을 넣는다.

1. 확장 수치를 만든다(`CreateExpansionConfig`). 이 단계의 예외는 잡지 않는다. 경제 수치와 같은 정책이며, 화면을 그리기 전이라 지도가 반쯤 그려지지 않는다(EC-005).
2. 지도, 경제, 확장 수치로 확장 규칙을 만들어 보관한다(`TerritoryExpansion` 생성자).
3. 지도 뷰에 지도와 확장 규칙을 연결한다(`HexMapView.Bind`).

지도나 경제가 거부되면 기존 조기 종료 때문에 확장 규칙도 만들지 않는다(EC-006).

#### 씬 구성 (Unity 에디터 작업)

`Map` 오브젝트의 `MapBootstrap`에서 계수 20, 지수 1.9를 확인하고 씬을 저장한다.

### 4.3 클릭으로 확장 (흐름 3)

#### `TerritoryExpansion`에 추가

```csharp
public bool TryExpand(HexCoord coord);
```

`TryExpand`:

1. 조건을 채우지 못했으면 아무것도 바꾸지 않고 거짓을 돌려준다(FR-005).
2. 지도에 그 타일의 획득을 요청하고 결과를 그대로 돌려준다. 확장 가능 타일이 아니면 지도가 거부한다.

인구와 돈은 건드리지 않는다(FR-006).

#### `MapBootstrap` 수정

`OnTileClicked`의 마지막 단계와 임시 연결 주석을 바꾼다.

1. 지난 시간의 수입을 반영한다(`EconomyTicker.ApplyElapsed`). 그대로 둔다.
2. 경제가 클릭을 처리했으면 종료한다(`NationEconomy.TryClickTile`). 그대로 둔다.
3. 그 좌표로 확장을 요청한다(`TerritoryExpansion.TryExpand`). 결과는 쓰지 않는다. 화면은 도메인 이벤트로 갱신되고, 조건 미달은 아무 일도 없는 것이 요구사항이다.

지도 획득을 직접 부르는 코드는 남기지 않는다.

### 4.4 EditMode 테스트

각 단계의 규칙을 5장의 S-02~S-09로 검증한다. 테스트 지도는 기존 `TestMapConfigs.Default()`를 쓴다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp(`script_recompile`, `test_run`, `editor_playmode_start`/`stop`, `script_eval`, `console_clear`, `console_get`, `capture_game_view`), `dotnet format`.

- "좌표 클릭"과 "강조 집합"은 `Docs/Designs/Map/HexMapViewDesign_VS003.md` 5장의 정의를 따른다.
- 시작값은 편집 모드에서 `script_eval`로 바꾸고 씬은 저장하지 않는다. 각 시나리오가 끝나면 Play를 멈추고 저장된 씬을 다시 연다.
- Play 시작은 비동기다. 에디터가 Play 상태가 된 것을 확인한 뒤 조회한다.
- 따로 적지 않으면 계수 20, 지수 1.9, 클릭당 인구 1이다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4장까지 작성, 씬 저장 | 재컴파일, 새 스크립트가 `.csproj`에 들어간 뒤 형식 검사 | 컴파일 오류 0, 형식 위반 0. 씬의 계수 20, 지수 1.9 | `script_recompile`, `dotnet format Hexpanse.sln --verify-no-changes --severity warn --include Assets/_Project/01_Scripts/`, `git diff` |
| S-02 | 보유 타일 1, 2, 3, 10, 40 | 기준 인구 조회 | 20.0, 74.6, 161.3, 1,588.7, 22,128.1(오차 0.05 이내, AC-001) | EditMode 테스트 |
| S-03 | 계수 5, 지수 1, 3타일 / 계수나 지수가 0, −1, NaN, ±무한대 | 기준 인구 조회 / 수치 생성 | 15 / 해당 인자 이름의 `ArgumentException`(AC-002) | EditMode 테스트 |
| S-04 | 새 게임 | 수도 19번 클릭 → (1, 0) 확장 → 수도 1번 클릭 → (1, 0) 확장 | 첫 확장은 거짓, 인구 19, 1타일. 둘째는 참, 인구 20, 2타일(AC-003, EC-001) | EditMode 테스트 |
| S-05 | 인구 20, 돈 50 | (1, 0) 확장 | 인구 20, 돈 50 그대로. 소유는 수도와 (1, 0)뿐이다(AC-004) | EditMode 테스트 |
| S-06 | 인구 1,000 | 비인접 (3, 0), 지도 밖 (9, 0), 소유 (0, 0) 확장 | 모두 거짓이고 1타일 그대로다(AC-005) | EditMode 테스트 |
| S-07 | 인구 75 | (1, 0) → (2, 0) → (3, 0) 확장 | 참, 참, 거짓. 3타일(AC-006, EC-002) | EditMode 테스트 |
| S-08 | 인구 19 / 20 / 저장 반지름 4, 소유 (0, 0)·(1, 0)·(2, 0)와 인구 300에서 (3, 0) 확장 뒤 / 복원 3타일과 인구 200, 100 / 복원 10타일과 인구 100 | 얻을 수 있는 타일 조회 | 0개 / 이웃 6개 / 반지름이 4에서 5가 되고 지도의 확장 가능 타일 12개와 같음 / 10개, 0개 / 0개(EC-003, EC-004, EC-008) | EditMode 테스트 |
| S-09 | 인구 20으로 만든 확장 규칙에 구독 | 수도 클릭 → (1, 0) 확장 → 조건 미달 확장 | 알림이 1회, 1회, 0회 온다 | EditMode 테스트 |
| S-10 | S-01 통과 | EditMode 전체 실행 | 기존 테스트 158개와 새 테스트 전체 통과 | `test_run` |
| S-11 | 저장된 씬 | 콘솔을 비우고 Play 시작. 수도 19번 클릭 → (1, 0) 클릭 → 수도 1번 클릭 → (1, 0) 클릭 | 강조 집합이 시작 0개, 19번 뒤 0개, 이웃 클릭 뒤에도 1타일·인구 19, 20번 뒤 6개(도메인의 확장 가능 타일과 같은 좌표), 획득 뒤 2타일·인구 20·강조 0개다. (1, 0)은 소유 머티리얼이다. 콘솔 오류와 경고 0건(AC-003, AC-007) | `script_eval`, `console_get`, `capture_game_view` |
| S-12 | 시작 인구 75 | (1, 0), (2, 0), (3, 0) 순서로 클릭 | 강조가 6개 → 8개 → 0개로 바뀌고 셋째 클릭은 획득하지 않는다. 3타일(AC-006) | `script_eval` |
| S-13 | 저장 반지름 4, 소유 (0, 0)·(1, 0)·(2, 0), 시작 인구 300 / 200 | 각각 Play 시작 → (3, 0) 클릭 | 둘 다 시작 강조 10개. 클릭 뒤 반지름 5, 타일 뷰 91개다. 인구 300은 강조 12개가 도메인의 확장 가능 타일과 같고, 200은 0개다. 콘솔 오류 0건(AC-007, AC-010, EC-004) | `script_eval`, `console_get` |
| S-14 | 소유 (0, 0)·(1, 0)·(2, 0)와 시작 인구 100 / 소유 10타일 (0, 0)·(1, 0)·(2, 0)·(3, 0)과 (0, 1)·(1, 1)·(2, 1)·(0, −1)·(1, −1)·(2, −1), 시작 인구 100. 저장 반지름은 5 | 각각 Play 시작 | 거부 없이 시작한다. 소유 3개 / 10개, 강조 0개, 오류 0건(AC-010, AC-014) | `script_eval`, `console_get` |
| S-15 | 저장 반지름 5와 소유 (1, 0)·(2, 0) / 시작 인구 −1 | 각각 콘솔을 비우고 Play 시작, 종료 | 기존 오류 로그 1건 외에 오류가 없다. 확장 규칙 없음, 타일 뷰 0개, 입력 꺼짐(AC-011) | `script_eval`, `console_get` |
| S-16 | 지수 0 | 콘솔을 비우고 Play 시작 | 지수를 가리키는 예외 1건, 타일 뷰 0개(EC-005) | `script_eval`, `console_get` |
| S-17 | 구현 완료 | 코드 확인 | `Domain/Expansion/`에 `UnityEngine`이 없다. 확장 규칙의 생성자는 알림을 내지 않는다. `HexMapView`에 인구, 기준, 조건 조회가 없다. 플레이 코드에서 `TryClaim`을 부르는 곳은 `TerritoryExpansion`뿐이고 HEX-3 임시 표시가 없다(AC-013) | 코드 검색 |

수동 확인 (사용자 결정에 따라 포함):

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| M-01 [수동 확인] | 저장된 씬 | Play하고 수도를 20번 클릭해 이웃을 얻고, 다시 강조될 때까지 내 영토를 클릭한다 | 강조가 켜지는 순간을 바로 알아볼 수 있고, 확장 조작이 자연스럽다 | Game 뷰 관찰 |
