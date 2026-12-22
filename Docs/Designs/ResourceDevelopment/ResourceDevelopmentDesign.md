# ResourceDevelopment Design (개요)

Level 2

## 1. 기능 개요

소유한 자원 타일을 돈으로 개발해 초당 수입을 늘린다. 이 문서는 VS 문서들이 공유하는 구조만 정리한다.

- Spec: `Docs/Specs/ResourceDevelopmentSpec.md` (Approved)
- ADR: `Docs/ADR/ResourceDevelopment/001-DevelopmentDomainModel.md`, `002-WorldSpaceLabels.md` (Accepted)
- Tasks: `Docs/Tasks/ResourceDevelopmentTasks.md`

## 2. 기존 코드 분석

확인된 사실 (2026-12-22, `feature/resource-development` 브랜치, 구현 전):

- `NationEconomy`가 인구와 돈을 소유한다. 초당 수입은 인구 × 인구당 수입뿐이고 돈을 쓰는 동작이 없다. 수입이 0이면 시간이 지나도 돈을 바꾸지 않는다.
- `HexWorld`는 좌표의 자원 등급과 소유 여부를 알려 준다. 등급은 시드와 등장 규칙으로 다시 계산한 값이다. 지도 밖 좌표는 조회가 거짓이다.
- `MapBootstrap`의 클릭 처리는 수입 반영 → 인구 증가 → 확장 순서이고, 앞 단계가 처리하면 끝난다.
- `EconomyHudView`는 인구가 바뀔 때만 초당 수입을 다시 그린다.
- `DesignDataParser`는 `constants`와 `resource_spawns`만 읽고, 하나라도 잘못되면 전체를 거부한다. 배포된 서버의 `/tables`에는 `resource_levels` 9줄이 이미 있다.
- 유저 데이터의 `resources`는 항상 빈 목록으로 쓰고, 읽을 때 무시한다. 서버의 초기 데이터에도 `resources: []`가 있다. 서버는 저장된 JSON의 내용을 검사하지 않는다.
- `PlayerAutoSave`는 인구와 돈이 바뀌면 30초 주기로, 타일을 얻으면 바로 저장하게 한다.
- 카메라는 각도가 고정이고 이동과 줌만 한다. 클릭은 광선과 평면으로 판정한다.

## 3. 목표 구조와 상태 소유권

```mermaid
classDiagram
    class MapBootstrap {
        생성·복원·클릭 순서
    }
    class ResourceDevelopment {
        <<Domain>>
        타일별 단계, 개발 규칙
    }
    class DevelopmentConfig {
        <<Domain>>
        등급별 단계 표
    }
    class NationEconomy {
        <<Domain>>
        인구, 돈, 초당 수입
    }
    class HexWorld {
        <<Domain>>
        등급, 소유
    }
    class EconomyHudView {
        초당 수입 표시
    }
    MapBootstrap --> ResourceDevelopment : 개발 요청
    ResourceDevelopment --> HexWorld : 등급·소유 조회
    ResourceDevelopment --> NationEconomy : 돈 쓰기, 개발 수입 전달
    ResourceDevelopment --> DevelopmentConfig : 비용·수입 조회
    EconomyHudView --> NationEconomy : 수입 바뀜 구독
```

- 타일별 단계는 `ResourceDevelopment`만 바꾼다. 0단계인 타일은 기록하지 않는다.
- 돈은 `NationEconomy`만 바꾼다. 개발 수입의 합은 `ResourceDevelopment`가 계산해 넘기고 `NationEconomy`가 보관한다.
- 단계 표는 `GameDesignData` 묶음에 들어 있고 플레이 중에 바뀌지 않는다.
- 저장(VS-002)과 타일 위의 표시(VS-003)는 개발 규칙을 계산하지 않고 도메인의 조회와 알림만 쓴다. 개발 알림 외에 돈 바뀜과 타일 획득 알림도 필요하다.

## 4. VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 자원 타일을 개발해 수입 늘리기 | `ResourceDevelopmentDesign_VS001.md` | 구현 완료 |
| VS-002 다시 접속해도 개발 상태 유지하기 | `ResourceDevelopmentDesign_VS002.md` | 구현 완료 |
| VS-003 개발 단계와 비용을 지도에서 보기 | `ResourceDevelopmentDesign_VS003.md` | 구현 완료 |
