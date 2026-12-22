# Facility Design — VS-005 놓기 전에 효과 미리 보기

Level 2

공유 구조는 개요 문서 `FacilityDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

배치 모드에서 놓을 수 있는 타일에 마우스를 올리면, 그 자리에 놓을 시설이 낼 효과를 인접 보너스까지 넣어 보여 준다.

- 요구사항: FR-010 / EC-013 / NFR-002
- 완료 조건: AC-011
- 정상 동작: 보이는 값은 실제로 놓은 뒤 그 시설의 효과와 같다. 마우스가 다른 타일로 가면 그 타일의 값으로 바뀐다.
- 제외: 이웃 시설과 나라 전체의 변화 표시

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (VS-004 구현 뒤의 코드):

- `NationFacilities`는 시설 하나의 효과를 `CalculateOutput`에서 계산하고, 놓인 시설의 합산도 이 메서드를 쓴다. 계산은 이웃만 보므로 아직 놓지 않은 자리에도 쓸 수 있다.
- `HexMapView.TryPickTile`이 광선에서 지도 안의 타일을 찾는다. `MapPointerInput`이 마우스 위치와 UI 위인지를 이미 판정한다.
- `EconomyNumberFormat.FormatRate`는 항상 소수 둘째 자리까지 쓰고, 1,000 이상이면 단위를 붙인다.
- 미리보기에 쓰는 글자는 모두 폰트 에셋에 있다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/EconomyNumberFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/EconomyNumberFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityOutputFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityOutputFormat.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapPointerInput.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapPointerInput.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityPreviewView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityPreviewView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/NationFacilitiesTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/NationFacilitiesTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityOutputFormatTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityOutputFormatTests.cs) | 생성 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정 |

## 3. 전체 실행 흐름 및 설계 구조

1. **자리별 효과** — 이미 있는 계산을 밖에서 조회할 수 있게 하고, 화면 표기로 바꾼다.
2. **가리키는 타일** — 입력 담당이 지금 마우스가 가리키는 타일을 알려 준다.
3. **미리보기** — 배치 모드, 가리키는 타일, 놓을 수 있는지를 매 프레임 확인해 글자를 보이거나 숨긴다.

미리보기는 알림을 모으지 않고 매 프레임 조회한다. 마우스와 카메라가 계속 움직여 바뀔 때를 알릴 곳이 여럿이기 때문이다. 글자는 시설이나 타일이 바뀔 때만 다시 만든다.

## 4. 단계별 구현 가이드

### 4.1 자리별 효과 (흐름 1)

#### `NationFacilities` 수정

```csharp
/// <summary>그 자리의 시설 하나가 내는 효과. 놓기 전에 물어도 놓은 뒤와 같다.</summary>
public double CalculateOutput(FacilityKind kind, HexCoord coord); // private에서 공개로 변경
```

처리는 바꾸지 않는다.

#### `EconomyNumberFormat` 수정

```csharp
/// <summary>소수점 두 자리까지 쓰고 뒤의 0을 뺀 표기.</summary>
public static string FormatRateTrimmed(double value);
```

`FormatRateTrimmed`: 비율 표기로 바꾼다(`FormatRate`). 단위가 붙었으면 그대로 돌려준다. 아니면 소수점 뒤의 0과, 남은 소수점을 뺀다.

#### `FacilityOutputFormat` 생성

```csharp
namespace Hexpanse.Game.Facilities
{
    /// <summary>시설 하나의 효과 표기.</summary>
    public static class FacilityOutputFormat
    {
        public static string Format(FacilityKind kind, double output);
    }
}
```

`Format`: 종류에 따라 `인구 +n/초`, `클릭 +n`, `수입 +n%`, `자원 +n/초`를 만든다. 시장의 비율은 100을 곱한다. 수는 뒤의 0을 뺀 표기를 쓴다(`EconomyNumberFormat.FormatRateTrimmed`).

### 4.2 가리키는 타일 (흐름 2)

#### `MapPointerInput` 수정

```csharp
/// <summary>마우스가 가리키는 타일을 찾는다. 지도 밖이거나 UI 위면 false. Update에서만 부른다.</summary>
public bool TryGetPointedTile(out HexCoord coord);
```

`TryGetPointedTile`: 마우스가 없거나 UI 위면 거짓을 돌려준다. 아니면 마우스 위치의 광선으로 지도 안의 타일을 찾는다.

### 4.3 미리보기 (흐름 3)

#### `FacilityPreviewView` 생성

```csharp
namespace Hexpanse.Game.Facilities
{
    /// <summary>배치 모드에서 마우스가 가리키는 자리의 효과를 보여 준다.</summary>
    public sealed class FacilityPreviewView : MonoBehaviour
    {
        [SerializeField] private MapPointerInput _pointerInput;
        [SerializeField] private TMP_Text _text;

        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private (FacilityKind Kind, HexCoord Coord)? _shownPreview; // 숨긴 동안 null

