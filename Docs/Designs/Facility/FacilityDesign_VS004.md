# Facility Design — VS-004 자동 배치로 바로 놓기

Level 2

공유 구조는 개요 문서 `FacilityDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

자리를 고르지 않고 가장 좋은 빈 타일에 바로 놓는다. 배치 모드의 "자동 배치" 버튼으로 한 번 쓰거나, 설정을 켜 두고 구매할 때마다 쓴다.

- 요구사항: FR-011, FR-012, FR-014와 FR-015의 설정 부분 / EC-003 / NFR-004
- 완료 조건: AC-012, AC-014~016의 설정 부분
- 정상 동작: 놓을 수 있는 모든 타일이 같은 확률로 뽑힌다. 설정은 언제든 바꿀 수 있고 다음 구매부터 적용된다. 다시 접속해도 유지된다.
- 제외: 자동 확장 설정(HEX-8). `settings.auto_expand`는 계속 `false`로 쓴다.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (VS-003 구현 뒤의 코드):

- `FacilityPlacement`가 놓으려는 시설만 갖고, 구매 버튼은 배치 모드로 들어가는 `TryBegin`을 부른다.
- 타일 클릭은 배치 전에 `EconomyTicker.ApplyElapsed`를 거친다. 구매 버튼은 아직 배치를 하지 않으므로 거치지 않는다.
- 저장 형식의 `settings`는 고정값을 쓰기만 하고 읽을 때 무시한다. 서버의 새 계정과 이미 저장된 계정에는 모두 `settings.auto_place`가 있다.
- `PlayerDataSaver.MarkChanged`는 30초 저장에 담고, `RequestImmediateSave`는 바로 저장한다.
- 폰트 에셋에는 `자동 배치`의 글자가 이미 있다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityPlacement.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityPlacement.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilitySiteSelector.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilitySiteSelector.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityPlacementPanel.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityPlacementPanel.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/AutoPlaceToggle.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/AutoPlaceToggle.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityPlacementTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityPlacementTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilitySiteSelectorTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilitySiteSelectorTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs) | 수정 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정 |

## 3. 전체 실행 흐름 및 설계 구조

1. **자동 배치 규칙** — 구매하면 설정에 따라 배치 모드로 들어가거나 바로 놓는다. 배치 모드에서 자동으로 놓을 수도 있다.
2. **저장 형식** — 설정을 서버의 키로 쓰고 읽는다.
3. **화면과 연결** — 버튼과 토글이 규칙을 부르고, 설정이 바뀌면 다음 저장에 담는다.

자리는 `FacilitySiteSelector`가 점수로 고르고(4.1), 점수가 같은 자리가 여럿일 때 쓰는 뽑기는 "후보 수를 받아 몇 번째인지 돌려주는 함수"로 받는다(ADR-002). 배치 모드와 설정은 알림을 나눈다. 설정만 바뀌었을 때 지도를 다시 칠하지 않고, 모드만 바뀌었을 때 저장할 변화로 보지 않기 위해서다.

구매 버튼과 자동 배치 버튼도 배치할 수 있으므로, 규칙을 부르기 전에 지난 시간을 이전 효과로 반영한다. 순서는 타일 클릭과 같다.

## 4. 단계별 구현 가이드

### 4.1 자동 배치 규칙 (흐름 1)

#### `NationFacilities` 수정

```csharp
public IReadOnlyList<HexCoord> GetPlaceableTiles(); // 반환형을 번호로 고를 수 있는 목록으로 변경
```

```csharp
public double GetRate(FacilityKind kind, HexCoord coord); // 이웃과 지형의 보너스를 더한 자리의 배율
public double GetBonusToNeighbors(FacilityKind kind, HexCoord coord); // 이웃한 시설들이 더 얻는 배율의 합
```

#### `FacilitySiteSelector` 생성

파일: [`Assets/_Project/01_Scripts/Domain/Facilities/FacilitySiteSelector.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilitySiteSelector.cs)

