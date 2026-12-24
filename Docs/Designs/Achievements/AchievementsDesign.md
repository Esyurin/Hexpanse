# Achievements Design

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

플레이하면서 채우는 업적 38종, 목표 159개를 둔다. 달성하면 화면 아래 가운데에 알림이 뜨고, 상단의 "업적" 버튼으로 창을 열어 진행도를 본다.

- 업적마다 목표가 여러 단계 있고, 작은 것부터 차례로 달성한다.
- 값은 최고값이거나 누적값이라 줄지 않는다. 타일을 빼앗기거나 시설을 팔아도 달성한 업적은 남는다.
- 보상은 없다. 성장 속도는 바뀌지 않는다.
- 업적이 없던 때의 저장 데이터도 그대로 이어진다. 그때 이미 채운 목표는 알림 없이 달성한 것으로 두고, 횟수를 세는 업적은 0부터 센다.
- "처음부터 시작"으로 진행을 지우면 업적도 지워진다.
- 목표는 서버 기획 데이터로 받는다. 서버에 목표가 없으면 업적 버튼을 숨기고 게임은 그대로 시작한다.

| 이름 | 키 | 재는 값 | 목표 |
|---|---|---|---|
| 넓은 영토 | `tiles` | 가졌던 가장 많은 타일 수 | 10, 25, 50, 100, 150, 200, 300, 500 |
| 지도의 끝 | `map_radius` | 지도 반지름 | 6, 8, 10, 12, 15, 20 |
| 정복 | `captured_tiles` | 다른 국가에게서 얻은 타일 누적 | 1, 5, 10, 25, 50 |
| 반란군 토벌 | `retaken_rebel_tiles` | 반란군에게서 얻은 타일 누적 | 1, 5, 10, 25 |
| 영토 방어 | `defenses` | 방어에 성공한 횟수 | 1, 3, 10, 25 |
| 부지런한 손 | `clicks` | 내 타일을 클릭한 횟수 | 10, 100, 500, 1,000, 2,500, 5,000, 10,000 |
| 늘어나는 인구 | `population` | 가장 많았던 인구 | 100, 1,000, 10,000, 100,000, 1,000,000, 10,000,000 |
| 번 돈 | `earned_money` | 번 돈 누적(쓴 돈은 빼지 않는다) | 1,000, 10,000, 100,000, 1,000,000, 10,000,000, 100,000,000 |
| 가득 찬 금고 | `held_money` | 가장 많이 가졌던 돈 | 1,000, 10,000, 100,000, 1,000,000, 10,000,000 |
| 높은 수입 | `income` | 가장 높았던 초당 수입 | 10, 100, 1,000, 10,000, 100,000 |
| 수도 발전 | `capital_level` | 수도 레벨 | 2, 4, 6, 8, 10, 12, 15, 20 |
| 건설 | `facilities` | 한때 가장 많았던 시설 수 | 1, 5, 10, 25, 50, 100 |
| 다양한 시설 | `facility_kinds` | 한때 가장 많았던 시설 종류 수 | 3, 5, 8, 10, 13, 18 |
| 특수 시설 | `special_facilities` | 한때 가장 많았던 특수 시설 종류 수 | 1, 2, 3, 5, 8 |
| 자원 개발 | `developed_tiles` | 한때 가장 많았던 개발한 자원 타일 수 | 1, 5, 10, 25, 50 |
| 최고 단계 개발 | `maxed_tiles` | 한때 가장 많았던 최고 단계 타일 수 | 1, 5, 10, 25, 50 |
| 축제 | `festivals` | 축제를 연 횟수 | 1, 3, 5, 10 |
| 보급 수령 | `supplies` | 보급을 받은 횟수 | 1, 10, 25, 50, 100 |
| 태풍 복구 | `storm_repairs` | 태풍으로 멈춘 시설을 고친 횟수 | 1, 10, 25, 50 |
| 반란 진압 | `rebellions` | 반란을 진압한 횟수 | 1, 3, 10, 25 |
| 시설 이름(10종) | `farm`, `lumberyard`, `temple`, `quarry`, `market`, `mine`, `fishery`, `ranch`, `smithy`, `library` | 한때 가장 많았던 그 시설의 수 | 1, 5, 10 |
| 자원 이름(8종) | `wheat`, `wood`, `stone`, `iron`, `fish`, `leather`, `tools`, `knowledge` | 가장 많이 가졌던 그 자원 | 100, 1,000, 10,000 |

## 2. 변경 범위

