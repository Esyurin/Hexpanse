# 축제 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

남는 밀, 생선, 가죽으로 후반에 모자란 인구를 얻는 반복 소모처다.

- 수도 6레벨부터 자원을 써서 축제를 연다. 5분 동안 클릭과 시설로 얻는 인구가 50% 늘어난다. 돈 수입에는 곱하지 않는다.
- 끝나면 다시 열 수 있고, 열 때마다 비용이 1.5배가 된다. 열려 있는 동안에는 열 수 없다.
- 남은 시간은 접속해 있는 동안에만 줄어들고, 연 횟수와 함께 저장한다.
- 건설 목록의 축제 카드로 연다. 잠겨 있으면 필요한 레벨을, 열려 있으면 효과와 남은 시간을 보여 준다.

| 기획 데이터 (`constants`) | 값 |
|---|---|
| `festival_unlock_level` | 6 |
| `festival_duration_seconds` | 300 |
| `festival_population_bonus` | 0.5 |
| `festival_wheat_cost`, `festival_fish_cost`, `festival_leather_cost` | 1000, 600, 300 |
| `festival_cost_rate` | 1.5 |

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Festivals/NationFestival.cs`](../../../Assets/_Project/01_Scripts/Domain/Festivals/NationFestival.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Festivals/FestivalConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Festivals/FestivalConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Festivals/FestivalRecord.cs`](../../../Assets/_Project/01_Scripts/Domain/Festivals/FestivalRecord.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Economy/MaterialCosts.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/MaterialCosts.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Festivals/FestivalButton.cs`](../../../Assets/_Project/01_Scripts/Game/Festivals/FestivalButton.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Festivals/FestivalFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Festivals/FestivalFormat.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/GameDesignData.cs`](../../../Assets/_Project/01_Scripts/Network/GameDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/BuildCardView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/BuildCardView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |

씬의 건설 목록을 `행사`와 `시설` 카테고리로 나눈다. 카테고리마다 제목과 구분선(`EventSection`, `FacilitySection`)을 두고, 행사 아래에 `FestivalButton` 카드를 놓아 `MapBootstrap`과 `FacilityTooltipView`에 연결한다. 아이콘을 `TileIconsMaster` 아틀라스에, 글자 `축`을 Extra 폰트 두 개에 더한다. **서버의 기획 데이터를 새 클라이언트보다 먼저 배포한다.** 값이 없으면 게임을 시작하지 않는다.

## 3. 실행 흐름

연 횟수와 비용은 `NationFestival`이, 남은 시간과 인구 배율은 시간을 반영하는 `NationEconomy`가 소유한다.

1. 카드를 누르면 그때까지의 시간을 이전 배율로 반영하고(`EconomyTicker.ApplyElapsed`) 축제를 연다(`NationFestival.TryStart`).
2. 연 횟수를 늘리고, 인구 배율과 시간을 넘기고(`NationEconomy.BoostPopulation`), 자원을 쓴 뒤 알린다. `MapBootstrap`이 알림을 받아 바로 저장한다.
3. 시간을 반영할 때(`NationEconomy.Advance`) 축제가 그사이에 끝나면 끝나기 전과 뒤를 나눠 계산한다. 탭을 오래 떠났다 돌아와도 5분만큼만 더 얻는다.
4. 카드는 열려 있는 동안 매 프레임 남은 시간을 고치고, 끝나면 다음 비용을 보여 준다.

## 4. 저장

`festival`에 `count`와 `remaining_seconds`를 담는다. 한 번도 열지 않았으면 쓰지 않고, 없으면 열지 않은 상태로 읽는다. 0보다 작거나 유한하지 않은 값은 복원할 수 없는 데이터로 거부한다.

## 5. 수치 근거

`Tools/BalanceSimulation/balance_sim.py`로 시드 4개를 비교했다. 살 것을 먼저 사고 남은 자원으로 열 수 있을 때마다 연다고 본다.

| 첫 비용 (밀 / 생선 / 가죽) | 30분 타일 평균 | 첫 축제 | 30분까지 연 횟수 |
|---|---|---|---|
| 축제 없음 | 140 | - | - |
| 300 / 100 / 60 | 200 | 11~15분 | 4 |
| 1000 / 600 / 300 (선택) | 186 | 14~19분 | 3 |
| 2000 / 1200 / 600 | 180 | 16~22분 | 2 |

비용을 올려도 30분 결과는 조금만 달라지고 첫 축제만 늦어진다. 15분까지의 속도를 바꾸지 않으면서 30분 플레이 안에 여러 번 열 수 있는 값을 골랐다.

## 6. 검증

- EditMode: 자원 소모와 인구 증가, 중간에 끝날 때의 인구와 돈, 겹쳐 열기, 비용 증가, 자원 부족, 해금 레벨, 저장과 복원, 거부하는 기록, 잘못된 설정, 기획 데이터의 필수 값, 화면 글자.
- Play 모드: 카드와 설명, 연 뒤 줄어든 자원과 남은 시간.
