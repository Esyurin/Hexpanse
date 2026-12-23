# 배속 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

버튼을 누를 때마다 게임의 시간이 1배속, 2배속, 4배속 순서로 빨라지고 다시 1배속으로 돌아온다.

- 배속이 적용되는 것: 돈과 인구와 시설 자원의 생산, 축제의 남은 시간, 영향도, 다른 국가와 반란군의 확장, 방어 보강의 남은 시간.
- 배속이 적용되지 않는 것: 보급·태풍·반란 사건, 오프라인 보상, 저장 간격, 화면 연출. 사건은 클릭할 시간이 줄지 않도록 실제 시간으로 흐른다.
- 화면의 초당 수입과 초당 생산은 1배속 기준으로 보여 준다.
- 처음부터 쓸 수 있고 비용이 없다. 고른 배속은 해상도처럼 이 기기에만 기억한다. 유저 데이터와 기획 데이터는 바꾸지 않는다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Economy/GameSpeed.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/GameSpeed.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Economy/GameSpeedButton.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/GameSpeedButton.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Economy/EconomyTicker.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/EconomyTicker.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Expansion/TerritoryInfluenceView.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/TerritoryInfluenceView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/GameSpeedTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/GameSpeedTests.cs) | 생성 |

씬의 `Hud/AutomationToggles` 맨 아래에 `GameSpeedButton`을 놓고 `MapBootstrap`에 연결한다. 1배속이 아니면 글자를 금색으로 보여 준다.

## 3. 실행 흐름

1. 게임을 시작할 때 이 기기에 기억한 배속을 읽는다(`GameSpeedButton.LoadSpeed`). 고를 수 없는 값이면 1배속이다.
2. 경제는 실제로 지난 시간에 배속을 곱해 반영한다(`EconomyTicker.ApplyElapsed`). 영향도, 다른 국가, 반란군도 같은 배속을 곱한다(`GameSpeed.Scale`).
3. 버튼을 누르면 그때까지의 시간을 이전 배속으로 먼저 반영하고(`EconomyTicker.ApplyElapsed`), 다음 배속으로 바꾼 뒤(`GameSpeed.SelectNext`) 기기에 저장한다.

`Time.timeScale`은 쓰지 않는다. 경제는 실제 시각의 차이로 시간을 재므로 `timeScale`의 영향을 받지 않고, 연출까지 빨라지기 때문이다.

## 4. 검증

- EditMode: 배속의 순서와 순환, 고를 수 없는 값, 시간 환산.
- Play: 배속마다 같은 실제 시간에 늘어난 돈과 영향도의 비율, 사건의 남은 시간이 그대로인지, 다시 시작했을 때의 배속.
