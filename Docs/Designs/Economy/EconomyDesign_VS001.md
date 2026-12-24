# Economy Design — VS-001 내 영토 클릭으로 인구 늘리기

Level 2

공유 구조는 개요 문서 `EconomyDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

소유 타일을 클릭하면 인구가 늘고 화면 상단에 보인다. 타일을 획득한 그 클릭으로는 늘지 않는다.

- 요구사항: FR-001, FR-002, FR-003, FR-005(클릭당 인구), FR-006, FR-007(인구) / EC-001, EC-005, EC-006(클릭당 인구), EC-007, EC-008 / NFR-001, NFR-002
- 완료 조건: AC-001, AC-002, AC-003, AC-007(클릭당 인구), AC-008, AC-009(인구), AC-011, AC-012, AC-013
- 시작 조건: Play 시작
- 정상 동작: HUD에 인구 `0`이 보이고, 수도를 10번 클릭하면 `10`이 된다.
- 제외: 시간 경과 수입, 돈과 초당 수입 표시, 인구당 수입 수치(VS-002), 1,000 이상 단위 표기와 개발용 시작값(VS-003)

돈은 시작값을 받고 검증해야 하므로(FR-001) 상태로만 둔다. 이 VS에서는 바뀌지 않는다.

## 2. 기존 코드 분석 및 변경 범위

기존 코드는 개요 문서 2장에 정리했다. 폰트에 관해 추가로 확인한 사실은 다음과 같다.

- Google Fonts의 Noto Sans KR은 가변 폰트이고, 메타데이터의 기본 이름이 Thin이다.
- 공식 저장소 `notofonts/noto-cjk`의 `Sans/SubsetOTF/KR/NotoSansKR-Bold.otf`는 고정 굵기 폰트다(4,816,044바이트). 같은 저장소의 `Sans/LICENSE`는 SIL OFL 1.1이다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Economy/EconomyConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/EconomyConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Economy/EconomyHudView.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/EconomyHudView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/EconomyConfigTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/EconomyConfigTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/NationEconomyTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/NationEconomyTests.cs) | 생성 |
| `Assets/_Project/01_Scripts/Game/Hexpanse.Game.asmdef` | 수정(`Unity.TextMeshPro` 참조) |
| `Assets/TextMesh Pro/` | 생성(TMP 기본 리소스) |
| `Assets/_Project/ThirdParty/NotoSansKR/` | 생성(원본 폰트, 라이선스, 폰트 에셋) |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(HUD, 참조 연결) |

`HexWorld`, `HexMapView`, `MapPointerInput`, `MapCameraRig`는 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant Input as MapPointerInput
    participant Boot as MapBootstrap
    participant Eco as NationEconomy
    participant World as HexWorld
    participant Hud as EconomyHudView
    Boot->>World: 생성 또는 복원
    Boot->>Eco: 생성
    Boot->>Hud: Bind
    Hud->>Eco: 인구 조회·구독
    Input->>Boot: 타일 클릭됨
    Boot->>Eco: 클릭 처리 요청
    Eco->>World: 소유 여부 조회
    alt 소유 타일
        Eco-->>Hud: 인구 바뀜
    else 소유 타일이 아님
        Boot->>World: 임시 획득 요청
    end
```

흐름은 세 구간이며 4장의 단계와 하나씩 대응한다.

1. **경제 생성** — 시작 담당이 지도 도메인을 만든 직후 경제 수치와 지도로 경제를 만든다. 저장 데이터가 거부되면 여기까지 오지 않으므로 경제가 없다(EC-007).
2. **HUD 연결** — 기존 지도·카메라 초기화 뒤 HUD를 경제에 연결한다. HUD는 현재 인구를 조회해 표시하고 변경을 구독한다. 지도가 시작되지 않으면 라벨만 보이고 값은 빈칸으로 남는다(사용자 결정).
3. **클릭 처리** — 경제가 먼저 소유 여부를 보고 인구를 늘린다. 소유 타일이 아닐 때만 임시 획득으로 넘긴다.

