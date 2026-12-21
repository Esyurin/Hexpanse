# HexMap Design — VS-003. 맞닿은 타일 획득으로 영토 넓히기

Level 2

공통 구조, 상태 소유권, 기존 코드 분석은 [HexMapDesign.md](HexMapDesign.md)를 따른다. 지도·영토·집합체의 기존 처리는 [HexMapDesign_VS001.md](HexMapDesign_VS001.md)를 따른다.

## 1. 기능 개요 및 요구사항

**목적:** 영토와 맞닿은 비소유 타일을 조회하고 획득할 수 있게 한다. 잘못된 획득은 거부하고, 성공하면 "타일 획득됨"을 알린다. 이후 경제·뷰 작업이 확장 후보를 보여 주고 확장을 실행하는 기반이 된다.

**범위 (Tasks VS-003):**
- Spec: FR-011, FR-012, FR-016 / EC-001~003 / AC-011, AC-012, AC-013
- 구현 작업: T-014(확장 가능 타일 계산), T-015(획득), T-016(공개 조회), T-017(테스트)

**시작 조건:** 새 게임으로 만든 집합체가 있다. 호출자가 확장 가능 타일을 조회하거나 좌표 하나의 획득을 요청한다. 이 VS에서는 EditMode 테스트가 호출한다.
**종료 조건:** 조회는 확장 가능 좌표 집합을 돌려준다. 획득은 성공 여부를 돌려주고, 성공했다면 영토에 그 좌표가 추가되고 이벤트가 한 번 발행된 상태다.

**정상 동작:**
- 확장 가능 타일 = 지도 안에 있고, 소유하지 않았고, 소유 타일과 이웃한 타일이다. 자원 타일도 포함한다(Spec 5.3).
- 확장 가능 타일을 획득하면 영토에 추가하고, 상태가 바뀐 직후 획득한 좌표로 "타일 획득됨"을 발행한다(ADR-003).
- 이미 소유한 타일(EC-001), 맞닿지 않은 타일(EC-002), 지도 밖 타일(EC-003)의 획득은 false를 반환한다. 영토, 반지름, 이벤트는 그대로다.

**승인된 결정:**
- **확장 가능 규칙은 영토 한 곳에 둔다.** 좌표 하나의 확장 가능 판정과 확장 가능 집합 조회가 같은 판정을 쓴다. 집합체의 획득은 그 판정 결과만 보고 추가·발행한다. 그래서 조회 결과와 획득 허용 여부가 어긋날 수 없다. 지도 포함 판정을 위해 지도에 포함 여부 조회를 추가한다.
- **지도 밖 이웃 제외는 영토 단위 테스트로 검증한다.** VS-004 이후에는 가장자리 근처를 획득하면 링이 늘어나므로, 집합체만으로는 "영토와 맞닿았지만 지도 밖인 좌표"를 만들 수 없다. 그래서 영토에 가장자리 좌표를 직접 넣고 지도와 함께 판정하는 테스트를 둔다. 집합체 테스트의 지도 밖 케이스는 멀리 떨어진 좌표로 확인한다. 두 테스트 모두 VS-004 이후에도 그대로 통과한다.

**주요 제약:** UnityEngine을 쓰지 않는다. 기획 수치를 코드에 두지 않는다. VS-001·002 테스트는 수정 없이 통과해야 한다.

**제외 범위:** 링 확장과 "링 추가됨"(VS-004), 복원(VS-005), 인구 조건 판정(경제 작업), 자동 확장 대상 선택.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (커밋 `76a6a98` 기준):

- `HexMap`은 생성자, `Radius`, `TileCount`, `TryGetTile`만 있다. Tasks T-006에 적힌 `Contains`는 구현되지 않았다. 사전에는 지도 안 좌표만 들어 있다.
- `Territory`는 `HashSet<HexCoord> _owned`, 수도를 받는 생성자, `Owned`(읽기 전용 컬렉션), `IsOwned`만 있다. 추가 메서드가 없다.
- `HexWorld`는 private 필드 `_map`, `_territory`와 `Seed`, `Radius`, `TileCount`, `OwnedTiles`, `CreateNew`, `TryGetTile`, `IsOwned`, `IsCapital`을 가진다. 이벤트가 없고 `using System;`도 없다.
- `HexCoord.Neighbors()`는 고정 방향 순서로 이웃 6개를 새 배열로 돌려준다. `Range`, `DistanceTo`, `==`가 있다.
- 테스트 헬퍼 `TestMapConfigs.Default()`는 시작 반지름 4와 기본 규칙을 준다. 테스트 시나리오 번호는 VS-002의 S-24까지 쓰였다.
- `HexWorldTests`의 기존 테스트는 획득을 쓰지 않는다. 이 VS의 변경은 조회 결과에 영향을 주지 않는다.

