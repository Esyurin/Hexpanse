# PlayerData Tasks

## Status

Approved

## References

- Spec: `Docs/Specs/PlayerDataSpec.md`
- ADR: `Docs/ADR/PlayerData/001-LoadInGameScene.md`, `Docs/ADR/PlayerData/002-SaveScheduling.md`, `Docs/ADR/PlayerData/003-SeedIssuance.md`
- 기존 ADR: `Docs/ADR/Auth/001-LoginSceneSeparation.md`, `Docs/ADR/Auth/002-NetworkLayerStructure.md`, `Docs/ADR/Auth/004-ErrorResponseContract.md`, `Docs/ADR/Economy/003-HudFramework.md`
- 노션 작업 보드: HEX-4 「유저 데이터 저장 연동 (Network)」 https://app.notion.com/p/43df21fbd9ae819c82fadc25c938e8b2

## Slice Overview

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 서버가 준 지도에서 시작하기 | - | Done |
| VS-002 | 진행을 저장하고 이어서 플레이하기 | VS-001 | Done |
| VS-003 | 불러오지 못하면 다시 시도하거나 로그아웃하기 | VS-002 | Done |
| VS-004 | 저장하고 로그아웃하기 | VS-003 | Done |

분해 기준: 유저가 확인할 수 있는 동작 순서로 나눴다. VS-002까지 끝나면 게임잼의 유저 데이터 연동 요건을 채운다.

파일 위치(공통):
- 저장 데이터와 저장 규칙: `Assets/_Project/01_Scripts/Network/`
- 화면과 연결: `Assets/_Project/01_Scripts/Game/`
- 테스트: `Assets/_Project/01_Scripts/Tests/EditMode/Network/`
- 씬: `Assets/_Project/00_Scenes/SampleScene.unity`
- 서버: hexpanse-server 저장소의 `src/`, `tests/`
- 타입과 멤버 이름은 설계 문서에서 확정한다.
- 새 문구에 폰트에 없는 글자가 있으면 그 슬라이스에서 폰트 에셋에 추가한다.
- 배포 서버의 실제 계정 확인은 설계 문서에 `[수동 확인]`으로 남긴다.

## Enabler Tasks

없음.

## Vertical Slices

### VS-001. 서버가 준 지도에서 시작하기

**Goal**
- 로그인하면 서버가 계정에 발급한 지도에서 게임을 시작한다.

**Outcome**
- 계정마다 지도가 다르고, 같은 계정은 다시 접속해도 같은 지도가 나온다.

**Requirements**
- FR-001, FR-002, FR-004(덮어쓰지 않음), FR-009(불러오기), FR-011, FR-012 / EC-001, EC-004(불러오기) / NFR-001
- AC-001, AC-002, AC-004, AC-012, AC-016

**Dependencies**
- ADR-001, ADR-003

**Scope**
- 포함: 서버의 시드 발급과 오류 응답, 불러오기, 복원, 불러오는 동안의 화면
- 제외: 저장(VS-002), 자동 재시도와 실패 버튼(VS-003). 이 슬라이스에서는 실패하면 안내만 보이고 게임이 시작되지 않는다

**Implementation Tasks**
- [x] T-001. 서버: 시드 발급 (ADR-003)
  - 저장 데이터가 없거나 `{}`이면 초기 데이터를 만들어 저장하고, 다시 읽어 돌려준다.
- [x] T-002. 서버: 데이터베이스 오류 응답 (FR-012)
  - `GET`과 `POST /player`에서 일시 오류를 503과 약속한 형식으로 바꾼다.
- [x] T-003. 서버: 테스트와 배포
  - 첫 요청, 두 번째 요청, `{}`인 데이터, 동시에 처리된 두 요청, 데이터베이스 오류를 가짜로 확인한다.
  - 사용자 승인을 받은 뒤 `main`에 push하고, 배포된 주소가 응답하는지 확인한다.
  - 결과(2026-12-22): 배포 주소의 응답을 확인했다. 사용자가 실제 계정으로 가입과 로그인, 확장한 영토가 다시 접속해도 유지되는 것을 확인했다.
- [x] T-004. 저장 데이터 읽기 (Spec 5.2)
  - 응답을 저장 형식으로 읽고 버전과 필요한 필드를 확인한다. 읽을 수 없으면 예외 없이 실패로 알린다.
- [x] T-005. 불러오기와 복원 (ADR-001)
  - 게임 씬이 화면을 가리고 불러온 뒤 지도와 경제를 복원해 시작한다. 그동안 지도 입력과 수입 계산은 시작하지 않는다.
  - 로그인을 생략하면 개발용 시작값으로 바로 시작한다.
