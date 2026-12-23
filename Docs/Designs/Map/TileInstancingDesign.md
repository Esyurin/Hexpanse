# 타일 인스턴싱 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 타일의 육각기둥과 산, 강을 메시와 머티리얼별로 묶어 GPU 인스턴싱으로 그린다. 보이는 모습은 바꾸지 않는다.
- 타일 오브젝트는 남긴다. 아이콘, 색이 번지는 연출, 타일의 자리가 여기에 있다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Game/Map/TileBatchRenderer.cs`](../../../Assets/_Project/01_Scripts/Game/Map/TileBatchRenderer.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexTileView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexTileView.cs) | 수정 |

`Map` 오브젝트에 `TileBatchRenderer`를 붙이고, `HexTile` 프리팹에서 육각기둥의 `MeshRenderer`와 `Terrain` 자식을 뺀다. 타일과 지형의 머티리얼 8개는 GPU Instancing을 켠다. 켜지 않으면 Web 빌드에서 셰이더 변형이 빠진다.

## 3. 실행 흐름

1. `HexMapView`가 타일을 만들 때 묶음에 등록한다(`TileBatchRenderer.Register`).
2. 타일의 색, 지형, 높이가 바뀌면 다시 묶어야 한다고 알린다(`TileBatchRenderer.Invalidate`).
3. 연출의 `LateUpdate`가 끝난 뒤 `TileBatchRenderer`가 바뀐 프레임에만 다시 묶고(`HexTileView.AddTo`), 묶음마다 한 번씩 그린다. 한 번에 1023개까지 그린다.
4. 색이 번지는 동안 번지는 쪽은 이전처럼 타일의 `MeshRenderer`가 그린다.

## 4. 프로파일러 비교

에디터 Play 모드, PC 품질, 1920×1080, 소유 타일 127개, 같은 시드. `ProfilerRecorder`로 6초 동안 잰 중앙값이다.

| 항목 | 반지름 10 전 | 반지름 10 후 | 반지름 20 전 | 반지름 20 후 |
|---|---|---|---|---|
| 그리기 호출 | 1942 | 354 | 2238 | 538 |
| 배치 | 1841 | 354 | 2085 | 536 |
| 그림자를 드리우는 물체 | 1315 | 140 | 1660 | 256 |
| 렌더러 컴포넌트 | 580 | 140 | 2090 | 414 |
| 삼각형 | 47K | 72K | 53K | 232K |
| 렌더 스레드 | 1.13ms | 1.27ms | 1.29ms | 1.35ms |
| 메인 스레드 | 2.26ms | 2.45ms | 2.58ms | 2.66ms |

- 그리기 호출은 반지름 10에서 82%, 20에서 76% 줄었다.
- PC 에디터의 CPU 시간은 줄지 않았다. 바꾸기 전에도 SRP Batcher가 셰이더 전환을 줄이고 있었고(SetPass 41 → 46), 지금 타일 수에서는 병목이 아니다.
- Web 빌드(헤드리스 Chrome, 지도 반지름 5, 소유 타일 24개)에서 센 프레임당 WebGL 그리기 호출은 이전 빌드 `18f288a`가 245회, 새 빌드 `205e062`가 95회다. 새 빌드에는 산, 강과 HUD가 더 있는데도 줄었다. 두 빌드 모두 60fps다.
- 묶음은 통째로 컬링하므로 화면 밖 타일도 그려 삼각형이 늘어난다.
- 앞뒤 화면은 시간에 따라 바뀌는 숫자를 빼고 같다.

## 5. 검증

- EditMode 전체 통과.
- Play 모드: 앞뒤 화면의 픽셀 비교, 확장 연출(떠오르기, 색 번짐), 배치 모드의 강조, 콘솔 오류 없음.
