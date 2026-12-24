# 시설 확장 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 시설을 10종, 자원을 8종으로 늘린다. 새 시설 6종은 새 자원을 하나씩 만든다.
- 시설마다 필요한 자원의 조합이 모두 다르다. 농장만 돈으로 짓는다.
- 자원은 더 나중에 해금되는 시설과 수도 업그레이드에 쓴다. 수도 업그레이드가 쓰는 자원은 [수도 업그레이드 설계](../Capital/CapitalUpgradeDesign.md)를 따른다.
- 이미 지은 시설과 모은 자원은 그대로다.
- 화면은 상단 한 줄, 왼쪽 자원 목록, 오른쪽 건설 카드로 나눠 가운데 지도를 넓게 쓴다.

| 시설 | 해금 | 돈 | 자원 | 만드는 자원 | 그 밖의 효과 | 보너스 | 아이콘 |
|---|---|---|---|---|---|---|---|
| 농장 | 1 | 100 | 없음 | 밀 | 인구 1/초 | 이웃 농장 +25%, 강 +50% | `Farm_House` |
| 벌목장 | 2 | 150 | 밀 20 | 목재 | 없음 | 이웃 나무 +25% | `Axe` |
| 신전 | 2 | 200 | 목재 30 | 없음 | 클릭 1 | 수도 옆 2배 | `Statue_Head_Marble` |
| 채석장 | 3 | 300 | 밀 30, 목재 30 | 석재 | 없음 | 산 +100% | `Hammer` |
| 시장 | 3 | 400 | 목재 40, 석재 20 | 없음 | 돈 수입 25% | 이웃한 개발된 자원 +5%p | `Money_Bag` |
| 광산 | 4 | 600 | 석재 60 | 철 | 이웃 자원 수입 50% | 산 +100% | `Pickaxe` |
| 어장 | 5 | 900 | 목재 60, 철 20 | 생선 | 인구 5/초 | 강 +50% | `Fishing_Pole` |
| 목장 | 6 | 1,800 | 밀 200, 생선 60 | 가죽 | 인구 3/초 | 이웃 농장 +25% | `Cow_Head` |
| 대장간 | 7 | 3,500 | 석재 200, 철 100 | 도구 | 돈 수입 5% | 이웃 광산 +25% | `Anvil` |
| 도서관 | 8 | 7,500 | 가죽 120, 도구 80 | 지식 | 인구 5/초 | 이웃 신전 +25% | `Book` |

자원을 만드는 시설은 하나가 1초에 1을 만든다. 비용은 같은 종류를 놓을 때마다 1.5배가 된다.

`Tools/BalanceSimulation/balance_sim.py`로 시드 1~8을 계산하면 1 / 5 / 15 / 30분의 타일이 평균 4 / 19 / 52 / 128이다(목표 4 / 15 / 60 / 125). 30분에 수도는 9~12레벨이고, 도서관은 19~29분에 처음 짓는다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Economy/MaterialAmount.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/MaterialAmount.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Capital/CapitalMaterialCost.cs`](../../../Assets/_Project/01_Scripts/Domain/Capital/CapitalMaterialCost.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityEffectKind.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityEffectKind.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/MaterialIds.cs`](../../../Assets/_Project/01_Scripts/Network/MaterialIds.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Economy/MaterialAmountSettings.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/MaterialAmountSettings.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Facilities/BuildCardView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/BuildCardView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Capital/CapitalConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Capital/CapitalConfig.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Capital/NationCapital.cs`](../../../Assets/_Project/01_Scripts/Domain/Capital/NationCapital.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Economy/FacilityEffects.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/FacilityEffects.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Economy/MaterialKind.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/MaterialKind.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationMaterials.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationMaterials.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Events/TileEvents.cs`](../../../Assets/_Project/01_Scripts/Domain/Events/TileEvents.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityConfig.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityKind.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityKind.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataLoader.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataLoader.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/FacilityIds.cs`](../../../Assets/_Project/01_Scripts/Network/FacilityIds.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Capital/CapitalTooltipFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Capital/CapitalTooltipFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Capital/CapitalUpgradeButton.cs`](../../../Assets/_Project/01_Scripts/Game/Capital/CapitalUpgradeButton.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/EconomyHudView.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/EconomyHudView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/MaterialFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/MaterialFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/MaterialHudView.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/MaterialHudView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityNames.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityNames.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityOutputFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityOutputFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilitySettings.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilitySettings.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/TerrainFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Map/TerrainFormat.cs) | 수정 |

`SampleScene`의 `Hud`와 `TileIconsMaster` 아틀라스, 두 Extra 폰트 에셋(1024×1024)도 바꾼다.

