# 특수 지형 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 지도에 산과 강이 있다. 산 위의 광산과 채석장은 효과와 생산이 100%, 강 위의 농장과 어장은 50% 늘어난다.
- 산과 강은 확장과 건설을 막지 않는다. 다른 시설을 지어도 되고 보너스만 없다.
- 이웃 보너스와 지형 보너스는 곱하지 않고 더한다.
- 지형은 시드와 좌표로 정하므로 저장하지 않는다. 자원이 나오는 위치는 바뀌지 않아 이미 만든 계정의 지도에도 산과 강만 더해진다.
- 산이나 강에 마우스를 올리면 어떤 시설에 좋은지 보여 준다. 그 시설들의 건설 카드에서도 보여 준다.

| 수치 | 값 | 위치 |
|---|---|---|
| 지형 보너스(농장·어장 / 광산·채석장) | 0.5 / 1 | `facilities.terrain_bonus` |
| 산의 기준값 | 0.68 (지도의 약 17%) | `constants.terrain_mountain_threshold` |
| 강의 폭 | 0.06 (지도의 약 20%) | `constants.terrain_river_half_width` |

지금 수치와 시뮬레이션 결과는 [시설 확장 설계](../Materials/FacilityExpansionDesign.md)를 따른다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Map/TerrainConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TerrainConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Map/TerrainGenerator.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TerrainGenerator.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Map/TerrainKind.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TerrainKind.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MountainMesh.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MountainMesh.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/RiverMaterials.cs`](../../../Assets/_Project/01_Scripts/Game/Map/RiverMaterials.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/TerrainFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Map/TerrainFormat.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/TerrainMeshes.cs`](../../../Assets/_Project/01_Scripts/Game/Map/TerrainMeshes.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityConfig.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Map/MapConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/MapConfig.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Map/TileHash.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TileHash.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilitySettings.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilitySettings.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexPrismMesh.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexPrismMesh.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexTileView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexTileView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |

`HexTile` 프리팹에 산이나 강을 그리는 `Terrain` 자식을 두고, 머티리얼 `TerrainMountain`, `TerrainWater`를 추가한다. 셰이더는 `03_Art/Shaders/`에 있고 텍스처를 쓰지 않는다.

| 셰이더 | 그리는 것 | 바꾸는 곳 |
|---|---|---|
| `Hexpanse/Tile` | 풀밭과 흙 옆면, 타일 상태의 테두리와 옅은 색 | `TileDefault`, `TileExpandable`, `TileOwned`, `TilePlaceable`, `TileSameFacility` |
| `Hexpanse/Mountain` | 산의 바위, 눈, 기슭의 풀 | `TerrainMountain` |
| `Hexpanse/River` | 물길, 거품, 모래 둑 | `TerrainWater` |

노이즈와 조명은 `TerrainCommon.hlsl`, 그림자는 `TerrainShadowCaster.hlsl`을 함께 쓴다.

서버 저장소는 `facilities.terrain_bonus` 열과 `constants` 두 줄을 추가한다. **서버의 기획 데이터를 새 클라이언트보다 먼저 배포한다.** 지형의 두 상수를 바꾸면 이미 만든 지도의 지형이 달라지므로 심사가 시작된 뒤에는 바꾸지 않는다.

## 3. 실행 흐름

1. `HexWorld.GetTerrain`이 시드, 기획 데이터, 좌표로 지형을 구한다(`TerrainGenerator.GetTerrain`). 수도는 언제나 평지다.
2. 지형은 격자의 꼭짓점마다 해시로 정한 값을 부드럽게 이은 노이즈로 정한다. 강은 노이즈가 0.5에 가까운 띠라서 이어지고, 산은 기준값보다 높은 곳이라서 뭉친다. 자원과 다른 해시 솔트를 쓴다.
3. `NationFacilities`가 농장과 광산의 효과와 생산에 지형 보너스를 더한다. 배치 미리보기도 같은 계산을 쓴다.
4. 타일의 육각기둥은 윗면 모서리를 깎고, 변까지의 거리를 UV에 담는다(`HexPrismMesh`). 셰이더가 이 거리로 상태 테두리를 그린다. `HexMapView`가 타일을 만들 때 지형을 얹는다. 강은 타일 윗면을 덮는 메시에 이웃한 강의 방향을 담고, 같은 모양은 함께 쓴다(`TerrainMeshes.GetRiver`). 물길은 `Hexpanse/River` 셰이더가 그린다. 월드 좌표로 정한 만큼 위치를 옮겨 물길을 구불구불하게 만든다. 이웃한 타일이 같은 값을 쓰므로 변에서 어긋나지 않고, 타일 안쪽에서 더 크게 휜다. 이어진 방향에서 물가까지의 거리를 구해 모래 둑, 둑의 벽, 거품, 깊이에 따른 색을 칠하고, 물결은 월드 좌표를 써서 이웃 타일과 이어 흐르게 한다. 서로 이웃한 강 타일 셋의 중심을 이은 삼각형은 물로 채워, 강이 뭉친 곳은 호수가 된다. 물이 타일의 상태 테두리를 가리므로, 타일 머티리얼마다 같은 테두리를 그리는 강 머티리얼을 만들어 쓴다(`RiverMaterials.Get`).
5. 산의 메시는 `MountainMesh`가 세 가지 모양으로 만든다. 좌표로 모양을 골라 이웃한 산끼리는 모양이 다르다(`TerrainMeshes.GetMountain`). 산은 자원의 글자를 가리고 보너스도 없으므로 자원 타일에는 그리지 않는다. 강은 끊겨 보이지 않게 자원 타일에도 그린다.

## 4. 검증

- EditMode: 따로 구현한 Python 계산과 같은 지형, 산과 강의 비율, 수도는 평지, 자원 위치 유지, 지형에 맞는 시설만 보너스, 이웃 보너스와 더하기, 기획 데이터의 필수 값.
- Play 모드: 강이 구불구불하면서 이웃 타일과 이어지는지, 봉우리가 시설 아이콘을 가리지 않는지, 산 위 광산의 철 +2/초, 툴팁.
