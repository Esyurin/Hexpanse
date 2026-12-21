# HexMapView Design — VS-002 카메라로 지도 둘러보기

Level 2

공유 구조와 기존 코드 분석은 개요 문서 `HexMapViewDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

마우스 왼쪽 버튼을 누른 채 끌면 지도가 커서를 따라 이동하고, 휠로 줌한다. 이동은 지도 경계 원 안에서, 줌은 최소·최대 거리 안에서만 바뀐다.

- 요구사항: FR-014, FR-015, FR-016 / EC-006, EC-007, EC-009, EC-010(드래그 종료)
- 완료 조건: AC-010
- 시작 조건: VS-001의 시작 흐름이 끝나 지도와 카메라가 배치된 상태
- 정상 동작: 누른 곳에서 8픽셀 이상 움직이면 드래그가 시작되고, 드래그를 시작한 지면 점이 커서 아래에 머문다. 휠 한 칸마다 거리가 1.15배씩 줄거나 는다.
- 종료 조건: 버튼을 떼거나, 버튼이 눌려 있지 않은 것으로 보고되거나, 창이 포커스를 잃으면 드래그가 끝난다.
- 제외: 클릭 판정과 타일 획득(VS-003), 링 확장 시 한계 갱신 호출(VS-004), 터치·키보드 입력, 감쇠, 창 크기가 바뀔 때 최대 거리 재계산.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (2026-12-21, `feature/hex-map-view` 브랜치, VS-001 구현 후):

- `MapCameraRig`(Main Camera에 붙어 있음)는 `[SerializeField, Range(20f, 85f)] float _pitch = 55f`, `[SerializeField, Min(1f)] float _startDistance = 16f`, private `Vector3 _pivot`, `float _distance`, `public void ResetView()`, `private void Apply()`를 가진다. `Apply`는 피치 회전과 거리로 위치·회전을 정한다. 방위각은 0이다.
- `MapBootstrap.Start`는 기획 데이터 생성 → 도메인 새 게임 생성(`_world` 필드에 보관) → `HexMapView.Bind` → `MapCameraRig.ResetView` 순서로 실행한다. `_mapView`, `_cameraRig`를 직렬화 참조로 가진다.
- `HexMapView`의 타일 크기는 `[SerializeField, Min(0.1f)] private float _tileSize = 1f`이고 외부에 공개되지 않는다.
- `HexWorld.Radius`로 현재 지도 반지름을 얻는다. 시작 반지름은 4다.
- Main Camera는 원근 투영, FOV 60이다. 씬에 EventSystem이나 UI가 없다.
- `Hexpanse.Game.asmdef`는 `Hexpanse.Domain`, `Hexpanse.Network`, `UniTask`, `Unity.InputSystem`을 참조한다. `UnityEngine.UI`(uGUI, `EventSystem` 포함)는 참조하지 않는다. `com.unity.ugui` 2.0.0, `com.unity.inputsystem` 1.20.0이 설치돼 있고, 입력 처리 방식은 Input System 전용이다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Game/Map/MapCameraRig.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapCameraRig.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정(프로퍼티 추가) |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapPointerInput.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapPointerInput.cs) | 신규 |
| `Assets/_Project/01_Scripts/Game/Hexpanse.Game.asmdef` | 수정(참조 추가) |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정 |

도메인 코드와 테스트는 바꾸지 않는다. 새 EditMode 테스트도 없다. 리그는 `Camera`가 필요한 MonoBehaviour라서 Play 모드 상태 조회로 검증한다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant Boot as MapBootstrap
    participant Rig as MapCameraRig
    participant Input as MapPointerInput
    participant Mouse as Mouse (Input System)
    Boot->>Rig: ResetView
    Boot->>Rig: SetMapRadius(world.Radius, mapView.TileSize)
    loop 매 프레임
        Input->>Mouse: 버튼·위치·휠 읽기
        alt 드래그 중
            Input->>Rig: Pan(이전 위치, 현재 위치)
        end
        alt 휠 값 있음
            Input->>Rig: Zoom(휠 값)
        end
    end
```

