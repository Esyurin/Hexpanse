# HexMap Design — VS-001. 시드로 새 게임 지도 만들기

Level 2

공통 구조, 상태 소유권, 기존 코드 분석은 [HexMapDesign.md](HexMapDesign.md)를 따른다.

## 1. 기능 개요 및 요구사항

**목적:** 시드와 기획 데이터로 새 게임을 만들면, 수도 1타일을 가진 반지름 R 지도가 결정론적으로 생성되고 타일을 조회할 수 있다.

**범위 (Tasks VS-001):**
- Spec: FR-001~008, FR-010, FR-018 / EC-003(조회), EC-004, EC-010, EC-011, EC-013 / NFR-001~005
- 완료 조건: AC-001~007, AC-009, AC-010, AC-018~021, AC-024

**시작 조건:** 호출자가 시드(int32)와 검증된 기획 데이터로 새 게임 생성을 요청한다. 이 VS에서는 EditMode 테스트가 호출한다.
**종료 조건:** 반지름 = 시작 반지름인 지도와 수도만 소유한 영토가 만들어지고, 지도 안의 모든 좌표에 대해 등급·소유·수도 여부를 조회할 수 있다.

**정상 동작:**
- 링 0(수도)은 빈 땅이다.
- 링 k≥1의 각 타일은 시드·좌표 해시 값 하나를 그 링에 적용되는 규칙의 누적 확률(등급 오름차순)과 비교해 등급을 정한다.

**주요 제약:**
- UnityEngine을 쓰지 않는다.
- 기획 수치를 코드에 두지 않는다.
- 해시 상수, 6방향 순서, 링 순회 순서, 규칙 정렬 순서는 고정한다(ADR-001).

**제외 범위 (후속 VS):**
- 최소 보장 적용(VS-002). 규칙의 보장 개수는 이 VS에서 보관하고 검증까지만 한다.
- 확장 가능 타일과 획득(VS-003)
- 링 추가와 이벤트(VS-004)
- 복원(VS-005)

**승인된 결정:** 타일 종류는 `ResourceTier` 하나로 표현하고, `None`을 빈 땅으로 쓴다.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실은 개요 문서 2장과 같다. Domain과 테스트 폴더에 코드가 없으므로, 이 VS의 파일은 모두 신규다. asmdef, 씬, 프리팹, 설정은 바꾸지 않는다.

생성 파일 (코드, `Hexpanse.Domain.Map`):
- [`HexCoord.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexCoord.cs)
- [`ResourceTier.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/ResourceTier.cs)
- [`ResourceSpawnRule.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/ResourceSpawnRule.cs)
- [`MapConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/MapConfig.cs)
- [`HexTile.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexTile.cs)
- [`TileHash.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TileHash.cs)
- [`TileGenerator.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TileGenerator.cs)
- [`HexMap.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexMap.cs)
- [`Territory.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/Territory.cs)
- [`HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs)

생성 파일 (테스트, `Hexpanse.Tests.EditMode.Map`):
- [`HexCoordTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexCoordTests.cs)
- [`TestMapConfigs.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/TestMapConfigs.cs)
- [`MapConfigTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/MapConfigTests.cs)
- [`TileGeneratorTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/TileGeneratorTests.cs)
- [`TileHashGoldenTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/TileHashGoldenTests.cs)
- [`HexWorldTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexWorldTests.cs)

모든 `.cs` 파일은 블록 네임스페이스를 쓴다(`.editorconfig`). Unity가 `.meta`를 자동 생성하므로 파일을 만든 뒤 에디터에서 에셋을 갱신(컴파일)한다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant Caller as 호출자(테스트)
    participant Config as MapConfig
    participant World as HexWorld
    participant Map as HexMap
    participant Gen as TileGenerator
    participant Hash as TileHash
    Caller->>Config: 규칙 목록·시작 반지름으로 생성 (검증)
    Caller->>World: CreateNew(seed, config)
    World->>Map: 생성(seed, config)
    loop 링 0 ~ R
        Map->>Gen: GenerateRing(seed, config, k)
        Gen->>Config: GetRulesForRing(k)
        loop 링 k의 각 좌표 (고정 순회 순서)
            Gen->>Hash: Hash → ToUnit
        end
        Gen-->>Map: 링 k 타일 목록
    end
    World->>World: 영토 = {수도}
    Caller->>World: 조회(TryGetTile, IsOwned, IsCapital, ...)
