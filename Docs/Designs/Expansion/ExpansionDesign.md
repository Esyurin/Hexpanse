# Expansion Design (개요)

Level 2

## 1. 기능 개요

인구가 기준에 닿아야 영토를 한 칸 넓힐 수 있다. 기준을 채우면 얻을 수 있는 타일이 강조되고, HUD에는 다음 확장까지 남은 인구가 보인다. 규칙은 모두 도메인에 두고 화면은 조회와 이벤트로 표시만 한다. 이 문서는 VS 문서들이 공유하는 구조만 정리한다.

- Spec: `Docs/Specs/ExpansionSpec.md` (Approved)
- ADR: `Docs/ADR/Expansion/001-ExpansionDomainModel.md` (Accepted)
- 기존 ADR: `Docs/ADR/HexMap/002-HexMapDomainModel.md`, `003-DomainEventNotification.md`, `Docs/ADR/Economy/001-EconomyDomainModel.md`, `003-HudFramework.md`
- Tasks: `Docs/Tasks/ExpansionTasks.md`

제외 범위: 자동 확장, 확장·강조·거부 연출, 확장 횟수 표시, 서버에서 수치 받기, 서버 저장(HEX-4).

## 2. 기존 코드 분석

확인된 사실 (2026-12-22, `feature/expansion-condition` 브랜치, VS-001 구현 전 기준. 이후 상태는 각 VS 문서 2장을 따른다):

- `HexWorld.TryClaim(HexCoord)`은 인구를 모르며, 확장 가능 타일이면 영토에 넣고 `TileClaimed`를 알린다. 이어서 필요하면 링을 추가하고 `RingAdded`를 알린다.
- `HexWorld.OwnedTiles`는 수도를 포함한 소유 좌표 모음이다. `GetExpandableTiles()`는 지도 안의 확장 가능 타일을 새로 계산해 돌려준다.
- `NationEconomy.PopulationChanged`는 인구가 바뀐 직후 새 인구를 알린다. 인구는 내 영토 클릭으로만 늘어난다.
- `MapBootstrap.OnTileClicked`는 지난 수입 반영 → 경제의 클릭 처리 → 소유 타일이 아니면 `TryClaim` 순서로 처리한다. 마지막 단계가 HEX-3에서 바꿀 임시 연결이다. 플레이 코드에서 `TryClaim`을 부르는 곳은 여기뿐이다.
- `HexMapView`는 `Bind`에서 `GetExpandableTiles()`로 강조 집합을 만들고, `TileClaimed`와 `RingAdded`를 받으면 다시 조회해 바뀐 타일의 바닥 머티리얼만 바꾼다.

## 3. 목표 구조와 상태 소유권

| 구분 | 폴더 | 네임스페이스 |
| --- | --- | --- |
| 도메인 | `Assets/_Project/01_Scripts/Domain/Expansion/` | `Hexpanse.Domain.Expansion` |
| 화면 | `Assets/_Project/01_Scripts/Game/Expansion/` | `Hexpanse.Game.Expansion` |
| 테스트 | `Assets/_Project/01_Scripts/Tests/EditMode/Expansion/` | `Hexpanse.Tests.EditMode.Expansion` |

```mermaid
classDiagram
    class MapBootstrap {
        시작 담당
        확장 수치 공급·클릭 전달
    }
    class HexMapView {
        강조 집합
    }
    class ExpansionHudView {
        확장 문구
    }
    class TerritoryExpansion {
        <<Domain>>
        기준 인구·남은 인구·조건·확장
    }
    class ExpansionConfig {
        <<Domain>>
        계수·지수
    }
    class HexWorld {
        <<Domain>>
    }
    class NationEconomy {
        <<Domain>>
    }
    MapBootstrap --> TerritoryExpansion : 생성·클릭 전달
    MapBootstrap --> HexMapView : Bind
    MapBootstrap --> ExpansionHudView : Bind
    ExpansionHudView --> TerritoryExpansion : 조건·남은 인구 조회·이벤트 구독
    HexMapView --> TerritoryExpansion : 얻을 수 있는 타일 조회·이벤트 구독
    HexMapView --> HexWorld : 타일 조회·이벤트 구독
    TerritoryExpansion --> ExpansionConfig
    TerritoryExpansion --> HexWorld : 타일 수 조회·획득 요청
    TerritoryExpansion --> NationEconomy : 인구 조회
```

상태 소유권:

- 보유 타일은 `HexWorld`, 인구는 `NationEconomy`가 그대로 소유한다. 두 타입은 바꾸지 않는다.
- `TerritoryExpansion`은 기준 인구와 조건을 저장하지 않고 조회할 때마다 계산한다(ADR-001). 이벤트를 받는 순서가 달라도 구독자가 옛 조건을 보지 않는다.
- `ExpansionConfig`는 만들 때 검증한 뒤 바뀌지 않는다. 수치를 정하는 곳은 `MapBootstrap` 한 곳이며, 기획 데이터 연동 때 이곳만 바꾼다(FR-002).
- `HexMapView`의 강조 집합은 바뀐 타일을 찾기 위한 화면 상태다. 규칙 판정에 쓰지 않는다.
- 지도, 경제, 확장 규칙은 `MapBootstrap`이 함께 만들고 함께 버린다. 도메인 사이의 구독은 해제하지 않는다.

## 4. VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 인구를 채워야 영토 넓히기 | `ExpansionDesign_VS001.md` | 구현 완료 |
| VS-002 다음 확장까지 남은 인구 보기 | `ExpansionDesign_VS002.md` | 구현 완료 |
