# GuideUi Design

Level 2

## 1. 기능 개요 및 요구사항

처음 하는 사람이 무엇을 클릭하고 무엇을 지을지 알 수 있게 한다. 게임 규칙과 저장 데이터는 바꾸지 않는다.

- 영토가 수도뿐인 동안 수도 아래에 "내 영토를 클릭하면 인구가 늘어납니다"를 보여 준다. 첫 확장을 하면 사라진다.
- 클릭으로 인구가 늘 때마다 마우스 자리에 늘어난 양을 띄운다(`+1`). 개발, 확장, 배치 클릭에는 띄우지 않는다.
- 놓인 시설에 마우스를 올리면 이름, 지금 효과, 인접 보너스 조건을 보여 준다. 배치 모드에서는 미리보기가 있으므로 띄우지 않는다.
- 건설 버튼에 마우스를 올리면 이름, 기본 효과, 인접 보너스 조건, 다음 비용을 보여 주고, 같은 종류의 시설이 있는 타일을 금색으로 강조한다. 누를 수 없는 버튼에서도 같다.
- 제외: 자원 타일, 빈 타일, 상단 숫자의 툴팁.

## 2. 변경 범위

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/PopulationClickView.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/PopulationClickView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityTooltipFormatTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Facilities/FacilityTooltipFormatTests.cs) | 생성 |

`PopulationGain.prefab`, `PopulationGain.mat`, `TileSameFacility.mat`을 만들고 `SampleScene`의 `Hud`에 `PopulationClick`, `FacilityTooltip`을 둔다. 두 오브젝트는 설정 창보다 앞 순서라 창이 열리면 가려진다. `NotoSansKR-Bold SDF`에 새 문구의 글자를 추가한다. 툴팁 제목만 `NotoSerifKR-Bold SDF`를 쓴다.

## 3. 실행 흐름

효과, 비용, 기본 수치는 모두 도메인에 묻고 뷰는 글자로만 바꾼다. 그래서 서버 기획 데이터를 바꾸면 툴팁도 따라 바뀐다.

1. `MapBootstrap`은 클릭이 인구를 늘렸을 때만 늘어난 양을 띄운다(`PopulationClickView.ShowGain`). 같은 글자 오브젝트를 돌려 쓴다.
2. `FacilityTooltipView`는 매 프레임 마우스가 올라간 버튼을 먼저 찾고, 없으면 가리키는 시설을 찾는다. 보고 있는 동안에도 비용과 효과가 바뀌므로 매번 다시 묻는다.
3. 버튼 위에 있으면 그 종류를 지도에 강조한다(`HexMapView.HighlightFacilities`). 종류가 바뀔 때만 시설 타일의 색을 다시 정한다. 강조 중에 새로 놓인 시설도 강조한다.
4. 툴팁은 버튼 위나 타일 오른쪽에 놓는다. 오른쪽이 넘치면 왼쪽에 놓고, 항상 화면 안에 둔다.

안내 문구와 툴팁은 `Raycast Target`을 꺼서 지도 클릭과 버튼을 막지 않는다.

## 4. 검증 시나리오

툴팁 문구는 EditMode 테스트로, 나머지는 Play 모드에서 가상 마우스 입력과 상태 조회로 확인한다.

| ID | 실행 조건과 행동 | 예상 결과 |
| --- | --- | --- |
| S-01 | 새 게임에서 수도를 클릭하고, 첫 확장을 한다 | 안내가 보이고 `+1`이 뜬다. 확장 뒤 안내가 사라진다 |
| S-02 | 신전이 있을 때 수도를 클릭하고, 자원을 개발한다 | 수도에는 클릭당 인구가 뜨고, 개발에는 뜨지 않는다 |
| S-03 | 이웃한 농장에 마우스를 올린다 | "인구 +1.25/초"와 보너스 조건이 보인다 |
| S-04 | 농장 버튼에 마우스를 올렸다 뗀다 | 기본 효과와 비용이 보이고 농장 타일만 금색이다. 떼면 모두 꺼진다 |
| S-05 | 자동 배치를 켜고 농장 버튼을 누른다 | 새 농장도 금색이 되고 비용이 다음 값으로 바뀐다 |
| S-06 | 배치 모드에서 놓인 시설에 마우스를 올린다 | 툴팁이 뜨지 않는다 |
| S-07 | 화면 오른쪽 끝의 시설에 마우스를 올린다 | 툴팁이 타일 왼쪽에 보인다 |
