# HexMap Design — VS-005. 저장 데이터로 지도·영토 복원

Level 2

공통 구조, 상태 소유권, 기존 코드 분석은 [HexMapDesign.md](HexMapDesign.md)를 따른다. 링 추가의 기존 처리는 [HexMapDesign_VS004.md](HexMapDesign_VS004.md)를 따른다.

## 1. 기능 개요 및 요구사항

**목적:** 서버에 저장된 시드, 반지름, 소유 좌표 목록으로 지도와 영토를 다시 만든다. 저장 연동 작업은 서버 데이터를 이 복원 팩토리에 넘기기만 하면 Domain 상태를 얻는다. 잘못된 저장 데이터는 거부하고, 반지름은 규칙에 맞게 보정한다.

**범위 (Tasks VS-005):**
- Spec: FR-015 / EC-005~008, EC-014, EC-015 / AC-016, AC-017, AC-022, AC-023
- 구현 작업: T-021(복원 팩토리), T-022(테스트)

**시작 조건:** 호출자(이후 저장 연동 작업, 이 VS에서는 EditMode 테스트)가 시드, 저장 반지름, 소유 좌표 목록, 기획 데이터로 복원을 요청한다.
**종료 조건:** 입력이 올바르면 복원 반지름의 지도와 입력 좌표를 소유한 영토를 가진 집합체를 돌려준다. 잘못된 입력이면 예외를 던지고 아무것도 만들지 않는다.

**정상 동작 (Spec 5.4):**
- 중복 좌표는 하나로 취급한다(EC-007).
- 복원 반지름 = max(저장 반지름, 기획 데이터의 시작 반지름, 소유 좌표의 최대 중심 거리 + 2)(EC-008). 지도 밖 판정은 보정 전 저장 반지름 기준이다(Tasks T-021).
- 바깥 링만 늘어나므로 링 0~저장 반지름의 타일은 같은 시드로 만든 어떤 지도와도 같다(FR-014, FR-015).
- 소유 좌표가 수도와 이어져 있는지는 검사하지 않는다(EC-015). 끊긴 영토의 확장 가능 타일은 각 조각 이웃의 합집합이 된다. VS-003의 확장 가능 판정이 이미 그렇게 동작한다.
- 복원 중에는 이벤트를 발행하지 않는다(ADR-003).

**잘못된 입력 (ADR-002: 예외로 거부):** 저장 반지름 0 이하(EC-014), 수도 (0,0) 없음(EC-005), 저장 반지름 밖 좌표(EC-006). 모두 `ArgumentException`이다. `MapConfig`의 기획 데이터 검증과 같은 예외 종류를 써서, 호출자(부팅·로드 흐름)가 잘못된 데이터를 한 종류로 잡을 수 있게 한다.

**승인된 결정:**
- **복원 지도는 시작 반지름 지도에 링을 반복 추가해 만든다.** 지도 생성자와 링 추가를 그대로 쓰고 지도의 공개 API를 바꾸지 않는다. 플레이 중 링 확장과 같은 생성 경로라서 "복원한 지도 = 플레이로 키운 지도"가 구조로 보장된다. 링 추가가 돌려주는 좌표 목록은 쓰지 않는다.

**주요 제약:** UnityEngine을 쓰지 않는다. 기획 수치를 코드에 두지 않는다. VS-001~004 테스트는 수정 없이 통과해야 한다.

**제외 범위:** JSON/DTO 변환, 서버 호출(Network 작업), 저장(현재 상태 읽기는 기존 `Seed`, `Radius`, `OwnedTiles`로 충분하다).

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (커밋 `234677c` 기준):

- `HexWorld`는 private 생성자 `HexWorld(int seed, HexMap map, Territory territory)`와 정적 팩토리 `CreateNew`를 가진다. `CreateNew`는 지도를 생성자로, 영토를 수도로 만들어 넘긴다. 이벤트 `TileClaimed`, `RingAdded`는 `TryClaim`에서만 발행된다. `using System;`, `using System.Collections.Generic;`이 있다.
- `HexMap(int seed, MapConfig config)`는 시작 반지름까지 생성하고 시드·기획 데이터를 보관한다. `AddRing()`은 반지름을 1 올리고 그 링만 생성해 추가한다. `Radius`는 외부에서 읽기만 할 수 있다.
- `Territory(HexCoord capital)`은 수도 하나로 시작하고, `Add`는 검증 없이 집합에 넣는다(중복은 집합이 합친다). `GetExpandable`은 소유 좌표마다 이웃을 판정하므로 끊긴 조각도 각각 처리한다.
- `MapConfig`는 잘못된 값에 `ArgumentException`을 던진다. `StartRadius`는 1 이상이 보장된다.
- `HexCoord.DistanceTo`, `Zero`, `Range`가 있다.
- 테스트 시나리오 번호는 VS-004의 S-38까지 쓰였다. 지도 타일 비교 헬퍼는 `HexWorldRingTests` 안에 private으로만 있다.

