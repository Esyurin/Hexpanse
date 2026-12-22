# ResourceDevelopment Tasks

## Status

Approved

## References

- Spec: `Docs/Specs/ResourceDevelopmentSpec.md`
- ADR: `Docs/ADR/ResourceDevelopment/001-DevelopmentDomainModel.md`, `Docs/ADR/ResourceDevelopment/002-WorldSpaceLabels.md`
- 기존 ADR: `Docs/ADR/DesignData/001-DomainConfigConversion.md`, `Docs/ADR/PlayerData/002-SaveScheduling.md`, `Docs/ADR/Economy/003-HudFramework.md`
- Design: `Docs/Designs/ResourceDevelopment/`
- 노션 작업 보드: HEX-6 https://app.notion.com/p/43df21fbd9ae8140ae01eed1c3539757

## Slice Overview

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 자원 타일을 개발해 수입 늘리기 | - | Todo |
| VS-002 | 다시 접속해도 개발 상태 유지하기 | VS-001 | Todo |
| VS-003 | 개발 단계와 비용을 지도에서 보기 | VS-001, VS-002 | Todo |

분해 기준: 확인할 수 있는 동작 순서로 나눴다. VS-001만 있으면 개발한 돈이 재접속 때 사라지므로 표시보다 저장을 먼저 한다. 새 빌드는 VS-002까지 끝난 뒤에 공개한다.

공통:
- 도메인은 `Assets/_Project/01_Scripts/Domain/Development/`, 화면은 `Game/Development/`, 테스트는 `Tests/EditMode/Development/`에 둔다.
- 타입과 멤버 이름은 설계 문서에서 확정한다.
- 서버와 SQL은 바꾸지 않는다.

## Enabler Tasks

없음.

## Vertical Slices

### VS-001. 자원 타일을 개발해 수입 늘리기

**Goal**
- 돈의 첫 사용처와 두 번째 수입원을 만든다.

**Outcome**
- 돈을 모아 소유한 자원 타일을 클릭하면 돈이 줄고 초당 수입이 늘어난다.

**Requirements**
- FR-001~007, FR-011 / EC-001~005, EC-009 / NFR-001, NFR-002
- AC-001~007, AC-013, AC-014

**Dependencies**
- ADR-001

**Scope**
- 포함: 단계 표 읽기와 검증, 개발 규칙, 수입 합산, 클릭 연결, HUD의 초당 수입
- 제외: 저장과 복원(VS-002). 그 전까지 `resources`는 빈 목록으로 저장된다. 타일 위의 표시(VS-003)

**Implementation Tasks**
- [ ] T-001. 단계 표 설정
  - 등급별 단계, 비용, 수입을 담고 Spec 5.4의 수치 조건을 검증한다.
- [ ] T-002. 경제에 돈 쓰기와 개발 수입 더하기 (ADR-001)
  - 돈이 충분할 때만 쓴다. 초당 수입이 바뀌면 알린다. 인구 수입의 기존 동작은 그대로다.
- [ ] T-003. 개발 규칙 (ADR-001)
  - 소유, 등급, 단계, 돈으로 판정하고 한 단계씩 올린다. 성공하면 알린다.
- [ ] T-004. 서버의 `resource_levels` 읽기
  - 기획 데이터 묶음에 더한다. 쓸 수 없으면 기존 안내가 나온다.
- [ ] T-005. 클릭과 HUD 연결
  - 개발 → 인구 → 확장 순서로 처리한다. 로그인을 생략하면 씬의 수치를 쓴다.
- [ ] T-006. 검증
  - EditMode 테스트와 Play 모드

**Acceptance Criteria**
- AC-001~004, AC-006, AC-007, AC-013을 EditMode 테스트로 확인한다.
- AC-005와 AC-014는 Play 모드에서 확인한다. AC-004, AC-006, AC-007은 연결을 보기 위해 Play 모드에서도 확인한다.

**Verification**
- EditMode 테스트, Play 모드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 클릭·수입·확장·기획 데이터의 회귀 없음

### VS-002. 다시 접속해도 개발 상태 유지하기

**Goal**
- 개발에 쓴 돈과 얻은 수입을 잃지 않게 한다.

