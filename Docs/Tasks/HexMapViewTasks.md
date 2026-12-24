# HexMapView Tasks

## Status

Draft

## References

- Spec: `Docs/Specs/HexMapViewSpec.md`
- ADR: `Docs/ADR/HexMapView/001-TileRendering.md`, `Docs/ADR/HexMapView/002-HexLayoutAndPicking.md`, `Docs/ADR/HexMapView/003-CameraRig.md`
- 기존 ADR: `Docs/ADR/HexMap/003-DomainEventNotification.md`
- 노션 작업 보드: HEX-2 「육각 맵 렌더링과 카메라 (Game)」

## Slice Overview

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 고정 시드 지도를 화면에 그리기 | - | Done |
| VS-002 | 카메라로 지도 둘러보기 | VS-001 | Done |
| VS-003 | 클릭으로 영토 넓히기 | VS-002 | Done |
| VS-004 | 링 확장을 화면에 반영 | VS-003 | Done |
| VS-005 | 저장 데이터로 시작하기 | VS-004 | Done |

분해 기준: 플레이어가 확인할 수 있는 동작 순서(보기 → 둘러보기 → 클릭으로 넓히기 → 지도 성장 → 저장 상태로 시작)로 나눴다. VS-003은 클릭/드래그 구분이 VS-002의 드래그 처리 위에 올라가므로 VS-002 뒤에 둔다. VS-005는 복원 실패 때 VS-002·VS-003의 입력을 끄고, 복원 뒤 링 확장(VS-004)까지 확인하므로 마지막에 둔다. 권장 순서는 VS-001 → VS-002 → VS-003 → VS-004 → VS-005다.

파일 위치(공통):
- 코드: `Assets/_Project/01_Scripts/Game/Map/`, 네임스페이스 `Hexpanse.Game.Map`
- 테스트: `Assets/_Project/01_Scripts/Tests/EditMode/Map/`, 네임스페이스 `Hexpanse.Tests.EditMode.Map`
- 머티리얼: `Assets/_Project/03_Art/Materials/Map/`
- 씬: `Assets/_Project/00_Scenes/SampleScene.unity`
- Play 모드 확인은 unity-editor-mcp(`editor_playmode_*`, `capture_game_view`, `script_eval`)로 하고, 사용자 확인이 필요한 조작(드래그·휠)은 체크리스트로 남긴다.

## Enabler Tasks

없음. `HexLayout`과 테스트 어셈블리 참조 변경은 VS-001에서 처음 쓰므로 VS-001 안에 둔다.

## Vertical Slices

### VS-001. 고정 시드 지도를 화면에 그리기

**Goal**
- Play를 누르면 고정 시드·기본 기획 데이터로 만든 새 게임 지도가 사선 카메라 화면에 그려지고, 타일 상태(기본/국가, 수도, 자원 등급, 확장 가능)가 구분된다.

**Outcome**
- Play 모드에서 61타일 지도가 보인다. `HexLayout` EditMode 테스트가 통과한다.

**Requirements**
- FR-001, FR-003, FR-004(새 게임), FR-005~FR-008, FR-013, FR-018 / NFR-002(왕복)
- AC-001, AC-003, AC-004, AC-005

**Dependencies**
- ADR-001, ADR-002, ADR-003(초기 카메라 배치만)

**Scope**
- 포함: 좌표 변환, 육각 기둥 메시, 타일 표시, 지도 뷰 초기 그리기, 시작 담당(고정 시드·기본 기획 데이터), 고정 사선 카메라 초기 배치
- 제외: 카메라 조작(VS-002), 픽킹·클릭·이벤트 갱신(VS-003), 링 추가 반영(VS-004), 복원 시작(VS-005)

**Implementation Tasks**
- [x] T-001. `HexLayout` 정적 클래스 (ADR-002)
  - `Vector3 ToWorld(HexCoord coord, float size)`: pointy-top. x = size·√3·(q + r/2), z = −size·1.5·r, y = 0. (0,0) → 원점.
  - `HexCoord FromWorld(Vector3 position, float size)`: 분수 axial을 구한 뒤 cube 반올림. y는 무시한다.
  - 반올림은 세 성분을 각각 반올림하고 오차가 가장 큰 성분을 나머지로 다시 계산한다.