```

흐름 구간과 구현 단계의 대응:

1. **좌표 기반** → 4.1. 모든 구간이 쓰는 값 타입이다.
2. **기획 데이터 구성·검증** → 4.2. 호출자가 규칙과 시작 반지름으로 `MapConfig`를 만든다. 잘못된 값은 여기서만 거부한다.
3. **링 타일 생성** → 4.3. 링 번호 하나에 대해 그 링 좌표 전부의 등급을 정한다. 상태가 없다.
4. **지도 구성** → 4.4. 링 0부터 R까지 생성 결과를 좌표→등급 사전에 담는다.
5. **새 게임 생성(영토 초기화 포함)** → 4.5. 지도와 수도만 가진 영토를 묶어 집합체를 만든다.
6. **조회** → 4.6. 지도 밖 좌표는 예외 없이 "없음"으로 응답한다.

상태 소유권은 개요 문서 3장과 같다. 검증은 신뢰할 수 없는 외부 데이터가 들어오는 경계(규칙·기획 데이터 생성자)에서만 한다. 내부 협력자(생성기, 지도)는 검증된 기획 데이터를 받는다고 전제하고 같은 검사를 반복하지 않는다(6.4 원칙).

## 4. 단계별 구현 가이드

### 4.1 좌표 기반 — `HexCoord`

[`HexCoord.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexCoord.cs) (신규)

```csharp
using System;
using System.Collections.Generic;

namespace Hexpanse.Domain.Map
{
    public readonly struct HexCoord : IEquatable<HexCoord>
    {
        public const int DirectionCount = 6;

        public static readonly HexCoord Zero = new HexCoord(0, 0);

        // 고정 순서 (ADR-001): 0:(+1,0) 1:(+1,-1) 2:(0,-1) 3:(-1,0) 4:(-1,+1) 5:(0,+1)
        private static readonly HexCoord[] s_directions =
        {
            new HexCoord(1, 0), new HexCoord(1, -1), new HexCoord(0, -1),
            new HexCoord(-1, 0), new HexCoord(-1, 1), new HexCoord(0, 1),
        };

        public HexCoord(int q, int r);

        public int Q { get; }
        public int R { get; }
        public int S => -Q - R;

        public static HexCoord Direction(int direction);
        public static HexCoord operator +(HexCoord a, HexCoord b);
        public static HexCoord operator *(HexCoord a, int scale);
        public static bool operator ==(HexCoord a, HexCoord b);
        public static bool operator !=(HexCoord a, HexCoord b);

        public HexCoord Neighbor(int direction);
        public IReadOnlyList<HexCoord> Neighbors();
        public int DistanceTo(HexCoord other);

        public static IReadOnlyList<HexCoord> Ring(HexCoord center, int radius);
        public static IReadOnlyList<HexCoord> Range(HexCoord center, int radius);

        public bool Equals(HexCoord other);
        public override bool Equals(object obj);
        public override int GetHashCode();
        public override string ToString();
    }
}
```

생성자는 두 축 값을 저장한다. 세 번째 축은 저장하지 않고 앞의 두 값의 합을 음수로 바꿔 계산한다. 이렇게 해서 cube 좌표의 합이 항상 0이 되게 한다(FR-001).

`Direction`은 방향 번호(0~5)에 해당하는 단위 좌표를 고정 순서 표에서 돌려준다. 범위 밖 번호는 호출 계약 위반으로 보고, 배열 접근 예외가 그대로 드러나게 둔다. 덧셈 연산자는 축별 합, 곱셈 연산자는 축별 배수를 만든다. 같음 비교는 두 축 값이 모두 같은지로 판정하고, 같음 연산자와 `Equals` 두 개가 같은 기준을 쓴다. `GetHashCode`는 두 축 값을 오버플로를 허용하는 곱셈·XOR로 섞는다. 이 값은 사전 키 전용이라 ADR-001 해시와 무관하고, 저장 호환 대상도 아니다. `ToString`은 `(q, r)` 형식이다.

`Neighbor`는 자기 좌표에 그 방향의 단위 좌표를 더한다(`Direction`). `Neighbors`는 0번부터 5번 방향까지 순서대로 이웃을 구해(`Neighbor`) 새 배열로 돌려준다(FR-002).

`DistanceTo`는 두 좌표의 세 축 차이 절댓값 중 가장 큰 값을 돌려준다(FR-003).

