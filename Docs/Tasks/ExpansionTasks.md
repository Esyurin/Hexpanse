# Expansion Tasks

## Status

Draft

## References

- Spec: `Docs/Specs/ExpansionSpec.md` (Approved)
- ADR: `Docs/ADR/Expansion/001-ExpansionDomainModel.md` (Accepted)
- 기존 ADR: `Docs/ADR/HexMap/002-HexMapDomainModel.md`, `Docs/ADR/HexMap/003-DomainEventNotification.md`, `Docs/ADR/Economy/001-EconomyDomainModel.md`, `Docs/ADR/Economy/003-HudFramework.md`

## Slice Overview

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 인구를 채워야 영토 넓히기 | - | Done |
| VS-002 | 다음 확장까지 남은 인구 보기 | VS-001 | Done |

분해 기준: 플레이어가 확인할 수 있는 동작(조건을 채워 확장 → 남은 인구 확인)으로 나눴다. 규칙과 강조를 나누면 클릭해도 반응 없는 강조 타일이 중간에 남으므로 VS-001에 함께 둔다.

파일 위치(공통):
- 도메인: `Assets/_Project/01_Scripts/Domain/Expansion/`, 네임스페이스 `Hexpanse.Domain.Expansion`
- 테스트: `Assets/_Project/01_Scripts/Tests/EditMode/Expansion/`, 네임스페이스 `Hexpanse.Tests.EditMode.Expansion`
- 씬: `Assets/_Project/00_Scenes/SampleScene.unity`
- 타입과 멤버 이름은 설계 문서에서 확정한다.
- Play 모드 확인은 unity-editor-mcp로 하고, 사람의 조작이 필요한 항목은 설계 문서에 `[수동 확인]`으로 남긴다.

## Enabler Tasks

없음. 폰트의 새 글자는 처음 쓰는 VS-002 안에서 추가한다.

## Vertical Slices

### VS-001. 인구를 채워야 영토 넓히기

**Goal**
- 인구가 기준에 닿았을 때만 이웃 타일이 강조되고, 클릭해 얻을 수 있다.

**Outcome**
- Play 모드에서 수도를 20번 클릭하면 이웃 6칸이 강조되고, 하나를 얻으면 강조가 꺼진다.

**Requirements**
- FR-001~007, FR-009(강조) / EC-001~006(HUD 제외), EC-008 / NFR-001, NFR-002
- AC-001~007, AC-010·AC-011·AC-014(강조와 시작), AC-013

**Dependencies**
- ADR-001
- HexMapView와 Economy(완료)

**Scope**
- 포함: 기준 인구, 조건 판정, 확장 실행, 임시 획득 교체, 강조 조건
- 제외: 남은 인구 표시(VS-002), 연출, 자동 확장

**Implementation Tasks**
- [x] T-001. 계수와 지수 설정 타입 (ADR-001)
  - 0보다 큰 유한한 수인지 검증하고, 벗어나면 예외로 거부한다(EC-005).
- [x] T-002. 확장 규칙 타입 (ADR-001)
  - 기준 인구와 조건을 조회할 때마다 계산한다.
  - 조건을 채웠을 때만 타일 획득을 요청하고 결과를 돌려준다.
  - 지금 얻을 수 있는 타일을 조회로 제공한다. 조건을 못 채웠으면 비어 있다.
  - 인구나 영토가 바뀌면 알린다.
- [x] T-003. 도메인 EditMode 테스트
  - AC-001~006, AC-010·AC-014의 판정 부분, 링이 추가되는 확장, 알림.
- [x] T-004. `MapBootstrap` 연결
  - 계수(기본값 20)와 지수(기본값 1.9)를 씬 설정값으로 두고, 수치를 만드는 부분을 한 메서드로 모은다(FR-002).
  - 소유 타일이 아닌 클릭을 확장 규칙으로 넘긴다. 임시 획득 호출과 HEX-3 교체 표시를 지운다.
- [x] T-005. 조건을 채웠을 때만 강조
  - `HexMapView`가 강조할 타일을 확장 규칙에 조회하고, 알림을 받으면 바뀐 타일만 갱신한다. 조건은 계산하지 않는다(FR-009).
- [x] T-006. 검증
  - EditMode 전체 테스트를 실행한다.
  - Play 모드: 19번·20번 클릭 경계, 확장 뒤 강조, 연속 확장, 링이 추가되는 확장, 저장 데이터로 시작, 거부된 저장 데이터.
  - 구현 메모(2026-12-22): 확장 규칙은 `TerritoryExpansion`, 수치는 `ExpansionConfig`에 추가했다. 컴파일 오류 0, 형식 위반 0, EditMode 187개 통과(기존 158 + 새 테스트 29). Play 모드 S-11~S-16을 `script eval`과 `console get`으로 확인했다(강조는 인구 19에서 0개, 20에서 6개, 획득 뒤 0개. 인구 75에서 강조 6 → 8 → 0개와 셋째 획득 거절. 반지름이 5로 늘어난 획득에서 타일 91개, 강조는 인구 300이면 12개, 200이면 0개. 기준보다 넓은 3타일과 10타일 저장 데이터는 그대로 시작. 거부된 저장 데이터, 인구 -1, 지수 0은 각각 오류 1건과 타일 0개). 수동 확인 M-01은 사용자가 완료했다. Web 빌드에서는 확인하지 않았다.

**Acceptance Criteria**
- AC-001~006이 EditMode 테스트로 통과한다.
- AC-003, AC-006, AC-007과 AC-010·AC-011·AC-014의 강조와 시작 부분을 Play 모드에서 확인한다.
- AC-013: 확장 규칙이 도메인에 있고, 강조 코드에 기준·조건 계산이 없다.