- [x] T-006. EditMode 테스트
  - 올바른 데이터, 필드 누락, 다른 버전, 읽을 수 없는 본문을 확인한다.
- [x] T-007. 검증
  - Play 모드에서 응답이 늦을 때의 입력 차단, 복원된 지도, 로그인 생략을 확인한다.
  - 결과: 서버 테스트 100건, EditMode 326건, Play S-10~S-14 통과. 서버 배포(T-003)와 S-15, S-16은 남음

**Acceptance Criteria**
- AC-001, AC-002, AC-016이 서버 테스트로 통과한다. AC-004, AC-012를 Play 모드에서 확인한다.

**Verification**
- 서버 테스트, EditMode 테스트, Play 모드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 서버 배포 완료, 지도·경제·확장·로그아웃이 기존처럼 동작

### VS-002. 진행을 저장하고 이어서 플레이하기

**Goal**
- 플레이한 내용이 자동으로 저장되고, 다시 접속하면 이어진다.

**Outcome**
- 영토를 넓히고 새로고침하면 그대로 남아 있다. 서버가 멈추면 안내가 보이고, 돌아오면 사라진다.

**Requirements**
- FR-005, FR-006, FR-007, FR-009, FR-010 / EC-002~007 / NFR-001
- AC-003, AC-007, AC-008, AC-009, AC-011, AC-013, AC-014, AC-015

**Dependencies**
- VS-001, ADR-002

**Scope**
- 포함: 저장 데이터 만들기, 저장 시점과 재시도 규칙, 저장 실패 안내
- 제외: 로그아웃 전 저장(VS-004). 그 전까지 로그아웃하면 마지막 저장 뒤의 진행은 사라진다

**Implementation Tasks**
- [x] T-008. 저장 데이터 만들기 (Spec 5.2)
  - 같은 순간의 지도, 영토, 인구, 돈을 저장 형식으로 바꾼다. 저장한 데이터를 다시 읽으면 같은 상태가 된다.
- [x] T-009. 저장 규칙 (ADR-002, Spec 5.3)
  - 30초 주기, 즉시 저장, 10초 재시도, 한 번에 하나만 보내기를 지킨다. 세션이 끝나면 멈춘다.
- [x] T-010. 게임과 연결
  - 인구와 돈이 바뀌면 저장할 내용이 있다고 알리고, 영토를 넓히면 즉시 저장을 요청한다. 씬이 끝나면 멈춘다.
- [x] T-011. 저장 실패 안내
  - 실패한 동안 화면 구석에 표시한다. 지도 입력을 막지 않는다.
- [x] T-012. EditMode 테스트
  - 5.3의 모든 상황과 세션 만료, 긴 멈춤, 중지한 뒤 도착한 응답을 가짜 시간으로 확인한다.
- [x] T-013. 검증
  - Play 모드에서 확장, 재접속, 서버 중단과 복구, 세션 만료를 확인한다.
  - 결과: EditMode 347건, Play S-10~S-14 통과

**Acceptance Criteria**
- AC-007~009, AC-011, AC-013, AC-015가 EditMode 테스트로 통과한다. AC-003, AC-009(안내), AC-014를 Play 모드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 기존 클릭·드래그·휠이 그대로 동작

### VS-003. 불러오지 못하면 다시 시도하거나 로그아웃하기

**Goal**
- 불러오기에 실패해도 유저가 상황을 알고 다음 행동을 고를 수 있다.

**Outcome**
- 서버가 멈춘 상태로 접속하면 약 90초 뒤 안내와 버튼이 나온다. 깨진 데이터는 바로 안내된다.

**Requirements**
- FR-003, FR-004 / EC-005(불러오기), EC-009
- AC-005, AC-006

**Dependencies**
- VS-002, ADR-001

**Scope**
- 포함: 자동 재시도, 실패 이유별 안내, "다시 시도"와 "로그아웃" 버튼
- 제외: 새로 시작하기(만들지 않음)

**Implementation Tasks**
- [x] T-014. 자동 재시도
  - 시작할 때의 재시도 규칙을 불러오기에 적용한다. 거부 응답과 깨진 데이터는 재시도하지 않는다.
- [x] T-015. 실패 화면
  - 일시 오류와 깨진 데이터에 맞는 안내와 두 버튼을 보여 준다. "다시 시도"는 처음부터 다시 불러오고, "로그아웃"은 저장하지 않고 로그인 화면으로 보낸다.
