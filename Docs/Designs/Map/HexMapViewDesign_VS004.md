# HexMapView Design — VS-004 링 확장을 화면에 반영

Level 2

공유 구조는 개요 문서 `HexMapViewDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

획득으로 지도에 링이 추가되면 새 링의 타일을 그리고, 확장 가능 강조와 카메라 한계를 새 지도에 맞춘다. 카메라 위치와 줌은 바꾸지 않는다.

- 요구사항: FR-010, FR-017 / EC-005
- 완료 조건: AC-007
- 시작 조건: VS-003까지의 시작 흐름이 끝나 지도, 카메라, 클릭 획득이 동작하는 상태
- 정상 동작: 시작 지도(반지름 4)에서 중심 거리 3 타일을 획득하면 타일이 61개에서 91개가 되고, 이동 범위와 줌아웃 한계가 넓어진다.
- 종료 조건: 획득 요청 한 번 안에서 화면과 카메라 한계 반영이 모두 끝난다.
- 제외: 확장 연출(3일차), 저장 데이터로 시작하기(VS-005).

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (2026-12-22, `feature/hex-map-view` 브랜치, VS-003 구현 후):

- `HexWorld.TryClaim`은 영토에 좌표를 넣고 `TileClaimed`를 낸 뒤, 획득한 타일의 중심 거리가 반지름 − 1 이상이면 링을 하나 추가하고 `RingAdded`를 낸다. `RingAdded`는 새 반지름과 새 링 좌표 목록을 넘기며, 이때 도메인 조회는 이미 새 링을 포함한다.
- 링은 영토가 가장자리에서 한 칸 안쪽에 닿을 때 추가된다. 시작 반지름이 2 이상이면(씬 값 4) 추가 직후의 새 링이 소유 타일과 맞닿지 않아, 링 추가만으로는 확장 가능 타일이 바뀌지 않는다. 시작 반지름이 1이면 새 링이 획득한 타일과 바로 맞닿아 확장 가능 타일이 늘어난다. 예를 들어 (1, 0)을 획득하면 5개에서 8개가 된다.
- `HexMapView.CreateTile`은 좌표 하나의 타일 뷰를 만들어 사전에 넣는다. 강조 차이 갱신은 `OnTileClaimed` 안에 들어 있다.
- `HexMapView.RefreshBaseMaterial`은 타일 뷰가 없는 좌표를 건너뛴다. 새 링이 화면에 없던 VS-003의 임시 상태를 위한 검사다.
- `MapCameraRig.SetMapRadius`는 경계 원 반지름과 최대 거리를 다시 계산하고, 현재 피벗과 거리는 새 한계 안으로 제한만 한다. 시작할 때 `MapBootstrap`이 한 번 호출한다.
- `MapBootstrap`은 도메인 참조를 보관하지만 도메인 이벤트는 구독하지 않는다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |

도메인, 카메라 리그, 씬, 프리팹은 바꾸지 않는다. 새 Inspector 참조도 없다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant Boot as MapBootstrap
    participant World as HexWorld (Domain)
    participant View as HexMapView
    participant Rig as MapCameraRig
    Boot->>World: TryClaim(좌표)
    World-->>View: TileClaimed(좌표)
    View->>View: 획득 타일·강조 갱신
    opt 링 추가됨
        World-->>View: RingAdded(새 반지름, 새 링)
        View->>View: 새 링 타일 생성, 강조 갱신
        World-->>Boot: RingAdded(새 반지름, 새 링)
        Boot->>Rig: SetMapRadius
    end
```

흐름은 세 구간이며 4장의 단계와 하나씩 대응한다.

1. **획득 반영** — 지도 뷰가 "타일 획득됨"을 받아 강조와 획득한 타일을 갱신한다. 결과는 VS-003과 같고, 강조 갱신을 다음 구간과 함께 쓰도록 분리한다.
2. **새 링 그리기** — 지도 뷰가 "링 추가됨"을 받아 새 링의 타일만 만들고 강조를 갱신한다. 기존 타일은 다시 만들지 않는다(ADR-001).
3. **카메라 한계 갱신** — 시작 담당이 같은 이벤트를 받아 새 반지름을 카메라 리그에 넘긴다.

책임과 의존성:

- 카메라 한계는 `MapBootstrap`이 잇는다. 시작할 때 한계를 설정하는 곳과 같고, 카메라 리그가 도메인을, 지도 뷰가 카메라를 알 필요가 없다.
- 링이 추가될 때도 강조를 도메인에 다시 조회한다(사용자 결정). 시작 반지름이 1이면 이 조회가 있어야 강조가 맞다. 씬 값 4에서는 결과가 같지만, 조회를 생략하면 뷰가 시작 반지름과 링 추가 규칙에 기대게 된다(NFR-001).
- 두 구독자는 서로의 결과를 쓰지 않으므로 2와 3의 순서에 의존하지 않는다.

## 4. 단계별 구현 가이드

### 4.1 강조 갱신 분리 (흐름 1)

#### `HexMapView` 수정

```csharp
private void RefreshExpandable();
```

`RefreshExpandable` (`OnTileClaimed`에 있던 처리를 옮긴다):

1. 도메인의 현재 확장 가능 타일을 새 집합으로 조회한다.
2. 이전 집합과 새 집합 중 한쪽에만 있는 좌표를 바뀐 좌표로 모은다.
3. 보관 중인 확장 가능 집합을 새 집합의 내용으로 바꾼다. 바닥 머티리얼 결정이 이 집합을 읽으므로 4보다 먼저 한다.
4. 바뀐 좌표마다 바닥을 갱신한다(`RefreshBaseMaterial`).

`OnTileClaimed` (최종):

1. 확장 가능 강조를 갱신한다(`RefreshExpandable`).
2. 획득한 좌표의 바닥을 갱신한다(`RefreshBaseMaterial`).

획득한 좌표는 확장 가능 집합에서 빠지므로 1에서도 갱신되지만, 획득한 타일의 갱신이 강조 집합의 차이에 기대지 않도록 2를 유지한다.

### 4.2 새 링 그리기 (흐름 2)

#### `HexMapView` 수정

```csharp
private void OnRingAdded(int newRadius, IReadOnlyList<HexCoord> ring);
```

`RefreshBaseMaterial` (최종): 사전에서 그 좌표의 타일 뷰를 꺼내, 도메인 상태로 정한 바닥 머티리얼(`GetBaseMaterial`)을 적용한다(`HexTileView.SetBaseMaterial`). 타일 뷰가 없을 때 건너뛰던 검사와 그 주석은 지운다(사용자 결정). 이 단계부터 지도 안의 모든 좌표에 타일 뷰가 있으므로, 없다면 드러나야 할 결함이다.

`OnRingAdded`:

1. 새 링의 좌표마다 타일 뷰를 만든다(`CreateTile`).
2. 확장 가능 강조를 갱신한다(`RefreshExpandable`). 새 링 좌표가 바뀐 좌표에 들어 있어도 타일 뷰를 찾을 수 있도록 1 뒤에 한다.

새 반지름은 쓰지 않는다. 이벤트 형식에 맞추기 위한 매개변수다.

`Bind` (최종): 기존 처리 끝의 "타일 획득됨" 구독 뒤에 "링 추가됨"을 구독하는 단계를 추가한다. 처리는 `OnRingAdded`가 맡는다.

`OnDestroy` (최종): 연결된 도메인이 있으면 두 구독을 모두 해제한 뒤, 기존대로 공유 메시를 정리한다.

### 4.3 카메라 한계 갱신 (흐름 3)

#### `MapBootstrap` 수정

```csharp
private void OnRingAdded(int newRadius, IReadOnlyList<HexCoord> ring);
```

`OnRingAdded`는 새 반지름과 지도 뷰의 타일 크기로 카메라 한계를 다시 설정한다(`MapCameraRig.SetMapRadius`). 새 링 좌표는 쓰지 않는다. 시점 초기화는 하지 않으므로 위치와 줌이 유지된다(FR-017).

`Start` (최종): 카메라 한계를 처음 설정한 뒤, "타일 클릭됨"을 구독하기 전에 도메인의 "링 추가됨"을 구독하는 단계를 추가한다. 처리는 `OnRingAdded`가 맡는다.

`OnDestroy` (최종):

1. 기존대로 "타일 클릭됨" 구독을 해제한다.
2. 도메인이 만들어져 있으면 "링 추가됨" 구독을 해제한다. 기획 데이터가 잘못돼 시작이 예외로 중단되면 도메인 없이 파괴될 수 있다.

알려진 한계: 최대 거리는 호출 시점의 화면 비율로 계산한다. 플레이 중 화면이 세로에서 가로로 바뀐 뒤 링이 추가되면 최대 거리가 오히려 줄어 줌이 당겨질 수 있다. 화면 비율 변경 대응은 이 VS에서 다루지 않는다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp(`script_recompile_status`, `test_run`, `editor_playmode_start`/`stop`, `script_eval`, `console_get`). Game 뷰는 가로 화면(화면 비율 1 이상)으로 둔다.