흐름은 세 구간이다.

1. **시작 시 한계 설정** — `MapBootstrap.Start`가 카메라를 시작 시점으로 놓은 뒤, 현재 지도 반지름과 타일 크기로 리그의 이동·줌 한계를 정한다(`MapCameraRig.SetMapRadius`). 한계를 정하면서 현재 피벗·거리를 그 안으로 제한한다. 가로 화면(화면 비율 1 이상)에서 최대 거리는 약 15.86이라 시작 거리 16은 최대 거리로 줄어든 채 시작한다. 피벗은 원점 그대로다.
2. **드래그 이동** — `MapPointerInput.Update`가 왼쪽 버튼의 누름·이동·뗌을 읽고, 드래그 중이면 프레임마다 이전 위치와 현재 위치를 리그에 넘긴다(`MapCameraRig.Pan`).
3. **휠 줌** — 같은 `Update`에서 휠 값이 있으면 리그에 넘긴다(`MapCameraRig.Zoom`).

`MapBootstrap.Start`는 모든 컴포넌트의 첫 `Update`보다 먼저 실행된다. 그래서 입력이 리그를 처음 호출하기 전에 한계가 정해져 있다. 별도 실행 순서 설정이나 준비 완료 검사는 두지 않는다.

상태 소유권:

- `MapCameraRig`는 피벗, 거리와 함께 이 VS에서 추가하는 경계 원 반지름, 최대 거리를 소유한다. 경계·한계 계산과 제한은 모두 리그 안에서 한다. 입력은 화면 좌표와 휠 값만 넘긴다.
- `MapPointerInput`은 누름 여부, 드래그 여부, 누른 위치, 직전 위치를 소유한다. VS-003에서 클릭과 드래그를 구분할 때 이 상태를 쓴다.
- 입력 → 리그 연결은 같은 오브젝트(Main Camera)의 Inspector 참조로 한다(사용자 결정). `MapBootstrap`은 입력을 알지 못한다.

한계 계산 (ADR-003의 구체 수치):

- 경계 원 반지름 = 지도 반지름 × √3 × 타일 크기. 수도에서 가장 먼 꼭짓점 타일 중심까지의 거리다. 반지름 4, 타일 크기 1에서 약 6.928이다. 육각형 지도를 외접원으로 근사하므로 변 중앙 쪽은 경계가 조금 넉넉하다(ADR-003 감수 사항).
- 최대 거리 = (경계 원 반지름 + 타일 크기) ÷ sin(반각). 반각은 세로 FOV의 절반과 가로 FOV의 절반 중 작은 쪽이다. 피벗을 중심으로 지도 전체를 감싸는 구가 화면에 들어오는 거리다. 반지름 4, FOV 60, 가로 화면(화면 비율 1 이상)에서는 가로 반각이 세로 반각 이상이므로 반각 30°, 최대 거리 약 15.856이다. 반각이 30° 이하이므로 반지름 1에서도 최대 거리(약 5.46)는 최소 거리 5보다 크다.
- 최소 거리 5, 휠 한 칸 배율 1.15, 드래그 임계값 8픽셀. 모두 Inspector 값이다.
- 휠은 값의 부호만 쓴다. 브라우저와 플랫폼마다 휠 값의 크기가 다르기 때문이다. 트랙패드처럼 여러 프레임에 걸쳐 작은 값이 들어오면 프레임마다 한 칸씩 줌한다.

실패 처리:

- 화면 점을 지면에 투영하지 못하면 이동하지 않는다. 피치는 Inspector에서 20°까지 낮출 수 있고, 그러면 화면 위쪽 광선이 지면에 닿지 않는다. 이때 투영하지 못한 값으로 피벗을 옮기면 피벗이 무한대나 잘못된 값이 된다.
- 마우스 장치가 없으면 입력을 처리하지 않는다. 마우스 없는 브라우저(모바일 Web)에서는 매 프레임 예외가 나기 때문이다.
- 씬 참조와 `Camera` 컴포넌트는 Unity 구성 계약으로 본다. `Camera`는 `[RequireComponent]`로 보장한다.