| 파일 | 내용 |
|---|---|
| [`AchievementKind.cs`](../../../Assets/_Project/01_Scripts/Domain/Achievements/AchievementKind.cs), [`AchievementRecord.cs`](../../../Assets/_Project/01_Scripts/Domain/Achievements/AchievementRecord.cs) | 업적의 종류(보이는 순서)와 저장 기록 |
| [`AchievementConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Achievements/AchievementConfig.cs) | 업적마다 점점 커지는 목표. 순서가 틀리면 거부한다 |
| [`NationAchievements.cs`](../../../Assets/_Project/01_Scripts/Domain/Achievements/NationAchievements.cs) | 도메인 이벤트를 듣고 값을 올리고, 목표를 넘으면 알린다 |
| [`NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | `TileClicked` 추가 |
| [`HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs) | `TileCaptured` 추가. 이전 주인의 번호를 함께 알려 국가와 반란군을 구별한다 |
| [`TileEvents.cs`](../../../Assets/_Project/01_Scripts/Domain/Events/TileEvents.cs) | `TileResolved` 추가. 클릭해 해결했을 때만 알린다 |
| [`AchievementIds.cs`](../../../Assets/_Project/01_Scripts/Network/AchievementIds.cs) | 기획 데이터와 저장 데이터가 함께 쓰는 키 |
| [`DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs), [`GameDesignData.cs`](../../../Assets/_Project/01_Scripts/Network/GameDesignData.cs) | `achievement_<키>_<단계>` 상수를 1단계부터 이어진 것까지 읽는다 |
| [`PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs), [`PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs), [`PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 선택 필드 `achievements`(`id`, `value`). 모르는 키는 건너뛴다 |
| [`AchievementsPanel.cs`](../../../Assets/_Project/01_Scripts/Game/Achievements/AchievementsPanel.cs), [`AchievementRowView.cs`](../../../Assets/_Project/01_Scripts/Game/Achievements/AchievementRowView.cs) | 업적 창과 한 칸 |
| [`AchievementNotice.cs`](../../../Assets/_Project/01_Scripts/Game/Achievements/AchievementNotice.cs) | 달성 알림 |
| [`AchievementFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Achievements/AchievementFormat.cs), [`AchievementGoalSettings.cs`](../../../Assets/_Project/01_Scripts/Game/Achievements/AchievementGoalSettings.cs) | 화면 문구, 로그인을 생략했을 때의 목표 |
| [`MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 만들고 연결한다 |

## 3. 전체 실행 흐름 및 설계 구조

1. 기획 데이터에서 목표를 읽는다. 상수가 하나도 없으면 빈 설정이 된다.
2. 저장된 기록을 먼저 넣고, 복원한 게임 상태의 값을 그 위에 올린다. 이때는 듣는 쪽이 없어 알림이 뜨지 않는다.
3. 게임이 바뀔 때마다 도메인 이벤트로 값을 올린다. 값이 다음 목표 이상이면 달성한 수를 늘리고 `Reached`를 알린다. 한 번에 여러 목표를 넘으면 목표마다 알린다.
4. 저장할 때는 값이 0보다 큰 기록만 담는다. 달성 여부는 저장하지 않고 값과 목표로 다시 센다. 목표를 바꿔도 저장 데이터를 고치지 않아도 된다.

돈, 인구, 자원은 프레임마다 바뀌므로 다음 목표 하나하고만 비교한다. 번 돈은 돈이 늘어난 만큼만 더해, 쓴 돈이 빠지지 않는다.

## 4. 화면

- 업적 버튼은 상단 오른쪽, 설정 버튼의 왼쪽에 둔다.
- 창은 두 줄로 늘어놓은 스크롤 목록이다. 칸마다 이름, 달성한 단계 수, 다음 목표, 진행도와 막대를 보인다. 모두 달성한 칸은 금색 글자로 "모두 달성"을 보인다. 열려 있는 동안 0.5초마다 갱신한다.
- 알림은 하나씩 2.5초 동안 보인다. 밀린 알림이 3개를 넘으면 "업적 N개 달성"으로 묶는다. 클릭을 막지 않는다.

## 5. 검증 기준 및 테스트 시나리오

| ID | 실행 조건과 행동 | 예상 결과 | 확인 방법 |
|---|---|---|---|
| S-01 | 목표 두 개를 한 번에 넘는다 | 작은 것부터 한 번씩 알린다 | `NationAchievementsTests` |
| S-02 | 달성한 뒤 타일을 빼앗겼다 되찾는다 | 다시 알리지 않는다 | `NationAchievementsTests` |
| S-03 | 이미 목표를 넘은 상태를 복원한다 | 알림 없이 달성한 것으로 센다 | `NationAchievementsTests` |
| S-04 | 국가와 반란군의 타일을 각각 빼앗고, 빈 타일을 얻는다 | 각각 1씩 늘고 빈 타일은 세지 않는다 | `NationAchievementsTests` |
| S-05 | 업적 상수가 없는 기획 데이터를 읽는다 | 목표 0개로 읽힌다 | `DesignDataParserTests` |
| S-06 | 업적이 없는 저장 데이터와 모르는 업적이 든 저장 데이터를 읽는다 | 둘 다 읽히고 모르는 업적만 빠진다 | `PlayerDataSerializerTests` |
| S-07 | 내 타일을 10번 클릭한다 | "업적 달성: 내 타일 10번 클릭"이 보인다 | Play 모드 화면 |
| S-08 | 업적 버튼을 누르고 끝까지 내린다 | 38칸이 두 줄로 보이고 글자가 잘리지 않는다 | Play 모드 화면 |