- [x] T-002. 테스트 어셈블리 참조 추가
  - `Hexpanse.Tests.EditMode.asmdef`의 `references`에 `Hexpanse.Game`을 추가한다.
- [x] T-003. `HexLayoutTests`
  - AC-001: 반지름 6 이내 모든 좌표의 `FromWorld(ToWorld(c))` == c.
  - AC-003: (0,0)과 (1,0)의 z가 같고, (0,0)과 (0,1)의 z가 다르다. 이웃 6개의 중심 거리가 모두 size·√3이다.
- [x] T-004. `HexPrismMesh` 정적 클래스 (ADR-001)
  - `Mesh Create(float size, float height)`: pointy-top 육각 기둥(윗면, 옆면 6장). 피벗은 윗면 중심이 y = height가 되게 바닥 중심(y=0)에 둔다. 노멀은 면별로 분리한다.
  - 감는 순서: 윗면은 (중심, k+1번, k번), 옆면은 법선이 바깥을 향하게. `HexPrismMeshTests`로 삼각형 수 18, 법선 방향, 경계 상자를 검증한다.
  - 타일 사이 틈을 위해 그릴 때 size에 간격 비율을 곱한 값을 쓴다(값은 설계에서 정한다). 좌표 배치에는 원래 size를 쓴다.
- [x] T-005. 머티리얼 7종 (ADR-001)
  - 바닥 3종(기본, 확장 가능, 국가), 표식 4종(수도, 자원 tier1(나무)·tier2(돌)·tier3(금)). 같은 URP 셰이더를 쓴다. 확장 가능 강조는 바닥 머티리얼로 표현한다(ADR-001). 색은 설계에서 정한다.
- [x] T-006. `HexTileView` MonoBehaviour와 타일 프리팹
  - 바닥 `MeshRenderer`와 표식 자식 하나(수도·자원 공용) 참조. 프리팹 `02_Prefabs/Map/HexTile.prefab`.
  - `Initialize(...)`: 좌표, 공유 메시, 표식 머티리얼(없으면 표식 끔)을 받는다. 표식은 이후 바뀌지 않는다.
  - `SetBaseMaterial(Material)`: 바닥 머티리얼 교체(기본/확장 가능/국가).
  - 게임 규칙을 계산하지 않고 받은 값만 그린다(NFR-001). 머티리얼 선택은 `HexMapView`가 도메인 조회 결과로 한다.
- [x] T-007. `HexMapView` MonoBehaviour
  - 직렬화: 타일 프리팹, 타일 크기, 높이, 그리기 배율, 머티리얼 7종.
  - `Bind(HexWorld world)`: 공유 메시를 만들고 `HexCoord.Range(Zero, world.Radius)`의 각 좌표에 `HexTileView`를 만든다. 타일 종류·소유·수도는 `TryGetTile`·`IsOwned`·`IsCapital`로, 강조는 `GetExpandableTiles()`로 조회한다(초기 그리기는 조회, HexMap ADR-003).
  - 현재 강조 집합을 기억한다(VS-003에서 차이 갱신에 쓴다). 좌표 → 타일 사전은 VS-003(T-020)에서 추가한다.
- [x] T-008. `MapCameraRig` MonoBehaviour 초기 배치 (ADR-003)
  - 상태: 피벗, 피치, 거리. `Apply()`로 카메라 위치·회전을 갱신한다.
  - 시작 시 피벗 = 원점(수도), 기본 거리로 배치한다. 조작은 VS-002.
