# HexMap Tasks

## Status

Approved

## References

- Spec: `Docs/Specs/HexMapSpec.md`
- ADR: `Docs/ADR/HexMap/001-DeterministicTileHash.md`, `Docs/ADR/HexMap/002-HexMapDomainModel.md`, `Docs/ADR/HexMap/003-DomainEventNotification.md`
- 노션 작업 보드: HEX-1 「육각 좌표와 맵 생성 (Domain)」

## Slice Overview

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 시드로 새 게임 지도 만들기 | - | Done |
| VS-002 | 링 1 나무 최소 보장 | VS-001 | Done |
| VS-003 | 맞닿은 타일 획득으로 영토 넓히기 | VS-001 | Done |
| VS-004 | 가장자리 도달 시 링 확장 | VS-003 | Done |
| VS-005 | 저장 데이터로 지도·영토 복원 | VS-004 | Done |

분해 기준: 시스템이 관찰할 수 있는 동작(지도 생성 → 보장 규칙 → 영토 확장 → 지도 성장 → 복원)으로 나눴다. VS-002와 VS-003은 서로 의존하지 않아 순서를 바꿔도 된다. 권장 순서는 VS-001 → VS-002 → VS-003 → VS-004 → VS-005다.

파일 위치(공통):
- 코드: `Assets/_Project/01_Scripts/Domain/Map/`, 네임스페이스 `Hexpanse.Domain.Map`
- 테스트: `Assets/_Project/01_Scripts/Tests/EditMode/Map/`, 네임스페이스 `Hexpanse.Tests.EditMode.Map`
- 테스트용 기획 데이터(경제·성장 밸런스 설계서 값)는 테스트 쪽 헬퍼 하나에 둔다. Domain 코드에는 수치를 두지 않는다(NFR-004).

## Enabler Tasks

없음. `HexCoord`는 VS-001에서 처음 쓰므로 VS-001 안에 둔다.

## Vertical Slices

### VS-001. 시드로 새 게임 지도 만들기

**Goal**
- 시드와 기획 데이터로 새 게임을 만들면 수도 1타일을 가진 반지름 R 지도가 결정론적으로 생성되고, 타일을 조회할 수 있다.

**Outcome**
- EditMode 테스트로 좌표 연산, 같은 시드는 같은 지도, 링별 등급 제한, 분포, 기준값을 확인할 수 있다.

**Requirements**
- FR-001~008, FR-010, FR-018 / EC-003(조회), EC-004, EC-010, EC-011 / NFR-001~005
- AC-001~007, AC-009, AC-010, AC-018, AC-019, AC-020, AC-021, AC-024

**Dependencies**
- ADR-001, ADR-002

**Scope**
- 포함: 좌표 연산, 기획 데이터 타입과 검증, 해시, 링 단위 타일 생성(최소 보장 제외), 지도, 영토(수도만), 새 게임 생성, 조회
- 제외: 최소 보장(VS-002), 획득(VS-003), 링 추가(VS-004), 복원(VS-005), 이벤트

**Implementation Tasks**
- [x] T-001. `HexCoord` (readonly struct, `IEquatable<HexCoord>`)
  - 필드 `Q`, `R`, 계산 속성 `S = -Q - R`.
  - `Directions`: 6방향 고정 순서. 링 순회 시작 방향과 함께 ADR-001 고정 대상이다.
  - `Neighbor(int direction)`, `Neighbors()`, `DistanceTo(HexCoord)` = max(|Δq|, |Δr|, |Δs|), 정적 `Ring(HexCoord center, int k)`(k=0이면 중심만, 순회 순서 고정), `Range(center, r)`.
  - `Equals`, `GetHashCode`(q, r 정수 조합. 사전 키 전용이라 ADR-001 해시와 별개), `==`, `ToString`.
- [x] T-002. `ResourceTier` enum(`Tier1`~`Tier3`), `TileType`(빈 땅 / 자원 + 등급) 표현.
- [x] T-003. `ResourceSpawnRule`(MinRing, MaxRing(null=무한), Tier, Chance, Guaranteed), `MapConfig`(StartRadius, Rules)
  - 생성 시 검증(EC-011): StartRadius ≥ 1, Chance ∈ [0, 1], Guaranteed ≥ 0, MinRing ≥ 1, MaxRing ≥ MinRing.
  - 링별 확률 합 > 1 검사: 규칙 경계(각 MinRing, MaxRing+1)마다 그 링에 적용되는 규칙의 합을 확인한다. 무한 구간은 마지막 경계 하나로 충분하다.
  - 보장 합계 > 링 타일 수(6k) 검사도 여기서 한다(EC-013). 무한 구간은 MinRing 기준으로 검사한다.
  - 잘못되면 `ArgumentException`.
