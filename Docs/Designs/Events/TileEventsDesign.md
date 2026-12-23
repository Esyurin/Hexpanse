# 사건과 태풍 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 접속해 있는 동안 내 영토에 사건이 가끔 생긴다. 한 번에 하나만 일어나고, 클릭하지 않으면 잠시 뒤 사라진다.
- **보급**: 수도를 뺀 내 타일 하나에 상자가 나타난다. 클릭하면 타일에 맞는 것을 준다. 시설이 있으면 그 시설이 만드는 자원, 없으면 강은 밀, 산은 석재, 나머지는 돈이다. 놓쳐도 손해가 없다.
- **태풍**: 시설 몇 개를 멈춘다. 멈춘 시설은 아무 효과도 내지 않고, 클릭하면 바로 다시 일한다. 시간이 지나면 저절로 풀린다. 시설은 부서지지 않는다.
- **반란**: 수도를 뺀 내 타일 하나에 불길이 나타나고 그 타일이 붉은색으로 바뀐다. 클릭하면 바로 진압되고 원래 색으로 돌아온다. 진압하지 못하면 그 타일과 주변 6칸이 반란군의 영토가 되고, 그 타일들의 시설과 개발 단계도 잃는다. 주변 타일은 내 타일과 빈 타일을 가리지 않는다. 수도, 방어해서 고정한 내 타일, 다른 국가의 타일은 넘어가지 않고, 반란이 일어난 타일 자체가 고정돼 있으면 아무것도 넘어가지 않는다. 영토가 작을 때는 일어나지 않는다.
- **반란군의 영토**: 1분마다 이웃한 타일 하나를 무작위로 얻는다. 빈 타일과 내 타일을 모두 얻을 수 있고, 수도, 방어해서 고정한 내 타일, 다른 국가의 타일은 얻지 못한다. 크기에 상한은 없다.
- 반란군은 다른 국가처럼 영향력을 주고받으므로 영향도를 채워 되찾는다. 모두 되찾으면 반란군이 사라진다. 이름은 "반란군", 색은 붉은색이다.
- 보급의 양은 그 순간의 초당 수입이나 생산의 몇 초치다. 생산이 적은 초반에는 최소량을 준다.
- 화면 오른쪽 위에 무슨 일이 몇 초 남았는지 보여 주고, 누르면 그 타일로 카메라를 옮긴다.
- 사건은 저장하지 않는다. 다시 접속하면 처음부터 기다린다. 반란군의 타일은 `rebels`에 저장하고, 접속하지 않은 동안에는 넓어지지 않는다.

