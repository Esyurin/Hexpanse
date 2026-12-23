# HexMapView Design (개요)

Level 2

## 1. 기능 개요

HEX-1에서 만든 지도 도메인(`HexWorld`)의 상태를 사선 카메라 화면에 그리고, 도메인 이벤트로 화면을 갱신하며, 타일 클릭을 도메인에 전달한다. 게임 규칙은 모두 도메인에 맡기고 뷰는 조회와 이벤트만 쓴다(NFR-001). 요구사항은 Spec을, 기술 결정은 ADR을 따르며 이 문서는 VS 문서들이 공유하는 구조만 정리한다.

- Spec: `Docs/Specs/HexMapViewSpec.md`
- ADR: `Docs/ADR/HexMapView/001-TileRendering.md`, `002-HexLayoutAndPicking.md`, `003-CameraRig.md` (모두 Accepted)
- 기존 ADR: `Docs/ADR/HexMap/003-DomainEventNotification.md` (초기 화면은 조회, 이후 갱신은 C# 이벤트)
- Tasks: `Docs/Tasks/HexMapViewTasks.md`

제외 범위: 인구 조건 판정(HEX-3), 클릭 → 인구(경제), 말풍선 아이콘, 확장 연출, 타일 인스턴싱, 서버 데이터, 터치·키보드 입력, hover 강조, UI 화면.

## 2. 기존 코드 분석

확인된 사실 (2026-12-21, `feature/hex-map-view` 브랜치):

- `Assets/_Project/01_Scripts/Game/`에는 `Hexpanse.Game.asmdef`만 있고 C# 코드가 없다. 참조는 `Hexpanse.Domain`, `Hexpanse.Network`, `UniTask`, `Unity.InputSystem`이다.
- `Hexpanse.Tests.EditMode.asmdef`는 `Hexpanse.Domain`, 테스트 러너, `nunit.framework.dll`만 참조한다. ADR-002에 따라 `Hexpanse.Game` 참조를 추가한다.
- 도메인 공개 API(`Hexpanse.Domain.Map`): `HexWorld.CreateNew(int, MapConfig)`, `Restore(...)`, `Radius`, `TryGetTile(HexCoord, out ResourceTier)`, `IsOwned`, `IsCapital`, `GetExpandableTiles()`, `TryClaim`, 이벤트 `TileClaimed`(`Action<HexCoord>`)·`RingAdded`(`Action<int, IReadOnlyList<HexCoord>>`). `HexCoord.Range(HexCoord, int)`, `HexCoord.Zero`. `ResourceTier`는 `None`/`Tier1`~`Tier3`. `MapConfig(int startRadius, IEnumerable<ResourceSpawnRule>)`, `ResourceSpawnRule(int minRing, int? maxRing, ResourceTier tier, double chance, int guaranteed)`이며 잘못된 값은 `ArgumentException`으로 거부한다.
- `Assets/_Project/00_Scenes/SampleScene.unity`: Main Camera(당시 원근, FOV 60, 지금은 직교, 위치 (0, 1, −10)), Directional Light, Global Volume만 있다.
- 입력: `ProjectSettings`의 `activeInputHandler: 1`(Input System 전용).
- 패키지: Cinemachine 3.1.8이 설치돼 있지만 쓰지 않는다(ADR-003).
- Odin Inspector(`Assets/Plugins/Sirenix`)는 작업 폴더에 있지만 git에 추가되지 않았다. 이 기능은 Unity 기본 Attribute만 쓴다(사용자 결정).
- `.editorconfig`: private 필드 `_camelCase`, private static 필드 `s_camelCase`, 상수 PascalCase, 블록 네임스페이스, 내장 타입에는 `var`를 쓰지 않는다.
- `Assets/_Project/02_Prefabs/`, `03_Art/`는 비어 있다.

재사용할 Game 코드는 없다. 도메인 코드는 수정하지 않는다.

## 3. 목표 구조와 상태 소유권

코드 폴더 `Assets/_Project/01_Scripts/Game/Map/`, 네임스페이스 `Hexpanse.Game.Map`. 테스트 폴더 `Assets/_Project/01_Scripts/Tests/EditMode/Map/`(네임스페이스 `Hexpanse.Tests.EditMode.Map`).

```mermaid
classDiagram
    class MapBootstrap {
        시작 담당
        시드·기획 데이터·저장 데이터 공급
    }
    class HexMapView {
        타일 뷰 사전
        확장 가능 집합 사본
    }
    class HexTileView {
        바닥·표식 렌더러
    }
    class MapCameraRig {
        피벗·피치·거리
        경계 원·최대 거리
    }
    class MapPointerInput {
        누름·드래그 상태
    }
    class HexLayout {
        <<static>>
        좌표 ↔ 월드
    }
    class HexPrismMesh {
        <<static>>
        육각 기둥 메시
    }
    class HexWorld {
        <<Domain>>
    }
    MapBootstrap --> HexWorld : 생성·획득 요청(임시)·링 추가됨 구독
    MapBootstrap --> HexMapView : Bind
    MapBootstrap --> MapCameraRig : 초기화·한계 설정
    MapPointerInput --> MapCameraRig : Pan·Zoom
    MapPointerInput --> HexMapView : 픽킹
    MapBootstrap --> MapPointerInput : 타일 클릭됨 구독·복원 실패 시 끄기
    HexMapView --> HexWorld : 조회·이벤트 구독
    HexMapView --> HexTileView : 생성·갱신
    HexMapView --> HexLayout
    HexMapView --> HexPrismMesh
```

상태 소유권:

- 지도·영토 상태(반지름, 타일 종류, 소유, 확장 가능 여부)는 도메인 `HexWorld`가 소유한다. 뷰는 사본을 판정 근거로 쓰지 않는다.
- `HexMapView`는 좌표 → `HexTileView` 사전과, 강조 차이 갱신용으로 마지막으로 조회한 확장 가능 집합을 소유한다. 이 집합은 도메인 조회 결과를 그대로 담은 표시용 기록이다.
- `MapCameraRig`는 피벗, 피치, 직교 크기(줌)와 이동·줌 한계(경계 원 반지름, 최대 줌)를 소유한다. 직접 확장하거나 시설을 놓으면 그 타일로 부드럽게 옮기고(`FocusOn`), 옮기는 중에 드래그하면 멈춘다. 자동 확장은 짧은 간격으로 이어지므로 따라가지 않는다.
- `MapPointerInput`은 마우스 누름·드래그 상태를 소유하고, 같은 오브젝트(Main Camera)의 리그를 Inspector 참조로 호출한다.
- `MapBootstrap`은 `HexWorld` 인스턴스를 만들고 참조를 갖는다. 시드·기획 데이터·저장 데이터를 정하는 곳은 여기 한 곳이며, 서버 연동 때 이곳만 바꾼다(FR-018).

타일 표시(ADR-001): 바닥 머티리얼은 서로 겹치지 않는 세 상태(기본, 확장 가능, 국가) 중 하나다. 확장 가능 타일은 정의상 비소유이기 때문이다. 표식 자식 하나가 수도 또는 자원 등급(tier1~3)을 나타낸다. 수도는 항상 빈 땅이라 두 표식이 겹치지 않는다(HexMapSpec FR-008).

## 4. VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 고정 시드 지도를 화면에 그리기 | `HexMapViewDesign_VS001.md` | 구현 완료 |
| VS-002 카메라로 지도 둘러보기 | `HexMapViewDesign_VS002.md` | 구현 완료 |
| VS-003 클릭으로 영토 넓히기 | `HexMapViewDesign_VS003.md` | 구현 완료 |
| VS-004 링 확장을 화면에 반영 | `HexMapViewDesign_VS004.md` | 구현 완료 |
| VS-005 저장 데이터로 시작하기 | `HexMapViewDesign_VS005.md` | 구현 완료 |
