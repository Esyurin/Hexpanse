# Economy Design (개요)

Level 2

## 1. 기능 개요

내 영토를 클릭하면 인구가 늘고, 인구에 비례해 돈이 들어오며, 화면 상단에서 그 값을 본다. 경제 규칙은 모두 도메인에 두고 HUD는 조회와 이벤트로 표시만 한다. 이 문서는 VS 문서들이 공유하는 구조만 정리한다.

- Spec: `Docs/Specs/EconomySpec.md` (Approved)
- ADR: `Docs/ADR/Economy/001-EconomyDomainModel.md`, `002-ElapsedTimeMeasurement.md`, `003-HudFramework.md` (모두 Accepted)
- 기존 ADR: `Docs/ADR/HexMap/002-HexMapDomainModel.md`, `003-DomainEventNotification.md`
- Tasks: `Docs/Tasks/EconomyTasks.md`

제외 범위: 확장 조건(HEX-3), 자원·시설, 오프라인 수익, 서버 저장(HEX-4), 기획 데이터 연동, UI Kit 스타일, 클릭 연출.

## 2. 기존 코드 분석

확인된 사실 (2026-12-22, `feature/economy-domain` 브랜치, VS-001 구현 전 기준. 이후 상태는 각 VS 문서 2장을 따른다):

- `HexWorld.IsOwned(HexCoord)`로 소유 여부를 조회하고, `TryClaim(HexCoord)`은 확장 가능 타일이면 바로 영토에 넣는다.
- `MapPointerInput.TileClicked`(`Action<HexCoord>`)는 지도 안 타일의 클릭만 알린다. 드래그로 끝난 조작과 지도 밖 클릭은 알리지 않는다.
- `MapBootstrap.OnTileClicked`는 받은 좌표로 `TryClaim`을 바로 부른다. HEX-3에서 바꿀 임시 연결이다.
- `MapBootstrap.Start`는 저장 데이터가 거부되면 `MapPointerInput`을 끄고 끝난다.
- `MapPointerInput`은 `EventSystem.current`가 있고 포인터가 UI 위일 때만 누름과 휠을 무시한다. 씬에는 Canvas와 `EventSystem`이 없다.
- `com.unity.ugui` 2.0.0에 TextMeshPro가 들어 있지만 TMP 기본 리소스는 가져오지 않았다. `Hexpanse.Game.asmdef`에 `Unity.TextMeshPro` 참조가 없다.
- `Hexpanse.Tests.EditMode.asmdef`는 `Hexpanse.Domain`과 `Hexpanse.Game`을 참조한다.

## 3. 목표 구조와 상태 소유권

| 구분 | 폴더 | 네임스페이스 |
| --- | --- | --- |
| 도메인 | `Assets/_Project/01_Scripts/Domain/Economy/` | `Hexpanse.Domain.Economy` |
| 뷰 | `Assets/_Project/01_Scripts/Game/Economy/` | `Hexpanse.Game.Economy` |
| 테스트 | `Assets/_Project/01_Scripts/Tests/EditMode/Economy/` | `Hexpanse.Tests.EditMode.Economy` |

ADR-001의 집합체 `Economy`는 `NationEconomy`로 이름을 정했다(사용자 결정). `Economy`로 두면 `Hexpanse.Game`과 `Hexpanse.Tests.EditMode` 아래 코드에서 타입보다 `Economy` 네임스페이스가 먼저 잡혀 컴파일되지 않는다.

```mermaid
classDiagram
    class MapBootstrap {
        시작 담당
        경제 수치 공급·클릭 순서
    }
    class EconomyHudView {
        표시 텍스트
    }
    class EconomyTicker {
        마지막 반영 시각
    }
    class EconomyNumberFormat {
        <<static>>
        수 표기
    }
    class MapPointerInput
    class NationEconomy {
        <<Domain>>
        인구·돈
    }
    class EconomyConfig {
        <<Domain>>
        경제 수치
    }
    class HexWorld {
        <<Domain>>
    }
    MapBootstrap --> NationEconomy : 생성·클릭 전달
    MapBootstrap --> EconomyHudView : Bind
    MapBootstrap --> MapPointerInput : 타일 클릭됨 구독
    MapBootstrap --> EconomyTicker : Bind·클릭 직전 반영
    EconomyTicker --> NationEconomy : 지난 초 전달
    EconomyHudView --> NationEconomy : 조회·이벤트 구독
    EconomyHudView --> EconomyNumberFormat
    NationEconomy --> EconomyConfig
    NationEconomy --> HexWorld : 소유 여부 조회
```

상태 소유권:

- `NationEconomy`가 인구와 돈을 소유한다. `HexWorld`의 상태는 조회만 하고 바꾸지 않는다.
- `EconomyConfig`는 만들 때 검증한 뒤 바뀌지 않는다.
- `EconomyHudView`는 경제 상태의 사본을 갖지 않는다.
- `EconomyTicker`는 마지막으로 반영한 실제 시각만 소유한다. 경과 시간의 출처는 여기 한 곳이다(ADR-002).
- `MapBootstrap`은 `NationEconomy` 인스턴스를 만들고 참조를 갖는다. 경제 수치를 정하는 곳은 여기 한 곳이며, 기획 데이터 연동 때 이곳만 바꾼다(FR-005).

클릭 한 번은 그때까지의 수입 반영 → 경제의 클릭 처리 → 소유 타일이 아닐 때만 임시 획득 순서로 처리한다. 수입을 나중에 반영하면 공백 시간의 수입이 새 인구로 계산되어 EC-002를 어긴다. 획득을 먼저 하면 획득한 그 클릭으로 인구가 늘어 EC-001을 어긴다.

## 4. VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 내 영토 클릭으로 인구 늘리기 | `EconomyDesign_VS001.md` | 구현 완료 |
| VS-002 인구로 돈이 자동으로 들어오기 | `EconomyDesign_VS002.md` | 구현 완료 |
| VS-003 큰 수를 짧게 표기하기 | `EconomyDesign_VS003.md` | 구현 완료 |
