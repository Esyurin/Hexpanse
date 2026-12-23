# 미니맵 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 화면 왼쪽 아래에 지도 전체를 작게 보여 준다. 내 영토, 다른 국가와 반란군의 영토, 수도, 빈 땅을 색으로 구분한다.
- 지금 화면에 보이는 범위를 네모로 표시한다.
- 누르거나 끌면 그 자리로 카메라를 옮긴다. 줌은 유지한다.
- 수도가 언제나 가운데에 있고, 링이 늘면 지도 전체가 들어오게 다시 맞춘다. 아직 지도에 없는 다른 국가의 땅은 보이지 않는다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Game/Map/MinimapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MinimapView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MinimapLayout.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MinimapLayout.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapCameraRig.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapCameraRig.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |

씬에 `Hud/Minimap`을 두고 `MapBootstrap`에 연결한다. 같은 자리에 있던 저장 실패 안내는 미니맵 오른쪽으로 옮긴다.

## 3. 실행 흐름

1. 시작할 때와 링이 늘 때 텍스처의 픽셀마다 어느 타일인지 구해 둔다(`MinimapLayout.ToCoord`).
2. 타일의 주인이 바뀌면 표시만 해 두고, 그 프레임의 끝에 한 번 다시 칠한다. 여러 타일이 한꺼번에 바뀌어도 한 번만 칠한다.
3. 매 프레임 보이는 지면의 범위를 받아(`MapCameraRig.GetGroundView`) 네모를 옮긴다. 지도 밖으로 나간 부분은 틀에서 잘린다.
4. 누르거나 끌면 그 자리를 지면의 위치로 바꿔 카메라를 옮긴다(`MapCameraRig.FocusOn`). 옮기는 중에 목표가 바뀌면 속도를 이어 가 끌 때 멈칫하지 않는다.

지도를 한 번 더 그리는 카메라를 두지 않고 텍스처에 직접 칠한다. Web에서 그리는 양이 늘지 않고, 작은 크기에서도 색이 또렷하다.

## 4. 검증

- EditMode: 모든 타일이 틀 안에 들어오는지, 자리와 좌표를 서로 바꾼 결과, 방향.
- Play 모드: 영토의 색, 보이는 범위, 누른 자리로의 이동, 타일을 얻은 뒤와 링이 늘어난 뒤의 표시.
