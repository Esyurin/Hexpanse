# Economy Tasks

## Status

Draft

## References

- Spec: `Docs/Specs/EconomySpec.md`
- ADR: `Docs/ADR/Economy/001-EconomyDomainModel.md`, `Docs/ADR/Economy/002-ElapsedTimeMeasurement.md`, `Docs/ADR/Economy/003-HudFramework.md`
- 기존 ADR: `Docs/ADR/HexMap/002-HexMapDomainModel.md`, `Docs/ADR/HexMap/003-DomainEventNotification.md`
- 노션 작업 보드: HEX-10 「클릭 → 인구 → 돈 (Domain)」

## Slice Overview

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 내 영토 클릭으로 인구 늘리기 | - | Pending |
| VS-002 | 인구로 돈이 자동으로 들어오기 | VS-001 | Pending |
| VS-003 | 큰 수를 짧게 표기하기 | VS-002 | Pending |

분해 기준: 플레이어가 확인할 수 있는 동작 순서(클릭으로 인구 → 인구로 돈 → 커진 수 읽기)로 나눴다. 수입은 인구가 있어야 생기므로 VS-002는 VS-001 뒤에 둔다. 표기는 인구, 돈, 초당 수입에 모두 적용되므로 세 값이 화면에 나온 뒤에 둔다.

파일 위치(공통):
- 도메인: `Assets/_Project/01_Scripts/Domain/Economy/`, 네임스페이스 `Hexpanse.Domain.Economy`
- 뷰와 연결: `Assets/_Project/01_Scripts/Game/Economy/`, 네임스페이스 `Hexpanse.Game.Economy`
- 테스트: `Assets/_Project/01_Scripts/Tests/EditMode/Economy/`, 네임스페이스 `Hexpanse.Tests.EditMode.Economy`
- 폰트: `Assets/_Project/ThirdParty/`
- 씬: `Assets/_Project/00_Scenes/SampleScene.unity`
- 타입과 멤버 이름은 제안이며 설계 문서에서 확정한다. 집합체 `Economy`와 네임스페이스 마지막 이름이 겹치므로, 설계에서 컴파일 충돌이 없는 이름 조합을 정한다.
- Play 모드 확인은 unity-editor-mcp로 하고, 사람의 조작이 필요한 항목은 설계 문서에 `[수동 확인]`으로 남긴다.

## Enabler Tasks

없음. TMP 기본 리소스와 한글 폰트는 VS-001에서 처음 쓰므로 VS-001 안에 둔다.

## Vertical Slices

### VS-001. 내 영토 클릭으로 인구 늘리기

**Goal**
- 소유 타일을 클릭하면 인구가 늘고 화면 상단에 보인다. 타일을 획득한 그 클릭으로는 늘지 않는다.

**Outcome**
- Play 모드에서 수도를 10번 클릭하면 HUD의 인구가 10이 된다.

**Requirements**
- FR-001, FR-002, FR-003, FR-005(클릭당 인구), FR-006, FR-007(인구) / EC-001, EC-005, EC-006(클릭당 인구), EC-007, EC-008 / NFR-001, NFR-002
- AC-001, AC-002, AC-003, AC-007(클릭당 인구), AC-008, AC-009(인구), AC-011, AC-012, AC-013

**Dependencies**
- ADR-001, ADR-003, HexMap ADR-003
- HexMapView의 "타일 클릭됨"(완료)

**Scope**
- 포함: 경제 도메인의 시작값과 클릭 규칙, 클릭 연결, 인구 HUD, TMP와 폰트 준비
- 제외: 시간 경과 수입, 돈과 초당 수입 표시, 인구당 수입 수치(VS-002), 1,000 이상 단위 표기(VS-003)

**Implementation Tasks**
- [ ] T-001. `EconomyConfig` (ADR-001)
  - 클릭당 인구를 받아 0보다 큰 유한한 수인지 검증하고, 벗어나면 예외로 거부한다(EC-006).