- [x] T-016. EditMode 테스트
  - 503 뒤 성공, 시간 한도 초과, 깨진 데이터에서 요청이 1회인지 확인한다.
- [x] T-017. 검증
  - Play 모드에서 서버 중단과 복구, 깨진 데이터 3종, 두 버튼, 불러오는 중 세션 만료를 확인한다. 저장 요청이 0회인지 본다.
  - 결과: EditMode 353건, Play S-06~S-10 통과

**Acceptance Criteria**
- AC-006의 규칙이 EditMode 테스트로 통과한다. AC-005, AC-006(안내)을 Play 모드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 정상 접속이 그대로 동작

### VS-004. 저장하고 로그아웃하기

**Goal**
- 로그아웃해도 최근 진행이 말없이 사라지지 않는다.

**Outcome**
- 로그아웃하고 다시 로그인하면 마지막 상태가 그대로다. 저장하지 못하면 유저가 고른다.

**Requirements**
- FR-008 / EC-004, EC-008 / NFR-002
- AC-010

**Dependencies**
- VS-003, ADR-002

**Scope**
- 포함: 로그아웃 전 저장, 최대 10초 대기, 실패했을 때의 선택, Web 빌드 확인
- 제외: 탭을 닫을 때의 저장(보장하지 않음)

**Implementation Tasks**
- [x] T-018. 로그아웃 전 저장 (Spec 5.4)
  - 진행 중인 요청을 기다린 뒤 최신 상태를 저장한다. 합쳐서 10초가 지나면 실패로 알린다. 바뀐 내용이 없으면 요청하지 않는다.
- [x] T-019. 로그아웃 화면
  - "저장 중"을 표시하고 지도 입력과 버튼을 막는다. 실패하면 "다시 시도"와 "저장하지 않고 로그아웃"을 보여 준다.
- [x] T-020. EditMode 테스트
  - 바뀐 내용 없음, 진행 중인 요청, 실패, 10초 초과, 다시 시도를 확인한다.
- [x] T-021. 검증
  - Play 모드에서 정상 로그아웃, 응답 없는 서버, 두 버튼을 확인한다.
  - Web 빌드에서 로그인, 저장, 새로고침 뒤 복원을 확인한다. 토큰을 담은 요청도 함께 확인한다(Auth에서 미룬 항목).
  - 결과: EditMode 366건, Play S-08~S-13, Web 빌드 S-14(가로챈 요청) 통과. 배포 서버와 실제 계정은 사용자가 확인

**Acceptance Criteria**
- AC-010의 규칙이 EditMode 테스트로 통과하고, 화면을 Play 모드에서 확인한다. NFR-002를 Web 빌드에서 확인한다.

**Verification**
- EditMode 테스트, Play 모드, Web 빌드

**Definition of Done**
- 구현 작업과 완료 조건 충족, 세션 만료와 실패 화면의 로그아웃이 그대로 동작

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-001, AC-002 |
| FR-002 | VS-001, VS-002 | AC-003, AC-004 |
| FR-003 | VS-003 | AC-005 |
| FR-004 | VS-001, VS-003 | AC-006 |
| FR-005 | VS-002 | AC-007 |
| FR-006 | VS-002 | AC-008 |
| FR-007 | VS-002 | AC-009 |
| FR-008 | VS-004 | AC-010 |
| FR-009 | VS-001, VS-002 | AC-003 |
| FR-010 | VS-002 | AC-011 |
| FR-011 | VS-001 | AC-012 |
| FR-012 | VS-001 | AC-016 |
| EC-001 | VS-001 | AC-002 |
| EC-002, EC-006 | VS-002 | - (보장하지 않는 동작) |
| EC-003 | VS-002 | AC-009 |
| EC-004 | VS-001, VS-002, VS-004 | AC-013 |
| EC-005 | VS-002, VS-003 | AC-014 |
| EC-007 | VS-002 | AC-015 |
| EC-008 | VS-004 | AC-010 |
| EC-009 | VS-003 | AC-006 |
| NFR-001 | VS-001~004 | EditMode 테스트 |
| NFR-002 | VS-004 | Web 빌드 확인 |

## Pending Decisions

없음

## Final Verification

- Spec의 모든 완료 조건을 확인한다.
- 배포 서버와 실제 계정으로 가입, 플레이, 저장, 새로고침, 로그아웃을 이어서 확인한다. `[수동 확인]`
- 로그인, 자동 로그인, 세션 만료, 확장, 수입의 회귀를 확인한다.
- 개발용 시작값이 빌드에서 쓰이지 않는지 확인한다.
