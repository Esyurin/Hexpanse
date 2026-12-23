# 다른 국가 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 지도에 다른 국가 두 곳(붉은 왕국, 보라 왕국)이 있고, 접속해 있는 동안 스스로 넓어진다.
- 내 영토와 맞닿으면 영향력으로 타일을 빼앗고 빼앗긴다. 규칙은 [영향력 설계](../Expansion/TerritoryInfluenceDesign.md)를 따른다.
- 접속하지 않은 동안에는 넓어지지도, 빼앗지도 않는다.
- 국가의 돈, 인구, 시설은 계산하지 않는다. 성장은 정해진 간격으로만 한다.
- 다른 국가의 타일은 직접 확장할 수 없고, 수도는 빼앗을 수 없다.

| 수치 | 값 | 위치 |
|---|---|---|
| 다른 국가의 수 | 2 | `constants.rival_count` |
| 내 수도에서 다른 국가의 수도까지의 거리 | 8 | `constants.rival_distance` |
| 타일 하나를 얻는 간격 | 30초 | `constants.rival_claim_seconds` |
| 스스로 넓히는 타일 수의 상한 | 90 | `constants.rival_max_tiles` |

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Rivals/RivalConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Rivals/RivalConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Rivals/RivalTerritory.cs`](../../../Assets/_Project/01_Scripts/Domain/Rivals/RivalTerritory.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Rivals/RivalNations.cs`](../../../Assets/_Project/01_Scripts/Domain/Rivals/RivalNations.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Expansion/RivalNames.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/RivalNames.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |

타일의 주인은 `HexWorld`가 함께 가진다. 내 타일이면서 다른 국가의 타일인 상태가 생기지 않는다.

## 3. 실행 흐름

1. 저장된 국가가 없으면 수도를 둘러싼 원 위에 고르게 놓는다. 자리는 지도의 시드로 정해 같은 지도면 같다. 영토가 이미 넓으면 가장 먼 내 타일보다 4칸 밖에 놓는다.
2. 간격마다 국가별로 이웃한 빈 타일 하나를 얻는다(`HexWorld.TryClaimForRival`). 내 타일이 더 많이 둘러싼 자리는 고르지 않고, 자기 타일 둘 이상과 붙은 자리를 먼저 고른다.
3. 아직 지도에 나타나지 않은 자리도 얻는다. 내 영토가 넓어져 링이 추가될 때 그 국가의 색으로 나타난다.
4. 다른 국가가 얻은 타일은 확장 가능 강조에서 빠진다. 얻을 수 있는 타일이 없으면 자동 확장은 멈춘다.

## 4. 저장

`rivals`에 국가마다 `{capital: {q, r}, tiles: [{q, r}]}`를 저장한다. 이 필드가 없는 이전 저장 데이터는 처음 접속할 때 국가를 새로 놓는다. 이미 주인이 있는 타일의 기록은 건너뛴다.

## 5. 검증

- EditMode: 같은 시드의 같은 자리, 넓은 영토 밖의 자리, 간격과 상한, 이어진 영토, 저장과 복원, 겹친 기록, 직접 확장 거부, 잘못된 설정.
- Play 모드: 국가의 색과 수도, 링이 추가될 때 나타나는 영토, 타일의 설명, 빼앗길 때의 알림과 남은 라벨.
- 밸런스: `Tools/BalanceSimulation/balance_sim.py`에서 국가가 있어도 30분 타일 수는 거의 같다. 시드 4개에서 30분 안에 빼앗거나 빼앗긴 타일은 없었다. 국경이 맞닿는 시점은 `rival_distance`와 `rival_claim_seconds`로 앞당긴다.