- [x] T-004. `TileHash` 정적 클래스(ADR-001)
  - `ulong Hash(int seed, int q, int r, uint salt)`: SplitMix64 finalizer, `unchecked`.
  - `double ToUnit(ulong)`: 상위 53비트 × 2^-53.
  - salt 상수 2개(타일 판정, 최소 보장)를 정의한다.
- [x] T-005. `TileGenerator` (상태 없음)
  - `GenerateRing(int seed, MapConfig config, int k)` → 좌표와 TileType의 목록(링 순회 순서).
  - k=0이면 수도 빈 땅(FR-008). k≥1이면 그 링에 적용되는 규칙을 등급 오름차순으로 누적하고 `ToUnit(Hash(...))`와 비교한다. 규칙이 없으면 전부 빈 땅(EC-010).
- [x] T-006. `HexMap`
  - 반지름, `Dictionary<HexCoord, TileType>`. 생성 시 링 0~R을 `TileGenerator`로 채운다.
  - `Contains(HexCoord)`, `TryGetTile(HexCoord, out TileType)`, `Radius`, `TileCount`.
- [x] T-007. `Territory`: `HashSet<HexCoord>`, `IsOwned`, `Owned`(읽기 전용), 생성 시 수도 포함.
- [x] T-008. `HexWorld`(집합체)
  - 정적 `CreateNew(int seed, MapConfig config)`: 반지름 = StartRadius, 영토 = {수도}.
  - 조회: `Seed`, `Radius`, `TryGetTile`, `IsOwned`, `IsCapital`, `OwnedTiles`.
  - 지도 밖 조회(EC-003)는 `TryGetTile`이 false를 반환한다. 예외를 던지지 않는다.
- [x] T-009. 테스트 헬퍼 `TestMapConfigs.Default`: 시작 반지름 4, 밸런스 설계서의 링별 비율(링 1 나무 15% 보장 1, 링 2 나무 15%, 링 3 나무 15%·돌 10%, 링 4+ 나무 14%·돌 10%·금 5%).
- [x] T-010. 테스트
  - `HexCoordTests`: AC-001~005 (왕복 변환, 이웃 6개·거리 1, 거리 대칭·기대값, 링 개수 6k, 범위 개수 r=0~6).
  - `MapConfigTests`: AC-018 (확률 합 > 1, 범위 밖 확률, 음수·초과 보장 → 예외).
  - `TileGeneratorTests`: AC-006 (같은 시드 두 번, 다른 시드 다름), AC-007 (수도 빈 땅, 시드 여러 개), AC-009 (링별 등급 제한, 시드 수백 개), AC-020 (링 4+ 10,000타일 이상 분포 ±2%p), AC-021 (시작 반지름 5, 다른 확률 주입), EC-004 (시드 0, -1, int.MinValue, int.MaxValue).
  - `TileHashGoldenTests`: AC-024. 해시 원시값 기준값과, 테스트 파일 안의 전용 고정 규칙(보장 0)으로 만든 타일 종류 기준값(고정 시드 3개 × 지정 좌표 10개). 밸런스 수치나 VS-002의 보장 단계에 영향받지 않는다. 기록 절차는 `Docs/Designs/Map/HexMapDesign_VS001.md` 5장을 따르며, 이 슬라이스에서 확정한 뒤 바꾸지 않는다(NFR-005).
  - `HexWorldTests`: AC-010 (소유 {(0,0)}, 반지름 4, 61타일), AC-019 (조회, 지도 밖 false).

**Acceptance Criteria**
- 위 테스트가 모두 통과한다.
- `Hexpanse.Domain`이 `noEngineReferences: true`로 컴파일된다(NFR-003).

**Verification**
- Unity EditMode Test Runner (`Hexpanse.Tests.EditMode`)

**Definition of Done**
- 모든 구현 작업 완료, 위 AC 충족, EditMode 테스트 통과, Domain 코드에 수치 리터럴(기획값) 없음.

### VS-002. 링 1 나무 최소 보장

