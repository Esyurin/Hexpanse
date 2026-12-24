# Economy Design — VS-003 큰 수를 짧게 표기하기

Level 2

공유 구조는 개요 문서 `EconomyDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

1,000 이상의 인구, 돈, 초당 수입을 `1.2K`, `1.0aa`처럼 단위를 붙여 표시한다. 큰 수를 화면에서 확인할 수 있게 개발용 시작 인구와 돈을 둔다.

- 요구사항: FR-008(1,000 이상), FR-001(다른 시작값) / EC-005, EC-007 / NFR-002
- 완료 조건: AC-009(큰 값), AC-010. AC-001과 AC-008은 시작 설정을 통한 경로를 추가로 확인한다.
- 시작 조건: Play 시작
- 정상 동작: 시작 인구 1,234와 돈 10^15로 시작하면 HUD에 `1.2K`, `1.0aa`, `24.68`이 보인다.
- 제외: UI Kit 스타일, 숫자 연출, 서버에서 시작값 받기(HEX-4)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (2026-12-22, `feature/economy-domain` 브랜치, VS-002 구현 후):

- `EconomyNumberFormat`의 `FormatAmount`와 `FormatRate`는 소수 자릿수만 다르게 `FormatTruncated(double, int)`를 부른다. `decimal` 범위(약 7.9×10^28)를 넘는 값은 변환에서 예외가 난다.
- `EconomyHudView`의 세 텍스트는 모두 이 클래스로 표기한다.
- `NationEconomy` 생성자는 시작 인구와 돈을 받고, 음수·NaN·무한대는 `ArgumentException`으로 거부한다. `MapBootstrap`은 시작값을 넘기지 않아 항상 0으로 시작한다.
- `MapBootstrap.TryCreateWorld`는 지도 저장 데이터가 거부되면 오류 로그 1건을 남기고, `Start`는 입력을 끄고 끝난다. 이때 HUD 값은 빈칸이다.
- 폰트 에셋에는 `a`~`z`, `K`, `M`, `B`, `T`, 숫자, `.`이 있다. `K`, `M`, `aa`~`dz` 가운데 가장 넓은 표기 `999.9bm`의 폭은 206으로 값 텍스트의 너비 220보다 좁다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Game/Economy/EconomyNumberFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/EconomyNumberFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/EconomyNumberFormatTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/EconomyNumberFormatTests.cs) | 수정 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(시작 인구와 돈 0 저장) |

도메인과 `EconomyHudView`, `EconomyTicker`는 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
flowchart TD
    A[지도 도메인 생성] -- 거부 --> E[오류 로그]
    A -- 성공 --> B[시작 인구·돈으로 경제 생성]
    B -- 거부 --> E
    E --> F[입력 끄기, 시작 중단]
    B -- 성공 --> C[지도·카메라·HUD·시간 반영 준비]
    C --> D[인구·돈·초당 수입을 단위로 표기]
```

흐름은 두 구간이며 4장의 단계와 하나씩 대응한다.

1. **시작값으로 경제 생성** — 개발용 시작 인구와 돈으로 경제를 만든다. 거부되면 지도 저장 데이터가 거부됐을 때와 똑같이 멈춘다.
2. **단위 표기** — HUD가 값을 표시할 때 1,000 이상이면 단위로 나눠 표기한다.

책임과 의존성:

- 시작 인구와 돈은 지도 저장 데이터와 따로 적용한다(사용자 결정). 지도 저장 데이터가 비어 새 지도로 시작해도 이 값을 쓴다. 기본값 0은 새 게임과 같다.
- 시작값의 유효성은 도메인만 판정한다. 시작 담당은 거부를 오류 로그와 시작 중단으로 바꾼다(사용자 결정).
- 클릭당 인구와 인구당 수입 같은 기획 수치의 오류는 지금처럼 예외로 드러낸다. 저장 데이터 오류로 다루지 않는다.
- HEX-4에서는 저장 데이터 입력을 읽는 두 곳(지도, 경제)만 서버 데이터로 바꾼다.

## 4. 단계별 구현 가이드

### 4.1 시작값으로 경제 생성 (흐름 1)

#### `MapBootstrap` 수정

필드는 개발용 소유 좌표 목록 뒤에 둔다.

```csharp
[SerializeField] private double _savedPopulation;
[SerializeField] private double _savedMoney;

private bool TryCreateEconomy(HexWorld world, EconomyConfig config, out NationEconomy economy);
```

두 필드에 인스펙터 최솟값 제한을 두지 않는다. 거부는 도메인이 맡는다.

`TryCreateEconomy`:

1. 지도, 경제 수치, 시작 인구, 시작 돈으로 경제를 만들어 내보내고 참을 돌려준다(`NationEconomy` 생성자).
2. 1에서 인자 오류로 거부되면, 저장 데이터로 시작할 수 없다는 설명과 거부 이유를 담은 오류 로그를 한 번 남긴다. 로그의 대상 오브젝트는 자신으로 한다. 빈 경제를 내보내고 거짓을 돌려준다. 0으로 대신 시작하지 않는다(EC-005).

