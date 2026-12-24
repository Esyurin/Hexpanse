# HexMapView Design — VS-003 클릭으로 영토 넓히기

Level 2

공유 구조는 개요 문서 `HexMapViewDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

타일을 클릭하면 좌표를 판정해 "타일 클릭됨"을 알리고, 임시로 바로 도메인에 획득을 요청한다. 획득되면 도메인 이벤트를 받아 타일 색과 확장 가능 강조를 갱신한다.

- 요구사항: FR-002, FR-009, FR-011, FR-012 / EC-001~EC-004, EC-010(클릭 아님) / NFR-001, NFR-002(경계 안쪽 판정)
- 완료 조건: AC-002, AC-006, AC-008, AC-009, AC-012
- 시작 조건: VS-002까지의 시작 흐름이 끝나 지도와 카메라가 준비된 상태
- 정상 동작: 확장 가능 타일을 클릭하면 국가색으로 바뀌고 자원 표식은 유지되며, 강조가 도메인의 새 확장 가능 타일과 같아진다.
- 종료 조건: 클릭 한 번의 처리는 버튼을 뗀 프레임 안에서 끝난다.
- 제외: "링 추가됨" 처리와 카메라 한계 갱신(VS-004), 인구 조건(HEX-3), 클릭 → 인구(경제), hover 강조, 확장 연출.

임시 상태: 중심 거리 3 타일을 획득하면 도메인에는 링이 추가되지만, VS-004 전까지 새 링은 화면에 없다.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (2026-12-22, `feature/hex-map-view` 브랜치, VS-002 구현 후):

- `HexWorld.TryClaim(HexCoord)`는 확장 가능 타일이 아니면 상태를 바꾸지 않고 거짓을 돌려준다. 획득하면 `TileClaimed`를 낸 뒤, 필요하면 링을 추가하고 `RingAdded`를 낸다. 따라서 `TileClaimed` 처리 중에는 링이 아직 추가되지 않았다.
- `HexWorld.TryGetTile`은 지도 밖 좌표에 거짓을 돌려준다. 확장 가능 여부만 묻는 공개 메서드는 없고, `GetExpandableTiles()`가 집합을 돌려준다.
- `HexMapView`는 도메인 참조, 마지막으로 조회한 확장 가능 집합, 공유 메시를 갖는다. 타일 뷰는 만들기만 하고 보관하지 않는다. 바닥 머티리얼은 `GetBaseMaterial`이 도메인 소유 여부와 그 집합으로 정한다.
- 타일은 y = 0에 놓이고 메시는 y = 0부터 타일 높이(0.3)까지다. 윗면은 y = 타일 높이다.
- `MapPointerInput.UpdateDrag`는 왼쪽 버튼이 눌려 있지 않으면 누름을 끝낸다. 뗀 조작이 클릭인지는 구분하지 않는다. Main Camera에 `Camera`, `MapCameraRig`와 함께 있다.
- `MapBootstrap`에는 `OnDestroy`가 없고 입력을 참조하지 않는다.
- `HexLayout.FromWorld`는 구현돼 있고 중심점 왕복만 테스트한다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Map/HexLayoutTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexLayoutTests.cs) | 수정(테스트 추가) |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapPointerInput.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapPointerInput.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(참조 연결) |

도메인 코드는 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant Input as MapPointerInput
    participant View as HexMapView
    participant Boot as MapBootstrap
    participant World as HexWorld (Domain)
    Input->>Input: 드래그 없이 뗌 → HandleClick
    Input->>View: TryPickTile(광선)
    View->>World: TryGetTile
    View-->>Input: 지도 안 좌표
    Input-->>Boot: TileClicked(좌표)
    Boot->>World: TryClaim(좌표)
    opt 획득됨
        World-->>View: TileClaimed(좌표)
        View->>World: GetExpandableTiles
        View->>View: 바뀐 타일만 바닥 갱신
    end
```

흐름은 세 구간이며 4장의 단계와 하나씩 대응한다.

1. **클릭 판정과 알림** — 입력이 드래그 없이 뗀 조작을 클릭으로 보고, 뗀 위치의 광선을 지도 뷰에 넘겨 좌표를 얻는다. 지도 안이면 "타일 클릭됨"을 낸다.
2. **임시 획득 요청** — 시작 담당이 이 이벤트를 받아 도메인에 획득을 요청한다(FR-012).
3. **화면 갱신** — 지도 뷰가 도메인의 "타일 획득됨"을 받아 획득한 타일과 강조가 바뀐 타일만 갱신한다(FR-009).

책임과 의존성:

- 클릭인지 드래그인지는 `MapPointerInput`이 판정한다. 도메인은 알지 못하고, Inspector로 참조한 지도 뷰에 픽킹을 맡긴다(사용자 결정).
- 픽킹은 `HexMapView`가 한다. 타일 크기, 윗면 높이, 지도 안인지 조회할 도메인 참조를 이미 갖고 있기 때문이다.
- 클릭을 도메인 획득으로 잇는 일은 `MapBootstrap`이 한다. HEX-3은 이 연결만 인구 조건 뒤로 옮기면 되고, 경제는 같은 이벤트를 따로 구독할 수 있다.
- 확장 가능 여부는 도메인만 판정한다. 시작 담당은 클릭된 좌표를 그대로 넘기고, 확장 가능하지 않으면 도메인이 상태 변경과 이벤트 없이 거부한다. Spec EC-003의 "획득을 요청하지 않는다"는 이 거부로 충족한다(Tasks T-019). 같은 규칙을 뷰 쪽에서 다시 검사하지 않는다(NFR-001).

구독은 모두 시작 시점(`Start`)에 끝나고, 클릭은 그 뒤의 `Update`에서만 생기므로 놓치는 이벤트가 없다.

## 4. 단계별 구현 가이드

### 4.1 클릭 판정과 알림 (흐름 1)

#### `HexLayoutTests` 수정

```csharp
[TestCase(0, 0), TestCase(2, -1), TestCase(-3, 2)]
public void FromWorld_PointJustInsideEdge_ReturnsSameCoord(int q, int r);
```

주어진 좌표의 중심에서 여섯 이웃 중심 쪽으로 각각 중심 간 거리의 0.49배만큼 떨어진 점을 만든다. 그 점을 좌표로 바꾼 결과가 원래 좌표와 같은지, 같은 점을 한 번 더 바꿔도 결과가 같은지 확인한다(AC-002).

#### `HexMapView` 수정

```csharp
public bool TryPickTile(Ray ray, out HexCoord coord);
```

1. 광선을 타일 윗면 높이의 수평 평면과 교차시킨다. 만나지 않으면 기본 좌표를 내보내고 거짓을 돌려준다.
2. 교차점을 타일 크기 기준으로 타일 좌표로 바꿔 내보낸다.
3. 그 좌표가 도메인 지도 안에 있는지를 돌려준다.

광선이 평면과 만나지 않는 경우는 VS-002의 지면 투영과 같은 이유(피치를 20°까지 낮출 수 있음)로 처리한다. 타일 사이 틈을 클릭하면 가까운 타일로 판정한다.

#### `MapPointerInput` 수정

클래스에 `[RequireComponent(typeof(Camera))]`를 붙이고 다음 멤버를 추가한다. `System`과 `Hexpanse.Domain.Map` 네임스페이스를 쓴다.

```csharp
[SerializeField] private HexMapView _mapView;

private Camera _camera;

/// <summary>지도 안의 타일을 클릭했을 때 그 좌표를 알린다.</summary>
public event Action<HexCoord> TileClicked;

private void Awake();
private void HandleClick(Vector2 screenPosition);
```

`Awake`는 같은 오브젝트의 카메라를 찾아 보관한다.

`HandleClick`:

1. 화면 위치를 지나는 카메라 광선으로 타일 좌표를 판정한다(`HexMapView.TryPickTile`). 지도 안의 타일이 아니면 종료한다(EC-002).
2. 그 좌표로 "타일 클릭됨"을 낸다.

`UpdateDrag` (최종, VS-002의 순서를 바꾼다):

1. 누르고 있지 않은 상태라면
   1. 이번 프레임에 왼쪽 버튼이 눌리지 않았거나 포인터가 UI 위라면 종료한다(`IsPointerOverUi`).
   2. 현재 포인터 위치를 누른 위치와 직전 위치로 기록하고, 누름 상태를 켜고 드래그 상태를 끈다. 종료하지 않고 다음 단계로 이어 간다.
2. 현재 포인터 위치를 읽는다.
3. 아직 드래그가 아니고 누른 위치에서 현재 위치까지가 임계값 이상이면 드래그 상태를 켠다.
4. 왼쪽 버튼이 더 이상 눌려 있지 않다면
   1. 이번 프레임에 뗐고 드래그 중이 아닌지를 기록한다.
   2. 누름을 끝낸다(`EndPress`).
   3. 기록한 조건이 참이면 현재 포인터 위치로 클릭을 처리한다(`HandleClick`).
   4. 종료한다.
5. 드래그 중이라면 직전 위치에서 현재 위치로 카메라를 옮기고(`MapCameraRig.Pan`), 직전 위치를 현재 위치로 바꾼다.