- [x] T-009. `MapBootstrap` MonoBehaviour (시작 담당)
  - 직렬화: 시드(고정값), 시작 반지름 4, 자원 규칙 목록(HexMapSpec 5.2 기본값: 링1 나무 15% 최소 1, 링2 나무 15%, 링3 나무 15%·돌 10%, 링4+ 나무 14%·돌 10%·금 5%). 규칙은 직렬화 가능한 구조체 목록으로 두고 시작 시 `ResourceSpawnRule`/`MapConfig`로 바꾼다.
  - `Start`에서 `HexWorld.CreateNew` → `HexMapView.Bind` → 카메라 리그 초기화.
  - 공급원 교체 지점(FR-018): 시드·기획 데이터를 얻는 부분을 한 메서드로 모아 HEX-4·기획 데이터 연동에서 바꾼다.
- [x] T-010. 씬 구성
  - `SampleScene`에 `MapBootstrap`, `HexMapView`, Main Camera에 `MapCameraRig`를 배치하고 참조를 연결한다.
- [x] T-011. 검증
  - EditMode 전체 테스트 통과.
  - Play 모드: 타일 61개, 사선 시점, 수도 표식, 확장 가능 강조 6개, 자원 표식 등급이 도메인과 일치(`script_eval`로 도메인 조회 결과와 대조).
  - 구현 메모(2026-12-21): EditMode 100개 통과(기존 91 + `HexLayoutTests` 6 + `HexPrismMeshTests` 3). Play 모드 S-03~S-08 통과(타일 61, 표식 불일치 0, 바닥 국가 1·확장 6·기본 54, 피치 55°, 화면 중앙 = 원점, 콘솔 오류 0). S-07은 카메라 비율 16:9 기준으로 확인했다. 현재 Game 뷰가 세로(1080×2400)라 그 비율에서는 가로 끝 타일이 잘린다. `dotnet format`이 `MapBootstrap._spawnRules`의 Attribute를 선언 위 줄로 옮겼다(포매터 결과를 따름).

**Acceptance Criteria**
- AC-001, AC-003 테스트 통과.
- AC-004: Play 시작 시 타일 61개가 두께가 보이게 그려지고 카메라가 수도를 중앙에 두고 사선으로 본다.
- AC-005: 수도가 구별되고, 자원 표식 등급이 도메인 등급과 일치하며, 강조 타일이 수도 이웃 6개다.

**Verification**
- Unity EditMode Test
- Play 모드 확인(스크린샷 + `script_eval` 대조)

**Definition of Done**
- 모든 구현 작업 완료, 위 완료 조건 충족
- 기존 EditMode 테스트(91개) 회귀 없음
- 콘솔 오류 없음

### VS-002. 카메라로 지도 둘러보기

**Goal**
- 마우스 왼쪽 드래그로 지도를 이동하고, 휠로 줌하며, 이동·줌이 한계에서 멈춘다.

**Outcome**
- Play 모드에서 드래그·휠로 지도를 둘러볼 수 있고, 지도 밖으로 벗어나지 않는다.

**Requirements**
- FR-014, FR-015, FR-016 / EC-006, EC-007, EC-009, EC-010(드래그 종료)
- AC-010

**Dependencies**
- VS-001, ADR-003

**Scope**
- 포함: 마우스 입력 처리(누름·이동·뗌, 드래그 임계값), 드래그 이동, 휠 줌, 경계·한계 계산(현재 반지름 기준), UI 위 입력 무시
- 제외: 클릭 판정과 획득(VS-003), 링 확장 시 한계 갱신(VS-004)

**Implementation Tasks**
- [x] T-012. `MapCameraRig` 조작 (ADR-003)
  - `SetMapRadius(int radius, float tileSize)`: 경계 원 반지름과 최대 거리를 계산한다. 피벗·거리는 그 범위 안으로만 고정(clamp)하고 다른 변경은 하지 않는다.
  - `Pan(Vector2 screenFrom, Vector2 screenTo)`: 두 화면 점을 지면 평면에 투영해 차이만큼 피벗을 옮긴 뒤 경계 원 안으로 제한한다.
  - `Zoom(float scrollDelta)`: 거리를 바꾸고 [최소, 최대]로 제한한다.