| 수치 | 값 | 위치 |
|---|---|---|
| 사건이 끝나고 다음 사건까지 | 60초 | `constants.event_interval_seconds` |
| 사건이 남아 있는 시간 | 30초 | `constants.event_duration_seconds` |
| 보급의 양 | 20초치, 최소 20 | `constants.event_reward_seconds`, `event_reward_minimum` |
| 태풍일 확률 | 35% | `constants.event_storm_chance` |
| 태풍이 멈추는 시설 | 최대 3개 | `constants.event_storm_facility_count` |
| 반란일 확률 | 15% | `constants.event_rebellion_chance` |
| 반란이 일어나는 내 타일 수 | 10타일부터 | `constants.event_rebellion_min_tiles` |
| 반란군이 타일 하나를 얻는 간격 | 60초 | `constants.rebel_expand_seconds` |

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Events/TileEventConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Events/TileEventConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Events/TileEventKind.cs`](../../../Assets/_Project/01_Scripts/Domain/Events/TileEventKind.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Events/TileEventReward.cs`](../../../Assets/_Project/01_Scripts/Domain/Events/TileEventReward.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Events/TileEvents.cs`](../../../Assets/_Project/01_Scripts/Domain/Events/TileEvents.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Events/TileEventFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Events/TileEventFormat.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Events/TileEventsView.cs`](../../../Assets/_Project/01_Scripts/Game/Events/TileEventsView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/PopulationClickView.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/PopulationClickView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexTileView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexTileView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapCameraRig.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapCameraRig.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/GameDesignData.cs`](../../../Assets/_Project/01_Scripts/Network/GameDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Events/RebellionConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Events/RebellionConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Rivals/RebelForces.cs`](../../../Assets/_Project/01_Scripts/Domain/Rivals/RebelForces.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TerritoryInfluence.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TerritoryInfluence.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Expansion/RivalNames.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/RivalNames.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Expansion/TerritoryInfluenceView.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/TerritoryInfluenceView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/TerritoryBorders.cs`](../../../Assets/_Project/01_Scripts/Game/Map/TerritoryBorders.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MinimapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MinimapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |

씬에 `TileEvents` 오브젝트(`TileEventsView`, 효과음)와 `Hud/TileEventNotice` 버튼을 두고, 타일 위 표시는 `TileEventMarker` 프리팹으로 만든다. 상자, 구름, 불 아이콘은 타일 아이콘 아틀라스에 넣는다.

서버 저장소는 `constants`에 위 수치를 추가한다. **서버의 기획 데이터를 새 클라이언트보다 먼저 배포한다.**

## 3. 실행 흐름

1. `TileEventsView`가 매 프레임 경제의 시간을 먼저 반영하고(`EconomyTicker.ApplyElapsed`) 사건의 시간을 흘린다(`TileEvents.Advance`). 순서를 지켜야 시설이 멈추기 전의 생산이 이전 효과로 계산된다.
2. 기다리는 시간이 끝나면 확률로 종류를 정한다. 태풍인데 시설이 없거나 반란인데 영토가 작으면 대신 보급이고, 수도뿐이면 다시 기다린다.
3. 태풍이면 고른 시설을 멈춘다(`NationFacilities.SetSuspended`). 멈춘 시설은 효과와 생산의 합에서 빠지지만, 이웃 농장에게 주는 보너스는 그대로다.
4. 타일을 클릭하면 배치 모드 다음, 개발보다 먼저 사건을 해결한다(`TileEvents.TryResolve`). 보급이면 받은 것을, 태풍이면 "복구"를, 반란이면 "진압"을 클릭한 자리에 띄운다. 해결한 클릭은 인구를 늘리지 않는다.
5. 타일을 모두 해결하거나 시간이 끝나면 멈춘 시설을 모두 풀고 다음 사건을 기다린다.
6. 반란의 시간이 끝나면 사건을 먼저 끝낸 뒤 그 타일을 알리고(`TileEvents.RebellionIgnored`), 반란군이 그 타일과 주변 6칸을 가져간다(`RebelForces.Rise`). 화면은 사건이 바뀔 때마다 반란이 일어난 타일의 색을 켜고 끈다(`HexMapView.ShowRebellion`).
7. `TerritoryInfluenceView`가 매 프레임 반란군의 시간을 흘린다(`RebelForces.Advance`). 간격마다 이웃한 타일 중 하나를 골라 얻는다. 첫 반란군은 온전한 간격을 기다린다.

반란군은 `HexWorld`에서 번호가 `HexWorld.Rebels`인 국가로 다룬다. 수도가 없어 `RivalCapitals`에는 없으므로 다른 국가의 성장과 저장에 섞이지 않는다.

프레임 시간에는 상한이 있어 브라우저 탭이 뒤에 있던 동안에는 사건이 흐르지 않는다.

## 4. 검증

- EditMode: 발생과 만료, 타일과 지형에 맞는 보상, 최소량, 시설마다 복구, 만료 때 전부 복구, 시설이 없을 때의 보급, 반란의 진압과 방치, 반란군의 확장과 얻지 못하는 타일, 영향력으로 되찾기, 반란군 저장, 잘못된 설정, 기획 데이터의 필수 값.
- Play 모드: 보급 상자와 태풍 구름, 멈춘 농장 두 개의 밀 생산 0과 복구 뒤 원래 값, 밀 +50(초당 2.5의 20초치), 툴팁과 안내 문구, 카메라 이동, 반란의 표시와 진압, 방치한 뒤의 반란군 영토와 미니맵.
