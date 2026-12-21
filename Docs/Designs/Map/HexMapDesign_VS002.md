# HexMap Design — VS-002. 링 1 나무 최소 보장

Level 2

공통 구조, 상태 소유권, 기존 코드 분석은 [HexMapDesign.md](HexMapDesign.md)를 따른다. 링 타일 생성의 기존 처리는 [HexMapDesign_VS001.md](HexMapDesign_VS001.md) 4.3을 따른다.

## 1. 기능 개요 및 요구사항

**목적:** 보장 개수가 있는 규칙이 적용된 링에서는, 확률 판정 결과가 모자라도 그 등급 자원이 보장 개수만큼 나오게 한다. 기본 기획 데이터에서는 어떤 시드로 시작해도 링 1에 나무가 1개 이상 있다.

**범위 (Tasks VS-002):**
- Spec: FR-009 / EC-012, EC-013 / AC-008
- 구현 작업: T-011(보장 단계), T-012(테스트)

**시작 조건:** 링 번호 하나에 대해 링 타일 생성이 호출되고, 그 링의 확률 판정이 끝난 시점이다. 호출 경로는 VS-001과 같다. 지도 생성 → 링마다 링 타일 생성 순서다.
**종료 조건:** 그 링에 적용되는 보장 규칙마다 해당 등급이 보장 개수 이상이 된다. 빈 땅이 모자라 다 채우지 못하면 남은 빈 땅까지만 바꾼다. 결과 목록을 돌려준다.

**정상 동작:**
- 보장 규칙마다(등급 오름차순) 그 링의 해당 등급 개수를 센다. 모자라면 그 링의 빈 땅(링 순회 순서) 중 해시로 고른 칸을 그 등급으로 바꾼다. 다 찰 때까지 반복한다.
- 확률 판정 결과로 이미 보장 개수 이상이면 아무것도 바꾸지 않는다(EC-012).
- 판정에는 그 링의 타일만 쓴다. 다른 링이 생겨도 이 링의 결과는 바뀌지 않는다(FR-014 유지).

**승인된 결정:**
- **빈 땅 부족 시 멈춤:** 보장 칸은 빈 땅에서만 고른다. 다른 등급이 확률 판정으로 빈 땅을 다 차지했으면 예외 없이 거기서 멈춘다. 이 상황은 보장 합계 ≤ 링 타일 수 검증(EC-011)을 통과해도 생길 수 있다. 예를 들어 링 1에 돌 100% + 나무 0%·보장 1인 경우다. 기본 기획 데이터(링 1에는 나무 규칙만 있음)로는 생기지 않는다. Spec EC-013을 이 동작에 맞게 고쳤다.
- **보장 칸 선택 해시 입력:** 기존 해시 함수를 그대로 쓰고 보장용 salt만 새로 둔다. 첫 번째 정수 입력은 링 번호다. 두 번째 정수 입력은 뽑기 번호(규칙마다 0부터)를 8비트 왼쪽으로 민 값에 등급 정수를 OR한 값이다. 해시값을 남은 빈 땅 수로 나눈 나머지를 인덱스로 쓴다. salt 값, 입력 형식, 처리 순서는 ADR-001의 고정 대상이다.

**주요 제약:** VS-001과 같다. UnityEngine을 쓰지 않고, 기획 수치를 코드에 두지 않는다. VS-001 테스트는 기준값 테스트를 포함해 수정 없이 통과해야 한다.

**제외 범위:** 보장 관련 기획 데이터 검증. VS-001 T-003에서 끝났다.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (커밋 `cde055b` 기준):

- `TileGenerator.GenerateRing`(VS-001 4.3)은 순서가 다음과 같다.
  1. 링 0이면 수도 빈 땅 하나를 돌려준다.
  2. 링 1 이상이면 그 링의 적용 규칙(등급 오름차순)과 링 좌표(고정 순회 순서)를 받는다.
  3. 좌표마다 해시로 등급을 정해 `List<HexTile>`에 담는다.
  4. 그 목록을 그대로 돌려준다.