- [ ] T-002. `Economy` 집합체 (ADR-001)
  - 지도, 수치, 시작 인구와 돈을 받아 만든다. 시작값을 주지 않으면 0이다. 음수, NaN, 무한대는 예외로 거부한다(EC-005).
  - 타일 클릭: 소유 타일이면 인구를 클릭당 인구만큼 늘리고 알린 뒤 참을, 아니면 아무것도 바꾸지 않고 거짓을 돌려준다.
  - 인구 변경은 상태가 바뀐 직후 C# 이벤트로 알린다. 생성할 때는 알리지 않는다.
- [ ] T-003. 도메인 EditMode 테스트
  - AC-001(시작값), AC-002(수도 10번), AC-003(획득 전후와 비인접 타일), AC-007(클릭당 인구 3과 거부 값), AC-008(잘못된 시작값), 알림 횟수.
- [ ] T-004. TMP와 폰트 준비 (ADR-003)
  - TMP 기본 리소스를 가져온다. Noto Sans KR과 OFL 라이선스 파일을 추가하고, 공식 배포처와 재배포 조건을 확인한다.
  - HUD에 쓰는 한글과 숫자, `.`, 영문 소문자, `K`, `M`, `B`, `T`를 담은 정적 폰트 에셋을 만든다. VS-002의 라벨과 VS-003의 단위까지 한 번에 담는다.
  - `Hexpanse.Game.asmdef`에 `Unity.TextMeshPro` 참조를 추가한다.
- [ ] T-005. 인구 HUD 뷰
  - 연결될 때 현재 값을 조회해 표시하고, 이후에는 이벤트로 갱신한다. 파괴될 때 구독을 해제한다.
  - 1,000 미만 규칙대로 소수를 버린 정수로 표시한다. 경제 규칙은 계산하지 않는다(NFR-002).
- [ ] T-006. `MapBootstrap` 연결
  - 클릭당 인구(기본값 1)를 씬 설정값으로 두고, 수치를 만드는 부분을 한 메서드로 모아 기획 데이터 연동 때 교체한다(FR-005).
  - 지도를 만든 뒤 경제를 만들고 HUD에 연결한다. 복원이 거부되면 경제를 만들지 않는다(EC-007).
  - 타일 클릭은 경제가 먼저 처리하고, 소유 타일이 아닐 때만 기존 임시 획득으로 넘긴다(EC-001). 임시 획득의 HEX-3 교체 표시는 유지한다.
- [ ] T-007. 씬 구성
  - 상단에 인구 텍스트가 있는 HUD Canvas를 추가하고 참조를 연결한다. 텍스트는 포인터 판정에서 뺀다(EC-008).
- [ ] T-008. 검증
  - EditMode 전체 테스트를 실행한다.
  - Play 모드: 시작 표시 `0`, 수도 클릭 10번, 획득 클릭과 다음 클릭, HUD와 겹친 타일 클릭, 수도가 빠진 저장 데이터로 시작.

**Acceptance Criteria**
- AC-001, AC-002, AC-003, AC-008과 AC-007의 클릭당 인구 부분이 EditMode 테스트로 통과한다.
- AC-003, AC-011, AC-012와 AC-009의 인구 부분을 Play 모드에서 확인한다.
- AC-013: 규칙이 도메인에 있고 HUD에 규칙 계산이 없다.

**Verification**
- Unity EditMode Test
- Play 모드 확인(상태 조회, 콘솔, 스크린샷)
- 코드 리뷰

**Definition of Done**
- 모든 구현 작업 완료, 완료 조건 충족
- 폰트 라이선스 파일이 함께 있고, 한글이 네모로 깨지지 않음
- 기존 EditMode 테스트와 지도 조작 회귀 없음, 콘솔 오류 없음

### VS-002. 인구로 돈이 자동으로 들어오기

**Goal**
- 인구에 비례해 돈이 실제 경과 시간만큼 자동으로 늘고, 돈과 초당 수입이 화면에 보인다.

**Outcome**
- Play 모드에서 인구를 늘리면 초당 수입이 바뀌고 돈이 계속 오른다.

