# 타일 호버 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 마우스를 올린 타일이 0.1초 동안 0.15만큼 떠오르고, 벗어나면 같은 빠르기로 내려온다.
- 산, 강, 아이콘, 자원의 단계 글자도 타일과 함께 움직인다.
- UI 위에 있거나 지도 밖이면 어떤 타일도 떠오르지 않는다. 배치 모드에서도 똑같이 동작한다.
- 확장할 때 튀어 오르는 연출과 겹치면 두 높이를 더한다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Game/Map/TileHoverView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/TileHoverView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/HexTileView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexTileView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Development/DevelopmentLabelsView.cs`](../../../Assets/_Project/01_Scripts/Game/Development/DevelopmentLabelsView.cs) | 수정 |

씬의 `Map` 오브젝트에 `TileHoverView`를 붙이고 `HexMapView`와 카메라의 `MapPointerInput`을 연결한다.

## 3. 실행 흐름

1. `TileHoverView`가 매 프레임 마우스가 가리키는 타일을 묻는다(`MapPointerInput.TryGetPointedTile`). 타일은 고정된 평면으로 고르므로 떠올라도 가리키는 타일이 달라지지 않는다.
2. 떠 있거나 내려오는 타일만 목록에 두고 높이를 조금씩 바꾼다(`HexTileView.HoverLift`). 다 내려온 타일은 목록에서 뺀다.
3. `HexTileView`는 연출의 높이와 호버의 높이를 더해 자리를 옮기고, 묶음을 다시 만들라고 알린다(`TileBatchRenderer.Invalidate`).

## 4. 검증

- Play 모드: 가리킨 타일만 0.15 떠오르고, 다른 타일로 옮기거나 지도 밖으로 나가면 0으로 돌아온다.