- [x] T-013. `MapPointerInput` MonoBehaviour
  - `Mouse.current`로 왼쪽 버튼 누름·이동·뗌과 휠 값을 읽는다.
  - 누른 위치에서 임계값(픽셀, 설계에서 정함) 이상 움직이면 드래그 상태가 되고, 이후 프레임마다 `Pan`을 호출한다.
  - 휠 값이 있으면 `Zoom`을 호출한다.
  - `EventSystem.current`가 있고 포인터가 UI 위면 누름·휠을 무시한다(EC-009). 지금은 EventSystem이 없으므로 검사만 둔다.
  - 버튼을 누른 채 포커스를 잃거나 창 밖에서 떼면 드래그를 끝내고 클릭으로 처리하지 않는다(EC-010).
- [x] T-014. `MapBootstrap`에서 시작 시 `ResetView` 뒤에 `SetMapRadius(world.Radius, tileSize)`를 호출한다. 입력은 Main Camera에 리그와 함께 붙이고 Inspector로 리그를 연결한다.
- [x] T-015. 검증
  - Play 모드 체크리스트: 드래그 이동, 지도 경계에서 멈춤(EC-007), 휠 최소·최대에서 멈춤(EC-006), 창 밖에서 뗌(EC-010).
  - 구현 메모(2026-12-21): 컴파일·콘솔 오류 0, EditMode 100개 통과. Play 모드 S-03~S-11을 `script_eval`로 확인했다(잡은 점 오차 0, 경계 6.928에서 멈춤, 줌 5와 최대 거리에서 멈춤, 한 칸 1.15배, `SetMapRadius(5)` 뒤 위치·줌 유지와 경계 8.660). 현재 Game 뷰가 세로(가로세로비 0.45)라 최대 거리는 같은 공식으로 31.529였다. 가로 화면 기준 15.856은 확인하지 않았다. 수동 확인 M-01~M-05는 사용자가 완료했다.

**Acceptance Criteria**
- AC-010: 드래그로 이동하되 지도 경계를 넘지 않고, 휠 줌이 최소·최대 한계에서 멈춘다.

**Verification**
- Play 모드 수동 확인(사용자 조작 체크리스트). 리그 상태 값은 `script_eval`로 확인한다.

**Definition of Done**
- 모든 구현 작업 완료, 완료 조건 충족
- VS-001 화면 회귀 없음, 콘솔 오류 없음

### VS-003. 클릭으로 영토 넓히기

**Goal**
- 타일 클릭을 좌표로 판정해 "타일 클릭됨"으로 알리고, 확장 가능 타일 클릭이면 임시로 바로 획득해 화면이 도메인 이벤트로 갱신된다.

**Outcome**
- Play 모드에서 수도 이웃을 클릭하면 국가색으로 바뀌고 강조가 새 확장 가능 타일로 옮겨 간다.

**Requirements**
- FR-002, FR-009, FR-011, FR-012 / EC-001~EC-004 / NFR-001, NFR-002(경계 안쪽 판정)
- AC-002, AC-006, AC-008, AC-009, AC-012

**Dependencies**
- VS-002, ADR-002, HexMap ADR-003

**Scope**
- 포함: 픽킹, 클릭 판정, "타일 클릭됨" 이벤트, 임시 획득 연결, `TileClaimed` 구독과 갱신, 구독 해제
- 제외: `RingAdded` 처리(VS-004). 단, VS-003에서 중심 거리 3 타일을 획득하면 도메인은 링을 추가하므로 VS-004 전에는 새 링이 화면에 없다(임시 상태로 허용).

**Implementation Tasks**
- [x] T-016. `HexLayoutTests`에 AC-002 추가
  - 여러 좌표에 대해 중심에서 6방향 이웃 쪽으로 (중심 간 거리 × 0.49) 떨어진 점이 원래 좌표로 판정된다.
  - 같은 점을 두 번 판정하면 같은 결과다.
- [x] T-017. 픽킹
  - `HexMapView.TryPickTile(Ray, out HexCoord)`: 카메라 광선 → 타일 윗면 높이 평면 교차 → `HexLayout.FromWorld` → `world.TryGetTile`로 지도 안인지 확인. 광선이 평면과 만나지 않으면 판정 없음.
