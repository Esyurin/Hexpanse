# DesignData Tasks

## Status

Approved

## References

- Spec: `Docs/Specs/DesignDataSpec.md`
- ADR: `Docs/ADR/DesignData/001-DomainConfigConversion.md`, `Docs/ADR/DesignData/002-LoadEveryGameStart.md`
- 기존 ADR: `Docs/ADR/PlayerData/001-LoadInGameScene.md`, `Docs/ADR/Auth/002-NetworkLayerStructure.md`, `Docs/ADR/Auth/004-ErrorResponseContract.md`, `Docs/ADR/Economy/003-HudFramework.md`
- Design: `Docs/Designs/DesignData/`
- 노션 작업 보드: HEX-5 https://app.notion.com/p/43df21fbd9ae81f3b18deb1f3b92a4e3

## Slice Overview

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 서버가 준 수치로 게임 시작하기 | - | Done |
| VS-002 | 수치를 받지 못하면 알맞게 알리기 | VS-001 | Done |
| VS-003 | 새 계정도 서버의 시작 반지름으로 시작하기 | VS-001 | Done |

분해 기준: 확인할 수 있는 동작 순서로 나눴다. VS-001을 배포하면 게임잼의 기획 데이터 연동 요건을 채운다.

공통:
- 클라이언트는 `Assets/_Project/01_Scripts/`의 `Network/`, `Game/`, `Tests/EditMode/Network/`, 서버는 hexpanse-server의 `sql/`, `src/`, `tests/`에 둔다.
- 타입과 멤버 이름은 설계 문서에서 확정한다.
- Supabase에서 SQL을 실행하는 일은 사용자가 한다. 서버 `main` push는 매번 사용자 승인을 받는다. 순서는 SQL 실행 → 서버 push → 확인 → 새 클라이언트 공개다.

## Enabler Tasks

없음.

## Vertical Slices

### VS-001. 서버가 준 수치로 게임 시작하기

**Goal**
- 지도, 경제, 확장 수치를 서버에서 받아 게임을 시작한다.

**Outcome**
- 서버의 수치를 바꾸고 다시 시작하면 게임이 바뀐 수치를 따른다.

**Requirements**
- FR-001, FR-002, FR-003, FR-004(자동 재시도), FR-005, FR-006, FR-008, FR-010 / EC-001, EC-002, EC-005 / NFR-001, NFR-002
- AC-001, AC-002, AC-004, AC-006, AC-008, AC-009

**Dependencies**
- ADR-001, ADR-002

**Scope**
- 포함: 서버 테이블과 `/tables`, 받기, 변환, 검증, 게임 시작에 쓰기
- 제외: 실패 안내 문구의 구분(VS-002). 그 전까지는 저장 데이터의 실패 안내를 같이 쓴다. 새 계정의 시작 반지름(VS-003)

**Implementation Tasks**
- [x] T-001. 서버: 기획 테이블 SQL
  - 네 테이블을 만들고 Spec 5.2의 값을 넣는다. 다시 실행해도 같은 결과가 되게 한다. RLS를 켜고 정책을 두지 않으며, 서버가 읽을 권한을 명시한다.
- [x] T-002. 서버: `/tables` 연결과 오류 응답
  - 비밀 키로 읽고 정해진 순서로 돌려준다. 데이터베이스 오류는 `/player`와 같게 응답한다. 가짜 데이터베이스로 테스트한다.
- [x] T-003. 클라이언트: 읽기와 변환 (ADR-001)
  - 응답을 도메인 설정으로 바꾼다. 쓸 수 없으면 예외 없이 알린다.
- [x] T-004. 클라이언트: 받기 (ADR-002)
  - 시작할 때의 재시도 규칙으로 받고, 받지 못함과 쓸 수 없음을 구분한다.
- [x] T-005. 게임 시작에 연결
  - 유저 데이터보다 먼저 받아 복원과 시작에 쓴다. 로그인을 생략하면 씬의 수치를 쓴다.
- [x] T-006. EditMode 테스트
  - 올바른 데이터, Spec 5.3의 각 경우, 재시도, 거부 응답, 취소를 확인한다.
- [x] T-007. 배포와 검증
  - 사용자가 SQL을 실행하고 승인하면 서버를 배포한다. 배포된 값을 Spec 5.2와 대조하고, Play 모드와 Web 빌드에서 확인한다.
  - 2026-12-22: 서버 테스트, SQL의 로컬 실행, EditMode, Play 모드 확인을 마쳤다. Supabase에서 SQL을 실행하고 서버를 배포한 뒤 배포된 값 29줄이 Spec 5.2와 같은 것, RLS와 정책, Web 빌드를 확인했다. 사용자가 기존 계정과 새 계정으로 게임이 시작되는 것을 확인했다.