`Ring` 처리 순서 (순회 순서는 고정 대상이다):
1. 반지름이 0이면 중심 하나만 담은 목록을 돌려준다.
2. 4번 방향 단위 좌표에 반지름을 곱해 중심에 더한 위치에서 시작한다(`Direction`).
3. 방향 0부터 5까지 차례로, 각 방향마다 반지름만큼 반복한다. 반복할 때마다 현재 위치를 목록에 넣고, 그 방향의 이웃으로 이동한다(`Neighbor`).
4. 6 × 반지름 개의 목록을 돌려준다(FR-004).

`Range`는 중심 기준 q 오프셋을 −반지름부터 +반지름까지 돈다. 각 q 오프셋마다 r 오프셋은 max(−반지름, −q오프셋−반지름)부터 min(반지름, −q오프셋+반지름)까지 돈다. 이렇게 모은 좌표 목록을 돌려준다. 개수는 3r(r+1)+1이다(FR-005). 지도 생성은 링 단위라 `Range`를 쓰지 않는다. 이 메서드는 FR-005 제공과 테스트 기대값 계산용이다.

**이 단계 테스트:** [`HexCoordTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexCoordTests.cs). 5장 S-01~S-05.

### 4.2 기획 데이터 구성·검증 — `ResourceTier`, `ResourceSpawnRule`, `MapConfig`

[`ResourceTier.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/ResourceTier.cs) (신규)

```csharp
namespace Hexpanse.Domain.Map
{
    public enum ResourceTier
    {
        None = 0,   // 빈 땅
        Tier1 = 1,  // 나무
        Tier2 = 2,  // 돌
        Tier3 = 3,  // 금
    }
}
```

값은 서버 `resource_spawns.tier` 정수와 같다. Network 계층이 정수를 그대로 변환해 쓴다.

[`ResourceSpawnRule.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/ResourceSpawnRule.cs) (신규)

```csharp
using System;

namespace Hexpanse.Domain.Map
{
    public sealed class ResourceSpawnRule
    {
        public ResourceSpawnRule(int minRing, int? maxRing, ResourceTier tier, double chance, int guaranteed);

        public int MinRing { get; }
        public int? MaxRing { get; }      // null = 무한
        public ResourceTier Tier { get; }
        public double Chance { get; }
        public int Guaranteed { get; }    // 링마다 최소 보장 개수. 적용은 VS-002

        public bool AppliesTo(int ring);
    }
}
```

`AppliesTo`는 링 번호가 최소 링 이상이고, 최대 링이 없거나 최대 링 이하이면 참이다.

생성자 처리 순서 (서버에서 온 값이 처음 들어오는 경계라 여기서 검증한다, EC-011):
1. 최소 링이 1보다 작으면 인자 예외를 던진다. 수도(링 0)에는 규칙을 둘 수 없다.
2. 최대 링이 있고 최소 링보다 작으면 인자 예외를 던진다.
3. 등급이 빈 땅이거나 열거형에 정의되지 않은 값이면 인자 예외를 던진다.
4. 확률이 0 이상 1 이하가 아니면 인자 예외를 던진다. 비교식이 거짓이 되므로 NaN도 여기서 걸린다.
5. 보장 개수가 음수이면 인자 예외를 던진다. 보장 개수가 링 타일 수를 넘는지는 규칙 사이의 합과 함께 `MapConfig`에서 한 번만 검사한다(EC-013).
6. 값을 저장한다.

이 기능의 모든 검증 실패는 `ArgumentException` 한 종류로 던진다. 파생 타입(`ArgumentOutOfRangeException` 등)은 쓰지 않는다. 테스트가 정확한 타입으로 단언하기 때문이다. 예외 메시지에는 어느 항목이 왜 잘못됐는지 적는다. 부팅 흐름(Network 작업)이 이 메시지를 로그로 남긴다.

[`MapConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/MapConfig.cs) (신규)

```csharp
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hexpanse.Domain.Map
{
    public sealed class MapConfig
    {
        private const double ChanceSumTolerance = 1e-9;

        private readonly ResourceSpawnRule[] _rules;   // 등급 오름차순, 같은 등급은 입력 순서 유지

        public MapConfig(int startRadius, IEnumerable<ResourceSpawnRule> rules);

        public int StartRadius { get; }
        public IReadOnlyList<ResourceSpawnRule> Rules => _rules;

        public IReadOnlyList<ResourceSpawnRule> GetRulesForRing(int ring);

        private static void ValidateRingBoundaries(IReadOnlyList<ResourceSpawnRule> rules);
    }
}
```