수정 파일 (코드):
- [`HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs)

생성 파일 (테스트):
- [`HexWorldRestoreTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexWorldRestoreTests.cs)

`HexMap`, `Territory`, `TileGenerator`, `TileHash`, `MapConfig`, `HexCoord`, `TestMapConfigs`, 기존 테스트, asmdef, 씬, 프리팹, 설정은 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant Caller as 호출자(테스트)
    participant World as HexWorld
    participant Map as HexMap
    participant Terr as Territory
    Caller->>World: Restore(seed, savedRadius, owned, config)
    World->>World: 입력 검증 (반지름, 중복 제거, 수도, 지도 밖), 최대 거리 계산
    alt 잘못된 입력
        World-->>Caller: ArgumentException
    else 올바른 입력
        World->>World: 복원 반지름 계산
        World->>Map: new HexMap(seed, config)
        loop 반지름 < 복원 반지름
            World->>Map: AddRing()
        end
        World->>Terr: new Territory(수도), Add(좌표)...
        World-->>Caller: HexWorld (이벤트 없음)
    end
```

흐름 구간과 구현 단계의 대응: 입력 검증, 반지름 보정, 지도 생성, 영토 채우기가 모두 하나의 정적 팩토리 안에서 순서대로 일어난다. 그래서 구현 단계는 4.1 하나다.

**상태 소유권:** 바뀌지 않는다. 복원은 기존 생성 경로(지도 생성자, 링 추가, 영토 생성자, 영토 추가)로 새 객체를 조립할 뿐 새 상태를 만들지 않는다.

**검증 위치:** 저장 데이터는 외부에서 들어오는 신뢰할 수 없는 값이므로, 경계인 복원 팩토리가 모두 검증한다. 영토 추가는 VS-003대로 검증하지 않는다. 검증을 모두 끝낸 뒤에 지도와 영토를 만들므로, 거부될 때는 생성 비용이 들지 않고 반쯤 만들어진 객체도 남지 않는다. 입력 목록이나 기획 데이터가 null인지는 검사하지 않는다. 호출자(저장 연동 작업)의 계약 위반이고, 그대로 두어도 .NET 예외로 즉시 드러나며 손상된 상태가 남지 않는다.

**지도 밖 판정 기준:** 보정 전 저장 반지름을 쓴다. 저장 반지름보다 먼 좌표는 저장 당시 지도에 없던 타일이므로 손상된 데이터다. 보정 후 반지름으로 판정하면 최대 거리 + 2로 늘린 반지름이 언제나 모든 좌표를 포함해 이 검사가 무의미해진다.

**이벤트가 없다는 보장:** 복원은 획득 경로를 쓰지 않고 이벤트를 발행하는 코드도 호출하지 않는다. 새로 만든 집합체는 반환되기 전까지 구독자가 있을 수 없다. 그래서 "복원 중 이벤트 없음"(AC-016, AC-022)은 구조로 보장되며, 테스트로 관찰할 방법이 없어 별도 단언을 두지 않는다. 뷰는 ADR-003대로 복원 직후 전체 상태를 조회해 초기 화면을 그린다.

## 4. 단계별 구현 가이드

### 4.1 복원 팩토리 — `HexWorld` (수정)

[`HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs)에 정적 메서드 하나를 추가한다. 위치는 `CreateNew` 바로 아래다. 기존 선언은 바뀌지 않는다. 호출하는 지도 생성자, `HexMap.AddRing`, `Territory` 생성자, `Territory.Add`는 이미 구현되어 있다.

```csharp
        // 저장 데이터로 지도와 영토를 다시 만든다. 잘못된 데이터는 ArgumentException으로 거부하고,
        // 이벤트는 발행하지 않는다 (FR-015, Spec 5.4, ADR-002).
        public static HexWorld Restore(int seed, int savedRadius, IEnumerable<HexCoord> owned, MapConfig config);
```