- [x] T-018. 클릭 판정과 알림
  - 뗄 때 드래그 상태가 아니었으면 클릭이다(EC-001).
  - `MapPointerInput`이 화면 점을 광선으로 바꿔 `HexMapView.TryPickTile`에 넘기고, 지도 안일 때만 `event Action<HexCoord> TileClicked`를 낸다(EC-002). `HexMapView`는 Inspector로 연결한다.
- [x] T-019. 임시 획득 연결 (FR-012)
  - `MapBootstrap`에서 `TileClicked`를 구독해 `world.TryClaim(coord)`를 호출한다. 확장 가능 여부는 도메인이 판정하고, 거부되면 아무 일도 없다(EC-003, EC-004). 뷰에서 확장 가능 여부를 다시 계산하지 않는다(NFR-001).
  - HEX-3에서 인구 조건 뒤로 옮길 임시 코드임을 주석과 Tasks에 남긴다.
- [x] T-020. `HexMapView`의 `TileClaimed` 처리
  - 좌표 → `HexTileView` 사전을 추가하고 `CreateTile`에서 채운다(VS-001 T-007에서 이동).
  - `Bind`에서 구독, `OnDestroy`에서 해제한다.
  - 획득 좌표 타일의 바닥을 국가 머티리얼로 바꾼다.
  - 강조 갱신: `GetExpandableTiles()`를 다시 조회해 이전 강조 집합과 비교하고, 바뀐 타일만 바닥 머티리얼을 다시 정한다.
- [x] T-021. 검증
  - EditMode: AC-002 통과, 전체 회귀 없음.
  - Play 모드: 수도 이웃 클릭 → 국가색, 자원 표식 유지, 강조 집합 = 도메인 확장 가능 타일 8개(`script_eval` 대조). 드래그 끝이 확장 가능 타일이어도 획득 없음(AC-008). 지도 밖·소유 타일 클릭 시 변화 없음(AC-009).
  - 리뷰: 뷰 코드에 규칙 계산이 없다(AC-012).
  - 구현 메모(2026-12-22): 컴파일·콘솔 오류 0, EditMode 전체 통과(AC-002 TestCase 3개 추가). Play 모드 S-03~S-07을 `script_eval`로 확인했다(지도 밖·소유·비인접 클릭 시 변화 없음, (1, 0) 획득 뒤 강조 8개 = 도메인, (2, 0) 나무 표식 유지, 타일 뷰가 없는 새 링 좌표에서도 오류 없음). 클릭·드래그 구분은 가상 마우스 입력으로도 확인했다(7px 이동 뒤 뗌과 같은 프레임 누름·뗌은 클릭, 30px 드래그와 40px 이동·뗌이 같은 프레임인 경우와 포커스 상실은 클릭 아님). AC-012는 `HexMapView`가 도메인 조회·이벤트만 쓰는 것을 코드로 확인했다. 수동 확인 M-01~M-07은 사용자가 완료했다. `MapBootstrap.OnTileClicked`의 획득 요청은 HEX-3 교체 대상이다.

**Acceptance Criteria**
- AC-002 테스트 통과.
- AC-006, AC-008, AC-009 Play 모드 확인.
- AC-012 리뷰 확인.

**Verification**
- Unity EditMode Test
- Play 모드 확인(`script_eval`로 클릭 시뮬레이션 또는 사용자 클릭, 도메인 상태 대조)
- 코드 리뷰

**Definition of Done**
- 모든 구현 작업 완료, 완료 조건 충족
- 임시 획득 연결이 HEX-3 교체 대상으로 표시됨
- VS-001·VS-002 회귀 없음, 콘솔 오류 없음

### VS-004. 링 확장을 화면에 반영

**Goal**
- 링이 추가되면 새 링 타일이 그려지고, 확장 가능 강조와 카메라 한계가 넓어진다. 카메라 위치·줌은 그대로다.

**Outcome**
- Play 모드에서 중심 거리 3 타일까지 넓히면 91타일이 되고 더 멀리 둘러볼 수 있다.