책임과 의존성:

- 클릭한 타일이 소유 타일인지는 경제만 판정한다. 시작 담당은 그 결과로 다음 동작을 고를 뿐 소유 여부를 다시 조회하지 않는다.
- 잘못된 경제 수치는 도메인이 예외로 거부하고, 시작 담당은 잡지 않는다. 기존 지도 기획 데이터와 같은 방식이다. 기본값으로 대신 시작하지 않는다(EC-006).
- 구독자가 이벤트 안에서 조회하면 이미 바뀐 인구를 본다(HexMap ADR-003).

## 4. 단계별 구현 가이드

### 4.1 경제 생성 (흐름 1)

#### `EconomyConfig` (신규, `Hexpanse.Domain.Economy`)

```csharp
public sealed class EconomyConfig
{
    public EconomyConfig(double populationPerClick);

    public double PopulationPerClick { get; }
}
```

`EconomyConfig` 생성자:

1. 클릭당 인구가 0보다 큰 유한한 수가 아니면 값을 담은 메시지로 인자 오류(`ArgumentException`)를 던진다. NaN도 걸러지도록 "허용 범위 안이 아니면 거부"하는 방향으로 비교한다.
2. 값을 보관한다.

#### `NationEconomy` (신규, `Hexpanse.Domain.Economy`)

```csharp
public sealed class NationEconomy
{
    private readonly HexWorld _world;
    private readonly EconomyConfig _config;

    public NationEconomy(HexWorld world, EconomyConfig config, double population = 0d, double money = 0d);

    public double Population { get; private set; }
    public double Money { get; }

    private static void ValidateStartAmount(double amount, string paramName);
}
```

`ValidateStartAmount`: 0 이상의 유한한 수가 아니면 값을 담은 메시지와 받은 매개변수 이름으로 인자 오류(`ArgumentException`)를 던진다. NaN도 걸러지게 비교한다.

`NationEconomy` 생성자:

1. 시작 인구를 검증한다(`ValidateStartAmount`).
2. 시작 돈을 검증한다(`ValidateStartAmount`).
3. 지도, 수치, 시작 인구, 시작 돈을 보관한다.

#### `MapBootstrap` 수정

`Hexpanse.Domain.Economy`를 추가로 쓴다. 직렬화 필드는 자원 규칙 목록 뒤, 개발용 저장 데이터 앞에 둔다.

```csharp
[SerializeField, Header("Economy")] private double _populationPerClick = 1d;

private NationEconomy _economy;

private EconomyConfig CreateEconomyConfig();
```

클릭당 인구에는 인스펙터 최솟값 제한을 두지 않는다. 거부는 도메인이 맡고, 인스펙터가 값을 몰래 고치면 EC-006이 가려진다.

`CreateEconomyConfig`: 씬 설정값으로 경제 수치를 만들어 돌려준다(`EconomyConfig` 생성자). 서버 연동 때 이 메서드만 바꾼다는 주석을 남긴다.

`Start` 수정: 도메인을 만들고 실패를 처리하는 기존 부분 바로 뒤, 지도 뷰를 연결하기 전에 다음을 추가한다.

1. 경제 수치를 만든다(`CreateEconomyConfig`).
2. 지도 도메인과 경제 수치로 새 경제를 만들어 보관한다(`NationEconomy` 생성자). 시작 인구와 돈은 기본값인 0이다.

### 4.2 HUD 연결 (흐름 2)

#### TMP와 폰트 준비 (Unity 에디터 작업)

