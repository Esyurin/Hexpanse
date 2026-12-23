# TileIcons Design

Level 2

## 1. 기능 개요 및 요구사항

수도, 자원 타일, 시설 타일의 육각 표식과 이름 글자를 아이콘으로 바꾼다(HEX-11).

- 자원 아이콘은 소유하지 않은 타일에도 보인다. 소유한 자원 타일에는 개발 단계와 다음 비용을 글자로 계속 보여 주고, 개발할 수 있으면 노란색으로 쓴다.
- 아이콘은 화면에서 타일 윗면의 중앙에 보인다. 자원 타일은 아이콘 위에 단계, 아래에 비용을 쓴다. 마지막 단계에서도 단계 글자의 위치는 같다.
- 시설 이름은 타일 위에 쓰지 않는다. 구매 버튼과 배치 안내에는 그대로 쓴다.
- 아이콘은 Low Poly Icon Pack을 GUID로 참조한다. 패키지는 커밋하지 않는다.
- 제외: 상단 숫자와 버튼의 아이콘, 아이콘 연출.

| 대상 | 아이콘 | 대상 | 아이콘 |
| --- | --- | --- | --- |
| 수도 | `Icon_Crown_A_Fantasy_LP` | 농장 | `Icon_Farm_House_LP` |
| 나무 | `Icon_Wood_LP` | 신전 | `Icon_Statue_Head_Marble_LP` |
| 돌 | `Icon_Stone_LP` | 시장 | `Icon_Money_Bag_LP` |
| 금 | `Icon_Bars_Gold_LP` | 광산 | `Icon_Pickaxe_LP` |

나중에 추가한 시설 6종과 화면에 쓰는 아이콘은 [시설 확장 설계](../Materials/FacilityExpansionDesign.md)에 있다. 시설 아이콘은 `HexMapView`의 한 목록에 `FacilityKind` 순서로 담는다.

## 2. 변경 범위

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Game/Map/HexTileView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexTileView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Development/DevelopmentLabelsView.cs`](../../../Assets/_Project/01_Scripts/Game/Development/DevelopmentLabelsView.cs) | 수정 |
| `FacilityLabelsView.cs`, `Marker*.mat` 4개 | 삭제 |
| `HexTile.prefab`, `ResourceLabel.prefab`, `SampleScene.unity` | 수정 |
| `03_Art/Atlases/TileIconsMaster.spriteatlasv2`, `TileIcons.spriteatlasv2` | 생성 |

## 3. 실행 흐름

1. `MapBootstrap`이 카메라를 먼저 맞춘다. 아이콘은 만들 때 한 번만 카메라 각도에 맞추기 때문이다.
2. `HexMapView`가 타일을 만들며 수도, 시설, 자원 순서로 확인해 아이콘을 고른다. 셋은 한 타일에 함께 있을 수 없다.
3. 시설이 놓이면(`FacilityPlaced`) 그 타일의 아이콘만 다시 고른다. 새 링의 타일은 만들 때 정해진다.
4. 아이콘은 타일의 자식(`Icon`)이라 확장 연출로 타일이 튀어 오르면 함께 움직인다.

```csharp
// HexTileView
public void Initialize(HexCoord coord, Mesh mesh, Quaternion iconRotation);
public void SetIcon(Sprite icon); // null이면 숨긴다

// HexMapView
private void RefreshIcon(HexCoord coord);
private Sprite GetIcon(HexCoord coord);
```

아이콘은 카메라를 향해 서 있어 아래쪽이 타일에 묻힐 수 있다. 그래서 윗면 중심에서 카메라 쪽으로 0.42 띄운다(`Icon` 위치 0, 0.64, -0.24). 카메라가 직교 투영이라 화면 어디서나 중앙 그대로 보인다. 글자도 같은 위치에 두고 줄 간격으로 아이콘 자리를 비운다.

## 4. 빌드 용량

원본은 한 장에 1024×1024다. 패키지의 가져오기 설정은 커밋되지 않으므로 바꾸지 않고, 아틀라스로 줄인다.

- `TileIconsMaster`는 쓰는 아이콘만 담고 빌드에 넣지 않는다.
- `TileIcons`는 이것을 0.25배로 줄인 변형이고 빌드에 넣는다. DXT5, 밉맵 사용.
- 프로젝트의 Sprite Packer 모드는 `SpriteAtlasV2`다.
- 아이콘을 바꾸거나 더할 때는 `TileIconsMaster`의 목록도 함께 고친다.

## 5. 검증 시나리오

에디터에서 Play 모드 상태 조회와 화면 캡처로 확인한다.

| ID | 실행 조건과 행동 | 예상 결과 |
| --- | --- | --- |
| S-01 | 자원과 시설이 있는 영토로 시작한다 | 수도, 자원, 시설 타일에만 아이콘이 보이고 카메라와 각도가 같다 |
| S-02 | 시설 4종을 놓는다 | 놓은 타일에 각 시설의 아이콘이 바로 보인다 |
| S-03 | 시설이 저장된 데이터로 시작한다 | 저장된 시설의 아이콘이 보인다 |
| S-04 | 자원을 개발한다 | 단계와 비용이 바뀌고, 개발할 수 있을 때만 노란색이다. 마지막 단계에서는 비용이 없다 |
| S-05 | 타일을 0.3 띄운다 | 아이콘도 0.3 올라간다 |
| S-06 | 스프라이트가 쓰는 텍스처를 조회한다 | 모두 아틀라스에 묶여 있고 텍스처 너비가 512다 |
