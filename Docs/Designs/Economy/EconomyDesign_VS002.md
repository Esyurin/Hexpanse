# Economy Design — VS-002 인구로 돈이 자동으로 들어오기

Level 2

공유 구조는 개요 문서 `EconomyDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

인구에 비례해 돈이 실제로 지난 시간만큼 자동으로 늘고, 돈과 초당 수입이 화면 상단에 보인다.

- 요구사항: FR-004, FR-005(인구당 수입), FR-006, FR-007(돈, 초당 수입), FR-008(1,000 미만) / EC-002, EC-003, EC-004, EC-006(인구당 수입), EC-007 / NFR-001, NFR-002
- 완료 조건: AC-004, AC-005, AC-006, AC-007(인구당 수입), AC-009, AC-013. AC-011은 회귀로 다시 확인한다.
- 시작 조건: Play 시작
- 정상 동작: HUD에 `0`, `0`, `0.00`이 보인다. 인구가 10이면 초당 수입은 `0.20`이고 10초마다 돈이 2씩 늘어난다.
- 제외: 1,000 이상 단위 표기와 개발용 시작값(VS-003), 오프라인 수익, 돈 소비, Web 빌드에서의 탭 복귀 확인(NFR-003)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (2026-12-22, `feature/economy-domain` 브랜치, VS-001 구현 후):

- `EconomyConfig(double populationPerClick)`는 0보다 큰 유한한 수가 아니면 `ArgumentException`을 던진다.
- `NationEconomy`의 `Money`는 읽기 전용이고 바뀌지 않는다. `TryClickTile`은 소유 타일이면 인구를 늘리고 `PopulationChanged`를 알린다.
- `EconomyHudView`는 인구만 표시한다. `Bind`에서 조회해 표시한 뒤 구독한다.
- `MapBootstrap.Start`는 경제 생성 → 지도 뷰 연결 → 카메라 초기화 → HUD 연결 → 구독 순서다. `OnTileClicked`는 경제에 먼저 맡기고, 소유 타일이 아니면 획득을 요청한다.
- 폰트 에셋 `NotoSansKR-Bold SDF`에는 `돈`, `초당 수입`, 숫자, `.`이 이미 들어 있다.
- `Hexpanse.Tests.EditMode`는 `Hexpanse.Game`을 참조하므로 Game 계층의 공개 정적 클래스를 테스트할 수 있다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Economy/EconomyConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/EconomyConfig.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/EconomyNumberFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/EconomyNumberFormat.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Economy/EconomyHudView.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/EconomyHudView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/EconomyTicker.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/EconomyTicker.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/EconomyConfigTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/EconomyConfigTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/NationEconomyTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/NationEconomyTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/EconomyNumberFormatTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/EconomyNumberFormatTests.cs) | 생성 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(텍스트 4개, `EconomyTicker`, 참조 연결) |

`HexWorld`, 지도 뷰, 카메라, 입력 코드는 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant Boot as MapBootstrap
    participant Tick as EconomyTicker
    participant Eco as NationEconomy
    participant Hud as EconomyHudView
    Boot->>Eco: 생성
    Boot->>Hud: Bind
    Boot->>Tick: Bind (기준 시각 기록)
    loop 매 프레임
        Tick->>Eco: 지난 초 전달
        Eco-->>Hud: 돈 바뀜
    end
    Note over Boot: 타일 클릭됨
    Boot->>Tick: 지난 시간 반영
    Tick->>Eco: 지난 초 전달
    Eco-->>Hud: 돈 바뀜
    Boot->>Eco: 클릭 처리
    Eco-->>Hud: 인구 바뀜
```

흐름은 네 구간이며 4장의 단계와 하나씩 대응한다.