`ValidateRingBoundaries`는 여러 규칙이 겹칠 때만 드러나는 제약을 검사한다(EC-011, EC-013). 링별 적용 규칙 집합은 규칙의 경계에서만 바뀌므로, 경계 링만 검사하면 모든 링을 검사한 것과 같다.
1. 각 규칙의 최소 링과, 최대 링이 있으면 최대 링 + 1을 경계 링 목록으로 모은다.
2. 경계 링마다 그 링에 적용되는 규칙을 찾아(`ResourceSpawnRule.AppliesTo`) 확률 합과 보장 개수 합을 구한다.
3. 확률 합이 1에 부동소수 허용치를 더한 값보다 크면 `ArgumentException`을 던진다. 0.7 + 0.2 + 0.1처럼 합이 정확히 1인 값을 오차 때문에 거부하지 않으려고 허용치를 둔다.
4. 보장 개수 합이 그 링의 타일 수(6 × 링)보다 크면 `ArgumentException`을 던진다. 규칙 하나의 보장 개수가 너무 큰 경우도 여기서 걸린다. 각 규칙의 최소 링이 경계에 들어가기 때문이다. 링 타일 수는 링이 커질수록 늘어나므로, 각 구간의 시작 경계가 가장 엄격한 지점이다.

생성자 처리 순서:
1. 시작 반지름이 1보다 작으면 `ArgumentException`을 던진다.
2. 받은 규칙을 등급 오름차순으로 안정 정렬해 배열로 만든다. LINQ의 정렬은 안정 정렬이다. 이 순서가 누적 확률 판정 순서이므로 고정 대상이다(ADR-001).
3. 겹치는 규칙의 제약을 검사한다(`ValidateRingBoundaries`).
4. 시작 반지름과 정렬된 규칙을 저장한다.

규칙이 하나도 없어도 거부하지 않는다. 모든 링이 빈 땅이 된다(EC-010).

`GetRulesForRing`은 정렬된 규칙 중 그 링에 적용되는 규칙만(`ResourceSpawnRule.AppliesTo`) 순서를 유지한 새 목록으로 돌려준다. 생성기가 링마다 한 번 호출한다. 수백 타일 규모라 할당은 문제가 되지 않는다.

[`TestMapConfigs.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/TestMapConfigs.cs) (신규, 테스트 전용)

```csharp
using Hexpanse.Domain.Map;

namespace Hexpanse.Tests.EditMode.Map
{
    internal static class TestMapConfigs
    {
        public const int DefaultStartRadius = 4;

        public static ResourceSpawnRule[] DefaultRules();
        public static MapConfig Default();
        public static MapConfig WithStartRadius(int startRadius);
    }
}
```

`DefaultRules`는 경제·성장 밸런스 설계서의 링별 표를 규칙 7개로 옮긴 새 배열을 돌려준다. 호출마다 새 배열이라 테스트끼리 영향을 주지 않는다.
- 링 1: 나무 15%, 보장 1
- 링 2: 나무 15%
- 링 3: 나무 15%, 돌 10%
- 링 4 이상: 나무 14%, 돌 10%, 금 5%

`WithStartRadius`는 받은 시작 반지름과 기본 규칙 목록(`DefaultRules`)으로 기획 데이터를 만든다. `Default`는 기본 시작 반지름 상수로 같은 일을 맡긴다(`WithStartRadius`). 규칙 표는 `DefaultRules` 한 곳에만 둔다. 이 VS에서는 보장 1이 저장만 되고 적용되지 않는다.

**이 단계 테스트:** [`MapConfigTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/MapConfigTests.cs). 5장 S-06~S-07a.

### 4.3 링 타일 생성 — `HexTile`, `TileHash`, `TileGenerator`

[`HexTile.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexTile.cs) (신규)

```csharp
namespace Hexpanse.Domain.Map
{
    public readonly struct HexTile
    {
        public HexTile(HexCoord coord, ResourceTier tier);

        public HexCoord Coord { get; }
        public ResourceTier Tier { get; }
    }
}
```

[`TileHash.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TileHash.cs) (신규)

```csharp
namespace Hexpanse.Domain.Map
{
    // ADR-001. 아래 상수와 처리 순서는 저장 호환을 위해 바꾸지 않는다.
    public static class TileHash
    {
        public const uint TileTypeSalt = 1u;

        private const ulong GoldenGamma = 0x9E3779B97F4A7C15UL;
        private const ulong MixMultiplier1 = 0xBF58476D1CE4E5B9UL;
        private const ulong MixMultiplier2 = 0x94D049BB133111EBUL;
        private const double UnitScale = 1.0 / (1UL << 53);

        public static ulong Hash(int seed, int x, int y, uint salt);
        public static double ToUnit(ulong hash);

        private static ulong Mix(ulong value);
    }
}
```

