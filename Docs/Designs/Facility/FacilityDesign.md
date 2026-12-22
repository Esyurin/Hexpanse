# Facility Design (개요)

Level 2

## 1. 기능 개요

돈으로 시설을 사서 소유한 빈 타일에 놓고, 이웃에 따라 달라지는 효과로 인구와 돈을 늘린다. 이 문서는 VS 문서들이 공유하는 구조만 정리한다.

- Spec: `Docs/Specs/FacilitySpec.md` (Approved)
- ADR: `Docs/ADR/Facility/001-FacilityDomainModel.md`, `002-PlacementSession.md`, `003-ClaimableChangeNotification.md` (Accepted)
- Tasks: `Docs/Tasks/FacilityTasks.md`

## 2. 기존 코드 분석

확인된 사실 (2026-12-22, `feature/facility-placement` 브랜치, 구현 전):

- `NationEconomy`가 인구와 돈을 소유한다. 인구는 클릭으로만 늘고, 지난 시간의 수입은 일정한 초당 수입 × 시간으로 계산한다. 돈 쓰기와 개발 수입 합계 받기가 있다.
- `ResourceDevelopment`가 타일별 단계와 개발 수입의 합을 갖는다. 타일 하나의 현재 수입을 묻는 조회는 없다.
- `TerritoryExpansion`은 인구나 영토가 바뀔 때마다 같은 알림을 낸다. `HexMapView`는 그때마다 얻을 수 있는 타일을 모두 다시 조회한다.
- `HexMapView`는 소유한 타일이면 강조 여부를 보지 않고 소유 머티리얼을 쓴다.
- `MapBootstrap`의 클릭 처리는 수입 반영 → 개발 → 인구 → 확장 순서다. 복원 순서는 지도 → 경제 → 개발이다.
- `MapPointerInput`은 UI 위에서 누른 입력을 타일 클릭으로 보지 않는다. 마우스가 가리키는 타일을 알려 주는 방법은 없다.
- 배포된 서버의 `/tables`에 `facilities` 4줄이 있다. `DesignDataParser`는 읽지 않는다.
- 유저 데이터의 `facilities`는 빈 목록으로, `settings`는 모두 `false`로 쓰고 읽을 때 무시한다. 서버의 초기 데이터에도 같은 값이 있다.
- 정적 폰트에 `농`, `배`, `치`, `취`, `소`, `신`, `전`, `광`, `산`, `동`, `클`, `릭`이 없다.

## 3. 목표 구조와 상태 소유권

```mermaid
classDiagram
    class MapBootstrap {
        생성·복원·클릭 순서
    }
    class FacilityPlacement {
        <<Domain>>
        놓으려는 시설, 자동 배치 설정
    }
    class NationFacilities {
        <<Domain>>
        좌표별 시설, 배치 규칙, 효과 계산
    }
    class FacilityConfig {
        <<Domain>>
        종류별 수치
    }
    class NationEconomy {
        <<Domain>>
        인구, 돈, 시설 효과 묶음
    }
    class ResourceDevelopment {
        <<Domain>>
        타일별 단계와 수입
    }
    class HexWorld {
        <<Domain>>
        등급, 소유
    }
    MapBootstrap --> FacilityPlacement : 배치 요청
    FacilityPlacement --> NationFacilities : 배치 실행
    NationFacilities --> FacilityConfig : 비용·효과 조회
    NationFacilities --> HexWorld : 등급·소유 조회
    NationFacilities --> ResourceDevelopment : 단계·수입 조회 (VS-002)
    NationFacilities --> NationEconomy : 돈 쓰기, 효과 전달
```

- 좌표별 시설은 `NationFacilities`만 바꾼다. 효과를 계산해 경제에 넘기는 곳도 여기 하나다.
- 인구와 돈은 `NationEconomy`만 바꾼다. 경제는 받은 효과의 합만 알고 시설 종류와 이웃을 모른다.
- 놓으려는 시설과 자동 배치 설정은 `FacilityPlacement`가 갖는다. 지도 강조, 배치 안내, 미리보기가 모두 이 상태를 본다.
- 도메인 객체는 함께 만들고 함께 버리므로 서로의 구독을 해제하지 않는다. 화면은 파괴될 때 해제한다.
- 화면은 도메인의 조회와 알림만 쓴다. 비용, 배치 가능 여부, 효과를 계산하지 않는다.

## 4. VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 농장을 사서 놓고 인구를 자동으로 늘리기 | `FacilityDesign_VS001.md` | 구현 완료 |
| VS-002 신전, 시장, 광산으로 클릭과 수입 늘리기 | `FacilityDesign_VS002.md` | 구현 완료 |
| VS-003 다시 접속해도 시설 유지하기 | `FacilityDesign_VS003.md` | 구현 완료 |
| VS-004 자동 배치로 바로 놓기 | `FacilityDesign_VS004.md` | 구현 완료 |
| VS-005 놓기 전에 효과 미리 보기 | `FacilityDesign_VS005.md` | 구현 완료 |