서버 저장소는 `facility_costs(facility_id, material, amount)` 테이블, `facilities` 6행, `constants` 3행을 추가한다. `GET /tables`는 `schema=2`를 보낸 요청에만 `facility_costs`와 시설 10종을 준다. 이전 빌드는 모르는 시설이 오면 시작하지 못하므로 `schema`가 없으면 처음의 4종만 준다. `facilities.wheat_cost`는 이전 빌드만 쓴다.

## 3. 실행 흐름

1. 기획 데이터를 읽을 때 `facility_costs`를 시설별로 묶어 `FacilityStats`를 만든다. 모르는 시설이나 자원이 있으면 전체를 거부한다.
2. `NationFacilities`가 효과를 종류별(`FacilityEffectKind`)로 합한다. 어장, 목장, 도서관의 인구에도 수도의 인구 배율을 곱하고, 만드는 자원에는 곱하지 않는다.
3. 신전, 시장, 광산의 효과는 전용 규칙으로 계산하고, 나머지는 `1 + 이웃 보너스 × 이웃 수 + 지형 보너스`를 효과와 생산에 함께 곱한다.
4. 시설을 놓거나 수도를 올릴 때 돈과 모든 자원이 충분한지 먼저 확인한 뒤 한꺼번에 쓴다. 하나라도 모자라면 아무것도 바꾸지 않는다.
5. 저장 데이터는 `wood`, `stone`, `fish`, `leather`, `tools`, `knowledge`를 더한다. 없으면 0이다.
6. 보급품은 그 지형에서 보너스를 받는 시설 중 먼저 해금되는 것의 자원을 준다. 강은 밀, 산은 석재다.

## 4. 화면 배치

| 자리 | 내용 |
|---|---|
| 상단 한 줄 | 인구, 돈과 초당 수입, 다음 확장, 설정 |
| 왼쪽 | 자원 8종의 아이콘, 이름, 보유량, 초당 생산. 가진 적 없는 자원은 흐리다 |
| 오른쪽 | 수도 업그레이드 카드를 맨 위에 고정하고, 구분선 아래에 시설 카드의 세로 스크롤 목록을 해금 순서로 둔다. 자동 배치는 목록 아래에 고정한다 |
| 상단 가운데 | 사건 알림, 그 아래 영토 달성 배너 |
| 하단 가운데 | 배치 안내 |
| 왼쪽 아래 | 미니맵, 그 오른쪽에 영토를 빼앗김 알림과 저장 실패 안내 |

여백은 보이는 테두리를 기준으로 화면 가장자리 32, 상단 줄과 그 아래 패널 사이 16이다. 오른쪽 열은 상단 줄, 스크롤바, 자동 배치의 끝선을 맞춘다. 패널 안의 글자와 아이콘은 테두리에서 16 이상 띄운다. 프레임, 레이아웃 그룹, 구분선의 기준은 [HUD 스타일 설계](../HudStyle/HudStyleDesign.md)를 따른다.

카드(`BuildCardView`)는 아이콘, 이름, 지은 개수, 돈, 자원 비용을 보여 준다. 모자란 비용만 빨갛게 쓰고, 잠긴 시설은 비용 대신 필요한 수도 레벨을 쓴다. 보유량은 계속 바뀌므로 모자란 비용이 달라졌을 때만 글자를 다시 만든다.

자원 아이콘은 밀 `Wheat`, 목재 `Wood`, 석재 `Stone`, 철 `Bars_Silver`, 생선 `Fish`, 가죽 `Leather`, 도구 `Tools_Steel`, 지식 `Paper_Old`이고, 인구는 `Prehistoric_Man_Head`, 돈은 `Coin_Crown_Gold`다.

## 5. 예외

- **막히는 비용:** 농장이 자원을 쓰거나 시설이 스스로 만드는 자원을 쓰면 첫 시설을 지을 수 없으므로 `FacilityStats`가 거부한다.
- **같은 조합:** 두 시설의 자원 조합이 같으면 양이 달라도 `FacilityConfig`가 거부한다.

## 6. 검증

- EditMode: 비용과 조합의 거부, 여러 자원의 동시 소비, 이웃·지형 보너스, 시설별 효과, 수도의 철과 지식, 기획 데이터의 필수 값, 저장과 복원, 이전 저장 데이터, 툴팁 문구.
- Play 모드: 시설 10종을 모두 놓고 타일 아이콘, 지은 개수, 자원 생산을 확인한다. 가짜 서버에 실제 기획 데이터를 넣고 이전 형식의 저장 데이터로 시작해 벌목장을 짓고 저장 내용을 확인한다.
