# 특수 시설 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 특수 시설은 8종이다. 4종은 영향력을 크게 올리고, 4종은 자동 옵션을 하나씩 쓸 수 있게 한다. 종류마다 하나만 지을 수 있다.
- 건설 목록에서는 일반 시설과 다른 `특수` 탭에 둔다.

### 영향력 시설

- 범위 안의 내 타일마다 영향력을 더한다. 특수 시설이 있는 타일도 범위에 들어가고, 여러 특수 시설의 효과는 더한다. 규칙은 [영향력 설계](../Expansion/TerritoryInfluenceDesign.md)를 따른다.

| 시설 | 더하는 영향력 | 범위 | 돈 | 자원 | 수도 레벨 |
|---|---|---|---|---|---|
| 요새 | 2 | 1칸 | 12,000 | 목재 150, 석재 150, 철 80 | 6 |
| 스핑크스 | 1 | 2칸 | 20,000 | 밀 300, 석재 200, 철 100 | 7 |
| 등대 | 1 | 3칸 | 40,000 | 목재 300, 도구 60 | 8 |
| 피라미드 | 0.5 | 영토 전체 | 150,000 | 석재 600, 지식 100 | 10 |

### 자동 옵션을 여는 시설

| 시설 | 쓸 수 있는 옵션 | 돈 | 자원 | 수도 레벨 |
|---|---|---|---|---|
| 개척소 | 자동 확장 | 1,000 | 밀 40, 석재 20 | 3 |
| 측량소 | 자동 배치 | 2,000 | 밀 60, 목재 60, 석재 60 | 4 |
| 작업장 | 자동 자원 강화 | 4,000 | 밀 100, 철 40 | 5 |
| 건설청 | 자동 시설 건설 | 8,000 | 밀 150, 목재 150, 철 80 | 6 |

- 시설이 없으면 옵션의 토글을 누를 수 없고, 토글에 필요한 시설의 이름을 보여 준다.
- 시설을 팔거나 빼앗기면 옵션이 바로 멈춘다. 켜고 끈 설정은 남아 있어 다시 지으면 이어서 동작한다.
- 이 시설들이 없던 때의 저장 데이터도 설정을 그대로 두고, 시설을 지을 때까지 멈춘다.
- 배치 안내의 `자동 배치` 버튼은 시설 하나를 놓는 조작이라 측량소가 없어도 쓸 수 있다.
- 자동 배치로 놓으면 빼앗길 위험이 적도록 국경에서 먼 자리를 고른다.

### 공통

- 자원과 인구, 돈을 만들지 않고 이웃과 지형의 효과도 받지 않는다.
- 태풍에 멈추지 않고, 자동 시설 건설은 특수 시설을 짓지 않는다.
- 다른 시설처럼 팔 수 있고, 팔거나 빼앗기면 다시 지을 수 있다.
- 수치는 `facilities`와 `facility_costs`로 받는다. `effect_value`가 더하는 영향력, `adj_value`가 범위(칸)이고 0이면 영토 전체다. 자동 옵션을 여는 시설은 두 값이 모두 0이다.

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
| [`Assets/_Project/01_Scripts/Game/Facilities/AutomationToggle.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/AutomationToggle.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Facilities/BuildTab.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/BuildTab.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataLoader.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataLoader.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/FacilityIds.cs`](../../../Assets/_Project/01_Scripts/Network/FacilityIds.cs) | 수정 |

씬의 건설 목록 `SpecialCards`에 카드 8장을 두고 `MapBootstrap`과 `FacilityTooltipView`에 연결하고, `HexMapView`에 타일 아이콘을 `FacilityKind` 순서로 더한다.

서버의 `GET /tables`는 `schema=3`부터 요새, 등대, 피라미드를, `schema=4`부터 나머지 5종을 준다. 이전 빌드는 모르는 시설이 오면 시작하지 못하기 때문이다. **서버와 기획 데이터를 새 클라이언트보다 먼저 배포한다.**

## 3. 실행 흐름

1. 특수 시설을 놓을 때 같은 종류가 이미 있으면 놓지 못한다(`NationFacilities.HasReachedLimit`). 건설 카드는 비용 대신 "건설 완료"를 보여 준다.
2. 시설이 놓이거나 없어지면 `TerritoryInfluence`가 유효 영향력을 다시 계산한다. 내 타일의 영향력에 그 타일이 받는 특수 시설의 영향력을 더한다(`NationFacilities.GetInfluenceBonus`).
3. 자동 옵션은 실행하기 직전에 필요한 시설이 있는지 묻는다(`NationFacilities.HasFacility`). 도메인의 자동 옵션 클래스는 시설의 종류를 모르고, 쓸 수 있는지 알려 주는 함수만 받는다.
4. 시설이 놓이거나 없어지면 토글이 누를 수 있는지와 글자를 다시 정한다(`AutomationToggle`).
5. 태풍은 특수 시설을 빼고 멈출 시설을 고른다(`TileEvents`).

## 4. 저장

시설 목록의 형식은 그대로고, 시설 id로 `fortress`, `sphinx`, `lighthouse`, `pyramid`, `outpost`, `survey_office`, `workshop`, `construction_office`를 쓴다. 같은 종류가 둘 이상인 저장 데이터는 평소 플레이로 생기지 않으므로 따로 거르지 않는다.

## 5. 검증

- EditMode: 종류마다 하나, 판 뒤에 다시 짓기, 범위 안과 밖의 영향력, 영토 전체, 효과의 합, 이웃한 타일의 유효 영향력, 태풍의 대상, 자동 옵션의 잠금과 해금, 자동 배치의 자리, 잘못된 범위, 해금 레벨, 기획 데이터와 저장.
- Play 모드: 탭 전환, 카드 8장의 비용과 "건설 완료", 설명, 타일 아이콘, 지은 뒤 위험한 타일이 줄어드는지, 시설을 짓고 팔 때 토글과 자동 옵션이 바뀌는지.