- 보장 단계는 없다.
- `HexTile`은 readonly struct라 목록의 칸을 바꾸려면 새 값으로 갈아 끼워야 한다.
- `TileHash`에는 `TileTypeSalt = 1u`만 있다. `Hash(int seed, int x, int y, uint salt)`는 입력을 순서대로 섞는다. 그래서 두 정수 입력 자리에 좌표가 아닌 값을 넣어도 된다.
- `MapConfig`는 규칙을 등급 오름차순으로 안정 정렬해 보관한다. 생성 시 경계 링마다 보장 합계 ≤ 6 × 링을 검사한다. `GetRulesForRing`은 이 순서를 유지한다.
- `ResourceSpawnRule.Guaranteed`는 저장만 되고 아직 쓰이지 않는다.
- 테스트에서 보장 개수가 0보다 큰 규칙은 `TestMapConfigs.DefaultRules`의 링 1 나무(15%, 보장 1)뿐이다. 이 규칙을 쓰는 VS-001 테스트와, 보장 단계가 들어가도 단언이 그대로 성립하는 이유는 다음과 같다.
  - S-08(같은 시드 두 번): 양쪽 모두 보장 단계를 거친다.
  - S-09(다른 시드 비교): 시드 10개 중 하나라도 다르면 통과한다.
  - S-10(링별 등급 제한): 링 1~2에 None/Tier1만 있으면 된다.
  - S-13~S-15(새 게임·조회): 타일 수와 소유만 보거나, 지도와 직접 생성한 링이 같은 생성기를 쓴다.
  - S-16 후반(`WithStartRadius(5)`): 기본 규칙을 쓰지만 타일 수만 단언한다.
- 기준값 테스트 S-12b의 전용 규칙과 S-16 전반의 규칙은 보장 0이다.

수정 파일 (코드):
- [`TileHash.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TileHash.cs)
- [`TileGenerator.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TileGenerator.cs)

