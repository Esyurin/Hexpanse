# 영토 표시 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

점령한 땅이 풀밭과 확장 가능 타일 사이에서 한눈에 드러나게 한다.

- 나라의 바깥을 향한 변에만 밝고 도톰한 국경선을 두른다. 같은 나라의 타일 사이에는 긋지 않아 영토가 한 덩어리로 보인다.
- 영토의 채움색을 진하게 하고, 타일마다 있는 안쪽 테두리는 가늘게 줄인다.
- 다른 국가와 반란군의 영토도 자기 색으로 같은 방식을 쓴다.
- 타일이 떠오르면 국경선도 함께 움직인다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Game/Map/TerritoryBorderMesh.cs`](../../../Assets/_Project/01_Scripts/Game/Map/TerritoryBorderMesh.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/TerritoryBorders.cs`](../../../Assets/_Project/01_Scripts/Game/Map/TerritoryBorders.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexTileView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexTileView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexPrismMesh.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexPrismMesh.cs) | 수정 |

셰이더 `TerritoryBorder.shader`와 머티리얼 `BorderOwned`, `BorderRivalRed`, `BorderRivalPurple`, `BorderRebel`을 만들어 `HexMapView`에 연결한다. 채움색과 안쪽 테두리는 `TileOwned`, `TileRivalRed`, `TileRivalPurple`, `TileRebel` 머티리얼의 값으로 정한다.

## 3. 실행 흐름

1. 타일을 만들 때와, 타일의 주인이 바뀌어 그 타일과 이웃 여섯을 다시 그릴 때 국경선을 고친다(`TerritoryBorders.Refresh`).
2. 이웃의 주인이 다른 방향을 비트로 모은다. 하나도 없으면 국경선을 없앤다.
3. 비트에 맞는 메시를 한 번만 만들어 함께 쓰고(`TerritoryBorderMesh.Create`), 나라에 맞는 머티리얼과 함께 타일에 얹는다(`HexTileView.SetBorder`).
4. 타일은 육각기둥과 같은 변환으로 국경선을 묶음에 넣는다(`HexTileView.AddTo`). 모양과 색이 같은 국경선은 `TileBatchRenderer`가 한 번에 그린다.

띠는 타일 사이의 틈 가운데부터 안쪽으로 놓인다. 꼭짓점에서 옆 변도 바깥이면 타일의 중심 쪽으로 꺾고, 같은 나라와 맞닿은 변이면 그 변을 따라가 이웃 타일의 띠와 이어진다. 멀리서도 색이 같도록 빛과 그림자를 받지 않는다.

## 4. 검증

- EditMode: 변의 수와 메시의 크기, 여섯 방향, 이웃한 타일의 띠가 이어지는지.
- Play 모드: 내 영토와 두 국가의 국경선, 산과 강 위의 표시, 타일을 얻은 뒤의 변화, 떠오른 타일.