1. **수입 규칙을 가진 경제 생성** — 시작 담당이 인구당 수입까지 넣어 경제를 만든다. 경제는 지난 초를 받으면 그동안의 인구로 돈을 늘린다.
2. **HUD 연결** — 인구, 돈, 초당 수입을 조회해 표시하고 변경을 구독한다. 초당 수입은 인구가 바뀔 때 도메인에서 다시 조회한다.
3. **시간 반영** — 시작 담당이 `EconomyTicker`를 경제에 연결한다. 연결한 시각이 수입 계산의 시작점이다. 이후 매 프레임 지난 시간을 도메인에 넘긴다.
4. **클릭 처리** — 그때까지의 수입을 먼저 반영한 뒤 인구를 늘린다. 공백 뒤 첫 처리에 클릭이 함께 들어와도 이전 인구로 계산한다(EC-002).

책임과 의존성:

- 수입 계산은 도메인만 한다. `EconomyTicker`는 시각의 차이만 넘기고 인구나 수입을 모른다(AC-013).
- 매 프레임 반영과 클릭 직전 반영은 같은 메서드를 쓴다. 반영할 때마다 기준 시각이 옮겨지므로, 두 컴포넌트의 `Update` 순서와 관계없이 같은 시간이 두 번 계산되지 않는다.
- 저장 데이터가 거부되면 `EconomyTicker`는 연결되지 않은 채 남고 아무 일도 하지 않는다(EC-007).
- `Time.realtimeSinceStartupAsDouble`이 Web에서 뒤에 있던 탭의 시간을 포함하는지는 아직 확인하지 않았다(ADR-002). 포함하지 않으면 `EconomyTicker`의 시각 출처만 바꾼다.
- 표기는 화면 규칙이므로 Game 계층의 `EconomyNumberFormat`에 둔다. 이번에는 1,000 미만 규칙만 넣고 VS-003에서 단위를 더한다(사용자 결정).

## 4. 단계별 구현 가이드

### 4.1 수입 규칙을 가진 경제 생성 (흐름 1)

#### `EconomyConfig` 수정

생성자에 인구당 수입을 추가한다. 기본값은 두지 않는다. 수치를 빠뜨린 호출이 컴파일되지 않게 하기 위해서다.

```csharp
public EconomyConfig(double populationPerClick, double incomePerPopulation);

public double IncomePerPopulation { get; }
```

`EconomyConfig` 생성자 (최종):

1. 기존대로 클릭당 인구를 검증한다.
2. 인구당 수입이 0 이상의 유한한 수가 아니면 값을 담은 메시지로 인자 오류(`ArgumentException`)를 던진다. NaN도 걸러지게 비교한다.
3. 두 값을 보관한다.

#### `NationEconomy` 수정

`Money`는 내부에서 바꿀 수 있게 한다. 나머지는 새 선언이다.

```csharp
public double Money { get; private set; }
public double IncomePerSecond { get; }

/// <summary>돈이 바뀐 직후 새 돈을 알린다.</summary>
public event Action<double> MoneyChanged;

public void Advance(double elapsedSeconds);
```

`IncomePerSecond`: 조회할 때마다 현재 인구 × 인구당 수입을 계산해 돌려준다. 값을 따로 보관하지 않는다.

`Advance`:

1. 지난 시간이 0보다 크지 않으면 종료한다(EC-003).
2. 현재 초당 수입을 구한다. 0이면 종료한다(EC-004).
3. 돈을 초당 수입 × 지난 시간만큼 늘린다. 인구는 바꾸지 않는다.
4. 새 돈으로 "돈 바뀜"을 알린다.

`TryClickTile`은 바꾸지 않는다. 클릭 전에 지난 시간을 먼저 반영하는 순서는 호출자가 지킨다.

#### `MapBootstrap` 수정

필드는 클릭당 인구 바로 뒤에 둔다.

```csharp
[SerializeField] private double _incomePerPopulation = 0.02d;
```

`CreateEconomyConfig` 수정: 인구당 수입도 함께 넘긴다(`EconomyConfig` 생성자).

#### 테스트 수정

기존 테스트의 `EconomyConfig` 생성 호출에 인구당 수입 0.02를 추가한다. S-02~S-06을 새로 작성한다.