생성 파일 (테스트):
- [`TileGeneratorGuaranteeTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/TileGeneratorGuaranteeTests.cs)

`HexMap`, `HexWorld`, `MapConfig`, `ResourceSpawnRule`, `TestMapConfigs`, asmdef, 씬, 프리팹, 설정은 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant Map as HexMap
    participant Gen as TileGenerator
    participant Config as MapConfig
    participant Hash as TileHash
    Map->>Gen: GenerateRing(seed, config, k)
    Gen->>Config: GetRulesForRing(k)
    loop 링 k의 각 좌표
        Gen->>Hash: Hash(seed, q, r, TileTypeSalt) → ToUnit
    end
    Gen->>Gen: ApplyGuarantees (신규)
    loop 보장 규칙마다, 모자라는 동안
        Gen->>Hash: Hash(seed, k, 뽑기 번호·등급, GuaranteeSalt)
        Gen->>Gen: 빈 땅 하나를 그 등급으로 교체
    end
    Gen-->>Map: 링 k 타일 목록
```

흐름 구간과 구현 단계의 대응:

1. **보장용 해시 구분값** → 4.1. 보장 칸 선택이 타일 판정과 다른 해시 값을 쓰도록 salt를 둔다.
2. **확률 판정 뒤 보장 적용** → 4.2. 링 타일 생성 안에서 확률 판정이 끝난 목록에 보장 단계를 적용한다. 지도 구성(`HexMap`)과 새 게임 생성(`HexWorld`)은 결과 목록만 받으므로 바뀌지 않는다.

상태 소유권은 바뀌지 않는다. 보장 단계는 링 타일 생성 안의 지역 상태만 쓴다. 지역 상태는 결과 목록, 빈 땅 인덱스 목록, 뽑기 번호다. 생성기는 계속 상태가 없다.

검증 위치도 바뀌지 않는다. 보장 개수 범위와 합계는 기획 데이터 생성 때 검증됐다(EC-011). 보장 단계는 같은 검사를 반복하지 않는다. 빈 땅 부족은 검증된 데이터에서도 생길 수 있는 정상 상황이다. 그래서 예외나 로그 없이 멈춘다(승인된 결정). 이때 결과는 결정론적이고 저장 데이터를 손상시키지 않는다.

## 4. 단계별 구현 가이드

### 4.1 보장용 해시 구분값 — `TileHash` (수정)

[`TileHash.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TileHash.cs)에 상수 하나를 추가한다. 기존 상수와 메서드는 바꾸지 않는다.

```csharp
        public const uint TileTypeSalt = 1u;      // 기존
        public const uint GuaranteeSalt = 2u;     // 신규. 최소 보장 칸 선택 (ADR-001 고정)
```

### 4.2 확률 판정 뒤 보장 적용 — `TileGenerator` (수정)

[`TileGenerator.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TileGenerator.cs)에 아래 선언을 추가한다. 기존 `Classify`는 바뀌지 않는다. 호출 대상부터 적는다. 순서는 `CountTier` → `ApplyGuarantees` → `GenerateRing`(수정)이다.

```csharp
        // 보장 칸 선택 해시의 두 번째 입력 = (뽑기 번호 << GuaranteeDrawShift) | 등급 (ADR-001 고정)
        private const int GuaranteeDrawShift = 8;

        private static int CountTier(IReadOnlyList<HexTile> tiles, ResourceTier tier);
        private static void ApplyGuarantees(int seed, int ring, IReadOnlyList<ResourceSpawnRule> rules, List<HexTile> tiles);
```

**`CountTier`**는 목록에서 등급이 주어진 등급과 같은 타일의 수를 돌려준다.

**`ApplyGuarantees`** 처리 순서:

1. 빈 땅 인덱스 목록은 아직 만들지 않은 상태로 시작한다. 실제로 보장이 필요할 때 처음 한 번만 만든다. 만든 뒤 비게 된 목록과 아직 만들지 않은 상태를 구분한다. 그래야 빈 땅을 다 쓴 뒤 다음 규칙에서 결과 목록을 다시 훑지 않는다.
2. 규칙을 받은 순서(등급 오름차순)대로 돈다. 보장 개수가 0인 규칙은 건너뛴다.
3. 규칙마다 결과 목록에서 그 등급의 현재 개수를 센다(`CountTier`). 보장 개수 이상이면 다음 규칙으로 넘어간다(EC-012).
4. 모자라고 빈 땅 인덱스 목록이 아직 없으면, 결과 목록을 앞에서부터 훑는다. 등급이 빈 땅인 칸의 인덱스를 순서대로 모아 목록을 만든다. 결과 목록이 링 순회 순서이므로 이 목록도 링 순회 순서다. 이 목록은 이후 규칙에서도 같이 쓴다.
5. 뽑기 번호를 0으로 두고, 현재 개수가 보장 개수보다 적은 동안 다음을 반복한다.
   1. 빈 땅 인덱스 목록이 비었으면 이 규칙의 반복을 멈추고 다음 규칙으로 넘어간다. 다음 규칙도 빈 땅이 없어 바로 멈추게 된다(EC-013, 승인된 결정).
   2. 시드, 링 번호, 뽑기 번호를 8비트 왼쪽으로 민 값에 등급 정수를 OR한 값, 보장 salt로 해시를 구한다(`TileHash.Hash`).
   3. 해시값을 남은 빈 땅 수로 나눈 나머지를 고른다. 나머지 계산은 부호 없는 64비트로 한다. 그 자리에 있는 결과 목록 인덱스의 칸을, 같은 좌표에 이 규칙 등급을 담은 새 타일로 바꾼다.
   4. 고른 자리를 빈 땅 인덱스 목록에서 뺀다. 남은 항목의 순서는 유지한다. 현재 개수와 뽑기 번호를 1씩 올린다.

빈 땅 수는 링 타일 수(6 × 링) 이하라 나머지는 항상 int 범위 안이다. 나머지 방식의 치우침은 2^64에 대한 링 타일 수 비율 수준이다. 결정론에는 영향이 없다. 뽑기 번호를 8비트 민 값은 뽑기 번호가 2^23을 넘어야 넘친다. 뽑기 번호는 보장 개수 ≤ 링 타일 수를 넘지 않는다. 해시 함수는 입력을 부호 없는 32비트로 바꿔 쓰므로 넘쳐도 결과는 정의된다.

같은 등급 규칙이 한 링에 둘 이상 적용되면, 규칙마다 따로 센다. 뽑기 번호는 규칙마다 0부터 시작한다. 이 경우 결과는 그 등급이 두 보장 개수 중 큰 값 이상이 되는 것과 같다. 기본 기획 데이터에는 이런 조합이 없다.

**`GenerateRing`** (수정). 기존 처리 순서에서 바뀌는 부분만 적는다.

1. 링 0이면 수도 빈 땅 하나를 돌려준다. 기존과 같다. 링 0에는 규칙이 없으므로 보장 단계도 없다.
2. 그 링의 규칙과 좌표를 받고, 좌표마다 확률 판정으로 등급을 정해 결과 목록에 담는다. 기존과 같다.
3. **(추가)** 확률 판정이 끝난 결과 목록에 그 링 규칙의 보장을 적용한다(`ApplyGuarantees`). 시드, 링 번호, 2에서 받은 규칙 목록, 결과 목록을 넘긴다.
4. 결과 목록을 돌려준다.

결과 목록의 좌표 순서는 보장 단계에서 바뀌지 않는다. 등급만 바뀐다.

[`TileGeneratorGuaranteeTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/TileGeneratorGuaranteeTests.cs) (신규)

```csharp
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class TileGeneratorGuaranteeTests
    {
        [Test] public void DefaultConfig_Ring1AlwaysHasTree();                    // S-17
        [Test] public void Guarantee_ChangesNothingWhenTreeAlreadyExists();       // S-18
        [Test] public void Guarantee_FollowsInjectedCount();                      // S-19
        [Test] public void Guarantee_AppliesToEachRingInRange();                  // S-20
        [Test] public void Guarantee_StopsWithoutExceptionWhenNoEmptyTile();      // S-21
        [Test] public void Guarantee_IsDeterministic();                           // S-22
        [Test] public void Guarantee_MatchesGoldenValues();                       // S-24

        private static MapConfig Ring1TreeConfig(double chance, int guaranteed);
        private static int CountTier(IReadOnlyList<HexTile> tiles, ResourceTier tier);
    }
}
```

`Ring1TreeConfig`는 시작 반지름 4와 링 1 전용 나무 규칙 하나(받은 확률과 보장 개수)로 기획 데이터를 만든다. S-17은 기본 기획 데이터를 쓴다. S-20과 S-21은 규칙 구성이 달라 기획 데이터를 테스트 안에서 직접 만든다. `CountTier`는 목록에서 그 등급 타일 수를 센다. 테스트용 헬퍼라 Domain의 같은 이름 메서드와 별개다. 각 테스트의 입력과 단언은 5장 표를 따른다.

## 5. 검증 기준 및 테스트 시나리오

모든 시나리오는 EditMode 테스트로 작성한다. 확인 방법은 VS-001과 같다.
1. `unity-editor-mcp` 컴파일 결과로 콘솔 오류 0개를 확인한다.
2. `test_run`(EditMode, 네임스페이스 `Hexpanse.Tests.EditMode.Map`)을 실행한다.
3. 각 테스트가 Passed인지 판정한다.

"기본 기획 데이터"는 `TestMapConfigs.Default()`다.

| ID | 관련 | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- | --- |
| S-17 | AC-008, FR-009 | 기본 기획 데이터, 시드 0~4999 | 시드마다 링 1 생성 | 모든 시드에서 Tier1 개수 ≥ 1. 링 1의 등급은 None/Tier1뿐이다 |
| S-18 | EC-012, AC-008 | 보장 없는 설정(링 1 나무 0.15, 보장 0)과 보장 있는 설정(링 1 나무 0.15, 보장 1), 시드 0~1999 | 시드마다 두 설정으로 링 1 생성 후 비교 | 보장 없는 결과에 나무가 있던 시드: 두 결과의 좌표·등급이 모두 같다. 나무가 없던 시드: 정확히 1칸만 다르고, 그 칸은 None → Tier1이다. 두 경우가 각각 1개 이상의 시드에서 나타난다(한쪽이 0개면 실패) |
| S-19 | FR-009, NFR-004 | 링 1 나무 0.15·보장 2 / 링 1 나무 0·보장 2, 시드 0~999 | 시드마다 링 1 생성 | 첫 설정: Tier1 ≥ 2. 두 번째 설정: Tier1이 정확히 2이고 나머지 4칸은 None |
| S-20 | FR-009 | 링 2~3 구간 나무 0·보장 1 규칙 하나, 시작 반지름 4, 시드 0~199 | 시드마다 링 1~4 생성 | 링 2와 링 3의 Tier1이 각각 정확히 1. 링 1과 링 4는 모두 None |
| S-21 | EC-013 | 링 1에 나무 0·보장 1, 돌 1.0 두 규칙, 시드 0~99 | 시드마다 링 1 생성 | 예외 없음, 6칸 모두 Tier2 |
| S-22 | NFR-001 | S-19의 두 번째 설정(보장 2), 시드 12345, -1, int.MinValue | 같은 시드로 링 1을 두 번 생성 | 두 결과의 좌표 순서와 등급이 모두 같다 |
| S-24 | NFR-005, ADR-001 | 링 1 나무 0·보장 2(`Ring1TreeConfig`), 시드 1, -42, 2147483647 | 시드마다 링 1 생성 | Tier1이 된 좌표 2개가 기록한 기준값과 같다(시드마다 좌표 쌍, 순서는 링 순회 순서) |
| S-23 | 회귀 | VS-001 테스트 전체(`HexCoordTests`, `MapConfigTests`, `TileGeneratorTests`, `TileHashGoldenTests`, `HexWorldTests`) | 테스트 코드 수정 없이 실행 | 모두 Passed |

S-17~S-22와 S-24는 `TileGeneratorGuaranteeTests`에 둔다. S-23은 같은 `test_run` 결과에서 VS-001 테스트의 판정으로 확인한다.

S-19의 두 번째 설정과 S-20은 확률 0 규칙을 쓴다. 그래서 보장 단계만으로 나온 개수를 정확히 단언할 수 있다. S-18은 보장 단계가 빈 땅이던 칸 하나만 바꾸는지 직접 비교한다. 그래서 "확률 결과를 덮어쓰지 않는다"를 확인할 수 있다.

**보장 기준값 테스트(S-24) 기록 절차:** S-24는 보장 salt, 해시 입력 형식(뽑기 번호 8비트 시프트 | 등급), 나머지 인덱스 방식, 빈 땅 목록에서 빼는 방식을 고정한다. 이 중 하나라도 바뀌면 실패한다. VS-001 기준값 테스트는 보장 0이라 이 경로를 지키지 않는다. 확률 0 규칙을 쓰므로 결과는 보장 단계로만 정해지고, 밸런스 수치를 바꿔도 깨지지 않는다.
1. 테스트를 먼저 기대값 없이 실행해 실제 좌표를 출력한다.
2. 시드 1의 결과는 문서 밖에서 따로 계산한 값과 대조한다. 예를 들어 Python으로 4.2의 처리 순서와 VS-001 4.3의 해시를 재현한다. 구현 실수가 그대로 고정되는 것을 막기 위해서다.
3. 대조가 맞으면 출력값을 단언으로 고정한다. 고정한 뒤로는 바꾸지 않는다. 바꿔야 한다면 ADR과 `save_version`을 함께 다룬다.

**자체 검증 범위 밖:** 없음.