1. `TMP_PackageResourceImporter.ImportResources`를 비대화형으로 불러 기본 리소스만 가져온다. 메뉴로 가져오면 확인 창이 떠서 자동으로 실행할 수 없다. 예제(Examples & Extras)는 가져오지 않는다.
2. `notofonts/noto-cjk` 저장소의 `Sans/SubsetOTF/KR/NotoSansKR-Bold.otf`와 `Sans/LICENSE`를 받아 `Assets/_Project/ThirdParty/NotoSansKR/`에 `NotoSansKR-Bold.otf`, `OFL.txt`로 둔다.
3. 같은 폴더에 폰트 에셋 `NotoSansKR-Bold SDF.asset`을 `TMP_FontAsset.CreateFontAsset`으로 만든다. 샘플링 크기 90, 여백 9, 렌더 모드 SDFAA, 아틀라스 1024×1024 한 장이고, 글자를 담을 수 있게 Dynamic으로 시작한다. 아틀라스 텍스처와 머티리얼은 폰트 에셋의 하위 에셋으로 저장한다.
4. 담을 글자는 `0123456789.abcdefghijklmnopqrstuvwxyzKMBT인구돈초당수입`과 공백이다. VS-002의 라벨과 VS-003의 단위까지 포함한다. `TryAddCharacters`로 담고 누락된 글자가 없는지 확인한다.
5. 아틀라스 채우기 방식을 Static으로 바꾸고, 아틀라스 텍스처를 읽기 불가로 바꾼 뒤 저장한다. 런타임의 원본 폰트 참조가 비워져 빌드에 원본 폰트가 들어가지 않는다.
6. `Hexpanse.Game.asmdef`의 참조에 `Unity.TextMeshPro`를 추가한다.

#### `NationEconomy` 수정

```csharp
/// <summary>인구가 바뀐 직후 새 인구를 알린다.</summary>
public event Action<double> PopulationChanged;
```

발행은 4.3에서 추가한다. 그때까지는 쓰지 않는 이벤트 경고가 날 수 있다.

#### `EconomyHudView` (신규, `Hexpanse.Game.Economy`)

```csharp
public sealed class EconomyHudView : MonoBehaviour
{
    [SerializeField] private TMP_Text _populationText;

    private NationEconomy _economy;

    private void ShowPopulation(double population);
    public void Bind(NationEconomy economy);
    private void OnDestroy();
}
```

`ShowPopulation`: 인구의 소수를 버린 정수를 언어 설정과 관계없는 형식으로 문자열로 만들어 인구 텍스트에 넣는다. 자릿수 구분 기호와 지수 표기는 쓰지 않는다. 1,000 이상의 단위 표기는 VS-003에서 바꾼다.

`Bind`:

1. 경제 참조를 보관한다.
2. 현재 인구를 조회해 표시한다(`ShowPopulation`).
3. "인구 바뀜"에 인구 표시를 연결한다(`ShowPopulation`).

`OnDestroy`: 연결된 경제가 있으면 "인구 바뀜" 구독을 해제한다. 저장 데이터가 거부되면 연결 없이 파괴될 수 있어 확인이 필요하다.

#### `MapBootstrap` 수정

`Hexpanse.Game.Economy`를 추가로 쓴다. 필드는 입력 컴포넌트 참조 뒤에 둔다.

```csharp
[SerializeField] private EconomyHudView _economyHud;
```

`Start` 수정: 카메라 한계를 설정한 뒤, "링 추가됨"을 구독하기 전에 HUD를 경제에 연결한다(`EconomyHudView.Bind`).

#### 씬 구성 (Unity 에디터 작업)

`SampleScene` 최상위에 다음을 만든다.

| 오브젝트 | 설정 |
| --- | --- |
| `Hud` | Canvas(Screen Space - Overlay), Canvas Scaler(Scale With Screen Size, 기준 1920×1080, Match 0.5), `EconomyHudView` |
| `Hud/PopulationLabel` | TextMeshProUGUI, 텍스트 `인구`, 왼쪽 위 기준 위치 (40, −30), 크기 (120, 70) |
| `Hud/PopulationValue` | TextMeshProUGUI, 텍스트 빈칸, 왼쪽 위 기준 위치 (170, −30), 크기 (300, 70) |