### 4.2 HUD 연결 (흐름 2)

#### `EconomyNumberFormat` (신규, `Hexpanse.Game.Economy`)

```csharp
public static class EconomyNumberFormat
{
    public static string FormatAmount(double value);
    public static string FormatRate(double value);

    private static string FormatTruncated(double value, int decimals);
}
```

`FormatTruncated`:

1. 값을 `decimal`로 바꾼다. 이 변환은 유효 숫자 15자리로 반올림하므로 `0.58`이 `0.57999…`로 다뤄지는 이진 오차가 사라진다.
2. 지정한 소수 자릿수 아래를 버린다.
3. 지정한 소수 자릿수를 항상 채워, 언어 설정과 관계없는 형식으로 문자열을 만든다. 자릿수 구분 기호는 쓰지 않는다.

`decimal`의 범위(약 7.9×10^28)를 넘는 값은 다루지 않는다. 지금은 큰 시작값을 넣을 방법이 없고, VS-003에서 1,000 이상은 단위로 나눈 뒤 이 처리를 하게 된다.

`FormatAmount`: 인구와 돈을 소수 0자리로 표기한다(`FormatTruncated`).

`FormatRate`: 초당 수입을 소수 두 자리로 표기한다(`FormatTruncated`).

`EconomyNumberFormatTests`를 만들어 S-07과 S-08을 작성한다.

#### `EconomyHudView` 수정

```csharp
[SerializeField] private TMP_Text _moneyText;
[SerializeField] private TMP_Text _incomeText;

private void ShowMoney(double money);
private void ShowIncome();
private void OnPopulationChanged(double population);
```

`ShowPopulation` 수정: 직접 만들던 문자열 대신 공통 표기를 쓴다(`EconomyNumberFormat.FormatAmount`).

`ShowMoney`: 받은 돈의 표기를 돈 텍스트에 넣는다(`EconomyNumberFormat.FormatAmount`).

`ShowIncome`: 경제에서 초당 수입을 조회해 그 표기를 초당 수입 텍스트에 넣는다(`EconomyNumberFormat.FormatRate`).

`OnPopulationChanged`:

1. 새 인구를 표시한다(`ShowPopulation`).
2. 초당 수입을 다시 표시한다(`ShowIncome`).

`Bind` (최종):

1. 경제 참조를 보관한다.
2. 현재 인구, 돈, 초당 수입을 차례로 표시한다(`ShowPopulation`, `ShowMoney`, `ShowIncome`).
3. "인구 바뀜"(`OnPopulationChanged`)과 "돈 바뀜"(`ShowMoney`)을 구독한다.

`OnDestroy` 수정: 연결된 경제가 있으면 두 구독을 모두 해제한다.

#### 씬 구성 (Unity 에디터 작업)

`Hud` 아래 텍스트를 한 줄로 배치한다. 새 텍스트의 앵커, 피벗, 폰트, 크기 48, 색, 정렬, 줄바꿈 없음, Raycast Target 꺼짐은 기존 텍스트와 같다. 세로 위치는 모두 −30, 높이는 70이다.

| 오브젝트 | 텍스트 | 가로 위치 | 너비 | 구분 |
| --- | --- | --- | --- | --- |
| `PopulationLabel` | `인구` | 40 | 120 | 유지 |
| `PopulationValue` | 빈칸 | 170 | 220 | 너비 변경 |
| `MoneyLabel` | `돈` | 420 | 60 | 생성 |
| `MoneyValue` | 빈칸 | 490 | 220 | 생성 |
| `IncomeLabel` | `초당 수입` | 740 | 220 | 생성 |
| `IncomeValue` | 빈칸 | 970 | 220 | 생성 |

`EconomyHudView`의 돈과 초당 수입 텍스트에 `MoneyValue`, `IncomeValue`를 연결한다.

### 4.3 시간 반영 (흐름 3)

#### `EconomyTicker` (신규, `Hexpanse.Game.Economy`)

