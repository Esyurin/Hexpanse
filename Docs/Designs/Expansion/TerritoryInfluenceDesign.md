# 영향력 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 점령한 타일마다 **영향력**이 있고, 점령되지 않은 타일마다 **영향도**가 있다.
- 점령되지 않은 타일은 이웃한 내 타일의 영향력을 더한 만큼 영향력을 받아 영향도가 오른다. 100%가 되면 저절로 내 타일이 된다.
- 유효 영향력이 1 늘 때마다 속도가 약 2.27배가 된다. 모든 타일의 영향력이 1이면 0%에서 100%까지 이웃 6칸이 모두 내 타일일 때 1분, 1칸뿐일 때 60분이 걸린다.

| 이웃한 내 타일 | 6 | 5 | 4 | 3 | 2 | 1 |
|---|---|---|---|---|---|---|
| 걸리는 시간 | 1분 | 약 2.3분 | 약 5.1분 | 약 11.7분 | 약 26.5분 | 60분 |

- 걸리는 시간 = `60초 × 2.268^(6 − 유효 영향력)`. 유효 영향력이 6을 넘어도 1분보다 빨라지지 않는다.
- 내 타일의 영향력 = `1 + 시설이 있으면 0.5 + 수도 레벨 보너스 + 특수 시설의 영향력`. 특수 시설은 [특수 시설 설계](../Facility/SpecialFacilityDesign.md)를 따른다. 수도 레벨 보너스는 2레벨부터 레벨마다 0.05이고 0.5까지만 더한다. 다른 국가의 타일은 1.2다. 보너스는 곱하지 않고 더한다.
- 빈 타일이 받는 내 영향력 = `이웃한 내 타일 수 × 1 + min(0.25 × 이웃한 내 타일이 받는 특수 시설의 영향력 합, 0.5)`. 시설과 수도 레벨의 영향력은 다른 국가와 빼앗고 막을 때만 쓴다. 보너스가 모두 쌓이면 이웃이 2칸뿐인 자리도 몇 분 만에 점령되고, 직접 넓힌 돌출부 사이가 메워져 영토가 육각형이 된다.
- 인구는 영향력에 넣지 않는다. 인구는 이미 직접 확장을 이끌어, 넣으면 앞선 국가가 더 빨리 앞서간다.
- 유효 영향력은 타일의 주인을 바꾸려는 쪽의 합에서 막는 쪽의 합을 뺀 값이다. 합은 이웃한 6칸만 센다.

| 타일 | 바꾸려는 쪽 | 막는 쪽 | 0 이하일 때 |
|---|---|---|---|
| 빈 타일 | 빈 타일이 받는 내 영향력 | 가장 강한 국가 하나의 합 | 영향도가 그대로 남는다 |
| 다른 국가의 타일 | 내 영향력의 합 | 그 국가의 합 + 그 타일 자신의 영향력 | 같은 공식의 속도로 되돌아간다 |
| 내 타일 | 가장 강한 국가 하나의 합 | 내 영향력의 합 + 그 타일 자신의 영향력 | 같은 공식의 속도로 되돌아간다 |

- 곧은 국경은 막는 쪽이 강해 무너지지 않고, 튀어나오거나 둘러싸인 타일만 주인이 바뀐다. 수도의 주인은 바뀌지 않는다.
- 빼앗긴 타일의 시설과 자원 개발은 환급 없이 사라진다.
- 인구로 넓히는 확장과 함께 일어난다. 인구 조건을 채우지 않아도 점령되고, 인구를 쓰지 않는다. 얻은 타일은 보유 타일 수에 들어가므로 다음 확장의 기준 인구는 올라간다.
- 접속해 있는 동안에만 오른다. 영향도는 저장하고, 다시 접속하면 이어서 오른다.
- 저절로 점령될 때 카메라는 움직이지 않는다.
- 다른 국가의 자리와 성장은 [다른 국가 설계](../Rivals/RivalNationsDesign.md)를 따른다.

