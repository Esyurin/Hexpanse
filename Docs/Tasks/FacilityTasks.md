# Facility Tasks

## Status

Approved

## References

- Spec: `Docs/Specs/FacilitySpec.md`
- ADR: `Docs/ADR/Facility/001-FacilityDomainModel.md`, `Docs/ADR/Facility/002-PlacementSession.md`, `Docs/ADR/Facility/003-ClaimableChangeNotification.md`
- 기존 ADR: `Docs/ADR/DesignData/001-DomainConfigConversion.md`, `Docs/ADR/PlayerData/002-SaveScheduling.md`, `Docs/ADR/Economy/003-HudFramework.md`, `Docs/ADR/ResourceDevelopment/002-WorldSpaceLabels.md`
- Design: `Docs/Designs/Facility/`
- 노션 작업 보드: HEX-7 https://app.notion.com/p/43df21fbd9ae8164846deca55b265c70

## Slice Overview

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 농장을 사서 놓고 인구를 자동으로 늘리기 | - | Pending |
| VS-002 | 신전, 시장, 광산으로 클릭과 수입 늘리기 | VS-001 | Pending |
| VS-003 | 다시 접속해도 시설 유지하기 | VS-002 | Pending |
| VS-004 | 자동 배치로 바로 놓기 | VS-003 | Pending |
| VS-005 | 놓기 전에 효과 미리 보기 | VS-002 | Pending |

분해 기준: 확인할 수 있는 동작 순서로 나눴다. 농장 하나로 구매부터 효과까지의 흐름을 먼저 완성하고 나머지 종류를 더한다. 새 빌드는 VS-003까지 끝난 뒤에 공개한다. 그 전에는 다시 접속하면 시설에 쓴 돈이 사라진다. 일정이 모자라면 VS-005, VS-004 순서로 미룬다.

공통:
- 도메인은 `Assets/_Project/01_Scripts/Domain/Facilities/`, 화면은 `Game/Facilities/`, 테스트는 `Tests/EditMode/Facilities/`에 둔다.
- 타입과 멤버 이름은 설계 문서에서 확정한다.
- 서버와 SQL은 바꾸지 않는다.

## Enabler Tasks

없음.

## Vertical Slices

### VS-001. 농장을 사서 놓고 인구를 자동으로 늘리기

**Goal**
- 구매, 배치 모드, 배치, 효과로 이어지는 전체 흐름을 농장으로 완성한다.

**Outcome**
- 농장 버튼을 누르고 강조된 타일을 클릭하면 돈이 줄고, 클릭하지 않아도 인구가 늘어난다. 농장끼리 붙이면 더 빨리 는다.

**Requirements**
- FR-001~005, FR-009, FR-013, FR-016~018 / EC-001, EC-002, EC-004~007, EC-009, EC-012 / NFR-001~003
- AC-001~003, AC-007~010, AC-013, AC-017~022

**Dependencies**
- ADR-001, ADR-002, ADR-003

**Scope**
- 포함: 4종 수치의 읽기와 검증, 비용과 배치 규칙, 농장 효과, 시간에 따른 인구와 돈, 배치 모드와 취소, 강조, 농장 구매 버튼, 타일 위 이름
- 제외: 나머지 3종의 효과와 버튼(VS-002), 저장과 복원(VS-003), 자동 배치(VS-004), 미리보기(VS-005)

**Implementation Tasks**
- [ ] T-001. 시설 수치 설정
  - 4종의 비용, 증가율, 효과, 보너스를 담고 Spec 5.6의 조건을 검증한다.
- [ ] T-002. 서버의 `facilities` 읽기
  - 기획 데이터 묶음에 더한다. 쓸 수 없으면 기존 안내가 나온다.
- [ ] T-003. 경제에 시설 효과와 자동 인구 증가 더하기 (ADR-001)
  - 효과 묶음을 받는다. 지난 시간의 인구와 돈을 식으로 계산한다. 시설이 없을 때의 기존 동작은 그대로다.
- [ ] T-004. 배치 규칙과 농장 효과 (ADR-001)
  - 소유, 수도, 등급, 기존 시설, 돈으로 판정한다. 이웃 농장을 세어 효과를 다시 계산하고, 성공하면 알린다.
- [ ] T-005. 배치 진행 (ADR-002)
  - 구매로 시작하고 배치나 취소로 끝난다. 자동 배치는 넣지 않는다.
- [ ] T-006. 얻을 수 있는 타일의 변경 알림 (ADR-003)
- [ ] T-007. 지도 연결
  - 배치 모드의 클릭과 강조, 타일 위 이름을 연결한다. 이름은 ResourceDevelopment ADR-002의 방식을 따른다.