```csharp
public sealed class EconomyTicker : MonoBehaviour
{
    private NationEconomy _economy;
    private double _lastAppliedTime;

    public void Bind(NationEconomy economy);
    public void ApplyElapsed();
    private void Update();
}
```

`Bind`: 경제 참조를 보관하고, 현재 실제 시각(`Time.realtimeSinceStartupAsDouble`)을 마지막 반영 시각으로 기록한다.

`ApplyElapsed`:

1. 현재 실제 시각을 읽고 마지막 반영 시각과의 차이를 구한다.
2. 마지막 반영 시각을 현재 시각으로 옮긴다.
3. 지난 초를 경제에 넘긴다(`NationEconomy.Advance`).

`Update`: 연결된 경제가 없으면 종료한다. 저장 데이터가 거부된 경우다. 있으면 지난 시간을 반영한다(`ApplyElapsed`).

실제 시각을 쓰는 이유를 주석으로 남긴다. `Time.deltaTime`은 상한이 있어 탭이 뒤에 있던 시간을 잃는다(ADR-002).

#### `MapBootstrap` 수정

필드는 HUD 참조 뒤에 둔다.

```csharp
[SerializeField] private EconomyTicker _economyTicker;
```

`Start` 수정: HUD를 연결한 바로 뒤에 `EconomyTicker`를 경제에 연결한다(`EconomyTicker.Bind`).

#### 씬 구성 (Unity 에디터 작업)

`Map` 오브젝트에 `EconomyTicker`를 추가하고 `MapBootstrap`에 연결한다. 인구당 수입이 0.02인지 확인하고 씬을 저장한다.

### 4.4 클릭 처리 (흐름 4)

#### `MapBootstrap` 수정

`OnTileClicked` (최종):

1. 그때까지의 수입을 먼저 반영한다(`EconomyTicker.ApplyElapsed`).
2. 기존대로 경제에 클릭 처리를 맡긴다(`NationEconomy.TryClickTile`). 소유 타일로 처리됐으면 종료한다.
3. 소유 타일이 아니면 기존대로 지도 도메인에 획득을 요청한다.

인구가 바뀌기 전에 이전 인구로 수입을 계산해야 한다는 주석을 남긴다(EC-002). 클릭은 경제를 연결한 뒤에만 구독하므로 연결 여부를 다시 확인하지 않는다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp(`script_recompile`, `test_run`, `editor_playmode_start`/`stop`, `script_eval`, `console_clear`, `console_get`, `capture_game_view`), `dotnet format`.

