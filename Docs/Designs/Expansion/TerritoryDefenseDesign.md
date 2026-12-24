# 영토 방어 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 다른 국가의 유효 영향력이 0보다 커서 빼앗기고 있는 내 타일을 **위험한 타일**이라고 한다. 규칙은 [영향력 설계](TerritoryInfluenceDesign.md)를 따른다.
- 위험한 타일이 있으면 화면에 수와 가장 먼저 빼앗길 때까지 남은 시간을 알린다. 새로 위험해진 타일이 있을 때만 소리를 낸다.
- 알림을 누르면 가장 먼저 빼앗길 타일로 카메라가 이동한다.
- 타일을 빼앗기면 미니맵 오른쪽에 `영토를 빼앗김` 알림 카드가 왼쪽에서 밀려 나온다. 10초 안에 더 빼앗기면 카드를 겹치고 `x3`처럼 수를 보여 준다. 소리는 내지 않는다.
- 빼앗김 알림을 누르면 가장 최근에 빼앗긴 타일로 카메라가 이동하고, 그 타일이 흰색으로 약 3.5초 동안 깜빡인다. 누를 때마다 하나씩 줄면서 그 전에 빼앗긴 타일로 간다.
- 빼앗김 알림은 마지막으로 빼앗기거나 누른 뒤 10초가 지나면 사라진다. 되찾은 타일은 알림에서 빠진다.
- 위험한 타일을 100번 클릭하면 상대의 영향도가 0%로 돌아가고, 5분 동안 내 영향도가 100%로 고정돼 빼앗기지 않는다.
- 위험한 타일을 클릭하면 화면 아래에 방어 보강의 비용과 버튼이 나온다. 자원을 쓰면 클릭한 수와 상관없이 바로 지켜 내고 똑같이 5분 동안 고정한다. 시설이 있는 타일이면 판매 안내 대신 보여 준다.
- 고정은 접속해 있는 동안에만 줄어들고 저장한다. 끝난 뒤에도 상대가 더 강하면 다시 위험해진다.
- 클릭한 수는 타일마다 센다. 위험이 잠시 사라졌다 돌아와도 이어서 세고, 타일을 빼앗기거나 다시 접속하면 0부터 센다.
- 방어하는 클릭에도 인구 증가, 자원 개발, 사건 해결은 평소대로 일어난다. 배치 모드의 클릭은 방어로 세지 않는다.

| 수치 | 값 | 위치 |
|---|---|---|
| 필요한 클릭 수 | 100 | `constants.defense_click_count` |
| 고정하는 시간 | 300초 | `constants.defense_hold_seconds` |
| 방어 보강의 비용 | 목재 100, 석재 100, 철 200 | `constants.defense_wood_cost`, `defense_stone_cost`, `defense_iron_cost` |

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Expansion/DefenseConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/DefenseConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TerritoryDefense.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TerritoryDefense.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TerritoryLosses.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TerritoryLosses.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Expansion/TerritoryLossNotice.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/TerritoryLossNotice.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/TileFlashView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/TileFlashView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Expansion/MilestoneBanner.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/MilestoneBanner.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Expansion/TerritoryRiskView.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/TerritoryRiskView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Expansion/ReinforcePanel.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/ReinforcePanel.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Economy/MaterialCosts.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/MaterialCosts.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TerritoryInfluence.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TerritoryInfluence.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TileInfluence.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TileInfluence.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Expansion/InfluenceFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/InfluenceFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/GameDesignData.cs`](../../../Assets/_Project/01_Scripts/Network/GameDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |

씬에 `TerritoryRisk` 오브젝트(`TerritoryRiskView`)와 `Hud/TerritoryRiskNotice` 버튼, `Hud/TerritoryLossNotice`, `TileFlash` 오브젝트(`TileFlashView`), `Hud/ReinforcePanel`을 두고 연결한다. **서버의 기획 데이터를 새 클라이언트보다 먼저 배포한다.**

## 3. 실행 흐름

1. `TerritoryRiskView`가 매 프레임 위험한 타일을 빼앗길 순서로 받아(`TerritoryInfluence.CopyTilesAtRiskTo`) 알림과 칼 표시를 갱신한다. 고정한 타일에는 방패를 표시한다.
2. 타일을 클릭하면 배치 모드가 아닐 때 가장 먼저 방어로 센다(`TerritoryDefense.TryClick`). 늘어난 인구 대신 `방어 37/100`처럼 센 수를 보여 준다.
3. 필요한 수를 채우면 상대의 영향도를 지우고 타일을 고정하고(`TerritoryInfluence.Hold`), 알림(`TerritoryDefense.Defended`)을 받은 `MapBootstrap`이 바로 저장한다. 방어 보강(`TerritoryDefense.TryReinforce`)도 자원을 쓴 뒤 같은 길로 고정한다.
4. 고정한 타일은 영향도가 오르지 않는다. 시간이 지나면 고정이 풀리고 영향도가 0%부터 다시 오른다.
5. 타일에 마우스를 올리면 위험한 타일은 남은 시간과 방어한 수를, 고정한 타일은 고정이 풀릴 때까지 남은 시간을 보여 준다.
6. 타일을 빼앗기면 `TerritoryLosses`가 확인하지 않은 타일로 모으고, `TerritoryLossNotice`가 카드와 수를 갱신한다. 카드를 누르면 가장 최근 타일을 꺼내(`TerritoryLosses.TryTakeLatest`) 카메라를 옮기고 깜빡인다(`TileFlashView.Flash`).

## 4. 저장

`influence`의 항목에 `hold_seconds`를 더한다. 고정한 타일에만 있고, 이때 `progress`는 0이다. 0보다 큰 유한한 수가 아니거나 내 타일이 아니면 버린다.

## 5. 검증

- EditMode: 위험한 타일의 목록과 순서, 클릭 수에 못 미칠 때와 채웠을 때, 고정하는 동안과 풀린 뒤, 위험하지 않은 타일, 방어 보강의 자원 소모와 부족, 빼앗긴 타일의 클릭 수, 빼앗김 알림의 순서와 되찾은 타일, 저장과 복원, 버리는 저장값, 잘못된 설정, 기획 데이터의 필수 값.
- Play 모드: 알림과 카메라 이동, 빼앗김 알림의 겹침과 클릭과 사라짐, 100번 클릭한 뒤의 표시와 설명, 방어 보강 버튼을 누른 뒤의 자원과 표시.