```csharp
public FacilitySiteSelector(HexWorld world, ResourceDevelopment development, NationFacilities facilities);

/// <summary>그 시설을 놓기에 가장 좋은 타일. 똑같이 좋은 타일이 여럿이면 모두 돌려주고, 놓을 자리가 없으면 비어 있다.</summary>
public IReadOnlyList<HexCoord> GetBestTiles(FacilityKind kind);
```

`GetBestTiles`:

1. 놓을 수 있는 타일을 조회한다(`NationFacilities.GetPlaceableTiles`). 하나 이하면 그대로 돌려준다.
2. 타일마다 자리의 손해를 구한다. 다른 일반 시설의 배율이 후보 평균보다 그 자리에서 얼마나 높은지 보고, 가장 큰 값 하나만 쓴다.
3. 자동 옵션을 여는 시설이면 내 땅이 아닌 이웃이 가장 적은 타일을, 영향력 시설이면 영향력 범위 안의 국경 수가 가장 많은 타일만 남기고, 그중 손해가 가장 작은 타일을 돌려준다. 다른 국가나 반란군과 닿은 국경은 두 번 센다.
4. 일반 시설이면 받는 배율과 이웃에 주는 보너스(`NationFacilities.GetBonusToNeighbors`)를 더하고 손해에 가중치를 곱해 뺀 점수가 가장 높은 타일을 남긴다.
5. 남은 타일 중 지금 효과가 가장 큰 타일을 돌려준다(`NationFacilities.CalculateOutput`).

받는 배율은 이웃도 지형도 없는 자리를 1로 본 값이라 종류가 달라도 견줄 수 있다. 시장과 광산은 개발하지 않은 내 자원 타일도 첫 단계의 수입으로 센다. 광산의 수입은 후보 중 가장 큰 값을 1로 맞춰 철 생산 배율과 더한다.

#### `FacilityPlacement` 수정

```csharp
private readonly FacilitySiteSelector _siteSelector;
private readonly Func<int, int> _pickIndex; // 후보 수를 받아 0 이상 후보 수 미만의 번호를 돌려준다

public FacilityPlacement(NationFacilities facilities, FacilitySiteSelector siteSelector, Func<int, int> pickIndex, bool isAutoPlaceEnabled); // 매개변수 추가

/// <summary>자동 배치 설정이 바뀌었음을 알린다.</summary>
public event Action AutoPlaceChanged;

/// <summary>구매하면 배치 모드 없이 바로 좋은 자리에 놓는지 여부.</summary>
public bool IsAutoPlaceEnabled { get; private set; }

public bool TryPurchase(FacilityKind kind); // TryBegin을 대신한다
public bool TryPlaceAutomatically();
public void SetAutoPlaceEnabled(bool isEnabled);

private void PlaceAutomatically(FacilityKind kind);
```

`PlaceAutomatically`: 살 수 있음이 확인된 종류만 받는다.

1. 가장 좋은 자리를 조회하고(`FacilitySiteSelector.GetBestTiles`), 뽑기 함수에 그 수를 넘겨 하나를 고른다.
2. 그 타일에 놓는다(`NationFacilities.TryPlace`).
3. 배치 모드를 끝낸다(`SetSelectedKind`).

`TryPurchase`:

1. 지금 살 수 없는 종류면 아무것도 바꾸지 않고 거짓을 돌려준다(`NationFacilities.CanPurchase`).
2. 자동 배치 설정이 켜져 있으면 가장 좋은 자리에 놓는다(`PlaceAutomatically`). 다른 시설의 배치 모드였어도 끝난다.
3. 꺼져 있으면 그 종류의 배치 모드로 들어간다(`SetSelectedKind`).

`TryPlaceAutomatically`: 배치 모드가 아니거나 지금 살 수 없으면 거짓을 돌려준다(`NationFacilities.CanPurchase`). 아니면 고른 종류를 가장 좋은 자리에 놓는다(`PlaceAutomatically`).

`SetAutoPlaceEnabled`: 값이 같으면 아무 일도 하지 않는다. 다르면 바꾸고 설정 알림을 낸다. 배치 모드는 그대로 둔다.