모든 연산은 `unchecked` 문맥의 부호 없는 64비트 정수로 한다. 부동소수 연산은 마지막 변환 한 번뿐이다.

`Mix`는 SplitMix64의 한 스텝(상태 증가 + finalizer)이다. 입력에 황금비 상수를 먼저 더하므로, 입력 0이 0으로 고정되지 않는다. 이어서 "30비트 오른쪽 시프트와 XOR → 첫 번째 곱셈 상수 곱", "27비트 시프트와 XOR → 두 번째 곱셈 상수 곱"을 차례로 적용한다. 마지막으로 31비트 시프트와 XOR한 값을 돌려준다.

`Hash` 처리 순서:
1. 시드를 부호 없는 32비트로 바꿔 하위 32비트에, salt를 상위 32비트에 놓은 값을 섞는다(`Mix`).
2. 첫 번째 정수 입력을 부호 없는 32비트로 바꿔 XOR한 뒤 다시 섞는다(`Mix`).
3. 두 번째 정수 입력도 같은 방식으로 XOR한 뒤 섞는다(`Mix`). 그 결과를 돌려준다.

ADR-001은 "64비트 키 하나로 섞은 뒤 믹싱"이라고 적었다. 하지만 시드, salt, 두 입력(32비트 넷)은 64비트 하나에 손실 없이 담을 수 없다. 그래서 하나씩 순서대로 섞어 넣는 방식으로 구체화했다. 입력 순서가 결과에 반영되므로 (q, r)과 (r, q)처럼 자리만 바뀐 입력도 거의 항상 다른 값이 나온다(확률적 성질이며 보장은 아니다). 타일 판정에서는 두 정수 입력이 좌표의 q, r이다. VS-002의 최소 보장 선택은 같은 함수를 다른 salt로 쓴다.

`ToUnit`은 해시의 상위 53비트(11비트 오른쪽 시프트)에 2^-53을 곱해 [0, 1) 값을 만든다. 53비트 정수는 double로 정확히 표현되고, 2의 거듭제곱 곱셈은 오차가 없다. 그래서 플랫폼마다 결과가 같다.

[`TileGenerator.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/TileGenerator.cs) (신규)

```csharp
using System.Collections.Generic;

namespace Hexpanse.Domain.Map
{
    public static class TileGenerator
    {
        public static IReadOnlyList<HexTile> GenerateRing(int seed, MapConfig config, int ring);

        private static ResourceTier Classify(double roll, IReadOnlyList<ResourceSpawnRule> rules);
    }
}
```

`Classify`는 규칙을 받은 순서(등급 오름차순)대로 확률을 누적한다. 판정 값이 누적값보다 작아지는 첫 규칙의 등급을 돌려준다. 끝까지 해당 규칙이 없으면 빈 땅을 돌려준다. 규칙 목록이 비어 있으면 바로 빈 땅이다(EC-010).

`GenerateRing` 처리 순서:
1. 링이 0이면 수도(`HexCoord.Zero`)에 빈 땅을 담은 목록 하나를 돌려준다(FR-008). 수도에는 규칙이 적용되지 않는다(4.2의 최소 링 ≥ 1 검증).
2. 이 링에 적용되는 규칙을 등급 오름차순으로 받는다(`MapConfig.GetRulesForRing`).
3. 수도(`HexCoord.Zero`)를 중심으로 이 링의 좌표를 고정 순회 순서로 받는다(`HexCoord.Ring`).
4. 좌표마다 시드, q, r, 타일 판정 salt로 해시를 구하고(`TileHash.Hash`), [0, 1) 값으로 바꾼다(`TileHash.ToUnit`). 이 값으로 등급을 정해(`Classify`) 좌표와 함께 결과 목록에 넣는다.
5. 순회 순서대로 담긴 목록을 돌려준다.

판정은 그 링의 좌표만 보므로, 다른 링이 생겨도 이 링의 결과는 바뀌지 않는다. 이것이 FR-014의 구조적 근거다.

**이 단계 테스트:** [`TileGeneratorTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/TileGeneratorTests.cs), [`TileHashGoldenTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/TileHashGoldenTests.cs). 5장 S-08~S-12b.

### 4.4 지도 구성 — `HexMap`

[`HexMap.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexMap.cs) (신규)