**Goal**
- 보장 개수가 있는 규칙이 적용된 링에서는, 확률 결과가 모자라도 그 등급 자원이 보장 개수 이상 나온다.

**Outcome**
- 어떤 시드로 시작해도 링 1에 나무가 1개 이상 있다.

**Requirements**
- FR-009 / EC-012, EC-013 / AC-008

**Dependencies**
- VS-001, ADR-001

**Scope**
- 포함: `TileGenerator.GenerateRing`의 보장 단계
- 제외: 보장 관련 기획 데이터 검증(VS-001 T-003에서 완료)

**Implementation Tasks**
- [x] T-011. `TileGenerator` 보장 단계
  - 확률 판정 뒤 보장 규칙마다(등급 오름차순) 그 링의 해당 등급 수를 센다. 부족하면 그 링의 빈 땅 목록(링 순회 순서)에서 `Hash(seed, k, tier, salt=보장)`로 인덱스를 골라 바꾸고, 다 채울 때까지 반복한다. 반복할 때는 고른 칸을 목록에서 빼고 다음 해시 입력을 바꾼다.
  - 판정에는 그 링 타일만 쓴다(FR-014가 유지된다).
- [x] T-012. 테스트 `TileGeneratorGuaranteeTests`
  - AC-008: 시드 수천 개에서 링 1의 나무 ≥ 1.
  - EC-012: 보장 없는 규칙으로 만든 링 1과 보장 있는 규칙으로 만든 링 1을 비교한다. 확률 결과로 나무가 이미 1개 이상인 시드에서는 두 결과가 같다.
  - 보장 2개 규칙을 주입하면 2개 이상 나온다(주입값을 따르는지 확인).
- ~~T-013~~ (삭제됨: VS-001 기준값 테스트가 보장 0인 전용 규칙을 쓰도록 설계가 바뀌어, 보장 단계가 기준값에 영향을 주지 않는다. ID는 재사용하지 않는다)

**Acceptance Criteria**
- AC-008이 통과하고, VS-001 테스트(기준값 테스트 포함)가 수정 없이 그대로 통과한다.

**Verification**
- EditMode 테스트

**Definition of Done**
- 구현 완료, 테스트 통과, VS-001 테스트 회귀 없음.

### VS-003. 맞닿은 타일 획득으로 영토 넓히기

**Goal**
- 영토와 맞닿은 비소유 타일을 조회하고 획득할 수 있다. 잘못된 획득은 거부되며, 성공하면 "타일 획득됨"이 발행된다.

**Outcome**
- 호출자(이후 경제·뷰)가 확장 후보를 보여 주고 확장을 실행할 수 있다.

**Requirements**
- FR-011, FR-012, FR-016 / EC-001~003 / AC-011, AC-012, AC-013

**Dependencies**
- VS-001, ADR-002, ADR-003

**Scope**
- 포함: 확장 가능 타일 계산, 획득, 거부, 타일 획득됨 이벤트
- 제외: 링 확장(VS-004), 인구 조건(경제 작업)

**Implementation Tasks**
- [x] T-014. `Territory.GetExpandable(HexMap)`: 소유 타일들의 이웃 중 비소유이면서 지도 안에 있는 좌표의 집합. 결과 순서는 테스트에 의존하지 않도록 집합으로 비교한다.
- [x] T-015. `HexWorld.TryClaim(HexCoord)` → bool
  - `Territory.CanExpandTo(HexCoord, HexMap)` 결과로 판정한다(지도 안, 비소유, 소유 타일과 맞닿음). 확장 가능 규칙은 이 메서드 한 곳에만 두고, `GetExpandable`도 같은 판정을 쓴다. 지도 포함 판정을 위해 `HexMap.Contains`를 추가한다. 확장할 수 없으면 false를 반환하고 상태를 바꾸지 않는다(EC-001~003, ADR-002 오류 처리).
  - 성공하면 영토에 추가하고 `TileClaimed` 이벤트를 발행한다(ADR-003).
- [x] T-016. `HexWorld.GetExpandableTiles()` 공개 조회.
- [x] T-017. 테스트 `HexWorldClaimTests`, `TerritoryTests`
  - AC-011: 시작 직후 확장 가능 = 수도 이웃 6개. 하나를 획득하면 기대 집합 8개.
  - AC-012: 이웃 획득 → 영토 2, 이벤트 1회, 인자 일치.
  - AC-013: 소유 타일, 비인접 타일, 지도 밖 타일 → false, 영토·반지름 불변, 이벤트 0회.
  - `TerritoryTests`: 가장자리까지 이은 영토에서 지도 밖 이웃이 확장 가능 집합과 판정에서 빠진다. VS-004 이후에는 `HexWorld`로 이 상태를 만들 수 없어 영토 단위로 검증한다.

