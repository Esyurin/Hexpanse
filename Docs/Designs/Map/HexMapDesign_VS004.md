# HexMap Design — VS-004. 가장자리 도달 시 링 확장

Level 2

공통 구조, 상태 소유권, 기존 코드 분석은 [HexMapDesign.md](HexMapDesign.md)를 따른다. 획득의 기존 처리는 [HexMapDesign_VS003.md](HexMapDesign_VS003.md)를 따른다.

## 1. 기능 개요 및 요구사항

**목적:** 영토가 지도 가장자리에 가까워지면 지도를 한 링 키워, 영토를 계속 넓혀도 확장할 곳이 사라지지 않게 한다. 뷰가 새 링을 그릴 수 있도록 "링 추가됨"을 알린다.

**범위 (Tasks VS-004):**
- Spec: FR-013, FR-014, FR-017 / AC-014, AC-015
- 구현 작업: T-018(지도 링 추가), T-019(획득 뒤 링 확장 판정), T-020(테스트)

**시작 조건:** 집합체가 확장 가능 타일 하나의 획득을 요청받는다. 이 VS에서는 EditMode 테스트가 호출한다.
**종료 조건:** 획득한 타일의 중심 거리가 획득 시점 반지름 − 1 이상이면, 반지름이 1 늘고 새 바깥 링 타일이 지도에 추가된 뒤 "링 추가됨"이 한 번 발행된 상태다. 그렇지 않으면 VS-003과 결과가 같다.

**정상 동작:**
- 처리 순서는 Spec 5.3을 따른다. 영토 추가 → "타일 획득됨" → 거리 판정과 링 추가 → "링 추가됨".
- 새 링 타일은 링 단위 생성기로 그 링만 만든다. 기존 링 0~R의 타일은 건드리지 않는다(FR-014).
- "링 추가됨"은 새 반지름과 새 링 좌표 목록(링 순회 순서, 6 × 새 반지름 개)을 전달한다(FR-017).
- 한 번 획득에 링은 최대 1개만 늘어난다. 획득은 소유 타일의 이웃에만 일어나므로 영토의 최대 중심 거리는 한 번에 1까지만 커진다. 그래서 판정은 한 번만 한다. 획득 직후에는 "영토의 최대 중심 거리 ≤ 반지름 − 2"가 성립한다(Spec 5.3).

**승인된 결정:**
- **링 생성 입력은 지도가 보관한다.** 지도는 생성자로 받은 시드와 기획 데이터를 그대로 가지고 있다가 링을 추가할 때 쓴다. 링 추가는 인자를 받지 않는다(Tasks T-018). 링 생성에 필요한 입력이 지도 한 곳에 모이고, 집합체는 기획 데이터를 따로 들고 있지 않는다.
- **"링 추가됨"은 `Action<int, IReadOnlyList<HexCoord>>`이다.** 첫 인자는 새 반지름, 둘째는 새 링 좌표 목록이다. "타일 획득됨"과 같은 방식이며 새 타입을 만들지 않는다.
- **처리 순서는 Spec 5.3 그대로다.** "타일 획득됨" 구독자가 예외를 던지면 그 획득에서는 링 확장이 일어나지 않는다. ADR-003이 감수한 구독자 예외 전파의 결과로 보고 따로 처리하지 않는다. 그런 경우에도 영토가 더 바깥 타일을 획득하면 그때의 판정으로 링이 늘어나므로 지도는 계속 커진다.

**주요 제약:** UnityEngine을 쓰지 않는다. 기획 수치를 코드에 두지 않는다. VS-001~003 테스트는 수정 없이 통과해야 한다.

**제외 범위:** 복원과 복원 시 반지름 보정(VS-005), 링 추가 비용·연출(뷰·경제 작업).

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (커밋 `e02711e` 기준):