수정 파일 (코드):
- [`HexMap.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexMap.cs)
- [`Territory.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/Territory.cs)
- [`HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs)

생성 파일 (테스트):
- [`TerritoryTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/TerritoryTests.cs)
- [`HexWorldClaimTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexWorldClaimTests.cs)

`TileGenerator`, `TileHash`, `MapConfig`, `HexCoord`, `TestMapConfigs`, 기존 테스트, asmdef, 씬, 프리팹, 설정은 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant Caller as 호출자(테스트)
    participant World as HexWorld
    participant Terr as Territory
    participant Map as HexMap
    Caller->>World: GetExpandableTiles()
    World->>Terr: GetExpandable(map)
    loop 소유 타일의 각 이웃
        Terr->>Terr: CanExpandTo(이웃, map)
        Terr->>Map: Contains(이웃)
    end
    Terr-->>World: 확장 가능 좌표 집합
    World-->>Caller: 확장 가능 좌표 집합
    Caller->>World: TryClaim(coord)
    World->>Terr: CanExpandTo(coord, map)
    Terr->>Map: Contains(coord)
    alt 확장 불가
        World-->>Caller: false (상태 불변, 이벤트 없음)
    else 확장 가능
        World->>Terr: Add(coord)
        World-->>Caller: 이벤트 TileClaimed(coord)
        World-->>Caller: true
    end
```

흐름 구간과 구현 단계의 대응:

1. **지도 포함 판정** → 4.1. 확장 가능 판정의 첫 조건인 "지도 안"을 지도가 답한다.
2. **영토의 확장 가능 판정·조회·추가** → 4.2. 좌표 하나의 판정, 이를 소유 타일의 이웃마다 적용한 집합 조회, 검증 없는 추가를 영토에 둔다.
3. **집합체의 조회·획득·이벤트** → 4.3. 외부 계층이 쓰는 공개 조회와 획득을 집합체에 두고, 획득 성공 시 이벤트를 발행한다.

**상태 소유권:** 바뀌지 않는다. 소유 좌표는 영토가, 반지름과 타일은 지도가 가진다. 집합체는 이벤트 구독 목록만 새로 가진다. 확장 가능 집합은 저장하지 않고 조회할 때마다 계산한다. 30분 플레이 기준 영토는 수십~수백 타일이라 매번 계산해도 비용이 작다. 캐시를 두면 획득·링 확장·복원마다 무효화 책임이 생긴다.

**검증 위치:** 외부 요청이 들어오는 경계는 집합체의 획득이다. 획득은 영토의 확장 가능 판정 한 번으로 EC-001~003을 모두 걸러낸다. 영토의 추가는 검증하지 않는다. 영토 자체의 불변 조건은 "소유 좌표 집합"뿐이고, 연결성은 불변 조건이 아니기 때문이다(EC-015: 복원은 끊긴 영토를 그대로 받는다). VS-005의 복원도 이 추가를 그대로 쓴다. 거부는 정상 플레이에서 생기는 상황이므로 예외나 로그 없이 false로 알린다(ADR-002).

**지도 포함 조건에 대해:** VS-004가 들어가면 "획득 직후 영토의 최대 중심 거리 ≤ 반지름 − 2" 불변식 때문에 확장 가능 타일은 항상 지도 안에 있다(Spec 5.3). 그래도 이 조건을 둔다. VS-003만으로는 가장자리까지 획득할 수 있어 실제로 지도 밖 이웃이 생기고, Spec FR-011·EC-003이 요구하는 조건이기 때문이다.

**이벤트:** ADR-003대로 집합체의 C# 이벤트로 발행한다. 영토에 추가한 직후 발행하므로 구독자가 이벤트 안에서 조회하면 이미 소유된 상태를 본다. 구독자 예외는 발행 도중 호출자에게 전파되며, 이때도 영토는 이미 바뀐 뒤라 상태는 일관된다(ADR-003 감수 사항). 이 VS에서 따로 처리하지 않는다.

## 4. 단계별 구현 가이드

### 4.1 지도 포함 판정 — `HexMap` (수정)

[`HexMap.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexMap.cs)에 메서드 하나를 추가한다. 기존 선언은 바뀌지 않는다.

```csharp
        public bool Contains(HexCoord coord);
```

**`Contains`**는 좌표가 타일 사전의 키에 있으면 참을 돌려준다. 사전에는 지도 안 좌표만 들어 있으므로 이것이 곧 지도 안 판정이다.

### 4.2 영토의 확장 가능 판정·조회·추가 — `Territory` (수정)

[`Territory.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/Territory.cs)에 아래 선언을 추가한다. 기존 생성자, `Owned`, `IsOwned`는 바뀌지 않는다. 호출 대상부터 적는다. 순서는 `Add` → `CanExpandTo` → `GetExpandable`이다.

```csharp
        public void Add(HexCoord coord);
        public bool CanExpandTo(HexCoord coord, HexMap map);
        public IReadOnlyCollection<HexCoord> GetExpandable(HexMap map);
```

**`Add`**는 좌표를 소유 집합에 넣는다. 맞닿음, 지도 포함, 중복 여부를 검사하지 않는다. 이미 있는 좌표면 집합이 그대로 유지된다. 검증은 호출하는 쪽(집합체의 획득)이 책임진다.

**`CanExpandTo`** 처리 순서:

1. 좌표가 지도 안에 없으면 거짓을 돌려준다(`HexMap.Contains`).
2. 좌표를 이미 소유했으면 거짓을 돌려준다.
3. 좌표의 이웃 6개를 고정 방향 순서로 돌며, 소유한 이웃을 하나라도 찾으면 바로 참을 돌려준다.
4. 소유한 이웃이 없으면 거짓을 돌려준다.

**`GetExpandable`** 처리 순서:

1. 결과를 담을 빈 좌표 집합을 만든다.
2. 소유 좌표마다 이웃 6개를 돌며, 그 이웃이 확장 가능하면 결과 집합에 넣는다(`CanExpandTo`). 결과 집합에 이미 있는 이웃도 따로 건너뛰지 않고 판정한다. 집합이라 중복은 저절로 하나로 합쳐진다.
3. 결과 집합을 읽기 전용 컬렉션으로 돌려준다. 호출마다 새 집합을 만들므로 호출자가 받은 결과는 이후 획득으로 바뀌지 않는다.

소유 타일의 이웃은 맞닿음 조건을 이미 만족하지만, 판정을 좌표 하나 판정에 맡겨 규칙을 한 곳에 둔다(승인된 결정). 이웃 하나당 소유 이웃 검사가 최대 6번 더 들지만 비용은 무시할 수준이다. 결과 순서는 보장하지 않는다. 테스트는 집합으로 비교한다.

[`TerritoryTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/TerritoryTests.cs) (신규)

```csharp
using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class TerritoryTests
    {
        private const int Seed = 12345;

        [Test] public void GetExpandable_ExcludesTilesOutsideMap();   // S-25
        [Test] public void CanExpandTo_ChecksMapOwnershipAndAdjacency(); // S-26

        private static Territory CreateLineToEdge();
    }
}
```

`CreateLineToEdge`는 수도로 영토를 만든 뒤 (1,0), (2,0), (3,0), (4,0)을 차례로 추가해 반지름 4 지도의 가장자리까지 이어진 영토를 돌려준다. 지도는 시드 상수와 `TestMapConfigs.Default()`로 각 테스트에서 직접 만든다(반지름 4). 각 테스트의 입력과 단언은 5장 표를 따른다.

### 4.3 집합체의 조회·획득·이벤트 — `HexWorld` (수정)

[`HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs) 파일 맨 위에 `using System;`을 추가하고, 아래 선언을 추가한다. 기존 선언은 바뀌지 않는다. 획득은 조회를 호출하지 않으므로 두 메서드 사이에 호출 순서 제약은 없다.

