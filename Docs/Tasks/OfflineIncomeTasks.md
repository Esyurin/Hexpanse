# OfflineIncome Tasks

## Status

Approved

## References

- Spec: `Docs/Specs/OfflineIncomeSpec.md`
- ADR: `Docs/ADR/OfflineIncome/001-OfflineIncomeGrant.md`
- 기존 ADR: `Docs/ADR/PlayerData/002-SaveScheduling.md`, `Docs/ADR/DesignData/001-DomainConfigConversion.md`, `Docs/ADR/Economy/003-HudFramework.md`
- Design: `Docs/Designs/OfflineIncome/`
- 노션 작업 보드: HEX-16 https://app.notion.com/p/43ef21fbd9ae8135867cc22b56ee0ed7

## Slice Overview

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 다시 접속하면 쌓인 돈 받기 | - | Pending |
| VS-002 | 얼마를 받았는지 팝업으로 알기 | VS-001 | Pending |

분해 기준: 돈이 맞게 들어오고 저장되는 흐름을 먼저 완성하고 안내를 더한다. VS-001만 있어도 보상은 정확하고, HUD의 돈으로 확인할 수 있다.

공통:
- 규칙은 `Assets/_Project/01_Scripts/Domain/Economy/`, 화면은 `Game/PlayerData/`, 테스트는 `Tests/EditMode/`의 같은 이름 폴더에 둔다.
- 타입과 멤버 이름은 설계 문서에서 확정한다.
- 서버와 저장 형식은 바꾸지 않는다.

## Enabler Tasks

없음.

## Vertical Slices

### VS-001. 다시 접속하면 쌓인 돈 받기

**Goal**
- 게임을 끈 동안의 수입을 서버가 잰 시간으로 계산해 지급한다.

**Outcome**
- 다시 접속하면 HUD의 돈에 보상이 들어 있고, 바로 저장된다.

**Requirements**
- FR-001~005 / EC-001~008 / NFR-001, NFR-002
- AC-001~005, AC-006의 지급과 즉시 저장 부분, AC-009의 지급 부분

**Dependencies**
- ADR-001

**Scope**
- 포함: 계산, 상수와 경과 시간 읽기, 지급, 즉시 저장, 개발용 경과 시간
- 제외: 팝업과 표기(VS-002)

**Implementation Tasks**
- [ ] T-001. 상한과 효율을 적용한 계산 (ADR-001)
  - 설정은 만들 때 0 이상의 유한한 수인지 검증한다. 0 이하의 경과 시간은 0으로 본다.
- [ ] T-002. `offline_max_hours`, `offline_efficiency`, `offline_seconds` 읽기
  - 없거나 잘못되면 각각 쓸 수 없는 기획 데이터, 복원할 수 없는 데이터로 다룬다(Spec 5.4).
- [ ] T-003. 지급과 즉시 저장 (ADR-001)
  - 연결이 끝난 뒤 한 번 지급한다. 받은 돈이 없으면 저장을 요청하지 않는다. 개발용 경과 시간을 더한다.
- [ ] T-004. 검증
  - EditMode 테스트, 가짜 서버로 Play 모드(지급, 다시 접속, 저장 실패)

**Acceptance Criteria**
- AC-001~004를 EditMode 테스트로, AC-002, AC-005, AC-006, AC-009의 해당 부분을 Play 모드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 불러오기, 저장, 자동 확장의 회귀 없음

### VS-002. 얼마를 받았는지 팝업으로 알기

**Goal**
- 자리를 비운 시간과 받은 돈을 돌아온 직후에 알린다.

**Outcome**
- 1분 넘게 비웠다가 접속하면 팝업이 나오고, 확인을 누르면 게임을 이어 간다.

**Requirements**
- FR-006~008 / EC-001~003 / NFR-002, NFR-003
- AC-006~010

**Dependencies**
- VS-001

**Scope**
- 포함: 팝업을 띄우는 조건, 시간과 돈의 표기, 상한 안내, 확인 버튼, 폰트 글자
- 제외: 카운트업과 스타일(HEX-14)

**Implementation Tasks**
- [ ] T-005. 팝업 조건과 상한 초과 판정
  - 1분 기준은 코드의 상수로 둔다. 서버 기획 데이터에 넣지 않는다.
- [ ] T-006. 시간 표기와 팝업 화면
  - 0인 단위는 뺀다. 정적 폰트에 없는 글자(간, 대, 리, 분, 쌓, 안, 운, 최)를 더한다. 팝업이 뒤의 지도와 버튼을 막는다.
- [ ] T-007. 검증
  - EditMode 테스트, Play 모드, 화면 캡처, Web 빌드

**Acceptance Criteria**
- AC-006, AC-007을 EditMode 테스트로, AC-006~009를 Play 모드에서, AC-010을 Web 빌드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드, 화면 캡처, Web 빌드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 불러오기 화면과 로그아웃 화면의 회귀 없음

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-001 |
| FR-002 | VS-001 | AC-003 |
| FR-003 | VS-001 | AC-001, AC-004 |
| FR-004 | VS-001 | AC-002 |
| FR-005 | VS-001 | AC-005 |
| FR-006 | VS-002 | AC-006, AC-007 |
| FR-007 | VS-002 | AC-007 |
| FR-008 | VS-002 | AC-008 |
| EC-001, EC-002 | VS-001, VS-002 | AC-006 |
| EC-003 | VS-001, VS-002 | AC-005 |
| EC-004, EC-005 | VS-001 | AC-005 |
| EC-006 | VS-001 | AC-003 |
| EC-007 | VS-001 | AC-002 |
| EC-008 | VS-001, VS-002 | AC-009 |
| NFR-001 | VS-001 | AC-001 |
| NFR-002 | VS-001, VS-002 | 코드 리뷰 |
| NFR-003 | VS-002 | AC-010 |

## Pending Decisions

없음

## Final Verification

- Spec의 모든 완료 조건을 확인한다.
- 실제 계정으로 1분 넘게 나갔다가 다시 접속해 팝업과 돈을 확인한다. `[수동 확인]`
- 불러오기, 저장, 로그아웃, 자동 확장, 로그인 생략의 회귀를 확인한다.