드래그 판정(3)이 뗌 처리(4)보다 먼저 오는 이유는, 임계값 이상의 이동과 뗌이 같은 프레임에 들어온 빠른 드래그를 클릭으로 처리하지 않기 위해서다. 1에서 종료하지 않는 이유는, 프레임이 끊겨 누름과 뗌이 같은 프레임에 들어온 짧은 클릭을 잃지 않기 위해서다. 이때는 뗀 위치만 알 수 있어 그 위치의 클릭으로 본다.

드래그였던 조작은 뗀 위치가 타일 위여도 클릭이 아니다(EC-001). 뗌 신호 없이 버튼이 풀린 경우와 포커스를 잃어 누름이 끝난 경우도 클릭이 아니다(EC-010). 누름을 먼저 끝내는 이유는 이벤트 구독자에서 예외가 나도 누름 상태가 남지 않게 하기 위해서다.

#### 씬 구성 (Unity 에디터 작업)

`SampleScene`의 `Main Camera`에 있는 `MapPointerInput`의 지도 뷰 필드에 `Map` 오브젝트의 `HexMapView`를 연결한다.

### 4.2 임시 획득 요청 (흐름 2)

#### `MapBootstrap` 수정

```csharp
[SerializeField] private MapPointerInput _pointerInput;

private void OnTileClicked(HexCoord coord);
private void OnDestroy();
```

`OnTileClicked`는 클릭된 좌표의 획득을 도메인에 요청하고 결과는 쓰지 않는다. 화면 반영은 도메인 이벤트로 한다. HEX-3에서 인구 조건 판정 뒤로 옮길 임시 연결이라는 주석을 남긴다.

`Start` (최종): 기존 다섯 단계(VS-002 4.1) 뒤에, 입력의 "타일 클릭됨"을 구독하는 단계를 추가한다. 처리는 `OnTileClicked`가 맡는다.

`OnDestroy`는 그 구독을 해제한다.

#### 씬 구성 (Unity 에디터 작업)

`Map` 오브젝트의 `MapBootstrap`에 있는 입력 필드에 `Main Camera`의 `MapPointerInput`을 연결하고 씬을 저장한다.

### 4.3 화면 갱신 (흐름 3)

#### `HexMapView` 수정

```csharp
private readonly Dictionary<HexCoord, HexTileView> _tiles = new();

private void RefreshBaseMaterial(HexCoord coord);
private void OnTileClaimed(HexCoord coord);
```

`CreateTile`은 기존 처리 끝에서 만든 타일 뷰를 좌표를 키로 사전에 넣는다.

`RefreshBaseMaterial`:

1. 사전에서 그 좌표의 타일 뷰를 찾는다. 없으면 종료한다.
2. 도메인 상태로 정한 바닥 머티리얼을(`GetBaseMaterial`) 타일 뷰에 적용한다(`HexTileView.SetBaseMaterial`).

타일 뷰가 없는 경우는 1장의 임시 상태에서 실제로 생긴다. 새 링의 타일이 확장 가능해지거나 클릭으로 획득될 수 있는데 화면에는 아직 없기 때문이다.

`OnTileClaimed`:

1. 도메인의 현재 확장 가능 타일을 새 집합으로 조회한다.
2. 이전 집합과 새 집합 중 한쪽에만 있는 좌표를 바뀐 좌표로 모은다.
3. 보관 중인 확장 가능 집합을 새 집합의 내용으로 바꾼다.
4. 획득한 좌표의 바닥을 갱신한다(`RefreshBaseMaterial`).
5. 바뀐 좌표마다 바닥을 갱신한다(`RefreshBaseMaterial`).

바닥 머티리얼 결정이 보관 중인 집합을 읽으므로 3은 4와 5보다 먼저 와야 한다. 자원 표식은 건드리지 않아 그대로 유지된다.

`Bind` (최종): 기존 처리로 모든 타일을 만든 뒤, 도메인의 "타일 획득됨"을 구독하는 단계를 추가한다. 처리는 `OnTileClaimed`가 맡는다.

`OnDestroy` (최종): 연결된 도메인이 있으면 그 구독을 해제한 뒤, 기존대로 공유 메시를 정리한다. 기획 데이터가 잘못돼 시작이 예외로 중단되면 도메인 없이 파괴될 수 있으므로 이 확인을 둔다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp(`script_recompile_status`, `test_run`, `editor_playmode_start`/`stop`, `script_eval`, `console_get`).