- "좌표 클릭"과 "강조 집합"은 `HexMapViewDesign_VS003.md` 5장의 정의를, 피벗·거리 계산은 `HexMapViewDesign_VS002.md` 5장의 방법을 따른다.
- 화면 밖 타일도 판정되도록, 클릭은 화면 점을 `HandleClick`에 직접 넘긴다.
- S-03~S-08은 한 번의 Play에서 순서대로 실행하고, S-09는 별도 Play로 실행한다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4.3까지 작성 | 재컴파일 | 컴파일 오류 0 | `script_recompile_status` |
| S-02 | S-01 통과 | EditMode 전체 실행 | 기존 테스트 전체 통과, 실패 0 | `test_run` |
| S-03 | Play 시작 직후 | (1, 0), (2, 0) 클릭 | 반지름 4, 타일 뷰 61개. 강조 집합이 도메인 확장 가능 타일과 같다(VS-003 회귀 없음) | `script_eval` |
| S-04 | S-03 뒤 | 화면 중앙에서 왼쪽 100픽셀로 `Pan`, `Zoom(1)` 1회를 호출하고, 카메라 위치·회전과 타일 뷰 61개의 인스턴스 ID를 기록한 뒤 (3, 0) 클릭 | 반지름 5, 타일 뷰 91개. (3, 0) 바닥은 국가 머티리얼이다. 강조 집합이 도메인 확장 가능 타일과 같고 12개다. 기록한 61개 ID가 모두 남아 있다. 카메라 위치·회전이 기록과 같다(±0.001) (AC-007, EC-005) | `script_eval` |
| S-05 | S-04 뒤 | 중심 거리 5인 타일 뷰 조회 | 30개다. 위치가 `HexLayout.ToWorld` 결과와 같고(±0.001), 바닥은 기본 머티리얼이며, 표식의 활성 상태와 머티리얼이 도메인 등급과 일치한다 | `script_eval` |
| S-06 | S-05 뒤 | `Zoom(-1)` 30회 | 거리 19.321(±0.01). 링 추가 전 한계는 15.856이다 | `script_eval` |
| S-07 | S-06 뒤 | 화면 중앙에서 왼쪽 5000픽셀로 `Pan` 호출 | 피벗 길이 8.660(±0.01). 링 추가 전 한계는 6.928이다 | `script_eval` |
| S-08 | S-07 뒤 | 카메라 위치를 기록하고 (4, 0) 클릭 | 반지름 6, 타일 뷰 127개. 강조 집합이 도메인 확장 가능 타일과 같고 14개다. 카메라 위치가 기록과 같다(±0.001) | `script_eval` |
| S-09 | Play를 끝내고 편집 모드에서 `MapBootstrap`의 `_startRadius`를 1로 바꾼 뒤(씬은 저장하지 않음) Play를 새로 시작 | (1, 0) 클릭. 확인이 끝나면 Play를 끝내고 `_startRadius`를 4로 되돌린다 | 반지름 2, 타일 뷰 19개. 강조 집합이 도메인 확장 가능 타일과 같고 8개다(FR-010). 되돌린 뒤 `_startRadius`가 4이고 씬 파일에 변경이 없다 | `script_eval`, `git status` |
| S-10 | Play 중·종료 후 | 콘솔 조회 | 오류·예외 0 | `console_get` |

수동 확인 (사용자 결정에 따라 포함):

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| M-01 [수동 확인] | Play를 새로 시작한 직후 | 수도에서 한 방향으로 강조된 타일을 3번 클릭한다 | 세 번째 클릭에 바깥 링이 나타나고 화면은 움직이지 않는다 | Game 뷰 관찰 |
| M-02 [수동 확인] | M-01 뒤, 수도가 화면 중앙에 있는 상태 | 휠로 끝까지 줌아웃한다 | 새 링을 포함한 지도 전체가 보인다 | Game 뷰 관찰 |
| M-03 [수동 확인] | M-02 뒤 | 한 방향으로 계속 끈다 | 확장 전보다 한 칸 더 먼 새 가장자리 근처에서 멈춘다 | Game 뷰 관찰 |

자체 검증 범위 밖: 플레이 중 화면 비율이 바뀐 경우(4.3의 알려진 한계).