HEX-4에서 시작값을 서버 데이터로 바꿀 자리라는 주석을 남긴다.

`Start` 수정: 앞부분을 다음 순서로 바꾸고, 지도 뷰 연결부터는 그대로 둔다.

1. 지도 기획 데이터를 만든다(`CreateConfig`).
2. 지도 도메인을 만들어 보관한다(`TryCreateWorld`). 실패하면 입력 컴포넌트를 끄고 종료한다.
3. 경제 수치를 만든다(`CreateEconomyConfig`). 이 단계의 예외는 잡지 않는다.
4. 경제를 만들어 보관한다(`TryCreateEconomy`). 실패하면 입력 컴포넌트를 끄고 종료한다.

`OnDestroy`는 바꾸지 않는다. 경제가 거부되면 지도 도메인은 있지만 구독하지 않은 상태인데, 구독하지 않은 이벤트의 해제는 아무 일도 하지 않는다.

#### 씬 구성 (Unity 에디터 작업)

`MapBootstrap`의 시작 인구와 돈이 0인지 확인하고 씬을 저장한다. 확인용으로 넣은 값은 저장하지 않는다.

### 4.2 단위 표기 (흐름 2)

#### `EconomyNumberFormat` 수정

기존 `FormatTruncated(double, int)`는 `decimal`을 받도록 바꾼다. 나머지는 새 선언이다.

```csharp
private const int UnitDecimals = 1;
private const int NoiseDecimals = 9;
private const double UnitStep = 1000d;
private const int LetterCount = 26;

private static readonly string[] s_shortUnits = { "", "K", "M", "B", "T" };

private static string FormatTruncated(decimal value, int decimals);
private static string GetUnit(int unitIndex);
private static string Format(double value, int smallDecimals);
```

`FormatTruncated`: 지정한 소수 자릿수 아래를 버리고, 그 자릿수를 항상 채워 언어 설정과 관계없는 형식으로 문자열을 만든다. 자릿수 구분 기호는 쓰지 않는다.

`GetUnit`: 1,000으로 나눈 횟수를 단위로 바꾼다.

1. 횟수가 짧은 단위 목록 안이면 그 단위를 돌려준다. 0번은 빈 문자열이다.
2. 목록을 넘은 만큼을 26으로 나눈 몫을 첫 글자, 나머지를 둘째 글자로 삼아 `aa`부터 두 글자 단위를 만들어 돌려준다. `double`의 최댓값도 `dt`에서 끝나므로 두 글자를 넘지 않는다.

`Format`:

1. 값이 1,000 미만이 될 때까지 1,000으로 나누며 횟수를 센다.
2. 결과를 `decimal`로 바꾸고 소수 9자리로 반올림한다. 여러 번 나누면서 쌓인 오차를 없애기 위해서다. 이 처리가 없으면 큰 단위에서 `1.2`가 `1.1`로 버려진다.
3. 반올림한 값이 1,000이 되었으면 한 번 더 1,000으로 나누고 횟수를 1 늘린다. 이미 `decimal`이므로 단위 간격 상수도 `decimal`로 바꿔 쓴다. `1000.0K` 대신 `1.0M`이 된다.
4. 나눈 횟수가 0이면 받은 자릿수로 표기해 돌려준다(`FormatTruncated`).
5. 아니면 소수 한 자리로 표기하고(`FormatTruncated`) 단위를 붙여 돌려준다(`GetUnit`).

허용 오차: 2의 반올림 때문에 경계에 10억분의 1 이내로 가까운 값은 올림될 수 있다. 예를 들어 1,999,999,999,999는 `2.0T`로 보인다. 계산 오차를 없애는 대가이며 플레이에는 영향이 없다.

값은 0 이상의 유한한 수라고 전제한다. 도메인은 시작값과 수치의 유한성만 보장하고, 누적된 돈이 `double` 범위를 넘는 경우는 다루지 않는다.

`FormatAmount` 수정: 1,000 미만의 소수 자릿수를 0으로 표기한다(`Format`).

`FormatRate` 수정: 1,000 미만의 소수 자릿수를 2로 표기한다(`Format`).

#### 테스트 수정

`EconomyNumberFormatTests`에 S-02~S-05를 추가한다. 기존 테스트는 그대로 둔다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp(`script_recompile`, `test_run`, `editor_playmode_start`/`stop`, `script_eval`, `console_clear`, `console_get`, `capture_game_view`), `dotnet format`.