```csharp
        public event Action<HexCoord> TileClaimed;

        public IReadOnlyCollection<HexCoord> GetExpandableTiles();
        public bool TryClaim(HexCoord coord);
```

**`TileClaimed`**는 타일을 획득한 직후 획득한 좌표로 한 번 발행된다(FR-016). 새 게임 생성에서는 발행하지 않는다.

**`GetExpandableTiles`**는 현재 지도를 넘겨 영토의 확장 가능 집합을 돌려준다(`Territory.GetExpandable`).

**`TryClaim`** 처리 순서:

1. 현재 지도 기준으로 좌표가 확장 가능한지 확인한다(`Territory.CanExpandTo`). 아니면 거짓을 돌려준다. 이 시점까지 아무 상태도 바꾸지 않았으므로 영토, 반지름, 이벤트가 그대로다(EC-001~003).
2. 좌표를 영토에 추가한다(`Territory.Add`).
3. 구독자가 있으면 획득한 좌표로 타일 획득 이벤트를 발행한다.
4. 참을 돌려준다.

VS-004는 3과 4 사이에 링 확장 판정을 넣는다. 이 VS에서는 미리 자리를 만들지 않는다.

[`HexWorldClaimTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexWorldClaimTests.cs) (신규)

```csharp
using System.Collections.Generic;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class HexWorldClaimTests
    {
        private const int Seed = 12345;

        [Test] public void GetExpandableTiles_AtStart_AreCapitalNeighbors();        // S-27
        [Test] public void GetExpandableTiles_AfterClaim_MatchExpectedSet();        // S-28
        [Test] public void TryClaim_CapitalNeighbor_AddsTileAndRaisesEventOnce();   // S-29
        [Test] public void TryClaim_OwnedTile_IsRejected();                         // S-30
        [Test] public void TryClaim_NonAdjacentTile_IsRejected();                   // S-31
        [Test] public void TryClaim_OutsideMap_IsRejected();                        // S-32

        private static void AssertRejected(HexWorld world, HexCoord target);
    }
}
```

`AssertRejected`는 S-30~S-32가 공유하는 단언 헬퍼다. 이벤트 수를 세는 구독을 건 뒤 획득을 시도하고, 반환값이 거짓인지, 소유 타일이 {(0,0)}인지, 반지름 4·타일 61개 그대로인지, 이벤트가 0회인지 확인한다. 세 테스트는 각자 대상 좌표를 넘긴다. 대상 좌표마다 새 게임을 만들어 넘기므로 구독은 집합체 하나에 한 번만 걸린다.

## 5. 검증 기준 및 테스트 시나리오

모든 시나리오는 EditMode 테스트로 작성한다. 확인 방법은 VS-001·002와 같다.
1. `unity-editor-mcp` 컴파일 결과로 콘솔 오류 0개를 확인한다.
2. `test_run`(EditMode, 네임스페이스 `Hexpanse.Tests.EditMode.Map`)을 실행한다.
3. 각 테스트가 Passed인지 판정한다.

"기본 기획 데이터"는 `TestMapConfigs.Default()`(시작 반지름 4)다. 시드는 모두 12345다. 획득 결과는 타일 등급과 무관하므로 시드 하나로 충분하다.

| ID | 관련 | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- | --- |
| S-25 | FR-011, EC-003 | 반지름 4 지도, 영토 = 수도 + (1,0)~(4,0) (`CreateLineToEdge`) | 영토의 확장 가능 집합 조회 | 11개. (5,0), (5,-1), (4,1)은 없다. (4,-1), (3,1)은 있다. 모든 결과의 중심 거리 ≤ 4, 결과에 소유 좌표 없음 |
| S-26 | FR-011, EC-001~003 | S-25와 같은 영토·지도 | 좌표별 확장 가능 판정 | (5,0) 거짓(지도 밖), (4,0) 거짓(소유), (0,-3) 거짓(비인접), (4,-1) 참 |
| S-27 | AC-011 | 새 게임 | 확장 가능 타일 조회 | 수도 이웃 6개와 집합으로 같다 |
| S-28 | AC-011 | 새 게임에서 (1,0) 획득 | 확장 가능 타일 조회 | {(1,-1), (0,-1), (-1,0), (-1,1), (0,1), (2,0), (2,-1), (1,1)} 8개와 집합으로 같다 |
| S-29 | AC-012, FR-012, FR-016 | 새 게임, 이벤트 구독(인자 기록, 핸들러 안에서 그 좌표의 소유 여부 기록) | (1,0) 획득 | 반환 참. 소유 = {(0,0), (1,0)}. 이벤트 1회, 인자 (1,0). 핸들러 안 소유 여부 참. 반지름 4 |
| S-30 | AC-013, EC-001 | 새 게임 | (0,0) 획득 (`AssertRejected`) | 반환 거짓, 소유 {(0,0)}, 반지름 4, 타일 61개, 이벤트 0회 |
| S-31 | AC-013, EC-002 | 새 게임 | (2,0) 획득 (지도 안, 수도와 거리 2) | S-30과 같다 |
| S-32 | AC-013, EC-003 | 좌표마다 새 게임 | (5,0), (100,100) 각각 획득 | 둘 다 S-30과 같다 |
| S-33 | 회귀 | VS-001·002 테스트 전체(`HexCoordTests`, `MapConfigTests`, `TileGeneratorTests`, `TileHashGoldenTests`, `HexWorldTests`, `TileGeneratorGuaranteeTests`) | 테스트 코드 수정 없이 실행 | 모두 Passed |

S-25·S-26은 `TerritoryTests`에, S-27~S-32는 `HexWorldClaimTests`에 둔다. S-33은 같은 `test_run` 결과에서 확인한다.

S-25의 기대 개수: 일직선 5타일의 비소유 이웃은 2 × 5 + 4 = 14개다. 그중 (4,0)의 이웃 (5,0), (5,-1), (4,1) 3개가 중심 거리 5라 빠지므로 11개다. S-32의 (5,0)은 VS-004 이후에도 새 게임에서는 지도 밖이고, 수도와 맞닿지 않아 거부된다. 그래서 링 확장이 들어와도 이 테스트는 그대로 통과한다.

**자체 검증 범위 밖:** 없음.