**Requirements**
- FR-004, FR-005(인구당 수입), FR-006, FR-007(돈, 초당 수입) / EC-002, EC-003, EC-004, EC-006(인구당 수입) / NFR-001, NFR-002
- AC-004, AC-005, AC-006, AC-007(인구당 수입), AC-009, AC-013

**Dependencies**
- VS-001, ADR-001, ADR-002

**Scope**
- 포함: 시간 경과 수입, 초당 수입 조회, 경과 시간 측정과 반영, 돈과 초당 수입 HUD
- 제외: 단위 표기(VS-003), 오프라인 수익, Web 빌드에서의 탭 복귀 확인(NFR-003, Web 빌드 점검)

**Implementation Tasks**
- [ ] T-009. `EconomyConfig`에 인구당 수입 추가
  - 0 이상의 유한한 수인지 검증하고, 벗어나면 예외로 거부한다.
- [ ] T-010. `Economy`에 수입 추가 (ADR-001, ADR-002)
  - 초당 수입 = 인구 × 인구당 수입을 조회로 제공한다.
  - 지난 초를 받아 돈을 늘리고 알린다. 지난 시간이 0 이하이거나 수입이 0이면 돈을 바꾸지 않고 알리지 않는다(EC-003, EC-004).
- [ ] T-011. 도메인 EditMode 테스트
  - AC-004, AC-005(한 번과 1,000번 분할의 상대 오차 1e-9 이내), AC-006(60초 반영 뒤 클릭 → 돈 12, 인구 11), AC-007(인구당 수입 0.5와 거부 값).
- [ ] T-012. 경과 시간 반영 (ADR-002)
  - Game 계층이 `Time.realtimeSinceStartupAsDouble`로 마지막 반영 시각을 기억하고 차이를 도메인에 넘긴다. 기준 시각은 경제를 시작한 때다.
  - 매 프레임과 클릭 처리 직전에 같은 절차를 부른다. 경제가 시작되지 않았으면 진행하지 않는다(EC-007).
- [ ] T-013. HUD에 돈과 초당 수입 추가
  - 돈은 소수를 버린 정수, 초당 수입은 소수점 두 자리까지 버려서 표시한다. 소수점은 항상 `.`이다.
  - 버림은 부동소수점 오차로 한 단위 작게 보이지 않아야 한다. 예: 인구 29의 초당 수입은 `0.57`이 아니라 `0.58`이다.
- [ ] T-014. `MapBootstrap`과 씬 연결
  - 인구당 수입(기본값 0.02)을 씬 설정값으로 추가하고, 돈과 초당 수입 텍스트를 연결한다.
- [ ] T-015. 검증
  - EditMode 전체 테스트를 실행한다.
  - Play 모드: 시작 표시 `0`, `0`, `0.00`, 시간 경과 뒤 HUD와 도메인 값 비교, 마지막 반영 시각을 60초 앞당긴 뒤 클릭(AC-006), 수도가 빠진 저장 데이터에서 추가 오류 없음(AC-011 회귀).

**Acceptance Criteria**
- AC-004, AC-005, AC-006과 AC-007의 인구당 수입 부분이 EditMode 테스트로 통과한다.
- AC-006과 AC-009를 Play 모드에서 확인한다.
- AC-013: 시간 측정만 Game에 있고 수입 계산은 도메인에 있다.

**Verification**
- Unity EditMode Test
- Play 모드 확인(상태 조회, 스크린샷)
- 코드 리뷰

**Definition of Done**
- 모든 구현 작업 완료, 완료 조건 충족
- VS-001 회귀 없음, 콘솔 오류 없음
- 탭 복귀는 Web 빌드 점검에서 확인할 항목으로 남아 있음

### VS-003. 큰 수를 짧게 표기하기

**Goal**
- 1,000 이상의 인구, 돈, 초당 수입을 `1.2K`, `1.0aa`처럼 짧게 표시한다.

**Outcome**
- 큰 시작값으로 Play하면 HUD가 단위가 붙은 수를 보여 준다.

**Requirements**
- FR-008 / NFR-002
- AC-009(표기), AC-010

**Dependencies**
- VS-002