## 4. 단계별 구현 가이드

### 4.1 시작 시 한계 설정 (흐름 1)

#### `MapCameraRig` 수정

추가할 선언이다. 기존 `_pitch`, `_startDistance`, `_pivot`, `_distance`, `ResetView`, `Apply`는 그대로 둔다.

```csharp
using UnityEngine;

namespace Hexpanse.Game.Map
{
    [RequireComponent(typeof(Camera))]
    public sealed class MapCameraRig : MonoBehaviour
    {
        // 기존 필드 (_pitch, _startDistance)
        [SerializeField, Min(0.1f)] private float _minDistance = 5f;
        [SerializeField, Min(1.01f)] private float _zoomStepFactor = 1.15f;

        private Camera _camera;
        // 기존 필드 (_pivot, _distance)
        private float _boundaryRadius;
        private float _maxDistance;

        private void Awake();
        public void SetMapRadius(int radius, float tileSize);
        private float CalculateMaxDistance(float enclosingRadius);
        private void ClampAndApply();
        // 기존 메서드 (ResetView, Apply)
    }
}
```

`[RequireComponent(typeof(Camera))]`를 클래스에 붙인다. 리그는 Main Camera에 있으므로 기존 씬 구성은 이 조건을 이미 만족한다.

`Awake`는 같은 오브젝트의 카메라 컴포넌트를 찾아 보관한다.

`CalculateMaxDistance`는 지도를 감싸는 구의 반지름을 받아, 그 구가 화면에 들어오는 거리를 돌려준다.

1. 카메라의 세로 FOV 절반을 구한다.
2. 그 값과 카메라의 화면 비율로 가로 FOV 절반을 구한다. 세로 반각의 탄젠트에 화면 비율을 곱한 값의 아크탄젠트다.
3. 둘 중 작은 반각의 사인으로 구의 반지름을 나눈 값을 돌려준다.

화면 비율은 호출 시점의 값을 쓴다. 창 크기가 바뀌어도 다시 계산하지 않는다(제외 범위).

`ClampAndApply`는 피벗을 원점 중심, 경계 원 반지름 안으로 제한한다. 지면 위 점이라 y가 0이므로 길이만 제한하면 된다. 거리는 최소 거리와 최대 거리 사이로 제한한다. 그다음 카메라 배치를 반영한다(`Apply`).

`SetMapRadius`:

1. 지도 반지름에 √3과 타일 크기를 곱해 경계 원 반지름으로 저장한다.
2. 경계 원 반지름에 타일 크기를 더한 구의 반지름으로 최대 거리를 구해 저장한다(`CalculateMaxDistance`).
3. 현재 피벗과 거리를 새 한계 안으로 제한하고 배치를 반영한다(`ClampAndApply`).

피벗과 거리를 다른 값으로 바꾸지 않는다. VS-004에서 링이 늘 때도 이 메서드를 그대로 호출해 위치·줌을 유지한다(FR-017).

#### `HexMapView` 수정

타일 크기를 읽기 전용으로 공개한다.

```csharp
public float TileSize => _tileSize;
```

#### `MapBootstrap` 수정

`Start` (최종):

1. 기획 데이터를 만든다(`CreateConfig`).
2. 인스펙터 시드와 그 기획 데이터로 도메인 새 게임을 만들어 보관한다.
3. 그 지도로 화면을 그린다(`HexMapView.Bind`).
4. 카메라를 수도를 바라보는 시작 시점으로 놓는다(`MapCameraRig.ResetView`).
5. 도메인 지도의 현재 반지름과 지도 뷰의 타일 크기로 카메라 한계를 정한다(`MapCameraRig.SetMapRadius`).

4와 5의 순서가 중요하다. 시작 시점으로 놓기가 거리를 시작 거리로 되돌리므로, 한계 설정이 그 뒤에 와야 시작 거리가 최대 거리를 넘지 않는다.

