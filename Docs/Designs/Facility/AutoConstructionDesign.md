# 자동 시설 건설 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

설정을 켜 두면 돈과 자원이 모일 때마다 클릭 없이 시설을 짓는다. 화면에는 `자동 시설 건설`로 표시하고, [건설청](SpecialFacilityDesign.md)이 있어야 쓸 수 있다.

- 해금한 일반 시설 중 다음 비용의 돈이 가장 적은 것부터 짓는다. 지을 때마다 그 시설의 비용이 오르므로 여러 종류를 고루 짓게 된다.
- 자원이 모자란 시설은 건너뛴다. 하나만 지을 수 있는 특수 시설은 직접 짓는다.
- 자리는 자동 배치와 같은 규칙으로 고른다. 자동 배치 옵션이 꺼져 있거나 잠겨 있어도 된다.
- 빈자리가 없으면 멈추고, 타일을 얻거나 시설을 팔아 자리가 생기면 이어서 짓는다. 특수 시설을 지을 자리를 남기려면 끈다.
- 놓을 시설을 고르는 동안에는 멈춘다.
- 카메라는 옮기지 않는다. 직접 지었을 때만 그 자리로 옮긴다.
- 자동 자원 강화와 함께 켜면 먼저 비용이 모인 쪽이 돈을 쓴다. 수도를 올릴 돈을 모으려면 둘 다 끈다.
- 설정은 저장하고 기본값은 꺼짐이다. 새 기획 상수는 없다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Facilities/AutoConstruction.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/AutoConstruction.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityPlacement.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityPlacement.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Capital/NationCapital.cs`](../../../Assets/_Project/01_Scripts/Domain/Capital/NationCapital.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |

씬의 건설 목록 아래에 `Hud/AutoConstructToggle`을 자동 배치 토글과 나란히 둔다.

## 3. 실행 흐름

지을 시설의 선택은 `AutoConstruction`이, 자리와 배치는 `FacilityPlacement`가 맡는다.

1. 돈이 바뀌었다는 알림(`NationEconomy.MoneyChanged`)을 받으면 건설을 시도한다(`AutoConstruction.BuildWhileReady`).
2. 켜져 있고 건설청이 있으며 놓을 시설을 고르는 중이 아니면, 돈이 적게 드는 순서로 자원이 충분한 첫 시설을 찾는다. 그 시설을 살 돈이 없으면 기다린다.
3. 찾은 시설을 가장 좋은 자리에 놓는다(`FacilityPlacement.TryPlaceAutomatically`). 지을 수 없을 때까지 되풀이한다.
4. 돈은 매 프레임 바뀌므로 비용과 빈자리는 시설, 영토, 수도 레벨이 바뀌었을 때만 다시 구한다.

돈이 줄었다는 알림에서도 건설이 시작될 수 있다. 직접 시설을 놓거나 수도를 올릴 때 같은 자리나 자원을 두 번 쓰지 않도록, 자원과 자리를 먼저 정하고 돈을 마지막에 쓴다(`NationFacilities.TryPlace`, `NationCapital.TryUpgrade`).

## 4. 저장

`settings.auto_construct`에 담는다. 이 값이 없는 이전 저장 데이터는 꺼진 상태로 읽는다.

## 5. 검증

- EditMode: 꺼짐과 잠김, 비용 경계, 싼 순서, 자원 부족, 수도 레벨, 특수 시설 제외, 빈자리 없음과 새 타일, 시설을 고르는 동안의 멈춤, 직접 건설과 수도 업그레이드 중의 끼어듦, 저장과 복원.
- Play 모드: 토글을 켠 뒤 지어지는 시설과 돈, 카메라가 움직이지 않는지.