**Scope**
- 포함: 표기 규칙, HUD 적용, 개발용 시작 인구와 돈 입력
- 제외: UI Kit 스타일, 숫자 연출

**Implementation Tasks**
- [ ] T-016. 큰 수 표기 정적 클래스
  - 화면 표시 규칙이므로 Game 계층에 둔다. 1,000 미만의 소수 자릿수(정수 또는 두 자리)만 다르고 1,000 이상은 같은 규칙을 쓴다.
  - 단위는 K, M, B, T, aa부터 az, ba 순서다. 표시하지 않는 자리는 버리고, 실행 환경의 언어와 관계없이 `.`을 쓴다.
  - VS-001과 VS-002의 1,000 미만 표시를 이 클래스로 옮긴다.
- [ ] T-017. 표기 EditMode 테스트
  - AC-010: 999, 1,234, 1,999, 999,999, 10^15, 10^18, 0.02, az의 다음 단위 `ba`.
  - 경계: 0, 1,000, 소수점이 `,`인 언어 설정, 인구 29의 초당 수입 0.58.
- [ ] T-018. HUD 적용과 개발용 시작값
  - 세 텍스트가 모두 새 표기를 쓴다.
  - 큰 수를 화면에서 확인할 수 있게 `MapBootstrap`의 개발용 저장 데이터에 시작 인구와 돈을 추가한다. 기본은 0이며 HEX-4에서 서버 데이터로 바꾼다.
- [ ] T-019. 검증
  - EditMode 전체 테스트를 실행한다.
  - Play 모드: 시작 인구와 돈을 큰 값으로 넣어 HUD가 도메인 값의 표기와 같은지, 단위 글자가 깨지지 않는지 확인한다. 확인한 뒤 입력을 0으로 되돌린다.

**Acceptance Criteria**
- AC-010이 EditMode 테스트로 통과한다.
- AC-009: 큰 값에서도 HUD가 도메인 값의 표기와 같다.

**Verification**
- Unity EditMode Test
- Play 모드 확인(상태 조회, 스크린샷)

**Definition of Done**
- 모든 구현 작업 완료, 완료 조건 충족
- 개발용 시작값을 0으로 둔 기본 씬 상태로 커밋
- VS-001과 VS-002 회귀 없음, 콘솔 오류 없음

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-001 |
| FR-002 | VS-001 | AC-002 |
| FR-003 | VS-001 | AC-003 |
| FR-004 | VS-002 | AC-004, AC-005, AC-006 |
| FR-005 | VS-001, VS-002 | AC-007 |
| FR-006 | VS-001, VS-002 | AC-009 |
| FR-007 | VS-001, VS-002 | AC-009 |
| FR-008 | VS-003 | AC-010 |
| EC-001 | VS-001 | AC-003 |
| EC-002 | VS-002 | AC-006 |
| EC-003, EC-004 | VS-002 | AC-004 |
| EC-005 | VS-001 | AC-008 |
| EC-006 | VS-001, VS-002 | AC-007 |
| EC-007 | VS-001, VS-002 | AC-011 |
| EC-008 | VS-001 | AC-012 |
| NFR-001 | VS-001, VS-002 | AC-013 |
| NFR-002 | VS-001, VS-002, VS-003 | AC-013 |
| NFR-003 | - | - (Web 빌드 점검에서 확인. 이 기능의 완료 조건 아님) |

## Pending Decisions

없음. ADR-001~003은 Accepted다. 타입 이름, HUD 배치와 글자 크기는 설계 문서에서 정한다.

## Final Verification

- Spec의 Must 요구사항 FR-001~FR-008 충족
- 새 게임 시작 → 영토 클릭 → 인구 증가 → 돈 증가 → 타일 획득까지 한 번에 플레이로 확인
- 기존 EditMode 테스트와 새 경제 테스트 전체 통과
- HUD 코드에 경제 규칙 계산이 없음(NFR-002)
- 임시 구현 확인: 임시 획득 연결은 HEX-3, 개발용 시작 인구와 돈은 HEX-4, 씬의 경제 수치는 기획 데이터 연동에서 교체한다. 세 곳 모두 표시가 남아 있는지 확인한다.
