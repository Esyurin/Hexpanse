# HexMap Design (개요)

Level 2

## 1. 기능 개요

육각 좌표, 시드 기반 지도 생성, 영토 확장, 링 확장, 저장 데이터 복원을 `Hexpanse.Domain`(순수 C#, `noEngineReferences: true`)에 구현한다. 요구사항은 Spec을, 기술 결정은 ADR을 따르며 이 문서는 VS 문서들이 공유하는 구조만 정리한다.

- Spec: `Docs/Specs/HexMapSpec.md` (Approved)
- ADR: `Docs/ADR/HexMap/001-DeterministicTileHash.md`, `002-HexMapDomainModel.md`, `003-DomainEventNotification.md` (모두 Accepted)
- Tasks: `Docs/Tasks/HexMapTasks.md`

제외 범위: 인구 기준 확장 판정(경제), 자동 확장 대상 선택, 자원 개발·시설, 화면 좌표 변환·렌더링, DTO·서버 통신.

## 2. 기존 코드 분석

확인된 사실 (2026-12-21 기준):

- `Assets/_Project/01_Scripts/Domain/`에는 `Hexpanse.Domain.asmdef`만 있고 C# 코드가 없다. `rootNamespace`는 `Hexpanse.Domain`, `noEngineReferences: true`, 참조 없음.
- `Assets/_Project/01_Scripts/Tests/EditMode/Hexpanse.Tests.EditMode.asmdef`는 `Hexpanse.Domain`과 `nunit.framework.dll`을 참조하고 Editor 전용이다. 테스트 코드는 없다.
- `.editorconfig`: private 필드 `_camelCase`, private static 필드 `s_camelCase`, 상수 PascalCase, 블록 네임스페이스, 내장 타입에는 `var`를 쓰지 않는다.
- 패키지: `com.unity.test-framework` 1.6.0. Odin Inspector 없음(이 기능은 Inspector를 쓰지 않으므로 무관).

재사용할 기존 코드는 없다. 모든 타입은 신규이며 asmdef 수정도 필요 없다.

## 3. 목표 구조와 상태 소유권

네임스페이스 `Hexpanse.Domain.Map`, 코드 폴더 `Assets/_Project/01_Scripts/Domain/Map/`, 테스트 폴더 `Assets/_Project/01_Scripts/Tests/EditMode/Map/`(네임스페이스 `Hexpanse.Tests.EditMode.Map`).

```mermaid
classDiagram
    class HexWorld {
        집합체: 생성·복원·획득·조회·이벤트
    }
    class HexMap {
        반지름, 좌표→등급 사전, 링 생성 입력(시드·설정)
    }
    class Territory {
        소유 좌표 집합
    }
    class TileGenerator {
        <<static>>
        링 단위 타일 생성
    }
    class TileHash {
        <<static>>
        결정론적 해시
    }
    class MapConfig {
        시작 반지름, 등장 규칙
    }
    class ResourceSpawnRule
    class HexCoord {
        <<struct>>
    }
    HexWorld *-- HexMap
    HexWorld *-- Territory
    HexMap ..> TileGenerator
    HexMap --> MapConfig
    TileGenerator ..> TileHash
    TileGenerator ..> MapConfig
    MapConfig o-- ResourceSpawnRule
```

| 상태 | 소유자 | 비고 |
| --- | --- | --- |
| 시드 | `HexWorld` | 생성 후 불변. `HexMap`도 링 생성 입력으로 같은 값을 보관한다(VS-004) |
| 반지름, 좌표별 타일 등급 | `HexMap` | 링 추가로만 늘어난다. 기존 항목은 바뀌지 않는다 |
| 소유 좌표 | `Territory` | 획득·복원으로 늘어난다 |
| 기획 데이터 | `MapConfig` | 생성 시 검증, 이후 불변 |

외부 계층(Game, Network)은 `HexWorld`만 사용한다. `HexMap`, `Territory`, `TileGenerator`는 Domain 내부 협력자지만, 단독 테스트를 위해 `public`으로 둔다.

공통 원칙:
- 기획 수치는 Domain 코드에 두지 않는다. 테스트용 값은 `TestMapConfigs`에만 둔다.
- 해시 상수, 6방향 순서, 링 순회 순서, 규칙 정렬 순서는 저장 호환을 위해 고정한다(ADR-001). `TileHashGoldenTests`가 이를 지킨다.
- 정상 플레이 중 거부는 bool 결과로, 잘못된 기획·저장 데이터는 예외로 알린다(ADR-002).

## 4. VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 시드로 새 게임 지도 만들기 | `HexMapDesign_VS001.md` | 작성됨 |
| VS-002 링 1 나무 최소 보장 | `HexMapDesign_VS002.md` | 작성됨 |
| VS-003 맞닿은 타일 획득으로 영토 넓히기 | `HexMapDesign_VS003.md` | 작성됨 |
| VS-004 가장자리 도달 시 링 확장 | `HexMapDesign_VS004.md` | 작성됨 |
| VS-005 저장 데이터로 지도·영토 복원 | `HexMapDesign_VS005.md` | VS-004 구현 후 작성 |