**Acceptance Criteria**
- AC-011~013이 통과한다.

**Verification**
- EditMode 테스트

**Definition of Done**
- 구현 완료, 테스트 통과, VS-001·002 테스트 회귀 없음.

### VS-004. 가장자리 도달 시 링 확장

**Goal**
- 획득한 타일이 중심 거리 R−1 이상이면 지도가 한 링 커지고 "링 추가됨"이 발행된다. 기존 타일은 바뀌지 않는다.

**Outcome**
- 영토를 계속 넓히면 지도가 무한히 커진다.

**Requirements**
- FR-013, FR-014, FR-017 / AC-014, AC-015

**Dependencies**
- VS-003, ADR-002, ADR-003

**Scope**
- 포함: 링 확장 판정, `HexMap` 링 추가, 링 추가됨 이벤트, 기존 타일 불변 검증
- 제외: 복원 시 반지름 보정(VS-005)

**Implementation Tasks**
- [x] T-018. `HexMap.AddRing()`: 반지름 + 1, `TileGenerator.GenerateRing(seed, config, 새 반지름)` 결과만 사전에 추가한다. 새 링 좌표 목록(링 순회 순서)을 반환한다. 시드와 `MapConfig`는 `HexMap`이 생성자에서 받아 보관한다.
- [x] T-019. `HexWorld.TryClaim` 확장: 타일 획득됨 발행 후, `DistanceTo(수도) ≥ Radius − 1`이면 `AddRing` → `RingAdded(반지름, 좌표 목록)` 발행. 이벤트 형식은 `Action<int, IReadOnlyList<HexCoord>>`이다.
- [x] T-020. 테스트 `HexWorldRingTests`
  - AC-014: 반지름 4에서 수도부터 한 방향으로 거리 3까지 연속 획득한다. 거리 2 획득은 반지름 불변이다. 거리 3 획득 → 반지름 5, 91타일, 이벤트 순서(획득 → 링), 링 좌표 30개. 타일 획득됨 핸들러 안에서는 아직 반지름 4다.
  - AC-015: 같은 시드로 반지름 4 지도를 만들고, 획득으로 반지름 6까지 키운 지도와 링 0~4 타일 종류를 비교해 모두 같다.
  - 한 번 획득에 링이 2개 늘지 않는다(불변식 확인).

**Acceptance Criteria**
- AC-014, AC-015가 통과한다.

**Verification**
- EditMode 테스트

**Definition of Done**
- 구현 완료, 테스트 통과, 이전 슬라이스 회귀 없음.

### VS-005. 저장 데이터로 지도·영토 복원

**Goal**
- 시드, 반지름, 소유 좌표 목록으로 지도와 영토를 다시 만든다. 잘못된 입력은 거부하고, 반지름은 규칙에 맞게 보정한다.

**Outcome**
- 저장 연동 작업이 서버 데이터를 Domain 상태로 바로 바꿀 수 있다.

**Requirements**
- FR-015 / EC-005~008, EC-014, EC-015 / AC-016, AC-017, AC-022, AC-023

**Dependencies**
- VS-004, ADR-002

**Scope**
- 포함: 복원 팩토리, 입력 검증, 반지름 보정, 중복 제거
- 제외: JSON/DTO 변환, 서버 호출(Network 작업)

**Implementation Tasks**
- [x] T-021. `HexWorld.Restore(int seed, int savedRadius, IEnumerable<HexCoord> owned, MapConfig config)`
  - 검증: savedRadius ≤ 0이면 예외(EC-014). 수도가 없으면 예외(EC-005). 예외는 모두 `ArgumentException`이고, `ParamName`은 `savedRadius` 또는 `owned`다. 검증을 모두 끝낸 뒤 지도를 만든다.
  - 중복 좌표는 집합으로 하나 취급한다(EC-007).
  - 복원 반지름 = max(savedRadius, config.StartRadius, 소유 최대 중심 거리 + 2)(EC-008). 지도 밖 판정(EC-006)은 보정 전 savedRadius 기준이다. 저장된 반지름 밖 좌표는 잘못된 데이터로 보고 예외를 던진다.
  - 지도는 시작 반지름으로 만든 뒤 복원 반지름까지 `HexMap.AddRing`을 반복해 키운다. 플레이 중 링 확장과 같은 생성 경로다.
  - 연결성은 검사하지 않는다(EC-015). 이벤트를 발행하지 않는다. 획득 경로를 쓰지 않고 반환 전에는 구독자가 없으므로 구조로 보장되며, 테스트로 단언하지 않는다.