- `HexMap`의 생성자는 시드와 기획 데이터를 받아 링 0~시작 반지름을 `TileGenerator.GenerateRing`으로 채우지만, 시드와 기획 데이터를 필드로 보관하지 않는다. `Radius`는 get 전용 자동 속성이다. `TileCount`, `Contains`, `TryGetTile`이 있다.
- `TileGenerator.GenerateRing(int seed, MapConfig config, int ring)`은 그 링의 `HexTile` 목록을 `HexCoord.Ring` 순회 순서로 돌려준다. 기획 데이터 중 링별 규칙만 쓰고 시작 반지름은 쓰지 않는다. 다른 링의 상태를 보지 않으므로 링을 나중에 생성해도 처음부터 생성한 것과 결과가 같다.
- `HexWorld`는 `using System;`이 이미 있고, `TileClaimed` 이벤트와 `TryClaim`(판정 → 영토 추가 → `TileClaimed` → true)을 가진다. 기획 데이터를 보관하지 않는다.
- `HexCoord`에 `DistanceTo`, `Ring`, `Range`, `Zero`가 있다.
- 기존 테스트 중 획득을 쓰는 것은 `HexWorldClaimTests`뿐이다. 획득하는 좌표는 수도 이웃 (1,0)이고 중심 거리 1 < 3이라 링이 늘지 않는다. 반지름 4를 단언하는 테스트도 그대로 통과한다. 거부 테스트는 상태를 바꾸지 않으므로 영향이 없다. `TerritoryTests`는 지도를 직접 만들고 링을 추가하지 않는다.
- 테스트 시나리오 번호는 VS-003의 S-33까지 쓰였다.

수정 파일 (코드):
- [`HexMap.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexMap.cs)
- [`HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs)