- "좌표 클릭"은 `Docs/Designs/Map/HexMapViewDesign_VS003.md` 5장의 정의를 따른다. 마지막 반영 시각은 `EconomyTicker`의 필드를 리플렉션으로 읽고 바꾼다.
- 테스트 실행 뒤에는 `SampleScene`이 다시 열린 것을 확인하고 Play를 시작한다.
- S-13의 시험 값은 편집 모드에서 `script_eval`로 바꾸고 씬은 저장하지 않는다. 끝나면 Play를 멈추고 저장된 씬을 다시 연다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4.4까지 작성, 씬 저장 | 재컴파일, 새 스크립트가 `.csproj`에 들어간 뒤 형식 검사 | 컴파일 오류 0, 형식 위반 0 | `script_recompile`, `dotnet format Hexpanse.sln --verify-no-changes --severity warn --include Assets/_Project/01_Scripts/` |
| S-02 | 인구당 수입 0.5, 0 / −0.01, NaN, 양의 무한대, 음의 무한대 | 경제 수치 생성 | 앞의 둘은 그대로 보관된다. 나머지는 `ArgumentException`(AC-007, EC-006) | EditMode 테스트 |
| S-03 | 인구 10, 인구당 수입 0.02 | 10초 반영 | 초당 수입 0.2, 돈 2(±1e-9), 인구 10. 돈 알림 1회이고 받은 값이 조회한 돈과 같다(AC-004, FR-006) | EditMode 테스트 |
| S-04 | 인구 0에서 10초 / 인구 10에서 0초, −1초 | 시간 반영 | 돈이 그대로이고 알림 0회(AC-004, EC-003, EC-004) | EditMode 테스트 |
| S-05 | 인구 10인 경제 둘 | 하나는 10초를 한 번에, 하나는 0.01초를 1,000번 반영 | 두 돈의 상대 오차 1e-9 이내(AC-005) | EditMode 테스트 |
| S-06 | 인구 10, 클릭당 인구 1 / 인구 10, 인구당 수입 0.5 | 앞은 60초 반영 뒤 수도 클릭, 뒤는 10초 반영 | 앞은 돈 12(±1e-9)·인구 11, 뒤는 돈 50(AC-006, AC-007) | EditMode 테스트 |
| S-07 | 0, 0.9, 999 / 0, 0.02, 0.2, 29 × 0.02, 0.029 | 인구·돈 표기 / 초당 수입 표기 | `0`, `0`, `999` / `0.00`, `0.02`, `0.20`, `0.58`, `0.02`(5.4) | EditMode 테스트 |
| S-08 | 현재 문화권을 소수점이 `,`인 `de-DE`로 바꿈 | 0.58의 초당 수입 표기 | `0.58`. 테스트 뒤 문화권을 되돌린다 | EditMode 테스트 |
| S-09 | S-01 통과 | EditMode 전체 실행 | 기존 테스트 120개와 새 테스트 전체 통과 | `test_run` |
| S-10 | 저장된 씬 | 콘솔을 비우고 Play 시작 | 인구 `0`, 돈 `0`, 초당 수입 `0.00`. 라벨 3개의 글자가 모두 폰트 에셋에 있다. 텍스트 6개의 Raycast Target이 꺼져 있다. 콘솔 오류와 경고 0건(AC-009) | `script_eval`, `console_get`, `capture_game_view` |
| S-11 | S-10 뒤 | 수도 좌표 클릭 10번. 몇 초 간격으로 돈과 마지막 반영 시각을 두 번 읽음 | 초당 수입 `0.20`. 돈의 증가량이 0.2 × 반영 시각의 차이와 같다(±1e-9). 세 텍스트가 도메인 값의 표기와 같다(AC-009) | `script_eval` |
| S-12 | S-11 뒤, 인구 10 | 마지막 반영 시각을 60초 앞당기고 같은 호출 안에서 수도 좌표 클릭 | 돈의 증가량이 0.2 × (클릭 뒤 반영 시각 − 앞당긴 반영 시각)과 같고(±1e-9) 12 이상이다. 인구 11, 초당 수입 `0.22`. 새 인구로 계산했다면 13.2 이상이 된다(AC-006, EC-002) | `script_eval` |
| S-13 | 저장 반지름 5, 소유 (1, 0)·(2, 0) | 콘솔을 비우고 Play 시작, 2초 뒤 상태 조회 | 오류 로그 1건, 예외 0건. 경제 없음, 값 3개 빈칸(AC-011, EC-007) | `script_eval`, `console_get` |
| S-14 | 구현 완료 | 코드 확인 | 인구당 수입을 쓰는 계산이 `Hexpanse.Domain`에만 있다. `EconomyTicker`는 시각 차이만, HUD는 조회와 표기만 다룬다(AC-013) | 코드 검색 |

수동 확인 (사용자 결정에 따라 포함):

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| M-01 [수동 확인] | Play 중 | 수도를 여러 번 클릭하고 지켜본다 | 클릭할 때 인구와 초당 수입이 함께 오르고, 가만히 있어도 돈이 계속 오른다 | Game 뷰 관찰 |
| M-02 [수동 확인] | Play 중 | HUD 한 줄을 읽는다 | 세 값이 겹치지 않고 어느 값이 무엇인지 구분된다 | Game 뷰 관찰 |

자체 검증 범위 밖: 브라우저 탭이 뒤에 있던 시간의 수입은 Web 빌드에서 확인한다(NFR-003).