- 개발용 시작값은 편집 모드에서 `script_eval`로 바꾸고 씬은 저장하지 않는다. 각 시나리오가 끝나면 Play를 멈추고 저장된 씬을 다시 열어 값을 되돌린다.
- 테스트 실행 뒤에는 `SampleScene`이 다시 열린 것을 확인하고 Play를 시작한다.
- 에디터가 뒤에 있으면 Play의 프레임이 진행되지 않을 수 있다. 시간이 지나야 하는 시나리오는 프레임 수가 늘었는지 함께 확인한다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4.2까지 작성, 씬 저장 | 재컴파일, 형식 검사 | 컴파일 오류 0, 형식 위반 0 | `script_recompile`, `dotnet format Hexpanse.sln --verify-no-changes --severity warn --include Assets/_Project/01_Scripts/` |
| S-02 | 999, 1,234, 1,999, 999,999, 10^15, 10^18, 10^90, 10^93, `double` 최댓값 | 인구·돈 표기 | `999`, `1.2K`, `1.9K`, `999.9K`, `1.0aa`, `1.0ab`, `1.0az`, `1.0ba`, `179.7dt`(AC-010) | EditMode 테스트 |
| S-03 | 999.99, 1,000, 10^6, 999,999.9999999999 | 인구·돈 표기 | `999`, `1.0K`, `1.0M`, `1.0M` | EditMode 테스트 |
| S-04 | 999.999, 1,000, 1,234.5 | 초당 수입 표기 | `999.99`, `1.0K`, `1.2K` | EditMode 테스트 |
| S-05 | 단위 1~101번째 각각에서 1.0부터 999.9까지 0.1 간격의 값. 현재 문화권은 `de-DE` | 인구·돈 표기 | 모두 넣은 수와 단위 그대로 표기된다. 단위의 기댓값은 테스트에서 `aa`부터 차례로 늘려 만든다 | EditMode 테스트 |
| S-06 | S-01 통과 | EditMode 전체 실행 | 기존 테스트 142개와 새 테스트 전체 통과 | `test_run` |
| S-07 | 시작 인구 1,234, 돈 10^15, 지도 저장 데이터는 빈 값 | 콘솔을 비우고 Play 시작 | 타일 뷰 61개인 새 지도다. HUD `1.2K`, `1.0aa`, `24.68`. 모든 글자가 폰트 에셋에 있다. 콘솔 오류와 경고 0건(AC-001, AC-009) | `script_eval`, `console_get`, `capture_game_view` |
| S-08 | 시작 인구 49,999, 돈 990,000 | Play 시작. 한 번의 `script_eval` 안에서 `EconomyTicker`의 마지막 반영 시각을 앞당기고 반영해 돈을 약 999,950으로 만든 뒤 읽는다. 같은 방법으로 1초를 더 반영한 뒤 읽는다. 이어서 수도 좌표를 한 번 클릭한다 | 돈이 `999.9K` → `1.0M`으로 바뀐다. 초당 수입이 `999.98` → `1.0K`로 바뀐다. 매번 세 텍스트가 도메인 값의 표기와 같다(AC-009) | `script_eval` |
| S-09 | 시작 인구 −1, 돈 0 / 인구 0, 돈 −1 | 각각 콘솔을 비우고 Play 시작 | 오류 로그 1건, 예외 0건. 경제 없음, 타일 뷰 0개, HUD 값 3개 빈칸, 입력 컴포넌트 꺼짐. Play를 끝낼 때도 추가 오류 없음(AC-008, EC-005) | `script_eval`, `console_get` |
| S-10 | 저장된 씬 | 콘솔을 비우고 Play 시작 | HUD `0`, `0`, `0.00`, 타일 뷰 61개, 콘솔 오류와 경고 0건. 씬 파일의 시작 인구와 돈이 0이다 | `script_eval`, `console_get`, 씬 파일의 `git diff` |
| S-11 | 저장 반지름 5, 소유 (1, 0)·(2, 0), 시작 인구와 돈 0 | 콘솔을 비우고 Play 시작 | 오류 로그 1건이고 수도가 없다는 이유를 담는다. 예외 0건. 나머지는 S-09와 같다(EC-007 회귀) | `script_eval`, `console_get` |
| S-12 | 구현 완료 | 코드 확인 | `EconomyNumberFormat`은 받은 값을 문자열로 바꾸기만 하고, HUD 코드는 바뀌지 않았다(NFR-002) | 코드 검색, `git diff` |

"좌표 클릭"은 `Docs/Designs/Map/HexMapViewDesign_VS003.md` 5장의 정의를 따른다.

수동 확인 (사용자 결정에 따라 포함):

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| M-01 [수동 확인] | `Map` 오브젝트의 인스펙터에 시작 인구 49,990, 돈 990,000을 넣음 | Play하고 수도를 여러 번 클릭하며 지켜본다 | 단위가 붙은 수를 바로 읽을 수 있고, 초당 수입이 `1.0K`로, 약 10초 뒤 돈이 `1.0M`으로 자연스럽게 넘어간다 | Game 뷰 관찰 |

수동 확인이 끝나면 씬을 저장하지 않고 두 값을 0으로 되돌린다.