### 4.2 드래그 이동 (흐름 2)

#### `MapCameraRig` 수정

```csharp
public void Pan(Vector2 screenFrom, Vector2 screenTo);
private bool TryProjectToGround(Vector2 screenPoint, out Vector3 groundPoint);
```

`TryProjectToGround`는 화면 점을 지나는 카메라 광선을 만들어 y = 0 지면 평면과 교차시킨다. 교차하면 교점을 내보내고 참을 돌려준다. 광선이 지면과 만나지 않으면 거짓을 돌려준다.

`Pan`:

1. 시작 화면 점을 지면에 투영한다(`TryProjectToGround`). 실패하면 종료한다.
2. 끝 화면 점을 지면에 투영한다(`TryProjectToGround`). 실패하면 종료한다.
3. 시작 지면 점에서 끝 지면 점을 뺀 만큼 피벗을 옮긴다.
4. 피벗과 거리를 한계 안으로 제한하고 배치를 반영한다(`ClampAndApply`).

두 점을 같은 카메라 상태에서 투영하고 카메라는 평행 이동만 하므로, 이동 뒤 끝 화면 점 아래에는 원래 시작 지면 점이 온다. 경계에 막히면 그만큼 덜 움직인다.

#### `Hexpanse.Game.asmdef` 수정

`references`에 `UnityEngine.UI`를 추가한다. `EventSystem`이 이 어셈블리에 있다.

#### `MapPointerInput` (신규)

```csharp
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 마우스 입력을 읽어 카메라 리그에 드래그 이동·휠 줌을 전달한다.
    /// </summary>
    public sealed class MapPointerInput : MonoBehaviour
    {
        [SerializeField] private MapCameraRig _cameraRig;
        [SerializeField, Min(0f)] private float _dragThreshold = 8f;

        private bool _isPressing;
        private bool _isDragging;
        private Vector2 _pressPosition;
        private Vector2 _lastPosition;

        private static bool IsPointerOverUi();
        private void EndPress();
        private void UpdateDrag(Mouse mouse);
        private void Update();
        private void OnApplicationFocus(bool hasFocus);
    }
}
```

드래그 임계값의 단위는 화면 픽셀이다.

`IsPointerOverUi`는 현재 이벤트 시스템이 있고 포인터가 UI 오브젝트 위에 있으면 참을 돌려준다. 지금은 씬에 이벤트 시스템이 없어 항상 거짓이다. UI가 생기면 별도 수정 없이 EC-009를 처리한다. 이 검사는 `Update` 안에서만 부른다. Input System 콜백 안에서 부르면 정확하지 않다.

`EndPress`는 누름 상태와 드래그 상태를 모두 끈다.

`UpdateDrag`:

1. 누르고 있지 않은 상태라면
   1. 이번 프레임에 왼쪽 버튼이 눌리지 않았거나 포인터가 UI 위라면 종료한다(`IsPointerOverUi`).
   2. 현재 포인터 위치를 누른 위치와 직전 위치로 기록하고, 누름 상태를 켜고 드래그 상태를 끈 뒤 종료한다.
2. 누르고 있는 상태에서 왼쪽 버튼이 더 이상 눌려 있지 않다면 누름을 끝내고 종료한다(`EndPress`). 이번 프레임에 뗀 경우와, 창 밖에서 떼어 뗌 신호 없이 눌리지 않은 상태로 보고되는 경우를 모두 이 조건으로 처리한다(EC-010).
3. 현재 포인터 위치를 읽는다.
4. 아직 드래그가 아니고 누른 위치에서 현재 위치까지가 임계값 이상이면 드래그 상태를 켠다. 직전 위치는 아직 누른 위치이므로, 다음 단계의 첫 이동이 누른 곳부터 현재 위치까지를 한꺼번에 따라잡는다.
5. 드래그 중이라면 직전 위치에서 현재 위치로 카메라를 옮기고(`MapCameraRig.Pan`), 직전 위치를 현재 위치로 바꾼다.

