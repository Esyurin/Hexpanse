# AutoExpand Design (개요)

Level 2

## 1. 기능 개요

설정을 켜 두면 기준 인구에 닿을 때마다 자원 타일을 우선으로 골라 영토를 저절로 넓힌다. 이 문서는 VS 문서들이 공유하는 구조만 정리한다.

- Spec: `Docs/Specs/AutoExpandSpec.md` (Approved)
- ADR: `Docs/ADR/AutoExpand/001-AutoExpansionTrigger.md` (Accepted)
- Tasks: `Docs/Tasks/AutoExpandTasks.md`

## 2. 기존 코드 분석

확인된 사실 (2026-12-22, `feature/auto-expand` 브랜치, 구현 전):

- `TerritoryExpansion`이 조건 판정과 획득을 맡고 상태를 두지 않는다. `GetClaimableTiles`는 조건을 채웠을 때만 확장 가능 타일을 새로 구한다.
- `HexWorld.TryClaim`은 영토 추가 → "타일 획득됨" 알림 → 링 추가 → "링 추가됨" 알림 순서다.
- `NationEconomy`는 클릭과 시간 반영에서 인구와 돈을 모두 바꾼 뒤에 "인구 바뀜"을 알린다. 인구는 줄지 않는다.
- `MapBootstrap`의 타일 클릭 처리는 지난 시간을 먼저 반영하고 클릭을 판단한다.
- `HexMapView`는 획득과 강조 변경을 알림으로 받아 다시 조회한다. 배치 모드에서는 놓을 수 있는 타일을 강조한다.
- `PlayerAutoSave`는 "타일 획득됨"마다 즉시 저장을 요청한다. `PlayerDataSaver`는 요청을 표시만 해 두고 프레임 끝에 한 번 보낸다.
- `FacilityPlacement`는 후보 수를 받아 번호를 돌려주는 함수를 생성할 때 받는다. `MapBootstrap`이 Unity의 난수를 연결한다.
- `settings.auto_expand`는 항상 `false`로 쓰고 읽은 값은 무시한다.
- 폰트에 `자동 확장`의 글자가 모두 있다.

## 3. 목표 구조와 상태 소유권

```mermaid
classDiagram
    class MapBootstrap {
        생성, 난수 연결
    }
    class AutoExpandToggle {
        설정 표시와 변경
    }
    class AutoExpansion {
        <<Domain>>
        자동 확장 설정, 대상 선택, 연속 확장
    }
    class TerritoryExpansion {
        <<Domain>>
        조건 판정, 획득
    }
    class NationEconomy {
        <<Domain>>
        인구
    }
    class HexWorld {
        <<Domain>>
        등급, 영토
    }
    MapBootstrap --> AutoExpansion : 생성
    AutoExpandToggle --> AutoExpansion : 설정 변경
    AutoExpansion --> TerritoryExpansion : 후보 조회, 획득 요청
    AutoExpansion --> NationEconomy : 인구 변경 알림 구독
    AutoExpansion --> HexWorld : 등급 조회
```

- 설정은 `AutoExpansion`만 바꾼다. 조건 판정과 획득은 `TerritoryExpansion`에 맡긴다.
- 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
- 화면은 얻은 이유를 구별하지 않는다. 지금 있는 알림만으로 갱신된다.

## 4. VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 켜 두면 영토가 저절로 넓어지기 | `AutoExpandDesign_VS001.md` | 구현 완료 |
| VS-002 다시 접속해도 자동 확장 설정 유지하기 | `AutoExpandDesign_VS002.md` | 구현 완료 |
