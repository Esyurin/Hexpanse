# 시설 판매 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 놓은 시설을 팔아 비용의 일부를 돌려받고 타일을 비운다.
- 돌려받는 양은 같은 종류에서 **마지막으로 놓은 하나의 비용**(돈과 자원)의 50%다. 어느 것을 팔아도 같은 종류면 같다.
- 팔면 같은 종류의 보유 수가 줄어 다음 건설 비용도 한 단계 내려간다. 돌려받는 양이 다시 짓는 비용보다 적어 사고팔아 벌 수 없다.
- 수도는 팔 수 없다. 자원 개발은 그대로 남는다.
- 다른 국가에 타일을 빼앗기면 시설은 환급 없이 사라진다.

| 수치 | 값 | 위치 |
|---|---|---|
| 돌려받는 비율 | 0.5 | `constants.facility_refund_rate` |

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilitySellPanel.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilitySellPanel.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityConfig.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Events/TileEvents.cs`](../../../Assets/_Project/01_Scripts/Domain/Events/TileEvents.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/MaterialFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/MaterialFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |

씬의 `Hud/FacilitySellPanel`에 이름, 환급 글자, 판매 버튼, 닫기 버튼을 연결한다.

## 3. 실행 흐름

1. 배치 모드가 아닐 때 시설이 있는 내 타일을 클릭하면 화면 아래에 시설 이름과 환급액, 판매와 닫기 버튼을 보여 준다. 배치 안내와 같은 자리를 쓰므로 배치 모드에 들어가면 닫힌다.
2. 판매를 누르면 그때까지의 수입을 먼저 반영하고(`EconomyTicker.ApplyElapsed`) 시설을 판다(`NationFacilities.TrySell`).
3. 보유 수가 줄기 전에 환급액을 구하고, 시설을 없앤 뒤 효과를 다시 계산하고, 돈과 자원을 돌려준다.
4. 시설이 없어진 사실을 알린다(`FacilityRemoved`). 지도는 모델을 지우고, 건설 카드는 비용을 고치고, 바로 저장하고, 안내는 닫힌다.
5. 안내를 보는 동안 같은 종류를 더 놓으면 환급액이 바뀌고, 보던 시설을 빼앗기면 안내가 닫힌다.

## 4. 저장

시설 목록의 형식은 그대로다. 팔린 시설은 목록에서 빠진다.

## 5. 검증

- EditMode: 환급액, 줄어든 보유 수와 다음 비용, 효과의 재계산, 시설이 없는 타일, 빼앗긴 타일의 시설, 잘못된 환급 비율.
- Play 모드: 클릭으로 열리는 안내, 표시된 환급액, 판 뒤 사라지는 모델과 닫히는 안내.