- [ ] T-008. 구매 버튼과 배치 안내
  - 농장 버튼과 취소 버튼, 놓을 시설의 이름을 보여 준다. 키보드로 눌리지 않게 한다(EC-009). 폰트에 없는 글자를 더한다.
- [ ] T-009. 검증
  - EditMode 테스트, Play 모드, 화면 캡처. 농장이 있는 상태에서 강조 갱신이 매 프레임 일어나지 않는지 알림 횟수로 확인한다.

**Acceptance Criteria**
- AC-001~003, AC-007, AC-008, AC-013, AC-019를 EditMode 테스트로 확인한다.
- AC-009, AC-010, AC-017, AC-018, AC-020~022를 Play 모드에서 확인한다. AC-009의 모드 전환과 AC-020의 알림 횟수는 EditMode 테스트로도 확인한다.
- AC-018의 복원된 시설은 VS-003에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드, 화면 캡처

**Definition of Done**
- 구현 작업과 완료 조건 충족, 클릭·개발·확장·저장·로그아웃의 회귀 없음

### VS-002. 신전, 시장, 광산으로 클릭과 수입 늘리기

**Goal**
- 시설 4종과 서로 다른 인접 보너스로 자리를 고를 이유를 만든다.

**Outcome**
- 4종을 모두 살 수 있고, 수도 옆 신전, 자원 옆 시장과 광산이 더 큰 효과를 낸다.

**Requirements**
- FR-001, FR-006~008, FR-016 / EC-008
- AC-004~006, AC-017

**Dependencies**
- VS-001, ADR-001

**Scope**
- 포함: 3종의 효과, 이웃 개발에 따른 재계산, 구매 버튼 3개
- 제외: 저장과 복원(VS-003)

**Implementation Tasks**
- [ ] T-010. 신전 효과
- [ ] T-011. 광산 효과
  - 개발에 타일의 현재 수입 조회를 더한다. 자원 수입 합계의 계산은 옮기지 않는다(ADR-001).
- [ ] T-012. 시장 효과
- [ ] T-013. 이웃을 개발하면 효과 다시 계산
- [ ] T-014. 신전, 시장, 광산의 구매 버튼과 폰트 글자
- [ ] T-015. 검증
  - EditMode 테스트와 Play 모드. HUD의 초당 수입이 도메인 값과 같은지 확인한다.

**Acceptance Criteria**
- AC-004~006을 EditMode 테스트로, AC-017과 HUD의 초당 수입을 Play 모드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 자원 개발 수입의 회귀 없음

### VS-003. 다시 접속해도 시설 유지하기

**Goal**
- 시설에 쓴 돈과 효과를 잃지 않게 한다.

**Outcome**
- 시설을 놓고 새로 고치거나 다시 로그인해도 시설, 효과, 다음 비용이 같다.

**Requirements**
- FR-014, FR-015의 시설 부분, FR-017 / EC-010~012 / NFR-004
- AC-014~016의 시설 부분, AC-018, AC-021

**Dependencies**
- VS-002

**Scope**
- 포함: `facilities` 쓰기와 읽기, 복원 규칙, 즉시 저장, 개발용 저장 입력
- 제외: 자동 배치 설정의 저장(VS-004), 서버 변경

**Implementation Tasks**
- [ ] T-016. 저장된 시설로 복원
  - Spec 5.7의 표대로 거부하거나 버린다. 돈은 쓰지 않고 배치 알림도 내지 않는다.
- [ ] T-017. `facilities` 저장 형식
  - 종류를 서버의 키로 쓰고 읽는다. 형식이 틀리거나 모르는 종류면 복원할 수 없는 데이터로 다룬다.
- [ ] T-018. 배치하면 바로 저장
- [ ] T-019. 검증
  - EditMode 테스트, 가짜 서버를 쓴 Play 모드, Web 빌드에서 새로 고친 뒤 유지되는지 확인한다.

**Acceptance Criteria**
- AC-014~016, AC-018, AC-021을 EditMode 테스트와 Play 모드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드, Web 빌드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 기존 계정(`facilities`가 빈 목록)이 그대로 시작됨

### VS-004. 자동 배치로 바로 놓기

**Goal**
- 자리를 고르지 않고도 시설을 빠르게 늘릴 수 있게 한다.

**Outcome**
- 배치 모드의 "자동 배치"나 켜 둔 설정으로 빈 타일에 바로 놓인다. 설정은 다시 접속해도 유지된다.

**Requirements**
- FR-011, FR-012, FR-014와 FR-015의 설정 부분 / EC-003 / NFR-004
- AC-012, AC-014~016의 설정 부분