```csharp
using System.Collections.Generic;

namespace Hexpanse.Domain.Map
{
    public sealed class HexMap
    {
        private readonly Dictionary<HexCoord, ResourceTier> _tiles;

        public HexMap(int seed, MapConfig config);

        public int Radius { get; }
        public int TileCount => _tiles.Count;

        public bool TryGetTile(HexCoord coord, out ResourceTier tier);
    }
}
```

생성자 처리 순서:
1. 기획 데이터의 시작 반지름을 지도 반지름으로 저장한다. 시작 반지름은 기획 데이터 생성 때 이미 검증됐으므로(≥ 1) 다시 검사하지 않는다. 저장된 반지름으로 지도를 만드는 경로는 복원 VS(VS-005)에서 추가한다.
2. 사전을 3r(r+1)+1 용량으로 만든다.
3. 링 0부터 반지름까지 차례로 그 링의 타일을 생성하고(`TileGenerator.GenerateRing`), 각 타일의 좌표와 등급을 사전에 넣는다.

`TryGetTile`은 사전 조회 결과를 그대로 돌려준다. 지도 밖 좌표는 사전에 없으므로 거짓과 빈 땅을 돌려준다(EC-003). 반지름 밖 판정을 따로 하지 않는다. 사전에 지도 안 좌표만 들어 있다는 불변 조건을 이 클래스가 지킨다.

### 4.5 새 게임 생성 — `Territory`, `HexWorld`

[`Territory.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/Territory.cs) (신규)

```csharp
using System.Collections.Generic;

namespace Hexpanse.Domain.Map
{
    public sealed class Territory
    {
        private readonly HashSet<HexCoord> _owned;

        public Territory(HexCoord capital);

        public IReadOnlyCollection<HexCoord> Owned => _owned;

        public bool IsOwned(HexCoord coord);
    }
}
```

생성자는 받은 수도 좌표 하나만 담은 집합을 만든다. `IsOwned`는 집합에 들어 있는지 돌려준다.

[`HexWorld.cs`](../../../Assets/_Project/01_Scripts/Domain/Map/HexWorld.cs) (신규, 이 단계에서는 생성까지만 작성)

```csharp
namespace Hexpanse.Domain.Map
{
    public sealed class HexWorld
    {
        private readonly HexMap _map;
        private readonly Territory _territory;

        private HexWorld(int seed, HexMap map, Territory territory);

        public int Seed { get; }

        public static HexWorld CreateNew(int seed, MapConfig config);
    }
}
```

private 생성자는 시드, 지도, 영토를 저장한다. 외부는 팩토리로만 만든다. VS-005에서 복원 팩토리가 같은 생성자를 쓴다.

`CreateNew` 처리 순서 (FR-010):
1. 시드와 기획 데이터로 시작 반지름 크기의 지도를 만든다(`HexMap` 생성자).
2. 수도(`HexCoord.Zero`)만 소유한 영토를 만든다(`Territory` 생성자).
3. 둘과 시드로 집합체를 만들어 돌려준다(`HexWorld` 생성자).

시드는 int32 전 범위를 받는다(EC-004). 기획 데이터는 이미 검증된 객체라 다시 검사하지 않는다. 생성 중에는 이벤트가 없다(ADR-003). 이 VS에는 이벤트 선언 자체가 없다.

### 4.6 조회 — `HexWorld` (수정)

4.5의 `HexWorld`에 아래 멤버를 추가한다.

```csharp
using System.Collections.Generic;   // 파일 상단에 추가

        public int Radius => _map.Radius;
        public int TileCount => _map.TileCount;
        public IReadOnlyCollection<HexCoord> OwnedTiles => _territory.Owned;

        public bool TryGetTile(HexCoord coord, out ResourceTier tier);
        public bool IsOwned(HexCoord coord);
        public bool IsCapital(HexCoord coord);
```

세 프로퍼티는 지도와 영토의 값을 그대로 전달하는 계산 프로퍼티다. `TryGetTile`은 지도 조회 결과를 그대로 돌려준다(`HexMap.TryGetTile`). 지도 밖이면 거짓이다(EC-003). `IsOwned`는 영토에 소유 여부를 묻는다(`Territory.IsOwned`). `IsCapital`은 좌표가 수도(`HexCoord.Zero`)와 같은지 돌려준다(FR-018). 지도 밖 좌표에 대한 소유·수도 조회도 예외 없이 거짓을 돌려준다.

**이 단계 테스트:** [`HexWorldTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexWorldTests.cs). 5장 S-13~S-16.

