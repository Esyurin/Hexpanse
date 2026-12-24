# 자원 자동 강화 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

설정을 켜 두면 돈이 모일 때마다 클릭 없이 내 영토의 자원 타일을 개발한다. 화면에는 `자동 자원 강화`로 표시하고, [작업장](../Facility/SpecialFacilityDesign.md)이 있어야 쓸 수 있다.

- 다음 단계의 비용이 가장 낮은 타일부터 돈이 닿는 만큼 이어서 개발한다. 모든 타일이 최고 단계면 돈을 쓰지 않는다.
- 놓을 시설을 고르는 동안에는 멈춘다. 고르는 사이에 시설 살 돈이 사라지지 않게 하기 위해서다.
- 돈이 충분할 때 켜면 바로 개발한다. 게임을 시작할 때는 오프라인 보상을 받은 뒤 개발한다.
- 설정은 저장하고 기본값은 꺼짐이다. 새 기획 데이터는 없다.
- 켜 두면 다음 개발 비용보다 많은 돈이 남지 않는다. 비싼 시설이나 수도를 먼저 올리려면 끈다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Development/AutoDevelopment.cs`](../../../Assets/_Project/01_Scripts/Domain/Development/AutoDevelopment.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Facilities/AutomationToggle.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/AutomationToggle.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |

씬의 자원 목록 아래에 `Hud/AutomationToggles`를 두고, 설정 창에 있던 `AutoExpandToggle`과 새 `AutoDevelopToggle`을 세로로 놓아 `MapBootstrap`에 연결한다.

## 3. 실행 흐름

설정과 대상 선택은 `AutoDevelopment`가, 비용 판정과 개발은 `ResourceDevelopment`가 맡는다.

1. 돈이 바뀌었다는 알림(`NationEconomy.MoneyChanged`)을 받으면 개발을 시도한다(`AutoDevelopment.DevelopWhileReady`). 시간을 반영한 뒤의 알림이라 수입이 바뀌기 전의 시간은 이미 이전 수입으로 계산돼 있다.
2. 켜져 있고 작업장이 있으며 놓을 시설을 고르는 중이 아니면, 비용이 가장 낮은 타일을 찾아 개발한다(`ResourceDevelopment.TryDevelop`). 돈이 모자라 실패할 때까지 되풀이한다.
3. 개발하며 돈을 쓰는 알림으로 다시 들어온 호출은 무시한다. 그러지 않으면 같은 단계를 두 번 산다.
4. 돈은 매 프레임 바뀌므로 찾은 대상을 기억하고, 타일을 얻거나 잃거나 개발했을 때만 다시 찾는다.

토글을 바꾸면 그때까지의 시간을 먼저 반영한다(`EconomyTicker.ApplyElapsed`). 켜자마자 개발해 수입이 바뀔 수 있기 때문이다.

## 4. 저장

`settings.auto_develop`에 담는다. 이 값이 없는 이전 저장 데이터는 꺼진 상태로 읽는다. 개발은 직접 한 것과 같이 바로 저장한다.

## 5. 검증

- EditMode: 꺼짐, 비용 경계, 비용이 낮은 순서, 시간 반영으로 번 돈, 모두 최고 단계, 새로 얻은 타일, 빼앗긴 타일, 시설을 고르는 동안의 멈춤, 켜고 끌 때의 알림, 저장과 복원, 이전 저장 데이터.
- Play 모드: 화면 왼쪽의 배치, 켠 뒤의 개발 단계와 돈.