**Dependencies**
- VS-003, ADR-002

**Scope**
- 포함: 무작위 배치, 자동 배치 버튼과 토글, `settings.auto_place` 저장과 복원
- 제외: 자동 확장 설정(HEX-8)

**Implementation Tasks**
- [ ] T-020. 무작위 배치 (ADR-002)
- [ ] T-021. 자동 배치 설정에 따른 구매
- [ ] T-022. `settings.auto_place` 읽기와 쓰기
  - 없거나 null이거나 형식이 다르면 복원할 수 없는 데이터로 다룬다(Spec 5.7). 바뀌면 다음 저장에 담는다. `auto_expand`는 `false` 그대로다.
- [ ] T-023. 자동 배치 버튼, 토글, 폰트 글자
- [ ] T-024. 검증
  - EditMode 테스트, Play 모드, Web 빌드

**Acceptance Criteria**
- AC-012, AC-014~016을 EditMode 테스트와 Play 모드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드, Web 빌드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 직접 배치의 회귀 없음

### VS-005. 놓기 전에 효과 미리 보기

**Goal**
- 좋은 자리를 계산하지 않고 비교할 수 있게 한다.

**Outcome**
- 배치 모드에서 타일에 마우스를 올리면 그 자리에서 낼 효과가 보인다.

**Requirements**
- FR-010 / EC-013 / NFR-002
- AC-011

**Dependencies**
- VS-002, ADR-001

**Scope**
- 포함: 자리별 효과 조회, 마우스가 가리키는 타일, 미리보기 텍스트
- 제외: 이웃 시설과 나라 전체의 변화 표시

**Implementation Tasks**
- [ ] T-025. 자리별 효과 조회
  - 배치한 뒤의 합산과 같은 계산을 쓴다.
- [ ] T-026. 마우스가 가리키는 타일 알기
  - 지도 밖과 UI 위에서는 없음으로 본다.
- [ ] T-027. 미리보기 표시와 표기, 폰트 글자
- [ ] T-028. 검증
  - EditMode 테스트, Play 모드, 화면 캡처

**Acceptance Criteria**
- AC-011의 값과 표기를 EditMode 테스트로, 표시와 숨김을 Play 모드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드, 화면 캡처

**Definition of Done**
- 구현 작업과 완료 조건 충족, 카메라 조작과 클릭의 회귀 없음

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001, VS-002 | AC-001 |
| FR-002 | VS-001 | AC-001 |
| FR-003 | VS-001 | AC-002 |
| FR-004 | VS-001 | AC-001, AC-002 |
| FR-005 | VS-001 | AC-003, AC-007 |
| FR-006 | VS-002 | AC-004 |
| FR-007 | VS-002 | AC-005, AC-006 |
| FR-008 | VS-002 | AC-005, AC-006 |
| FR-009 | VS-001 | AC-009, AC-010 |
| FR-010 | VS-005 | AC-011 |
| FR-011 | VS-004 | AC-012 |
| FR-012 | VS-004 | AC-012 |
| FR-013 | VS-001 | AC-013 |
| FR-014 | VS-003, VS-004 | AC-014, AC-015 |
| FR-015 | VS-003, VS-004 | AC-016 |
| FR-016 | VS-001, VS-002 | AC-017 |
| FR-017 | VS-001, VS-003 | AC-018 |
| FR-018 | VS-001 | AC-019 |
| EC-001 | VS-001 | AC-001 |
| EC-002 | VS-001 | AC-009 |
| EC-003 | VS-004 | AC-012 |
| EC-004 | VS-001 | AC-017 |
| EC-005 | VS-001 | AC-008 |
| EC-006 | VS-001 | AC-020 |
| EC-007 | VS-001 | AC-007 |
| EC-008 | VS-002 | AC-006 |
| EC-009 | VS-001 | AC-022 |
| EC-010 | VS-003 | AC-016 |
| EC-011 | VS-003 | AC-014 |
| EC-012 | VS-001, VS-003 | AC-021 |
| EC-013 | VS-005 | AC-011 |
| NFR-001, NFR-002 | VS-001~VS-005 | AC-019 |
| NFR-003 | VS-001 | AC-020 |
| NFR-004 | VS-003, VS-004 | Web 빌드 확인 |

## Pending Decisions

없음

## Final Verification

- Spec의 모든 완료 조건을 확인한다.
- 실제 계정으로 시설을 놓고 자동 배치 설정을 켠 뒤 다시 로그인해 유지되는지 확인한다. `[수동 확인]`
- 클릭, 개발, 확장, 저장, 로그아웃, 로그인 생략의 회귀를 확인한다.