## 5. 검증 기준 및 테스트 시나리오

모든 시나리오는 EditMode 테스트로 작성한다. 확인 방법은 공통이다.
1. `unity-editor-mcp`의 컴파일 결과로 콘솔 오류 0개를 확인한다.
2. `test_run`(EditMode, 네임스페이스 `Hexpanse.Tests.EditMode.Map`)으로 테스트를 실행한다.
3. 각 테스트가 Passed인지 판정한다.

"기본 기획 데이터"는 `TestMapConfigs.Default()`다.

| ID | 관련 | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- | --- |
| S-01 | AC-001 | 좌표 (0,0), (3,-1), (-2,5), (-7,-4) | cube 변환, axial 값으로 다시 생성 | q + r + s = 0, 다시 만든 좌표가 원래 좌표와 같다 |
| S-02 | AC-002 | 좌표 (0,0), (2,-3) | 이웃 목록 | 서로 다른 6개, 모두 거리 1, 방향 0번 이웃 = (q+1, r) |
| S-03 | AC-003 | (0,0)–(2,-1), (0,0)–(3,-3), (1,2)–(-2,0), 같은 좌표 | 거리 | 2, 3, 5, 0이고 a→b와 b→a가 같다 |
| S-04 | AC-004 | 중심 (0,0), (1,-2), 반지름 0~6 | 링 | 반지름 0은 1개, k≥1은 6k개, 모두 중심 거리 k, 중복 없음. 반지름 1의 첫 원소는 중심 (0,0)이면 (-1,1), 중심 (1,-2)이면 (0,-1) |
| S-05 | AC-005 | 중심 (0,0), 반지름 0~6 | 범위 | 개수 1, 7, 19, 37, 61, 91, 127, 모두 중심 거리 ≤ r |
| S-06 | AC-018, EC-011, EC-013 | 아래 각 입력 | 규칙 또는 기획 데이터 생성 | 모두 정확히 `ArgumentException` (`Assert.Throws<ArgumentException>`). 규칙 생성에서: 최소 링 0, 최대 링 < 최소 링, 등급 None, 등급 (ResourceTier)9, 확률 -0.1, 1.1, NaN, 보장 -1. 기획 데이터 생성에서: 링 1 보장 7인 규칙 하나, 링 1에 확률 0.6 + 0.5 두 규칙, 링 1에 보장 4 + 4 두 규칙, 무한 구간(링 4~)과 링 5~5 구간이 겹쳐 링 5 확률 합 1.2, 시작 반지름 0 |
| S-07 | AC-018 | 링 1에 확률 0.7, 0.2, 0.1 세 규칙 / 규칙 0개 / 기본 기획 데이터 | 기획 데이터 생성 | 예외 없음 |
| S-07a | ADR-001 정렬 고정 | 규칙을 Tier3(링 1~, 0.05), Tier1(링 1~, 0.1, 표식 A), Tier2(링 1~, 0.1), Tier1(링 1~, 0.2, 표식 B) 순서로 입력 | 링 1 적용 규칙 조회 | 순서가 Tier1(A), Tier1(B), Tier2, Tier3. 같은 등급은 입력 순서를 유지하고, 확률로 A·B를 구분한다 |
| S-08 | AC-006, NFR-001 | 기본 기획 데이터, 시드 12345 | 링 0~6을 두 번 생성 | 두 결과의 좌표 순서와 등급이 모두 같다 |
| S-09 | AC-006 | 기본 기획 데이터, 시드 0과 1~10 | 링 1~6 생성 후 비교 | 시드 1~10 중 적어도 하나는 시드 0과 등급이 다른 좌표가 있다 |
| S-10 | AC-009, AC-007 | 기본 기획 데이터, 시드 0~299 | 링 0~6 생성 | 링 0은 항상 None. 링 1~2에는 None/Tier1만, 링 3에는 Tier3 없음. 시드 300개 전체에서 링 4 이상에 Tier3이 1개 이상 나온다 |
| S-11 | AC-020, NFR-002 | 기본 기획 데이터, 시드 0~39 | 링 4~10 생성 (시드당 294타일, 총 11,760타일) | Tier1 비율 0.14±0.02, Tier2 0.10±0.02, Tier3 0.05±0.02 |
| S-12a | AC-024, NFR-005 | 해시 원시값: 시드 1, -42, 2147483647 × 입력 (0,0), (3,-1), (-5,2) × 타일 판정 salt | 해시와 [0,1) 변환 | 기록한 ulong 기준값과 double 기준값이 정확히 같다(허용 오차 없음) |
| S-12b | AC-024, NFR-005 | 전용 고정 규칙(테스트 파일 안에 둔다. 링 1~ Tier1 0.3, Tier2 0.2, Tier3 0.1, 보장 0), 시드 1, -42, 2147483647 | 시드마다 아래 좌표 10개의 등급 생성 | 기록한 등급 기준값과 같다 |
| S-13 | AC-010 | 기본 기획 데이터, 시드 12345 | 새 게임 | 반지름 4, 타일 61개, 소유 = {(0,0)} 1개, 시드 12345 |
| S-14 | EC-004 | 기본 기획 데이터 | 시드 0, -1, int.MinValue, int.MaxValue로 새 게임 | 모두 예외 없이 타일 61개 |
| S-15 | AC-019, EC-003, FR-018 | S-13의 새 게임 | (0,0), (1,0), (4,-4), (5,0), (100,100) 조회 | (0,0): 지도 안·None·소유·수도 / (1,0): 지도 안·비소유·비수도 / (4,-4): 지도 안 / (5,0)·(100,100): 지도 밖(거짓, None), 비소유, 비수도, 예외 없음. 지도 안 61개 좌표의 등급이 같은 시드로 직접 생성한 링 결과와 같다 |
| S-16 | AC-021, NFR-004 | 시작 반지름 5 + 링 1 이상 Tier2 100% 규칙 하나 | 새 게임 | 타일 91개, 수도 외 90개가 모두 Tier2. 시작 반지름 5 + 기본 규칙(`WithStartRadius`)으로는 타일 91개 |