**Requirements**
- FR-010, FR-017 / EC-005
- AC-007

**Dependencies**
- VS-003, ADR-001, ADR-003

**Scope**
- 포함: `RingAdded` 구독, 새 링 타일 생성, 강조 갱신, 카메라 한계 갱신
- 제외: 확장 연출(3일차)

**Implementation Tasks**
- [x] T-022. `HexMapView`의 `RingAdded` 처리
  - 이벤트의 새 링 좌표마다 `HexTileView`를 만든다(VS-001 생성 코드 재사용). 기존 타일은 건드리지 않는다.
  - 강조를 다시 조회해 차이만 갱신한다. `TileClaimed` 다음에 오므로 두 이벤트 결과가 모두 반영된다(EC-005).
- [x] T-023. 카메라 한계 갱신
  - `MapBootstrap`에서 `RingAdded`를 구독해 `MapCameraRig.SetMapRadius(newRadius, tileSize)`를 호출한다. 피벗·거리는 바꾸지 않는다(FR-017).
  - 구독 해제를 `OnDestroy`에서 한다.
- [x] T-024. 검증
  - Play 모드: 수도에서 바깥쪽으로 3칸 획득 → 타일 91개, 강조 = 도메인, 줌아웃 한계·이동 범위 증가, 카메라 위치·거리 유지(`script_eval`로 리그 값 비교).
  - 구현 메모(2026-12-22): 컴파일 오류 0, EditMode 전체 통과. Play 모드 S-03~S-09를 `script_eval`로 확인했다((3, 0) 획득 뒤 타일 91개·강조 12개 = 도메인, 기존 타일 61개 유지, 카메라 위치·회전 변화 없음, 최대 거리 15.856 → 19.320, 이동 한계 6.928 → 8.660, 시작 반지름 1에서 (1, 0) 획득 뒤 타일 19개·강조 8개). 현재 Game 뷰가 세로(가로세로비 0.45)라 S-03~S-08은 카메라 비율을 16:9로 바꿔 확인했다. 수동 확인 M-01~M-03은 사용자가 완료했다.

**Acceptance Criteria**
- AC-007 Play 모드 확인.

**Verification**
- Play 모드 확인(`script_eval` 대조, 스크린샷)

**Definition of Done**
- 모든 구현 작업 완료, 완료 조건 충족
- VS-001~VS-003 회귀 없음, 콘솔 오류 없음

### VS-005. 저장 데이터로 시작하기

**Goal**
- 시작 설정의 개발용 저장 데이터 입력이 있으면 복원 상태로 시작하고, 잘못된 입력이면 오류만 남기고 지도를 그리지 않는다.

**Outcome**
- 인스펙터에 반지름·소유 좌표를 넣고 Play하면 그 상태로 지도가 그려진다.

**Requirements**
- FR-004(복원 상태), FR-019 / EC-008, EC-011
- AC-011, AC-013

**Dependencies**
- VS-004, HexMap VS-005(`HexWorld.Restore`)

**Scope**
- 포함: 개발용 저장 데이터 입력, 새 게임/복원 분기, 잘못된 입력 처리
- 제외: 서버에서 데이터 받기(HEX-4)

**Implementation Tasks**
- [x] T-025. `MapBootstrap` 저장 데이터 입력
  - 직렬화: 저장 반지름(int), 소유 좌표 목록(`Vector2Int` 목록, x=q, y=r). 반지름이 0이고 목록도 비어 있을 때만 입력 없음으로 본다.
  - 입력이 없으면 `CreateNew`, 있으면 `HexWorld.Restore(seed, radius, owned, config)`.
- [x] T-026. 잘못된 입력 처리 (EC-011)
  - `Restore`의 `ArgumentException`을 잡아 `Debug.LogError`로 남기고, 뷰 바인딩·카메라 초기화를 하지 않고 `MapPointerInput`을 끈다. 새 게임으로 대신 시작하지 않는다.