"좌표 클릭"은 `script_eval`에서 다음을 뜻한다. 그 타일 중심의 윗면(y = 0.3) 위치를 `Camera.main.WorldToScreenPoint`로 화면 점으로 바꾸고, `MapPointerInput.HandleClick`을 리플렉션으로 호출한다. 도메인은 `MapBootstrap`의 `_world`를 리플렉션으로 읽는다. "강조 집합"은 바닥 공유 머티리얼이 확장 가능 머티리얼인 타일 뷰의 좌표 집합이다. S-03~S-07은 한 번의 Play에서 순서대로 실행하고, 시작할 때 `TileClicked` 횟수와 좌표를 기록하는 구독을 붙인다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4.3까지 작성, 씬 연결 완료 | 재컴파일, 씬 참조 조회 | 컴파일 오류 0. 입력의 지도 뷰, 시작 담당의 입력 참조가 비어 있지 않다 | `script_recompile_status`, `script_eval` |
| S-02 | S-01 통과 | EditMode 전체 실행 | 기존 100개와 새 TestCase 3개, 합계 103개 통과(AC-002) | `test_run` |
| S-03 | Play 시작 직후 | 지도 밖 (6, 0) 클릭 | `TileClicked` 0회. 소유 타일 1개, 강조 집합 6개 그대로(EC-002, AC-009) | `script_eval` |
| S-04 | S-03 뒤 | 소유 타일 (0, 0), 비인접 타일 (3, 0) 클릭 | `TileClicked`가 두 좌표로 1회씩. 소유 타일 1개, 강조 집합 6개 그대로(EC-003, EC-004, AC-009) | `script_eval` |
| S-05 | S-04 뒤 | 수도 이웃 (1, 0) 클릭 | `TileClicked` 1회. (1, 0) 바닥이 국가 머티리얼이고 표식의 활성 상태와 머티리얼은 클릭 전과 같다. 강조 집합이 도메인 확장 가능 타일과 같고 8개다(AC-006) | `script_eval` |
| S-06 | S-05 뒤 | (2, 0), (3, 0) 클릭 | (2, 0)은 클릭 전 표식이 켜진 나무 타일이고, 획득 뒤 바닥은 국가 머티리얼, 표식은 켜진 채 같은 머티리얼이다(AC-006 표식 유지). 도메인 반지름 5, 타일 뷰 61개 그대로. 강조 집합이 도메인 확장 가능 타일과 같고 12개다 | `script_eval` |
| S-07 | S-06 뒤 | (4, 0), (5, 0) 클릭 | 두 타일 모두 도메인에서 소유 상태다. 타일 뷰 61개 그대로이고, 강조 집합이 도메인 확장 가능 타일 중 타일 뷰가 있는 것과 같고 11개다 | `script_eval` |
| S-08 | Play 중·종료 후 | 콘솔 조회 | 오류·예외 0 | `console_get` |

수동 확인 (사용자 결정에 따라 포함):

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| M-01 [수동 확인] | Play 중 | 강조된 타일을 실제로 클릭한다 | 커서 아래 타일이 국가색이 되고 강조가 옮겨 간다 | Game 뷰 관찰 |
| M-02 [수동 확인] | Play 중 | 지도를 끌다가 강조된 타일 위에서 뗀다 | 타일이 획득되지 않는다(AC-008) | Game 뷰 관찰 |
| M-03 [수동 확인] | Play 중 | 이동·줌한 뒤 강조된 타일들을 빠르게 연달아 클릭한다 | 클릭한 타일이 모두 획득되고 지도는 움직이지 않는다 | Game 뷰 관찰 |
| M-04 [수동 확인] | Play 중(에디터와 Web 빌드 양쪽) | 화면 가장자리에 걸친 강조 타일에서, 가장자리 8픽셀 안쪽을 누른 채 창 밖으로 나가 뗀다 | 타일이 획득되지 않는다(EC-010) | Game 뷰 관찰 |
| M-05 [수동 확인] | Play 중 | 강조된 타일을 누르자마자 빠르게 튕기며 뗀다 | 타일이 획득되지 않는다(EC-001) | Game 뷰 관찰 |
| M-06 [수동 확인] | Play 중 | 강조된 타일을 누르고 8픽셀 미만으로 움직인 뒤 뗀다 | 타일이 획득되고 지도는 움직이지 않는다 | Game 뷰 관찰 |
| M-07 [수동 확인] | Play 중, `Application.targetFrameRate`를 10으로 낮춤(VSync 끔) | 강조된 타일들을 짧게 클릭한다 | 클릭한 타일이 모두 획득된다 | Game 뷰 관찰 |

M-04 메모: 창 밖에서 뗄 때 플랫폼에 따라 포인터 위치가 창 안에 멈춘 채 뗌 신호만 올 수 있는지는 확인되지 않았다. M-04가 실패하면 화면 밖 위치를 클릭에서 제외하는 대안을 검토한다.

자체 검증 범위 밖: AC-012(뷰 코드에 규칙 계산이 없음)는 코드 리뷰로 확인한다. 기둥 옆면을 클릭하면 윗면 높이 기준으로 판정되는데(ADR-002), 이것이 어색하지 않은지는 M-01에서 사용자가 함께 본다.