**`Restore`** 처리 순서:

1. 저장 반지름이 0 이하면 잘못된 저장 데이터로 보고 예외를 던진다(EC-014).
2. 입력 좌표를 새 좌표 집합에 모은다. 중복 좌표는 여기서 하나로 합쳐진다(EC-007).
3. 집합에 수도가 없으면 예외를 던진다(EC-005).
4. 집합의 좌표마다 수도까지의 거리를 구한다. 거리가 저장 반지름보다 크면 그 좌표를 메시지에 담아 예외를 던진다(EC-006). 아니면 지금까지의 최대 거리를 갱신한다.
5. 복원 반지름을 저장 반지름, 기획 데이터의 시작 반지름, 최대 거리 + 2 중 가장 큰 값으로 정한다(EC-008).
6. 시드와 기획 데이터로 시작 반지름 지도를 만든다(`HexMap` 생성자). 지도 반지름이 복원 반지름보다 작은 동안 바깥 링을 하나씩 추가한다(`HexMap.AddRing`). 돌려받은 좌표 목록은 쓰지 않는다.
7. 수도로 영토를 만들고(`Territory` 생성자), 집합의 나머지 좌표를 모두 영토에 넣는다(`Territory.Add`). 수도를 다시 넣어도 집합이 합치므로 따로 건너뛰지 않는다. 연결성은 검사하지 않는다(EC-015).
8. 시드, 지도, 영토로 집합체를 만들어 돌려준다.

예외는 모두 `ArgumentException`이다. 잘못된 값을 메시지에 담고, 문제가 된 매개변수 이름을 `ParamName`으로 넘긴다(`MapConfig`와 같은 방식). 1은 저장 반지름(`savedRadius`), 3·4는 소유 목록(`owned`)이다. 1~4는 지도를 만들기 전에 끝나므로, 예외가 나면 아무 객체도 만들어지지 않는다.