시나리오와 테스트 파일 대응: S-01~S-05는 `HexCoordTests`, S-06~S-07a는 `MapConfigTests`, S-08~S-11은 `TileGeneratorTests`, S-12a~S-12b는 `TileHashGoldenTests`, S-13~S-16은 `HexWorldTests`다.

**기준값 테스트(S-12a, S-12b) 기록 절차:**
- 좌표 10개는 링 1~4에 걸친 (1,0), (0,-1), (-1,2), (2,-2), (0,3), (-3,1), (3,0), (-2,-2), (4,-1), (-1,-3)이다.
- S-12b는 `TestMapConfigs`가 아니라 테스트 파일 안의 전용 고정 규칙을 쓴다. 밸런스 수치를 바꿔도 이 테스트는 깨지지 않는다. 보장 0이라 VS-002의 보장 단계 영향도 받지 않는다.
- 기록 순서는 다음과 같다.
  1. 테스트를 먼저 기대값 없이 실행해 실제 값을 출력한다.
  2. S-12a의 원시값 중 최소 1개(시드 1, 입력 (0,0))는 4.3의 수식대로 문서 밖에서 따로 계산한 값(예: Python으로 SplitMix64 스텝을 재현)과 대조한다. 구현 실수가 그대로 고정되는 것을 막기 위해서다.
  3. 대조가 맞으면 출력값을 단언으로 고정한다.
- 고정한 뒤로는 기준값을 바꾸지 않는다. 바꿔야 한다면 ADR과 `save_version`을 함께 다룬다.

추가 확인:
- NFR-003: `Hexpanse.Domain.asmdef`를 바꾸지 않은 상태(`noEngineReferences: true`)에서 컴파일 오류가 없다. 콘솔 오류 0개로 확인한다.
- Domain 코드에 기획 수치가 없다. `Domain/Map/` 폴더에서 정규식 `\b\d+\.\d+|\d+e-?\d+`(소수·지수 표기)로 검색해 `TileHash.UnitScale`, `ChanceSumTolerance`만 나오는지 확인한다. 정수 기획값(시작 반지름 등)은 `MapConfig`와 `ResourceSpawnRule`을 만드는 호출이 Domain 코드에 없는지(`new ResourceSpawnRule(`, `new MapConfig(` 검색 결과가 테스트 폴더에만 있는지)로 확인한다.

**자체 검증 범위 밖:** Web(IL2CPP) 빌드에서도 같은 지도가 나오는지(NFR-001 비고). 1일차 Web 빌드 점검에서 S-12a~S-12b와 같은 기준값으로 확인한다.