### 4.2 저장 형식 (흐름 2)

#### `PlayerDataDtos` 수정

```csharp
// PlayerDataDto의 쓰기 전용 settings를 대신한다
[Preserve, JsonProperty("settings", Required = Required.Always)] public PlayerSettingsDto Settings { get; set; }

// PlayerSettingsDto
[Preserve, JsonProperty("auto_place", Required = Required.Always)] public bool AutoPlace { get; set; }
```

`auto_expand`는 지금처럼 `false`를 쓰기만 하고 읽을 때 무시한다.

#### `PlayerSaveData` 수정

```csharp
public PlayerSaveData(int seed, int radius, IReadOnlyList<HexCoord> ownedTiles, double population, double money, IReadOnlyList<DevelopedTile> developedTiles, IReadOnlyList<PlacedFacility> placedFacilities, bool isAutoPlaceEnabled); // 매개변수 추가

public bool IsAutoPlaceEnabled { get; }

public static PlayerSaveData Capture(HexWorld world, NationEconomy economy, ResourceDevelopment development, NationFacilities facilities, FacilityPlacement placement); // 매개변수 추가
```

`Capture`: 자동 배치 설정을 함께 담는다. 배치 모드는 담지 않는다.

#### `PlayerDataSerializer` 수정

`TryRead`와 `Write`가 설정을 함께 읽고 쓴다. 형식이 다르면 역직렬화 단계에서 이미 거부된다.

### 4.3 화면과 연결 (흐름 3)

#### `FacilityBuyButton` 수정

```csharp
private EconomyTicker _economyTicker;

public void Bind(HexWorld world, NationEconomy economy, NationFacilities facilities, FacilityPlacement placement, EconomyTicker economyTicker); // 매개변수 추가
```

`OnClicked`: 지난 시간을 이전 효과로 반영한 다음 구매한다(`FacilityPlacement.TryPurchase`).

#### `FacilityPlacementPanel` 수정

```csharp
[SerializeField] private Button _autoPlaceButton;
private EconomyTicker _economyTicker;

public void Bind(FacilityPlacement placement, EconomyTicker economyTicker); // 매개변수 추가
private void OnAutoPlaceClicked();
```

`OnAutoPlaceClicked`: 지난 시간을 이전 효과로 반영한 다음 가장 좋은 자리에 놓는다(`FacilityPlacement.TryPlaceAutomatically`).

`Bind`: 자동 배치 버튼의 클릭도 연결한다.

#### `AutoPlaceToggle` 생성

네 자동 옵션의 토글은 [특수 시설 설계](SpecialFacilityDesign.md)의 `AutomationToggle` 하나로 합쳤다. 아래는 처음 구현한 형태다.

```csharp
namespace Hexpanse.Game.Facilities
{
    /// <summary>자동 배치 설정을 보여 주고 바꾼다.</summary>
    [RequireComponent(typeof(Toggle))]
    public sealed class AutoPlaceToggle : MonoBehaviour
    {
        public void Bind(FacilityPlacement placement);
    }
}
```

`Bind`: 복원한 설정을 알림 없이 토글에 넣은 다음, 토글이 바뀌면 설정을 바꾸도록 연결한다(`FacilityPlacement.SetAutoPlaceEnabled`). 설정을 바꾸는 곳은 이 토글뿐이라 반대 방향의 알림은 받지 않는다.

#### `PlayerAutoSave` 수정

```csharp
private FacilityPlacement _placement;

public void Bind(HexWorld world, NationEconomy economy, ResourceDevelopment development, NationFacilities facilities, FacilityPlacement placement, PlayerDataSaver saver); // 매개변수 추가
private void OnSettingChanged();
```

`OnSettingChanged`: 저장할 변화가 생겼다고 알린다. 바로 저장하지는 않는다(FR-015).

`Bind`: 설정 알림을 연결하고, 파괴될 때 해제한다.

#### `MapBootstrap` 수정