**Outcome**
- 개발하고 새로 고치거나 다시 로그인해도 단계와 수입이 같다.

**Requirements**
- FR-008, FR-009 / EC-006~009 / NFR-003
- AC-008~010, AC-014(개발용 저장 입력)

**Dependencies**
- VS-001

**Scope**
- 포함: `resources` 쓰기와 읽기, 복원 규칙, 즉시 저장, 개발용 저장 입력
- 제외: 서버 변경, 저장 재시도 규칙 변경

**Implementation Tasks**
- [ ] T-007. 저장된 단계로 복원
  - Spec 5.5의 표대로 거부하거나, 버리거나, 낮춘다. 돈은 쓰지 않는다.
- [ ] T-008. `resources` 저장 형식
  - 1단계 이상만 쓰고 읽는다. 형식이 틀리면 복원할 수 없는 데이터로 다룬다.
- [ ] T-009. 개발하면 바로 저장
- [ ] T-010. 검증
  - EditMode 테스트, 가짜 서버를 쓴 Play 모드, Web 빌드에서 새로 고친 뒤 유지되는지 확인한다.

**Acceptance Criteria**
- AC-008~010, AC-014를 EditMode 테스트와 Play 모드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드, Web 빌드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 기존 계정(`resources`가 빈 목록)이 그대로 시작됨

### VS-003. 개발 단계와 비용을 지도에서 보기

**Goal**
- 어느 타일을 얼마에 개발할 수 있는지 지도에서 바로 알게 한다.

**Outcome**
- 소유한 자원 타일 위에 이름, 단계, 비용이 보이고, 살 수 있게 되면 색이 바뀐다.

**Requirements**
- FR-010, FR-011 / NFR-002
- AC-011, AC-012

**Dependencies**
- VS-001, VS-002(복원된 데이터 확인), ADR-002

**Scope**
- 포함: 임시 텍스트 표시, 폰트 글자 추가
- 제외: 아이콘과 말풍선(HEX-11), 연출(HEX-12)

**Implementation Tasks**
- [ ] T-011. 폰트에 없는 글자 추가 (Economy ADR-003)
- [ ] T-012. 타일 위의 표시 (ADR-002)
  - 시작할 때, 타일을 얻을 때, 개발할 때, 개발 가능 여부가 바뀔 때 갱신한다.
- [ ] T-013. 검증
  - 글자, 색, 새 타일, 겹친 클릭, 복원된 데이터를 Play 모드와 화면 캡처로 확인한다.

**Acceptance Criteria**
- AC-011, AC-012를 Play 모드와 화면 캡처로 확인한다.

**Verification**
- EditMode 테스트, Play 모드, 화면 캡처

**Definition of Done**
- 구현 작업과 완료 조건 충족, 지도 조작의 회귀 없음

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-001 |
| FR-002 | VS-001 | AC-001, AC-002 |
| FR-003 | VS-001 | AC-003 |
| FR-004 | VS-001 | AC-002 |
| FR-005 | VS-001 | AC-004 |
| FR-006 | VS-001 | AC-005 |
| FR-007 | VS-001 | AC-007 |
| FR-008 | VS-002 | AC-008, AC-009 |
| FR-009 | VS-002 | AC-010 |
| FR-010 | VS-003 | AC-011, AC-012 |
| FR-011 | VS-001, VS-003 | AC-013 |
| EC-001 | VS-001 | AC-001 |
| EC-002, EC-003 | VS-001 | AC-005 |
| EC-004 | VS-001 | AC-006 |
| EC-005 | VS-001 | AC-004 |
| EC-006 | VS-002 | AC-009 |
| EC-007 | VS-002 | AC-008 |
| EC-008 | VS-002 | AC-010 |
| EC-009 | VS-001, VS-002 | AC-014 |
| NFR-001, NFR-002 | VS-001, VS-003 | AC-013 |
| NFR-003 | VS-002 | Web 빌드 확인 |

## Pending Decisions

없음

## Final Verification

- Spec의 모든 완료 조건을 확인한다.
- 실제 계정으로 자원을 개발하고 다시 로그인해 유지되는지 확인한다. `[수동 확인]`
- 클릭, 확장, 저장, 로그아웃, 로그인 생략의 회귀를 확인한다.