- 두 텍스트의 앵커와 피벗은 왼쪽 위 (0, 1)이다. 폰트 에셋은 `NotoSansKR-Bold SDF`, 글자 크기 48, 흰색, 왼쪽 가운데 정렬, 줄바꿈 없음이다.
- 두 텍스트의 Raycast Target을 끈다. `Hud`에 `GraphicRaycaster`를 붙이지 않는다. 버튼이 없으므로 `EventSystem`도 추가하지 않는다(EC-008).
- `EconomyHudView`의 인구 텍스트에 `PopulationValue`를, `MapBootstrap`의 HUD 참조에 `Hud`를 연결한다. 클릭당 인구가 1인지 확인하고 씬을 저장한다.

### 4.3 클릭 처리 (흐름 3)

#### `NationEconomy` 수정

```csharp
public bool TryClickTile(HexCoord coord);
```

`TryClickTile`:

1. 클릭한 타일이 소유 타일이 아니면 아무것도 바꾸지 않고 거짓을 돌려준다(FR-003).
2. 인구를 클릭당 인구만큼 늘린다.
3. 새 인구로 "인구 바뀜"을 알린다.
4. 참을 돌려준다.

#### `MapBootstrap` 수정

`OnTileClicked` (최종):

1. 경제에 클릭 처리를 맡긴다(`NationEconomy.TryClickTile`). 소유 타일로 처리됐으면 종료한다.
2. 소유 타일이 아니면 기존대로 지도 도메인에 획득을 요청한다.

경제를 먼저 처리해야 획득한 그 클릭으로 인구가 늘지 않는다는 주석을 남긴다(EC-001). 획득 요청이 HEX-3 교체 대상이라는 기존 주석은 유지한다. `OnDestroy`는 바꾸지 않는다.

#### 테스트 작성

지도는 `Hexpanse.Tests.EditMode.Map`의 `TestMapConfigs.Default()`로 만든 새 게임을 쓴다. `EconomyConfigTests`는 S-02를, `NationEconomyTests`는 S-03~S-07을 검증한다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp(`script_recompile`, `test_run`, `editor_playmode_start`/`stop`, `script_eval`, `console_clear`, `console_get`, `capture_game_view`), `dotnet format`.

