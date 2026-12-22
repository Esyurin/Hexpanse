# ResourceDevelopment Design — VS-003 개발 단계와 비용을 지도에서 보기

Level 2

공유 구조는 개요 문서 `ResourceDevelopmentDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

소유한 자원 타일 위에 이름, 단계, 다음 비용을 보이고, 지금 개발할 수 있으면 글자색을 바꾼다.

- 요구사항: FR-010, FR-011 / NFR-002
- 완료 조건: AC-011, AC-012
- 정상 동작: 시작할 때, 타일을 얻을 때, 개발할 때, 돈이 바뀔 때 표시가 도메인의 상태와 같아진다.
- 제외: 아이콘과 말풍선(HEX-11), 연출(HEX-12), 줌에 따른 글자 크기 조절

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- `ResourceDevelopment`는 다음 단계를 찾는 조회를 내부에만 갖고 있다. 최고 단계와 개발 가능 여부를 묻는 방법이 없다.
- 돈은 수입이 있으면 매 프레임 바뀌고 그때마다 알림이 온다.
- 개발할 때의 알림 순서는 돈 → 초당 수입 → 개발이다. 돈 알림이 올 때는 아직 이전 단계다.
- 타일 윗면은 높이 0.3이고 등급 표식은 그보다 조금 높다. 카메라 각도는 고정이고 클릭은 광선과 평면으로 판정하므로, 콜라이더와 캔버스가 없는 오브젝트는 입력을 막지 않는다.
- 정적 폰트에 `나`, `돌`, `금`이 없다. `무`와 숫자, `/`, 단위 글자는 있다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Development/ResourceDevelopment.cs`](../../../Assets/_Project/01_Scripts/Domain/Development/ResourceDevelopment.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Development/DevelopmentLabelsView.cs`](../../../Assets/_Project/01_Scripts/Game/Development/DevelopmentLabelsView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Development/ResourceDevelopmentTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Development/ResourceDevelopmentTests.cs) | 수정 |
| `Assets/_Project/ThirdParty/NotoSansKR/NotoSansKR-Bold SDF.asset` | 수정(글자 3개 추가) |
| `Assets/_Project/02_Prefabs/Map/ResourceLabel.prefab` | 생성 |
| `Assets/_Project/03_Art/Materials/Map/ResourceLabel.mat` | 생성 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정 |

## 3. 전체 실행 흐름 및 설계 구조

1. **조회** — 화면이 규칙을 계산하지 않도록 도메인이 최고 단계, 다음 단계, 개발 가능 여부를 알려 준다.
2. **표시** — 시작할 때 소유한 자원 타일마다 글자를 만들고, 도메인 알림이 오면 다시 조회해 갱신한다.
3. **연결** — 시작 담당이 카메라를 맞춘 다음 표시를 연결한다.

- 개발 가능 여부와 실제 개발은 같은 판정을 쓴다. 표시가 가능하다고 하면 클릭도 성공한다.
- 표시 뷰는 타일 뷰와 별개다(ADR-002). 좌표별 글자 오브젝트만 소유한다.
- 돈이 바뀔 때는 색만 다시 정한다. TextMeshPro는 같은 색을 다시 넣으면 메시를 새로 만들지 않으므로 이전 상태를 따로 기억하지 않는다.

## 4. 단계별 구현 가이드

### 4.1 조회 (흐름 1)

#### `NationEconomy` 수정

```csharp
public bool CanSpend(double amount);
```

돈이 요청한 양 이상인지 돌려준다. `TrySpend`도 이 판정을 쓴다(`CanSpend`).

#### `ResourceDevelopment` 수정

```csharp
/// <summary>타일의 자원 등급이 가질 수 있는 최고 단계. 자원이 아니면 0이다.</summary>
public int GetMaxLevel(HexCoord coord);

// private에서 public으로 바꾼다. 처리는 그대로다.
public bool TryGetNextLevel(HexCoord coord, out ResourceLevel nextLevel);

/// <summary>지금 클릭하면 개발되는지 알린다.</summary>
public bool CanDevelop(HexCoord coord);
```

`CanDevelop`: 다음 단계가 있고(`TryGetNextLevel`) 그 비용을 쓸 수 있으면(`NationEconomy.CanSpend`) 참이다.

### 4.2 표시 (흐름 2)

#### `DevelopmentLabelsView` 생성

```csharp
namespace Hexpanse.Game.Development
{
    public sealed class DevelopmentLabelsView : MonoBehaviour
    {
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private TMP_Text _labelPrefab;
        [SerializeField] private Vector3 _labelOffset;
        [SerializeField] private Color _developableColor;
        [SerializeField] private Color _defaultColor;

        private readonly Dictionary<HexCoord, TMP_Text> _labelByCoord = new();
        private HexWorld _world;
        private NationEconomy _economy;
        private ResourceDevelopment _development;

        public void Bind(HexWorld world, NationEconomy economy, ResourceDevelopment development);
        private static string GetResourceName(ResourceTier tier);
        private void RefreshColor(HexCoord coord);
        private void RefreshLabel(HexCoord coord);
        private void TryCreateLabel(HexCoord coord);
        private void OnMoneyChanged(double money);
        private void OnDestroy();
    }
}
```

`GetResourceName`: 1등급은 나무, 2등급은 돌, 3등급은 금이다. 글자를 바꾸면 폰트에도 추가해야 한다는 주석을 둔다.

`RefreshColor`: 도메인이 알려 준 개발 가능 여부(`ResourceDevelopment.CanDevelop`)에 따라 글자색을 정한다.

`RefreshLabel`:

1. 이름(`GetResourceName`)과 현재 단계, 최고 단계(`ResourceDevelopment.GetLevel`, `ResourceDevelopment.GetMaxLevel`)로 첫 줄을 만든다.
2. 다음 단계가 있으면(`ResourceDevelopment.TryGetNextLevel`) 정수로 올린 비용을 둘째 줄에 붙인다.
3. 글자를 바꾸고 색을 갱신한다(`RefreshColor`).

`TryCreateLabel`: 자원 타일이 아니면 끝낸다. 자원이면 타일 위치에서 정한 만큼 띄운 곳에 카메라와 같은 각도로 글자 오브젝트를 만들어 보관하고 내용을 채운다(`RefreshLabel`).

`OnMoneyChanged`: 모든 글자의 색을 갱신한다(`RefreshColor`).

`Bind`: 도메인을 보관하고 소유한 타일마다 글자를 만든 다음(`TryCreateLabel`), 타일 획득은 `TryCreateLabel`, 개발은 `RefreshLabel`, 돈 바뀜은 `OnMoneyChanged`에 연결한다. `OnDestroy`에서 해제한다. 저장 데이터가 거부되면 연결 없이 파괴될 수 있으므로 기존 뷰처럼 연결되었을 때만 해제한다.

**Unity 에디터 작업:**

- 정적 폰트에 `나`, `돌`, `금`을 추가한다(Economy ADR-003의 절차).
- `ResourceLabel` 머티리얼: 폰트 머티리얼을 복사해 어두운 언더레이를 켠다. 파란 소유 타일과 노란 금 표식 위에서도 읽히게 한다. 외곽선은 작은 글자에서 글자색과 섞여 사라지므로 쓰지 않는다.
- `ResourceLabel` 프리팹: 3D TextMeshPro, 위 폰트와 머티리얼, 가운데 정렬, 줄바꿈 없음, 그림자 없음. 콜라이더는 없다.

### 4.3 연결 (흐름 3)

#### `MapBootstrap` 수정

```csharp
[SerializeField] private DevelopmentLabelsView _developmentLabels;
```

`BeginGame`: 카메라 위치를 정한 뒤 다른 화면 연결과 함께 표시를 연결한다(`DevelopmentLabelsView.Bind`). 표시가 카메라의 각도를 읽으므로 카메라가 먼저다.

**Unity 에디터 작업:** `SampleScene`의 원점에 `DevelopmentLabels` 오브젝트를 만들어 지도 뷰, 카메라, 프리팹을 연결하고 시작 담당에 넣는다.

## 5. 검증 기준 및 테스트 시나리오

"클릭"은 가상 마우스로 화면의 타일 위치를 누르는 것이다. 표시한 경우를 빼면 로그인을 생략한다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4장까지 작성, 씬 저장 | 재컴파일, 형식 검사, EditMode 전체 실행 | 오류 0, 형식 위반 0, 모두 통과 | 컴파일 상태, `dotnet format --verify-no-changes`, `test_run` |
| S-02 | 돈이 비용보다 조금 적음 / 같음, 최고 단계, 소유하지 않은 자원, 빈 땅 | 개발 가능 여부, 다음 단계, 최고 단계 조회 | 같을 때만 가능하다. 최고 단계면 다음 단계가 없다. 빈 땅의 최고 단계는 0이다. 가능 여부가 이어지는 개발의 결과와 같다 | EditMode 테스트 |
| S-03 | 폰트 갱신 | 글자 검사 | 189자, 누락 0, 정적, 1024×2048이다. 기존 글자가 모두 있다 | C# 실행 |
| S-04 | 나무를 소유, 나무 1단계, 돈 0 | Play 시작 | 표시가 1개이고 `나무 1/3` / `320`, 기본 색이다. 소유하지 않은 자원에는 없다(AC-011) | C# 실행, 화면 캡처 |
| S-05 | S-04에 이어서 | 돈이 320을 넘게 한 뒤 개발하고, 1280을 넘게 한 뒤 다시 개발 | 넘으면 개발 가능 색으로 바뀌고, 개발하면 `나무 2/3` / `1.2K`에 기본 색으로 돌아온다. 마지막은 `나무 3/3` 한 줄이다(AC-011) | C# 실행 |
| S-06 | 새 게임, 인구 20 | 나무 타일을 클릭해 획득 | 획득한 순간 `나무 0/3` / `80` 표시가 생긴다. 빈 땅을 얻으면 생기지 않는다(AC-011) | C# 실행 |
| S-07 | 나무 소유, 돈 200 | 글자 위를 가상 마우스로 클릭, 드래그, 휠 | 클릭으로 그 타일이 1단계가 되고, 드래그와 휠로 카메라가 움직인다(AC-012) | C# 실행 |
| S-08 | 나무, 돌, 금을 소유. 하나는 최고 단계 | 기본 줌, 최대 줌 아웃 | 세 이름이 모두 보이고 글자가 타일에 가려지지 않는다. 개발 가능한 타일의 색이 구별된다 | 화면 캡처 |
| S-09 | 가짜 서버, 저장된 나무 2단계 | 로그인 | `나무 2/3`으로 표시된다 | C# 실행 |
| S-10 | 구현된 코드 | 화면 코드에서 비용 비교와 단계 판정 검색 | 없다(NFR-002) | 텍스트 검색 |
