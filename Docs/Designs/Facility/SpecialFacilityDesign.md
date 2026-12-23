# 특수 시설 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 영향력을 크게 올리는 시설 3종을 더한다. 종류마다 하나만 지을 수 있다.
- 범위 안의 내 타일마다 영향력을 더한다. 특수 시설이 있는 타일도 범위에 들어가고, 여러 특수 시설의 효과는 더한다. 규칙은 [영향력 설계](../Expansion/TerritoryInfluenceDesign.md)를 따른다.

| 시설 | 더하는 영향력 | 범위 | 돈 | 자원 | 수도 레벨 |
|---|---|---|---|---|---|
| 요새 | 2 | 1칸 | 12,000 | 목재 150, 석재 150, 철 80 | 6 |
| 등대 | 1 | 3칸 | 40,000 | 목재 300, 도구 60 | 8 |
| 피라미드 | 0.5 | 영토 전체 | 150,000 | 석재 600, 지식 100 | 10 |

- 자원과 인구, 돈을 만들지 않고 이웃과 지형의 효과도 받지 않는다.
- 태풍에 멈추지 않는다.
- 다른 시설처럼 팔 수 있고, 팔거나 빼앗기면 다시 지을 수 있다.
- 수치는 `facilities`와 `facility_costs`로 받는다. `effect_value`가 더하는 영향력, `adj_value`가 범위(칸)이고 0이면 영토 전체다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityKind.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityKind.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityEffectKind.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityEffectKind.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TerritoryInfluence.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TerritoryInfluence.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Events/TileEvents.cs`](../../../Assets/_Project/01_Scripts/Domain/Events/TileEvents.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityNames.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityNames.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityOutputFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityOutputFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataLoader.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataLoader.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/FacilityIds.cs`](../../../Assets/_Project/01_Scripts/Network/FacilityIds.cs) | 수정 |

씬의 건설 목록에 카드 3장을 더해 `MapBootstrap`과 `FacilityTooltipView`에 연결하고, `HexMapView`에 타일 아이콘을 `FacilityKind` 순서로 더한다.

서버의 `GET /tables`는 `schema=3`을 보낸 요청에만 특수 시설을 준다. 이전 빌드는 모르는 시설이 오면 시작하지 못하기 때문이다. **서버와 기획 데이터를 새 클라이언트보다 먼저 배포한다.**

## 3. 실행 흐름

1. 특수 시설을 놓을 때 같은 종류가 이미 있으면 놓지 못한다(`NationFacilities.HasReachedLimit`). 건설 카드는 비용 대신 "건설 완료"를 보여 준다.
2. 시설이 놓이거나 없어지면 `TerritoryInfluence`가 유효 영향력을 다시 계산한다. 내 타일의 영향력에 그 타일이 받는 특수 시설의 영향력을 더한다(`NationFacilities.GetInfluenceBonus`).
3. 태풍은 특수 시설을 빼고 멈출 시설을 고른다(`TileEvents`).

## 4. 저장

시설 목록의 형식은 그대로고, 시설 id로 `fortress`, `lighthouse`, `pyramid`를 쓴다. 같은 종류가 둘 이상인 저장 데이터는 평소 플레이로 생기지 않으므로 따로 거르지 않는다.

## 5. 검증

- EditMode: 종류마다 하나, 판 뒤에 다시 짓기, 범위 안과 밖의 영향력, 영토 전체, 효과의 합, 이웃한 타일의 유효 영향력, 태풍의 대상, 잘못된 범위, 해금 레벨, 기획 데이터와 저장.
- Play 모드: 카드 3장의 비용과 "건설 완료", 설명, 타일 아이콘, 지은 뒤 위험한 타일이 줄어드는지.