| 수치 | 값 | 위치 |
|---|---|---|
| 받는 영향력이 6일 때 걸리는 시간 | 60초 | `constants.influence_claim_seconds` |
| 받는 영향력이 1 줄 때마다 늘어나는 배수 | 60의 5제곱근(약 2.268) | `constants.influence_growth_base` |
| 타일 하나의 영향력 | 1 | `constants.influence_per_tile` |
| 시설이 있는 타일에 더하는 영향력 | 0.5 | `constants.influence_facility_bonus` |
| 수도 레벨마다 더하는 영향력 | 0.05 | `constants.influence_capital_level_bonus` |
| 수도 레벨 보너스의 상한 | 0.5 | `constants.influence_capital_bonus_max` |
| 빈 타일에 쓰는 특수 시설의 영향력 비율 | 0.25 | `constants.influence_neutral_bonus_rate` |
| 빈 타일에 쓰는 특수 시설의 영향력 상한 | 0.5 | `constants.influence_neutral_bonus_max` |
| 막을 때 그 타일 자신의 영향력을 더하는 비율 | 1 | `constants.influence_defense_rate` |
| 다른 국가의 타일 하나의 영향력 | 1.2 | `constants.rival_influence_per_tile` |

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Expansion/InfluenceConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/InfluenceConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TileInfluence.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TileInfluence.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TerritoryInfluence.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TerritoryInfluence.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Expansion/InfluenceFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/InfluenceFormat.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Expansion/TerritoryInfluenceView.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/TerritoryInfluenceView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Expansion/MilestoneBanner.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/MilestoneBanner.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/GameDesignData.cs`](../../../Assets/_Project/01_Scripts/Network/GameDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |

씬에 `TerritoryInfluence` 오브젝트(`TerritoryInfluenceView`)를 두고 지도, 경제의 시간, 내 영토의 머티리얼을 연결한다.

서버 저장소는 `constants`에 위 수치를 추가한다. **서버의 기획 데이터를 새 클라이언트보다 먼저 배포한다.**

## 3. 실행 흐름

1. 복원할 때 `TerritoryInfluence`가 내 영토와 그 이웃의 유효 영향력을 계산하고, 저장된 영향도를 넣는다. 지금 겨루지 않는 타일이나 0과 1 사이가 아닌 값은 버린다. 영향도는 다시 차오르므로 저장 데이터 전체를 거부하지 않는다.
2. `TerritoryInfluenceView`가 매 프레임 경제의 시간을 먼저 반영하고(`EconomyTicker.ApplyElapsed`), 다른 국가(`RivalNations.Advance`)와 영향력(`TerritoryInfluence.Advance`)의 시간을 흘린다. 영토가 바뀌기 전의 수입이 이전 값으로 계산된다.
3. 모든 타일의 영향도를 바꾼 뒤 100%가 된 타일의 주인을 바꾼다. 빈 타일은 점령하고(`HexWorld.TryClaim`), 다른 국가의 타일은 빼앗고(`HexWorld.TryCapture`), 내 타일은 넘어간다(`HexWorld.TryLose`). 빼앗은 타일도 획득 알림이 오므로 색이 번지는 연출, 저장, 링 추가가 똑같이 일어난다.
4. 타일의 주인, 시설, 수도 레벨이 바뀌면 다음에 쓸 때 유효 영향력을 한 번만 다시 계산한다. 이미 쌓인 영향도는 그대로 두고 속도만 바뀐다.
5. 타일의 가운데부터 새 주인의 색을 채워 그린다. 채운 넓이의 비율이 영향도와 같고, 2%보다 작으면 점처럼 보여 그리지 않는다. 국가마다 한 번에 묶어 그리므로 타일 수가 늘어도 그리기 호출은 늘지 않는다.
6. 타일에 마우스를 올리면 주인이 있는 타일은 영향력을, 주인이 바뀔 수 있는 타일은 영향도와 남은 시간을 보여 준다. 다른 국가가 더 강하면 그 사실을 알린다.
7. 내 타일을 빼앗기면 미니맵 옆에 알림을 띄우고 바로 저장한다.

프레임 시간에는 상한이 있어 브라우저 탭이 뒤에 있던 동안에는 영향도가 오르지 않는다.

## 4. 저장

`influence`에 영향도가 0보다 큰 타일을 `{q, r, progress}`로 저장한다. 이 필드가 없는 이전 저장 데이터는 모든 영향도를 0으로 시작한다.

## 5. 검증

- 밸런스: `Tools/BalanceSimulation/balance_sim.py`에 타일의 자리와 영향력을 넣어 확인한다. 다른 국가가 두 곳일 때 시드 12개 평균으로 30분에 약 154타일이고, 그중 영향력으로 얻는 타일은 약 36개다. 보너스를 빈 타일에도 모두 쓰면 약 108개로 늘어난다.
- 모양: 영토의 바깥 둘레를 같은 넓이의 육각형과 비교한다. 1이면 육각형이다. 시드 12개의 중앙값이 보너스를 빈 타일에 모두 쓰면 1.23, 지금 식은 1.80이다. 강과 산의 점령 시간만 바꾸면 거의 달라지지 않는다. 점령 시간을 모두 4배로 늘려도 1.76이지만 이웃 6칸 1분, 1칸 60분의 기준이 깨진다.
- EditMode: 이웃 수마다 걸리는 시간, 시설과 수도의 보너스와 상한, 빈 타일에 쓰는 특수 시설의 비율과 상한, 빼앗기와 빼앗기기, 막은 뒤 되돌아가는 영향도, 바뀌지 않는 수도, 직접 넓힌 뒤 속도와 쌓인 영향도, 동시에 여러 타일 점령, 링 추가, 저장과 복원, 버리는 저장값, 잘못된 설정, 기획 데이터의 필수 값.
- Play 모드: 빈 타일과 물 위의 표시, 이웃 6칸인 타일의 자동 점령, 내 타일과 빈 타일의 설명, 점령 뒤 다음 확장 기준.