[`HexWorldRestoreTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexWorldRestoreTests.cs) (신규)

```csharp
using System;
using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class HexWorldRestoreTests
    {
        private const int Seed = 12345;

        [Test] public void Restore_AfterClaims_MatchesOriginalState();                  // S-39
        [Test] public void Restore_CapitalOnly_MatchesNewGame();                        // S-40
        [Test] public void Restore_WithoutCapital_Throws();                             // S-41
        [Test] public void Restore_CoordOutsideSavedRadius_Throws();                    // S-42
        [TestCase(0)]
        [TestCase(-1)]
        public void Restore_NonPositiveRadius_Throws(int savedRadius);                  // S-43
        [Test] public void Restore_DuplicateCoords_AreMerged();                         // S-44
        [Test] public void Restore_StartRadiusLargerThanSaved_UsesStartRadius();        // S-45
        [Test] public void Restore_OwnedTileNearEdge_GrowsRadius();                     // S-46
        [Test] public void Restore_CoordOnSavedRadius_IsAccepted();                     // S-47
        [Test] public void Restore_DisconnectedTerritory_ExpandsFromEachPiece();        // S-48

        private static void AssertSameTiles(HexWorld expected, HexWorld actual, int radius);
    }
}
```

S-48의 기대 집합은 수도와 (3,0)의 이웃 목록을 이어 붙여(`Neighbors()`를 `Concat`) 만들고 `Is.EquivalentTo`로 비교한다. 이 때문에 `System.Linq`가 필요하다. 예외 단언은 `Assert.Throws`가 돌려준 예외의 매개변수 이름을 확인하므로 `System`이 필요하다.

`AssertSameTiles`는 `Range(Zero, 반지름)`의 모든 좌표에서 두 집합체가 타일을 찾고 등급이 같은지 단언한다. `HexWorldRingTests`의 같은 이름 헬퍼와 내용이 같다. 기존 테스트 파일을 바꾸지 않기 위해 이 파일에 private으로 따로 둔다. 각 테스트의 입력과 단언은 5장 표를 따른다.

## 5. 검증 기준 및 테스트 시나리오

모든 시나리오는 EditMode 테스트로 작성한다. 확인 방법은 VS-001~004와 같다.
1. `unity-editor-mcp`의 에셋 새로고침 후 컴파일 결과로 콘솔 오류 0개를 확인한다.
2. `test_run`(EditMode, 어셈블리 `Hexpanse.Tests.EditMode`)을 실행한다. 새 테스트가 결과에 없으면 테스트 목록이 갱신되지 않은 것이므로 다시 실행한다.
3. 각 테스트가 Passed인지 판정한다.

"기본 기획 데이터"는 `TestMapConfigs.Default()`(시작 반지름 4)다. 시드는 모두 12345다. "예외(이름)"는 `Assert.Throws<ArgumentException>`으로 확인하고, 돌려받은 예외의 `ParamName`이 괄호 안 이름과 같은지도 단언한다.

| ID | 관련 | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- | --- |
| S-39 | AC-016, FR-015 | 새 게임에서 (1,0), (2,0), (3,0), (4,0), (0,1)을 차례로 획득해 반지름 6이 된 원본. 각 획득이 참인지 단언한다 | 원본의 시드, 반지름, 소유 타일과 기본 기획 데이터로 복원 | 반지름 6, 타일 127개. 소유 타일이 원본과 집합으로 같다. `Range(Zero, 6)` 타일이 원본과 같다(`AssertSameTiles`). 확장 가능 타일이 원본과 집합으로 같다 |
| S-40 | AC-016 | 없음 | 반지름 4, 소유 {(0,0)}로 복원 | 새 게임과 반지름 4, 타일 61개, 소유 {(0,0)}, `Range(Zero, 4)` 타일이 같다 |
| S-41 | AC-017, EC-005 | 없음 | 반지름 4, 소유 {(1,0)}로 복원 | 예외(`owned`) |
| S-42 | AC-017, EC-006 | 없음 | 반지름 4, 소유 {(0,0), (5,0)}으로 복원 | 예외(`owned`) |
| S-43 | AC-017, EC-014 | 저장 반지름 0, −1 (`TestCase`) | 소유 {(0,0)}으로 복원 | 각각 예외(`savedRadius`) |
| S-44 | EC-007 | 없음 | 반지름 4, 소유 [(0,0), (1,0), (1,0), (0,0)]으로 복원 | 소유 타일 2개, {(0,0), (1,0)}과 집합으로 같다 |
| S-45 | AC-022, EC-008 | 기획 데이터 `TestMapConfigs.WithStartRadius(5)` | 반지름 4, 소유 {(0,0)}으로 복원 | 반지름 5, 타일 91개. `Range(Zero, 4)` 타일이 기본 기획 데이터 새 게임과 같다 |
| S-46 | AC-022, EC-008 | 없음 | 반지름 4, 소유 {(0,0), (1,0), (2,0), (3,0)}으로 복원 | 반지름 5, 타일 91개. `Range(Zero, 4)` 타일이 새 게임과 같다 |
| S-47 | EC-006 (경계) | 없음 | 반지름 4, 소유 {(0,0), (4,0)}으로 복원 | 예외 없음. 반지름 6, 타일 127개, (4,0) 소유 |
| S-48 | AC-023, EC-015 | 없음 | 반지름 4, 소유 {(0,0), (3,0)}으로 복원 | 예외 없음. 반지름 5. 확장 가능 타일이 수도 이웃 6개와 (3,0) 이웃 6개의 합집합(12개)과 집합으로 같다 |
| S-49 | 회귀 | VS-001~004 테스트 전체(`HexCoordTests`, `MapConfigTests`, `TileGeneratorTests`, `TileHashGoldenTests`, `HexWorldTests`, `TileGeneratorGuaranteeTests`, `TerritoryTests`, `HexWorldClaimTests`, `HexWorldRingTests`) | 테스트 코드 수정 없이 실행 | 모두 Passed |

S-39~S-48은 `HexWorldRestoreTests`에 둔다. S-49는 같은 `test_run` 결과에서 확인한다.

기대값 근거:
- S-39: 최대 거리 4이므로 max(6, 4, 6) = 6이다.
- S-46: 최대 거리 3이므로 max(4, 4, 5) = 5다.
- S-47: (4,0)은 저장 반지름과 같은 거리라 지도 밖이 아니다. max(4, 4, 6) = 6이다.
- S-48: 최대 거리 3이므로 반지름 5다. (3,0)의 이웃은 모두 중심 거리 2~4라 지도 안이고, 수도 이웃과 겹치지 않는다.

"복원 중 이벤트 없음"은 3장 설명대로 구조로 보장되므로 시나리오에 넣지 않는다.

**자체 검증 범위 밖:** 없음.