임계값 미만으로 움직이다 떼면 카메라는 움직이지 않는다. VS-003에서 이 경우를 클릭으로 처리한다.

`Update` (이 단계):

1. 현재 마우스 장치가 없으면 종료한다.
2. 그 마우스로 드래그를 처리한다(`UpdateDrag`).

휠 처리는 4.3에서 추가한다.

`OnApplicationFocus`는 포커스를 잃었을 때 누름을 끝낸다(`EndPress`). 버튼을 누른 채 다른 창으로 전환하면 뗌 신호가 오지 않을 수 있기 때문이다(EC-010).

#### 씬 구성 (Unity 에디터 작업)

`SampleScene`의 `Main Camera`에 `MapPointerInput`을 추가하고, 카메라 리그 필드에 같은 오브젝트의 `MapCameraRig`를 연결한다. `MapCameraRig`의 새 필드(최소 거리 5, 줌 배율 1.15)는 기본값 그대로 둔다. 씬을 저장한다.

### 4.3 휠 줌 (흐름 3)

#### `MapCameraRig` 수정

```csharp
public void Zoom(float scrollDelta);
```

`Zoom`:

1. 휠 값이 0이면 종료한다.
2. 휠 값이 양수(위로 굴림)면 거리를 줌 배율로 나누고, 음수면 줌 배율을 곱한다.
3. 피벗과 거리를 한계 안으로 제한하고 배치를 반영한다(`ClampAndApply`).

한계에 닿은 상태에서 계속 굴려도 제한 단계가 같은 값으로 되돌린다(EC-006).

#### `MapPointerInput` 수정

```csharp
private void UpdateZoom(Mouse mouse);
```

`UpdateZoom`:

1. 마우스 휠의 세로 값을 읽는다.
2. 값이 0이거나 포인터가 UI 위라면 종료한다(`IsPointerOverUi`).
3. 그 값으로 카메라를 줌한다(`MapCameraRig.Zoom`).

`Update` (최종):

1. 현재 마우스 장치가 없으면 종료한다.
2. 그 마우스로 드래그를 처리한다(`UpdateDrag`).
3. 그 마우스로 휠 줌을 처리한다(`UpdateZoom`).

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp(`script_recompile_status`, `test_run`, `editor_playmode_start`/`stop`, `script_eval`, `console_get`). Game 뷰는 가로 화면(화면 비율 1 이상)으로 둔다. 화면 중앙과 픽셀 오프셋은 `Camera.main.pixelWidth`·`pixelHeight`로 계산한다(에디터 쪽 `Screen` 크기는 Game 뷰가 아닐 수 있다). 리그의 피벗과 거리는 private이므로 카메라에서 계산한다. 피벗은 `Camera.main.ViewportPointToRay(0.5, 0.5)`와 y = 0 평면의 교점이고, 거리는 카메라 위치와 그 교점 사이 거리다. 리그 메서드는 `script_eval`로 `Camera.main.GetComponent<MapCameraRig>()`에서 직접 호출한다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 모든 스크립트 작성 후 | 재컴파일 | 컴파일 오류 0 | `script_recompile_status`, `console_get` |
| S-02 | S-01 통과 | EditMode 전체 실행 | 기존 100개 모두 통과 | `test_run` |
| S-03 | 씬 구성 완료 | Play 시작 후 1프레임 이상 대기 | `Camera.main.aspect` ≥ 1. 피벗 (0, 0, 0)(±0.01), 거리 15.856(±0.01), 카메라 x축 회전 55°(±0.01). Main Camera에 `MapPointerInput`이 있고 리그 참조가 같은 오브젝트의 `MapCameraRig`다 | `script_eval`로 교점·거리·회전 계산, 컴포넌트 참조 조회 |
| S-04 | S-03 상태 | 화면 중앙의 지면 교점 G를 기록하고, 화면 중앙에서 오른쪽 100픽셀 점으로 `Pan` 호출 | 호출 뒤 오른쪽 100픽셀 점의 지면 교점이 G와 같다(±0.01). 거리는 변하지 않는다 | `script_eval`로 `ScreenPointToRay` 교점 계산, `Pan` 호출, 다시 계산 |
| S-05 | S-04 뒤 | 화면 중앙에서 왼쪽 5000픽셀로 `Pan` 호출 (EC-007) | 피벗 길이 6.928(±0.01), 피벗 x > 0, 거리 불변 | `script_eval` |
| S-06 | S-05 뒤 | 같은 방향으로 `Pan`을 10회 더 호출 | 피벗 길이 6.928(±0.01) 유지 | `script_eval` |
| S-07 | Play 재시작 후 S-03 상태 | `Zoom(1)` 1회 | 거리 15.856 ÷ 1.15 = 13.788(±0.01) | `script_eval` |
| S-08 | S-07 뒤 | `Zoom(1)` 20회 (EC-006) | 거리 5(±0.01) | `script_eval` |
| S-09 | S-08 뒤 | `Zoom(-120)` 30회 (EC-006, 값 크기 무시) | 거리 15.856(±0.01). 한 번 호출 때마다 거리가 1.15배를 넘게 바뀌지 않는다 | `script_eval`로 매 호출 후 거리 기록 |
| S-10 | S-09 뒤 | `Zoom(0)` 1회 | 거리 불변 | `script_eval` |
| S-11 | S-10 뒤 | 화면 중앙에서 왼쪽 5000픽셀로 `Pan`을 호출해 피벗 길이 6.928(±0.01)을 확인한다. 그다음 `SetMapRadius(5, 1)` 호출 후, 화면 중앙에서 왼쪽 5000픽셀로 `Pan` 호출 | 한계 설정 직후 피벗·거리가 호출 전과 같다(±0.01). 이동 뒤 피벗 길이 8.660(±0.01) | `script_eval` |
| S-12 | Play 중·종료 후 | 콘솔 조회 | 오류·예외 0 | `console_get` |