```csharp
[SerializeField] private AutoPlaceToggle _autoPlaceToggle;
[SerializeField] private bool _savedAutoPlace;
```

저장 데이터를 복원할 때 배치 진행도 함께 만든다. Unity의 난수로 번호를 고르는 함수와 저장된 설정을 넘긴다. 게임을 시작할 때 토글을 연결하고, 버튼과 패널에는 시간 반영 컴포넌트를, 저장 규칙과 자동 저장에는 배치 진행을 넘긴다.

**Unity 에디터 작업:**

- `FacilityPlacementPanel/Content`: `SelectedText`를 (-250, 0)으로 옮기고, `AutoPlaceButton`(0, 0, 200×64, 라벨 `자동 배치`)을 추가하고, `CancelButton`을 (210, 0)으로 옮긴다. 패널의 `_autoPlaceButton`에 연결한다.
- `Hud/AutoPlaceToggle`: (620, 110), 220×64, 구매 버튼과 같은 앵커와 배경. 왼쪽에 흰 상자와 켜졌을 때만 보이는 안쪽 표시, 오른쪽에 라벨 `자동 배치`를 둔다. Navigation은 None이다. `MapBootstrap`에 연결한다.

## 5. 검증 기준 및 테스트 시나리오

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 실행 | 오류 0, 형식 위반 0, 모두 통과 | 컴파일 상태, `dotnet format`, `test run` |
| S-02 | 빈 타일 3개, 자원 1개, 돈 100, 농장의 배치 모드 | 뽑기가 0, 1, 2를 돌려주는 게임에서 각각 자동으로 놓기 | 세 자리의 점수가 같아 받은 후보 수는 3이고, 세 빈 타일이 한 번씩 뽑힌다. 수도와 자원에는 놓이지 않는다. 모드가 끝난다(AC-012) | EditMode 테스트 |
| S-03 | 설정 켜짐 | 구매 → 신전의 배치 모드 중 설정을 켜고 농장 구매 | 바로 배치되고 모드 알림이 없다. 배치 모드였으면 농장이 놓이고 모드가 끝난다 | EditMode 테스트 |
| S-04 | 설정 켜짐, 돈 부족 또는 빈 타일 없음 / 배치 모드가 아님 | 구매 / 자동으로 놓기 | 거짓이고 뽑기 호출 0회, 돈과 시설이 그대로다 | EditMode 테스트 |
| S-05 | 배치 모드 | 설정을 두 번 같은 값으로 켜기 | 설정 알림 1회, 모드 알림 0회, 모드 유지 | EditMode 테스트 |
| S-06 | 저장 형식 | 켜짐과 꺼짐을 쓰고 읽기 / `settings` 없음과 null, `auto_place` 없음, null, 문자열, 목록 | 값이 유지된다 / 모두 읽기 실패(AC-014, AC-015) | EditMode 테스트 |
| S-07 | Play 모드, 빈 타일 2개 | 농장 구매 → 자동 배치 버튼 → 토글 켜기 → 농장 구매 | 첫 배치 뒤 패널이 꺼진다. 다음 구매는 패널 없이 바로 놓이고, 그 뒤 모든 구매 버튼을 누를 수 없다(EC-003) | C# 실행, 화면 캡처 |
| S-08 | 가짜 서버 | 저장이 끝난 직후 토글만 켜기 → 3초 대기 → 모두 32초 대기 → 다시 불러오기 | 3초까지 `POST /player` 0회, 30초 저장에 `auto_place: true`가 담긴다. 다시 시작하면 토글이 켜져 있다(AC-016) | C# 실행, 가짜 서버의 기록 |
| S-09 | 1920×1080 | 배치 모드의 화면 캡처 | 버튼과 토글이 서로, 로그아웃 버튼과 겹치지 않고 글자가 빠지지 않는다 | 화면 캡처 |
| S-10 | Web 빌드, 가짜 서버 | 시설을 놓고 설정을 켠 뒤 저장하고 새로 고침 | 시설과 설정이 그대로다(NFR-004) | 브라우저 자동 조작, 가짜 서버의 기록 |