- [x] T-027. 검증
  - Play 모드: 반지름 5와 소유 여러 칸(수도 포함) 입력 → 타일 91개, 소유·강조가 도메인과 일치(AC-011).
  - 수도가 빠진 입력 → 오류 로그 1건, 타일 0개(AC-013).
  - 입력을 비우면 VS-001과 같은 새 게임.
  - 구현 메모(2026-12-22): 컴파일 오류 0, EditMode 103개 통과. Play 모드 S-03~S-11을 `script_eval`과 `console_get`으로 확인했다(반지름 5·소유 4칸 복원 뒤 타일 91개·강조 12개 = 도메인, (4, 0) 획득 뒤 타일 127개, 저장 반지름 4가 5로 늘 때 이동 한계 8.660, 수도 없음·반지름만 입력·반지름 밖 좌표·반지름 0은 각각 오류 로그 1건·타일 0개·입력 꺼짐, 빈 입력은 새 게임 61개). 수동 확인 M-01·M-02는 사용자가 완료했다. 저장 데이터 입력은 HEX-4 교체 대상이다.

**Acceptance Criteria**
- AC-011, AC-013 Play 모드 확인.

**Verification**
- Play 모드 확인(`console_get`, `script_eval`)

**Definition of Done**
- 모든 구현 작업 완료, 완료 조건 충족
- 저장 데이터 입력을 비운 기본 씬 상태로 커밋
- 콘솔에 의도하지 않은 오류 없음

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-001, AC-003 |
| FR-002 | VS-003 | AC-001, AC-002 |
| FR-003 | VS-001 | AC-004 |
| FR-004 | VS-001, VS-005 | AC-004, AC-011 |
| FR-005 | VS-001 | AC-005 |
| FR-006 | VS-001 | AC-005 |
| FR-007 | VS-001 | AC-005 |
| FR-008 | VS-001 | AC-005 |
| FR-009 | VS-003 | AC-006 |
| FR-010 | VS-004 | AC-007 |
| FR-011 | VS-003 | AC-006, AC-008 |
| FR-012 | VS-003 | AC-006 |
| FR-013 | VS-001 | AC-004 |
| FR-014 | VS-002 | AC-010 |
| FR-015 | VS-002 | AC-010 |
| FR-016 | VS-002 | AC-010 |
| FR-017 | VS-004 | AC-007 |
| FR-018 | VS-001 | AC-004 |
| FR-019 | VS-005 | AC-011, AC-013 |
| EC-001 | VS-003 | AC-008 |
| EC-002, EC-003 | VS-003 | AC-009 |
| EC-004 | VS-003 | AC-009 |
| EC-005 | VS-004 | AC-007 |
| EC-006, EC-007 | VS-002 | AC-010 |
| EC-008 | VS-005 | AC-011 |
| EC-009 | VS-002 | - (UI가 없어 검사 코드만 둔다. UI 작업에서 확인) |
| EC-010 | VS-002 | - (Play 모드 체크리스트) |
| EC-011 | VS-005 | AC-013 |
| NFR-001 | VS-001, VS-003 | AC-012 |
| NFR-002 | VS-001, VS-003 | AC-001, AC-002 |
| NFR-003 | - | - (Web 빌드 점검에서 확인. 이 기능의 완료 조건 아님) |

## Pending Decisions

없음. ADR-001~003은 Accepted다. 색·임계값·카메라 수치 같은 구체 값은 설계 문서에서 정한다.

## Final Verification

- Spec의 Must 요구사항 FR-001~FR-019 충족
- 새 게임 시작 → 둘러보기 → 클릭으로 넓히기 → 링 확장까지 한 번에 플레이로 확인
- 기존 EditMode 테스트와 새 `HexLayoutTests` 전체 통과
- 뷰 코드에 게임 규칙 계산이 없음(NFR-001)
- 임시 구현 확인: FR-012 임시 획득 연결은 HEX-3에서 교체한다. 개발용 저장 데이터 입력은 HEX-4에서 서버 데이터로 교체한다. 두 곳 모두 표시가 남아 있는지 확인한다.