- "좌표 클릭"은 `Docs/Designs/Map/HexMapViewDesign_VS003.md` 5장의 정의를 따른다.
- 테스트 실행 뒤에는 `SampleScene`이 다시 열린 것을 확인하고 Play를 시작한다.
- S-13과 S-14의 시험 값은 편집 모드에서 `script_eval`로 바꾸고 씬은 저장하지 않는다. 각 시나리오가 끝나면 Play를 멈추고 저장된 씬을 다시 열어 값을 되돌린다. 앞 시나리오의 값이 남으면 다른 오류가 먼저 난다.
- S-12의 임시 오브젝트는 Play 중에만 만든다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4.3까지 작성, 씬 저장 | 재컴파일, 새 스크립트가 `.csproj`에 들어간 뒤 형식 검사 | 컴파일 오류 0, 형식 위반 0 | `script_recompile`, `dotnet format Hexpanse.sln --verify-no-changes --severity warn --include Assets/_Project/01_Scripts/` |
| S-02 | 클릭당 인구 3 / 0, −1, NaN, 양의 무한대, 음의 무한대 | 경제 수치 생성 | 3은 그대로 보관된다. 나머지는 `ArgumentException`(AC-007, EC-006) | EditMode 테스트 |
| S-03 | 새 지도 | 시작값 없이, 그리고 인구 100·돈 50으로 경제 생성 | 각각 0과 0, 100과 50(AC-001) | EditMode 테스트 |
| S-04 | 새 지도 | 시작 인구와 시작 돈에 각각 −1, NaN, 양의 무한대를 넣어 생성 | 모두 `ArgumentException`(AC-008, EC-005) | EditMode 테스트 |
| S-05 | 클릭당 인구 1인 새 경제 | 수도를 10번 클릭 | 매번 참, 인구 10, 돈 0. 알림 10회이고 마지막 값이 10이며, 알림 안에서 조회한 인구가 받은 값과 같다(AC-002, FR-006) | EditMode 테스트 |
| S-06 | 클릭당 인구 1인 새 경제 | (1, 0) 클릭 → 지도에서 (1, 0) 획득 → (1, 0) 클릭 → 비인접 (3, 0) 클릭 | 거짓·인구 0 → 인구 0 유지 → 참·인구 1 → 거짓·인구 1. 알림은 1회. 경제의 클릭 처리만으로는 소유 타일 수가 바뀌지 않는다(AC-003, EC-001) | EditMode 테스트 |
| S-07 | 클릭당 인구 3인 새 경제 | 수도를 2번 클릭 | 인구 6(AC-007) | EditMode 테스트 |
| S-08 | S-01 통과 | EditMode 전체 실행 | 기존 테스트 103개와 새 테스트 전체 통과 | `test_run` |
| S-09 | 저장된 씬 | 콘솔을 비우고 Play 시작 | 인구 텍스트 `0`, 라벨 `인구`. 두 텍스트의 모든 글자가 지정한 폰트 에셋에 있다. 콘솔 오류와 경고 0건(AC-009) | `script_eval`, `console_get`, `capture_game_view` |
| S-10 | S-09 뒤 | 수도 좌표 클릭 10번 | 도메인 인구 10, HUD `10`(AC-002, AC-009) | `script_eval` |
| S-11 | S-10 뒤 | (1, 0) 클릭 → 다시 (1, 0) 클릭 → (3, 0) 클릭 | 획득되고 HUD `10` → HUD `11` → HUD `11`, 소유 타일 2개(AC-003, EC-001) | `script_eval` |
| S-12 | 새 Play, 수도가 화면 중앙에 있음, Game 뷰에 포커스가 있음 | 인구 값 텍스트를 화면 중앙으로 옮기고 임시 `EventSystem`, `InputSystemUIInputModule`, `GraphicRaycaster`를 추가한다. 가상 마우스를 중앙으로 옮긴 뒤 다음 프레임부터 누름과 뗌을 차례로 보낸다. 먼저 Raycast Target을 잠시 켜고, 다시 끈 뒤 한 번 더 한다 | 켰을 때는 UI 판정이 1건 이상이고 인구가 그대로다(차단 코드가 동작한다는 확인). 껐을 때는 UI 판정이 0건이고 인구가 1 늘어난다(AC-012, EC-008) | `script_eval`(`EventSystem.RaycastAll`, Input System 가상 마우스) |
| S-13 | 저장 반지름 5, 소유 (1, 0)·(2, 0) | 콘솔을 비우고 Play 시작 | 오류 로그 1건, 예외 0건. 경제 없음, HUD 값 빈칸, 입력 컴포넌트 꺼짐. Play를 끝낼 때도 추가 오류 없음(AC-011, EC-007) | `script_eval`, `console_get` |
| S-14 | 클릭당 인구 0 | 콘솔을 비우고 Play 시작 | `ArgumentException` 1건, 경제 없음, HUD 값 빈칸(EC-006) | `script_eval`, `console_get` |
| S-15 | 구현 완료 | 도메인과 HUD 코드 확인 | 인구 규칙이 `Hexpanse.Domain`에만 있고 HUD에는 표시 변환만 있다(AC-013) | 코드 검색 |
| S-16 | 폰트 에셋 저장 뒤 | 폰트 에셋과 폴더 조회 | 채우기 방식 Static, 4.2의 글자가 모두 들어 있음, 런타임 원본 폰트 참조 없음, `OFL.txt` 있음 | `script_eval`, 파일 목록 |

수동 확인 (사용자 결정에 따라 포함):

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| M-01 [수동 확인] | Play 중 | 수도를 여러 번 클릭하고, 이웃 타일을 획득한 뒤 다시 클릭한다 | 클릭할 때마다 인구가 오르고, 획득한 클릭에서는 오르지 않는다. 글자가 읽기 쉽다 | Game 뷰 관찰 |
| M-02 [수동 확인] | Play 중 | HUD 글자 위에서 드래그를 시작하고 휠을 굴린다 | 글자가 없는 곳과 똑같이 지도가 움직이고 확대·축소된다 | Game 뷰 관찰 |