**Verification**
- Unity EditMode Test
- Play 모드 확인(상태 조회, 콘솔, 스크린샷)
- 코드 리뷰

**Definition of Done**
- 모든 구현 작업 완료, 완료 조건 충족
- 플레이 코드에서 조건 없이 타일을 얻는 경로가 없음
- 기존 EditMode 테스트와 지도·경제 회귀 없음, 콘솔 오류 없음

### VS-002. 다음 확장까지 남은 인구 보기

**Goal**
- 화면 상단에서 다음 확장까지 남은 인구를 보고, 기준을 채우면 "확장 가능"을 본다.

**Outcome**
- Play 모드에서 HUD가 `20` → `확장 가능` → `55`로 바뀐다.

**Requirements**
- FR-008, FR-009(HUD) / EC-003, EC-006, EC-007, EC-008 / NFR-002
- AC-008, AC-009, AC-010·AC-011·AC-014(HUD), AC-012, AC-013

**Dependencies**
- VS-001, Economy ADR-003

**Scope**
- 포함: 남은 인구 조회, 올림 표기, HUD 항목, 폰트 글자 추가
- 제외: 문구의 색 구분, 확장 횟수 표시, UI Kit 스타일

**Implementation Tasks**
- [x] T-007. 남은 인구 조회와 표기, 테스트
  - 도메인이 남은 인구를 조회로 제공한다.
  - 표기는 정수로 올린 뒤 기존 인구 표기 규칙을 쓴다(AC-009).
- [x] T-008. HUD 폰트에 새 글자 추가
  - "다음 확장까지", "확장 가능"의 글자를 넣어 정적 폰트 에셋을 다시 만든다. 기존 글자가 빠지지 않았는지 확인한다.
- [x] T-009. HUD 항목과 씬 연결
  - 연결될 때 현재 상태를 표시하고 이후에는 알림으로 갱신한다. 텍스트는 포인터 판정에서 뺀다(EC-007).
- [x] T-010. 검증
  - EditMode 전체 테스트를 실행한다.
  - Play 모드: AC-008 순서, 저장 데이터로 시작, 거부된 저장 데이터, 표시와 겹친 타일 클릭, 글자 깨짐.
  - 구현 메모(2026-12-22): 남은 인구는 `TerritoryExpansion.RemainingPopulation`, 올림 표기는 `EconomyNumberFormat.FormatAmountCeiling`, 화면은 `ExpansionHudView`에 추가했다. 폰트 에셋은 그 자리에서 고쳐 글자 8개를 더했다(49 → 57자). 컴파일 오류 0, 형식 위반 0, EditMode 201개 통과(기존 187 + 새 테스트 14). Play 모드 S-07~S-12를 확인했다(문구 `20` → `1` → `확장 가능` → `55` → `1` → `확장 가능`. 3타일은 인구 200에서 `확장 가능`, 100에서 `62`, 10타일은 `1.4K`. 거부된 저장 데이터와 인구 -1은 각각 오류 1건과 빈 문구. 문구와 겹친 수도 클릭으로 인구 1 증가. 가장 긴 문구의 폭 492.8). 수동 확인 M-01은 사용자가 완료했다. Web 빌드에서는 확인하지 않았다.

**Acceptance Criteria**
- AC-009가 EditMode 테스트로 통과한다.
- AC-008, AC-012와 AC-010·AC-011·AC-014의 HUD 부분을 Play 모드에서 확인한다.
- AC-013: HUD 코드에 기준·조건 계산이 없다.

**Verification**
- Unity EditMode Test
- Play 모드 확인(상태 조회, 콘솔, 스크린샷)

**Definition of Done**
- 모든 구현 작업 완료, 완료 조건 충족
- 기존 HUD 세 값과 한글 표시 회귀 없음, 콘솔 오류 없음

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-001 |
| FR-002 | VS-001 | AC-002 |
| FR-003 | VS-001 | AC-003, AC-006 |
| FR-004 | VS-001 | AC-004 |
| FR-005 | VS-001 | AC-003, AC-005 |
| FR-006 | VS-001 | AC-004 |
| FR-007 | VS-001 | AC-007 |
| FR-008 | VS-002 | AC-008, AC-009 |
| FR-009 | VS-001, VS-002 | AC-013 |
| EC-001 | VS-001 | AC-003 |
| EC-002 | VS-001 | AC-006 |
| EC-003 | VS-001, VS-002 | AC-010 |
| EC-004 | VS-001 | AC-007 |
| EC-005 | VS-001 | AC-002 |
| EC-006 | VS-001, VS-002 | AC-011 |
| EC-007 | VS-002 | AC-012 |
| EC-008 | VS-001, VS-002 | AC-014 |
| NFR-001 | VS-001 | AC-013 |
| NFR-002 | VS-001, VS-002 | AC-013 |

## Pending Decisions

없음. 타입 이름과 HUD 배치는 설계 문서에서 정한다.

## Final Verification

- Spec의 Must 요구사항 FR-001~FR-009 충족
- 새 게임 시작 → 영토 클릭 → 인구 증가 → 돈 증가 → 조건 충족 → 타일 획득까지 한 번에 이어서 확인
- 기존 EditMode 테스트와 새 확장 테스트 전체 통과
- 화면 코드에 확장 규칙 계산이 없음(NFR-002)
- 임시 획득 연결이 지워졌고, 씬의 확장 수치에 기획 데이터 연동 때 교체한다는 표시가 있음
