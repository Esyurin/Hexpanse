# AutoExpand Tasks

## Status

Approved

## References

- Spec: `Docs/Specs/AutoExpandSpec.md`
- ADR: `Docs/ADR/AutoExpand/001-AutoExpansionTrigger.md`
- 기존 ADR: `Docs/ADR/Expansion/001-ExpansionDomainModel.md`, `Docs/ADR/Facility/002-PlacementSession.md`, `Docs/ADR/PlayerData/002-SaveScheduling.md`
- Design: `Docs/Designs/AutoExpand/`
- 노션 작업 보드: HEX-8 https://app.notion.com/p/43df21fbd9ae819b9a52e19db71a8620

## Slice Overview

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 켜 두면 영토가 저절로 넓어지기 | - | Pending |
| VS-002 | 다시 접속해도 자동 확장 설정 유지하기 | VS-001 | Pending |

분해 기준: 토글부터 확장까지의 흐름을 먼저 완성하고 저장을 더한다. VS-001만 있어도 다시 접속하면 꺼질 뿐 잃는 데이터는 없다.

공통:
- 규칙은 `Assets/_Project/01_Scripts/Domain/Expansion/`, 화면은 `Game/Expansion/`, 테스트는 `Tests/EditMode/Expansion/`에 둔다.
- 타입과 멤버 이름은 설계 문서에서 확정한다.
- 서버는 바꾸지 않는다.

## Enabler Tasks

없음.

## Vertical Slices

### VS-001. 켜 두면 영토가 저절로 넓어지기

**Goal**
- 기준 인구에 닿을 때마다 자원을 우선으로 타일을 자동으로 얻는다.

**Outcome**
- 토글을 켜면 클릭이나 농장으로 인구가 기준에 닿는 순간 영토가 넓어진다. 끄면 멈춘다.

**Requirements**
- FR-001~007, FR-009 / EC-001~004, EC-007 / NFR-001~003
- AC-001~004, AC-005의 켜는 부분, AC-006, AC-007, AC-010의 표시 부분, AC-011, AC-012

**Dependencies**
- ADR-001

**Scope**
- 포함: 설정, 대상 선택, 연속 확장, 토글. 항상 꺼진 채로 시작한다
- 제외: 저장과 복원, 켜진 설정으로 시작하기(VS-002), 확장 연출(HEX-12)

**Implementation Tasks**
- [ ] T-001. 대상 선택과 연속 확장 (ADR-001)
  - 자원 후보가 있으면 그중에서, 없으면 전체에서 뽑는다. 조건을 먼저 확인하고, 획득이 끝날 때마다 후보를 다시 구한다.
- [ ] T-002. 설정과 확장 시점 (ADR-001)
  - 인구가 바뀔 때와 켤 때 시도한다. 꺼져 있으면 아무 일도 하지 않는다.
- [ ] T-003. 시작 담당 연결과 토글
  - Unity 난수를 연결하고 토글을 게임 화면에 둔다.
- [ ] T-004. 검증
  - EditMode 테스트, Play 모드(클릭, 농장, 배치 모드, 끄기), 화면 캡처

**Acceptance Criteria**
- AC-001~006, AC-011을 EditMode 테스트로, AC-005~007과 AC-010을 Play 모드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드, 화면 캡처

**Definition of Done**
- 구현 작업과 완료 조건 충족, 직접 확장, 배치, 개발의 회귀 없음

### VS-002. 다시 접속해도 자동 확장 설정 유지하기

**Goal**
- 켜 둔 설정이 다음 접속에도 이어지게 한다.

**Outcome**
- 토글을 켜고 다시 접속하면 켜져 있고, 조건을 채우면 바로 확장한다.

**Requirements**
- FR-008, FR-006의 시작 부분 / EC-005, EC-006 / NFR-004
- AC-005의 시작 부분, AC-008~010

**Dependencies**
- VS-001

**Scope**
- 포함: `settings.auto_expand` 읽기와 쓰기, 켜진 설정으로 시작하기, 저장 시점, 개발용 시작값
- 제외: 서버 변경

**Implementation Tasks**
- [ ] T-005. `settings.auto_expand` 읽기와 쓰기
  - 없거나 null이거나 형식이 다르면 복원할 수 없는 데이터로 다룬다(Spec 5.3).
- [ ] T-006. 켜진 설정으로 시작하기와 저장 시점 (ADR-001)
  - 화면과 저장이 연결된 뒤에 첫 확장을 한 번 요청한다. 개발용 입력에 설정을 더한다.
  - 설정이 바뀌면 다음 저장에 담는다. 자동으로 얻은 타일은 기존의 즉시 저장을 따른다.
- [ ] T-007. 검증
  - EditMode 테스트, 가짜 서버로 Play 모드, Web 빌드

**Acceptance Criteria**
- AC-008을 EditMode 테스트로, AC-009와 AC-010을 Play 모드에서, NFR-004를 Web 빌드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드, Web 빌드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 자동 배치 설정과 시설 저장의 회귀 없음

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-001, AC-006 |
| FR-002 | VS-001 | AC-001 |
| FR-003 | VS-001 | AC-002 |
| FR-004 | VS-001 | AC-003 |
| FR-005 | VS-001 | AC-004 |
| FR-006 | VS-001, VS-002 | AC-005 |
| FR-007 | VS-001 | AC-007 |
| FR-008 | VS-002 | AC-008, AC-009 |
| FR-009 | VS-001, VS-002 | AC-010 |
| EC-001 | VS-001 | AC-004 |
| EC-002, EC-004 | VS-001 | AC-011 |
| EC-003 | VS-001 | AC-012 |
| EC-005 | VS-002 | AC-008 |
| EC-006 | VS-002 | AC-009 |
| EC-007 | VS-001 | AC-005 |
| NFR-001~003 | VS-001 | AC-012 |
| NFR-004 | VS-002 | Web 빌드 확인 |

## Pending Decisions

없음

## Final Verification

- Spec의 모든 완료 조건을 확인한다.
- 실제 계정으로 설정을 켜고 다시 로그인해 유지되는지 확인한다. `[수동 확인]`
- 클릭, 직접 확장, 개발, 배치, 저장, 로그아웃, 로그인 생략의 회귀를 확인한다.