- [x] T-022. 테스트 `HexWorldRestoreTests`
  - AC-016: 새 게임에서 여러 칸 획득(링 확장 포함) 후 (Seed, Radius, OwnedTiles)로 복원한다. 타일 종류, 소유, 반지름이 같고 복원 중 이벤트가 없다.
  - AC-017: 수도 없음, 저장 반지름 밖 좌표, 반지름 0·음수 → 예외.
  - AC-022: 저장 반지름 4 + 시작 반지름 5 주입 → 반지름 5. 거리 3 소유가 있는 반지름 4 저장 → 반지름 5. 두 경우 모두 링 0~4 불변, 이벤트 없음.
  - AC-023: 끊긴 영토 입력이 복원되고, 확장 가능 타일 = 각 조각 이웃 비소유 타일의 합집합.
  - EC-007: 중복 좌표가 하나로 합쳐진다. EC-006 경계: 저장 반지름과 같은 거리의 좌표는 거부하지 않는다.

**Acceptance Criteria**
- AC-016, AC-017, AC-022, AC-023이 통과한다.

**Verification**
- EditMode 테스트

**Definition of Done**
- 구현 완료, 전체 EditMode 테스트 통과.

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-001 |
| FR-002 | VS-001 | AC-002 |
| FR-003 | VS-001 | AC-003 |
| FR-004 | VS-001 | AC-004 |
| FR-005 | VS-001 | AC-005 |
| FR-006 | VS-001 | AC-006 |
| FR-007 | VS-001 | AC-009, AC-021 |
| FR-008 | VS-001 | AC-007 |
| FR-009 | VS-002 | AC-008 |
| FR-010 | VS-001 | AC-010 |
| FR-011 | VS-003 | AC-011 |
| FR-012 | VS-003 | AC-012 |
| FR-013 | VS-004 | AC-014 |
| FR-014 | VS-004 (VS-002 판정 범위로 보장) | AC-015 |
| FR-015 | VS-005 | AC-016 |
| FR-016 | VS-003 | AC-012 |
| FR-017 | VS-004 | AC-014 |
| FR-018 | VS-001 | AC-019 |
| EC-001~003 | VS-003 (EC-003 조회는 VS-001) | AC-013, AC-019 |
| EC-004 | VS-001 | (T-010 시드 경계 테스트) |
| EC-005, EC-006, EC-014 | VS-005 | AC-017 |
| EC-007 | VS-005 | (T-022 중복 입력 포함) |
| EC-008 | VS-005 | AC-022 |
| EC-010, EC-011, EC-013 | VS-001 | AC-018 |
| EC-012 | VS-002 | (T-012) |
| EC-015 | VS-005 | AC-023 |
| NFR-001, NFR-005 | VS-001 | AC-006, AC-024 |
| NFR-002 | VS-001 | AC-020 |
| NFR-003 | VS-001 | (컴파일) |
| NFR-004 | VS-001 | AC-021 |

EC-009는 Spec에서 삭제됐다(EC-008에 통합).

## Pending Decisions

- ADR-001, ADR-002, ADR-003은 Accepted다. 보류된 의사결정은 없다.
- Web 빌드에서의 결정론 확인(NFR-001 비고)은 이 Tasks 범위 밖이다. 1일차 Web 빌드 점검에서 `TileHashGoldenTests`와 같은 기준값으로 확인한다.

## Final Verification

- Spec FR-001~018 전부 충족, 전체 EditMode 테스트 통과
- 새 게임 → 연속 획득 → 링 확장 → 상태 읽기 → 복원 → 같은 상태가 되는 흐름을 테스트 하나로 확인(AC-016)
- `Hexpanse.Domain`에 UnityEngine 참조나 기획 수치 리터럴이 없음
- 기준값 테스트 확정 여부
- 임시 구현이나 주석 처리된 테스트가 없음