생성 파일 (테스트):
- [`HexWorldRingTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexWorldRingTests.cs)

`Territory`, `TileGenerator`, `TileHash`, `MapConfig`, `HexCoord`, `TestMapConfigs`, 기존 테스트, asmdef, 씬, 프리팹, 설정은 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant Caller as 호출자(테스트)
    participant World as HexWorld
    participant Terr as Territory
    participant Map as HexMap
    participant Gen as TileGenerator
    Caller->>World: TryClaim(coord)
    World->>Terr: CanExpandTo(coord, map)
    alt 확장 불가
        World-->>Caller: false (상태 불변, 이벤트 없음)
    else 확장 가능
        World->>Terr: Add(coord)
        World-->>Caller: 이벤트 TileClaimed(coord)
        opt 중심 거리 ≥ 반지름 − 1
            World->>Map: AddRing()
            Map->>Gen: GenerateRing(seed, config, 새 반지름)
            Map-->>World: 새 링 좌표 목록
            World-->>Caller: 이벤트 RingAdded(새 반지름, 좌표 목록)
        end
        World-->>Caller: true
    end
```

흐름 구간과 구현 단계의 대응:

1. **지도의 링 추가** → 4.1. 지도가 생성 입력을 보관하고, 그 입력으로 다음 링 하나를 만들어 덧붙인다.
2. **획득 뒤 링 확장 판정과 이벤트** → 4.2. 집합체의 획득이 "타일 획득됨" 발행 뒤 거리를 판정하고, 필요하면 링을 추가하고 "링 추가됨"을 발행한다.

**상태 소유권:** 반지름과 타일 사전은 계속 지도가 가진다. 지도는 시드와 기획 데이터 참조를 새로 보관한다. 둘 다 생성 후 바뀌지 않는다. 시드는 집합체도 가지고 있지만, 집합체 쪽은 외부 조회용이고 지도 쪽은 링 생성 입력이다. 둘 다 같은 생성 호출에서 같은 값으로 정해지므로 어긋나지 않는다. 기획 데이터는 생성 후 바뀌지 않으므로(공통 원칙) 참조만 보관한다.

**FR-014 보장 방식:** 링 추가는 사전에 새 키만 넣는다. 기존 키의 값을 바꾸는 경로가 없으므로 기존 타일은 구조적으로 불변이다. 새 링 타일은 링 단위 생성기가 그 링 좌표만 보고 정하므로, 같은 시드로 처음부터 큰 반지름 지도를 만든 결과와 같다. 테스트는 두 성질을 모두 확인한다(S-36).

**검증 위치:** 새 검증은 없다. 획득 대상의 유효성은 VS-003의 확장 가능 판정이 이미 걸러낸다. 링 추가는 집합체만 호출하고 전제 조건이 없다(어떤 반지름에서도 다음 링을 만들 수 있다). 거리 판정은 오류 처리가 아니라 정상 규칙이다.

**이벤트:** "링 추가됨"은 지도에 새 링을 넣고 반지름을 올린 직후 발행한다. 구독자가 이벤트 안에서 반지름이나 새 좌표의 타일을 조회하면 이미 바뀐 상태를 본다(ADR-003). 두 이벤트 모두 발행되는 획득에서 "타일 획득됨" 핸들러는 아직 반지름이 오르기 전의 지도를 본다. Spec 5.3 순서를 따른 결과다.

## 4. 단계별 구현 가이드

### 4.1 지도의 링 추가 — `HexMap` (수정)

[`HexMap.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexMap.cs)에 필드 두 개와 메서드 하나를 추가하고, `Radius`와 생성자를 수정한다. `TileCount`, `Contains`, `TryGetTile`은 바뀌지 않는다.

```csharp
        private readonly int _seed;           // 신규
        private readonly MapConfig _config;   // 신규

        public HexMap(int seed, MapConfig config);      // 수정: 생성 입력 보관
        public int Radius { get; private set; }         // 수정: get 전용 → private set
        public IReadOnlyList<HexCoord> AddRing();       // 신규
```

**생성자** 처리 순서 (기존 처리 앞에 1을 추가한다):

1. 받은 시드와 기획 데이터를 필드에 보관한다.
2. 반지름을 시작 반지름으로 정하고, 그 반지름의 타일 수만큼 용량을 잡아 타일 사전을 만든다.
3. 링 0부터 반지름까지 링마다 타일을 생성해 사전에 넣는다.

2와 3은 기존과 같다.

**`AddRing`** 처리 순서:

1. 반지름을 1 올린다.
2. 보관한 시드와 기획 데이터로 새 반지름의 링 타일을 생성한다.
3. 생성된 타일을 순서대로 사전에 추가하면서, 그 좌표를 같은 순서로 새 목록에 담는다. 기존 키와 겹치는 좌표는 없다(새 링의 좌표는 모두 중심 거리가 새 반지름이다).
4. 좌표 목록을 돌려준다. 목록 순서는 링 순회 순서이고, 길이는 6 × 새 반지름이다.

사전에 새 키를 추가하는 것 외에 기존 항목을 바꾸지 않는다. 사전 용량은 생성 시 값보다 커지면 자동으로 늘어나므로 따로 조정하지 않는다.

### 4.2 획득 뒤 링 확장 판정과 이벤트 — `HexWorld` (수정)

[`HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs)에 이벤트 하나를 추가하고 `TryClaim`을 수정한다. `using System;`은 이미 있다. 나머지 선언은 바뀌지 않는다. 호출 대상인 `HexMap.AddRing`은 4.1에서 구현했다.

```csharp
        // 링을 추가한 직후 새 반지름과 새 링 좌표(링 순회 순서)로 발행한다 (FR-017, ADR-003).
        public event Action<int, IReadOnlyList<HexCoord>> RingAdded;   // 신규

        public bool TryClaim(HexCoord coord);                          // 수정: 링 확장 판정 추가
```

**`RingAdded`**는 획득 때문에 링이 추가된 직후 한 번 발행된다. 새 게임 생성에서는 발행하지 않는다.

**`TryClaim`** 처리 순서 (VS-003의 3과 4 사이에 4~5를 넣는다):

1. 현재 지도 기준으로 좌표가 확장 가능한지 확인한다(`Territory.CanExpandTo`). 아니면 거짓을 돌려준다. 상태와 이벤트는 그대로다.
2. 좌표를 영토에 추가한다(`Territory.Add`).
3. 구독자가 있으면 획득한 좌표로 타일 획득 이벤트를 발행한다.
4. 획득한 좌표의 수도까지 거리가 현재 반지름 − 1보다 작으면 6으로 건너뛴다.
5. 지도에 바깥 링을 하나 추가하고 새 링 좌표 목록을 받는다(`HexMap.AddRing`). 구독자가 있으면 늘어난 반지름과 그 목록으로 링 추가 이벤트를 발행한다.
6. 참을 돌려준다.

4의 판정은 한 번만 한다. 반복하지 않는다. 1장의 불변식 때문에 한 번 획득에 링이 2개 필요한 경우는 없다. 수도는 항상 원점이다.

[`HexWorldRingTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexWorldRingTests.cs) (신규)

```csharp
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class HexWorldRingTests
    {
        private const int Seed = 12345;

        [Test] public void TryClaim_BelowEdgeThreshold_KeepsRadius();                 // S-34
        [Test] public void TryClaim_AtEdgeThreshold_AddsRingAfterClaimEvent();        // S-35
        [Test] public void RingExpansion_KeepsExistingTilesAndMatchesFreshMap();      // S-36
        [Test] public void TryClaim_AddsAtMostOneRingPerClaim();                      // S-37

        private static void ClaimLine(HexWorld world, int distance);
    }
}
```

`ClaimLine`은 (1,0)부터 (거리,0)까지 수도에서 한 방향으로 이어지는 좌표를 차례로 획득하고, 각 획득이 참인지 단언한다. S-34·S-35·S-36이 쓴다. S-35는 구독 전 사전 획득에만 쓰고, 검증 대상인 (3,0)은 직접 획득한다. S-37은 획득마다 상태를 기록해야 하므로 모두 직접 획득한다. 각 테스트의 입력과 단언은 5장 표를 따른다.

## 5. 검증 기준 및 테스트 시나리오

모든 시나리오는 EditMode 테스트로 작성한다. 확인 방법은 VS-001~003과 같다.
1. `unity-editor-mcp` 컴파일 결과로 콘솔 오류 0개를 확인한다.
2. `test_run`(EditMode, 네임스페이스 `Hexpanse.Tests.EditMode.Map`)을 실행한다.
3. 각 테스트가 Passed인지 판정한다.

"기본 기획 데이터"는 `TestMapConfigs.Default()`(시작 반지름 4)다. 시드는 모두 12345다. 링 확장은 거리로만 정해지고 타일 등급과 무관하므로 시드 하나로 충분하다. S-36의 타일 비교도 시드에 상관없이 성립하는 성질이다.

| ID | 관련 | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- | --- |
| S-34 | AC-014 | 새 게임, 링 추가 이벤트 구독(횟수 기록) | (1,0), (2,0) 획득 (`ClaimLine` 거리 2) | 반지름 4, 타일 61개, 링 추가 이벤트 0회 |
| S-35 | AC-014, FR-013, FR-017 | 새 게임에서 (1,0), (2,0) 획득 (`ClaimLine` 거리 2). 그 뒤 두 이벤트를 구독해 공용 기록 목록에 발생 순서를 남긴다. 타일 획득 핸들러는 받은 좌표와 핸들러 안의 집합체 반지름·타일 수도 기록한다. 링 추가 핸들러는 받은 반지름, 좌표 목록 사본, 핸들러 안의 집합체 반지름·타일 수, 첫 링 좌표의 타일 조회 성공 여부도 기록한다 | (3,0) 획득 | 반환 참. 기록 순서 = [획득 (3,0), 링 추가]. 각 1회. 타일 획득 핸들러 안 반지름 4, 타일 61개(링 추가 전). 받은 반지름 5. 좌표 목록이 `HexCoord.Ring(Zero, 5)`와 순서까지 같다(30개). 핸들러 안 반지름 5, 타일 91개, 조회 성공. 획득 뒤 반지름 5, 타일 91개, (5,0) 조회 성공 |
| S-36 | AC-015, FR-014 | 같은 시드로 새 게임 A(기본, 반지름 4), B(기본), C(`TestMapConfigs.WithStartRadius(6)`) | B에서 (1,0)~(4,0) 획득 (`ClaimLine` 거리 4) | B 반지름 6, 타일 127개. `Range(Zero, 4)`의 모든 좌표에서 A와 B의 타일 등급이 같다. `Range(Zero, 6)`의 모든 좌표에서 B와 C의 타일 등급이 같다 |
| S-37 | FR-013 (불변식) | 새 게임, 링 추가 이벤트 구독(받은 반지름과 좌표 수 기록) | (1,0), (2,0), (3,0), (4,0)을 차례로 획득하며 매번 반지름과 영토 최대 중심 거리를 기록 | 모두 참. 반지름 순서 [4, 4, 5, 6]. 링 추가 이벤트 2회, 반지름 [5, 6], 좌표 수 [30, 36]. 매 획득 뒤 영토 최대 중심 거리 ≤ 반지름 − 2 |
| S-38 | 회귀 | VS-001~003 테스트 전체(`HexCoordTests`, `MapConfigTests`, `TileGeneratorTests`, `TileHashGoldenTests`, `HexWorldTests`, `TileGeneratorGuaranteeTests`, `TerritoryTests`, `HexWorldClaimTests`) | 테스트 코드 수정 없이 실행 | 모두 Passed |

S-34~S-37은 `HexWorldRingTests`에 둔다. S-38은 같은 `test_run` 결과에서 확인한다.

S-37의 기대 반지름: (3,0)은 거리 3 ≥ 4 − 1이라 반지름 5가 된다. (4,0)은 거리 4 ≥ 5 − 1이라 반지름 6이 된다. (1,0), (2,0)은 거리 1, 2 < 3이라 그대로다. S-36의 C는 시작 반지름만 다르고 규칙은 같으므로, B가 링 확장으로 만든 링 5·6이 처음부터 생성한 링과 같은지 확인할 수 있다.

**자체 검증 범위 밖:** 없음.