수동 확인 (사용자 요청에 따라 포함):

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| M-01 [수동 확인] | Play 중 | 지도 위에서 왼쪽 버튼을 누르고 천천히 끈다 | 누른 지점의 타일이 커서 아래에 머문 채 지도가 움직인다 | Game 뷰 관찰 |
| M-02 [수동 확인] | Play 중 | 한 방향으로 계속 끈다 | 지도 가장자리 근처에서 더 이상 움직이지 않는다 | Game 뷰 관찰 |
| M-03 [수동 확인] | Play 중 | 휠을 끝까지 위·아래로 굴린다 | 가까이와 멀리에서 각각 멈추고, 가장 멀 때 지도 전체가 보인다 | Game 뷰 관찰 |
| M-04 [수동 확인] | Play 중 | 누른 뒤 8픽셀 미만으로만 움직이고 뗀다 | 카메라가 움직이지 않는다 | Game 뷰 관찰 |
| M-05 [수동 확인] | Play 중(에디터와 Web 빌드 양쪽) | 누른 채 Game 뷰 밖으로 나가 떼고, 버튼을 누르지 않은 채 다시 Game 뷰로 돌아와 움직인다 | 돌아온 뒤 커서를 움직여도 지도가 따라오지 않는다 | Game 뷰 관찰 |

M-05 메모: 창 밖에서 뗀 신호가 Input System에 전달되는지는 에디터와 Web에서 확인되지 않았다. 에디터에서는 Game 뷰를 벗어나는 것만으로 포커스가 바뀌지 않을 수 있다. M-05가 실패하면 포인터가 화면 밖으로 나가면 누름을 끝내는 대안을 검토한다.

자체 검증 범위 밖: EC-009(UI 위 입력 무시)는 씬에 이벤트 시스템과 UI가 없어 이 VS에서는 확인하지 않는다. UI가 생기는 작업에서 확인한다. 드래그·줌 속도가 적당한지 같은 조작감은 사람이 판단해야 하므로 M-01~M-03에서 사용자가 함께 본다.