**Acceptance Criteria**
- AC-001을 배포된 서버에서, AC-008을 서버 테스트로, AC-002, AC-004, AC-006, AC-009를 EditMode 테스트와 Play 모드에서 확인한다.

**Verification**
- 서버 테스트, EditMode 테스트, Play 모드, 배포된 `/tables` 요청, Web 빌드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 유저 데이터 불러오기와 저장의 회귀 없음

### VS-002. 수치를 받지 못하면 알맞게 알리기

**Goal**
- 게임 수치를 받지 못한 것과 저장 데이터를 받지 못한 것을 유저가 구분한다.

**Outcome**
- 기획 데이터가 문제일 때 저장 데이터를 잃었다고 오해하지 않고, 다시 시도하거나 로그아웃할 수 있다.

**Requirements**
- FR-004, FR-007 / EC-004
- AC-003, AC-005

**Dependencies**
- VS-001

**Scope**
- 포함: 기획 데이터의 실패 안내 두 가지, 폰트 글자 추가, 두 버튼의 동작 확인
- 제외: 버튼과 화면 배치의 변경

**Implementation Tasks**
- [x] T-008. 안내 문구 구분
  - 받지 못함과 쓸 수 없음의 문구를 저장 데이터와 따로 둔다.
- [x] T-009. 폰트에 없는 글자 추가 (Economy ADR-003)
- [x] T-010. 검증
  - 서버 중단과 복구, 500, 쓸 수 없는 데이터, 두 버튼, 저장 데이터 실패의 회귀를 Play 모드에서 확인한다.

**Acceptance Criteria**
- AC-003, AC-005를 Play 모드와 화면 캡처로 확인한다.

**Verification**
- EditMode 테스트, Play 모드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 저장 데이터의 안내가 그대로임

### VS-003. 새 계정도 서버의 시작 반지름으로 시작하기

**Goal**
- 시작 반지름을 고칠 곳을 기획 데이터 한곳으로 줄인다.

**Outcome**
- `start_radius`를 바꾸면 새 계정의 초기 데이터도 그 값을 쓴다.

**Requirements**
- FR-009 / EC-006
- AC-007

**Dependencies**
- VS-001

**Scope**
- 포함: 서버의 초기 데이터 생성, 서버 문서의 설명
- 제외: 저장된 계정의 변경

**Implementation Tasks**
- [x] T-011. 초기 데이터가 기획 데이터의 시작 반지름을 쓰게 하기
  - 초기 데이터를 만들 때만 읽는다. 값이 없거나 잘못되면 저장하지 않고 500으로 응답한다.
- [x] T-012. 서버 테스트와 배포
  - 새 계정, `{}`인 계정, 저장된 계정, 잘못된 값을 확인한다. 승인을 받아 배포한다.
  - 2026-12-22: 서버 테스트를 마치고 배포했다.

**Acceptance Criteria**
- AC-007이 서버 테스트로 통과한다.

**Verification**
- 서버 테스트, 배포된 서버의 응답 확인

**Definition of Done**
- 구현 작업과 완료 조건 충족, 시드 발급의 회귀 없음

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001, FR-002 | VS-001 | AC-001 |
| FR-003 | VS-001 | AC-002 |
| FR-004 | VS-001, VS-002 | AC-003 |
| FR-005, FR-006 | VS-001 | AC-004 |
| FR-007 | VS-002 | AC-005 |
| FR-008 | VS-001 | AC-006 |
| FR-009 | VS-003 | AC-007 |
| FR-010 | VS-001 | AC-008 |
| EC-001 | VS-001 | AC-002 |
| EC-002 | VS-001 | AC-009 |
| EC-003 | - | - (운영 규칙이라 구현 없음) |
| EC-004 | VS-002 | AC-003 |
| EC-005 | VS-001 | EditMode 테스트(취소) |
| EC-006 | VS-003 | AC-007 |
| NFR-001 | VS-001~003 | EditMode 테스트, 서버 테스트 |
| NFR-002 | VS-001 | Web 빌드 확인 |

## Pending Decisions

없음

## Final Verification

- Spec의 모든 완료 조건을 확인한다.
- 배포 서버와 실제 계정으로 로그인해 게임이 시작되는지 확인한다. `[수동 확인]`
- 로그인, 불러오기, 저장, 로그아웃, 로그인 생략의 회귀를 확인한다.