        public void Bind(NationFacilities facilities, FacilityPlacement placement);

        private void Awake();
        private (FacilityKind Kind, HexCoord Coord)? FindPreview();
        private void Update();
    }
}
```

`Awake`: 글자를 숨긴다.

`FindPreview`: 배치 모드이고, 마우스가 타일을 가리키고(`MapPointerInput.TryGetPointedTile`), 그 타일에 놓을 수 있으면(`NationFacilities.CanPlaceAt`) 시설과 좌표를 돌려준다. 하나라도 아니면 없음을 돌려준다.

`Update`:

1. 아직 연결되지 않았으면 끝낸다. 저장 데이터가 거부되면 연결 없이 남는다.
2. 보여 줄 시설과 좌표를 찾는다(`FindPreview`). 지금 보이는 것과 같으면 끝낸다.
3. 없으면 글자를 숨긴다.
4. 있으면 그 자리의 효과를 계산해(`NationFacilities.CalculateOutput`) 표기로 바꾸고(`FacilityOutputFormat.Format`) 보여 준다.

배치 모드 동안에는 이웃 시설과 개발 단계가 바뀌지 않으므로, 시설과 좌표가 같으면 값도 같다. 모드가 끝나면 숨기면서 기억한 값을 지운다.

#### `MapBootstrap` 수정

```csharp
[SerializeField] private FacilityPreviewView _facilityPreview;
```

게임을 시작할 때 시설과 배치 진행을 넘겨 연결한다.

**Unity 에디터 작업:** `Hud`에 `FacilityPreview`(0, 262, 600×56, 구매 버튼과 같은 앵커)를 만들고 그 자식으로 `Text`를 둔다. 가운데 정렬이고 입력을 막지 않는다. 컴포넌트에 `MapPointerInput`과 글자를, `MapBootstrap`에 이 컴포넌트를 연결한다.

## 5. 검증 기준 및 테스트 시나리오

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 실행 | 오류 0, 형식 위반 0, 모두 통과 | 컴파일 상태, `dotnet format`, `test run` |
| S-02 | 네 종류 각각, 보너스가 있는 자리 | 놓기 전에 효과를 조회하고 그 자리에 놓기 | 조회한 값이 놓은 뒤의 값과 같다. 조회만으로는 상태가 바뀌지 않는다(AC-011) | EditMode 테스트 |
| S-03 | 표기 | 농장 1.25와 1, 신전 2, 시장 0.3과 0.25, 광산 1.5와 0, 광산 1,234 | `인구 +1.25/초`, `인구 +1/초`, `클릭 +2`, `수입 +30%`, `수입 +25%`, `자원 +1.5/초`, `자원 +0/초`, `자원 +1.2K/초` | EditMode 테스트 |
| S-04 | Play 모드, 농장이 1개 있고 농장의 배치 모드 | 마우스를 농장 옆의 빈 타일, 떨어진 빈 타일, 수도, 소유하지 않은 타일, 지도 밖, 버튼 위로 차례로 옮김 | 앞의 둘에서 `인구 +1.25/초`, `인구 +1/초`가 보이고 나머지에서는 보이지 않는다(EC-013) | 가상 마우스, C# 실행, 화면 캡처 |
| S-05 | S-04에 이어 빈 타일을 가리킴 | 취소 → 배치 모드가 아닌 상태로 같은 타일을 가리킴 | 보이지 않는다 | C# 실행 |
| S-06 | Play 모드 | 가상 마우스로 타일 클릭, 드래그 | 클릭하면 놓이고, 드래그는 카메라만 옮기며 놓지 않는다 | 가상 마우스, C# 실행 |
