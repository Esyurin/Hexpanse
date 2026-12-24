# HexMapView Design — VS-001 고정 시드 지도를 화면에 그리기

Level 2

공유 구조와 기존 코드 분석은 개요 문서 `HexMapViewDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

Play를 누르면 고정 시드와 기본 기획 데이터로 새 게임 지도를 만들고, 반지름 4 지도의 61타일을 두께가 보이는 육각 기둥으로 사선 카메라 화면에 그린다. 바닥 색으로 기본/확장 가능/국가를, 표식으로 수도와 자원 등급을 구분한다.

- 요구사항: FR-001, FR-003, FR-004(새 게임), FR-005~FR-008, FR-013, FR-018, NFR-002(왕복 변환)
- 완료 조건: AC-001, AC-003, AC-004, AC-005
- 시작 조건: 씬 `SampleScene`에서 Play 시작
- 종료 조건: 첫 프레임에 지도와 카메라 배치가 끝난다. 이후 상태는 바뀌지 않는다(조작·클릭·이벤트 갱신은 VS-002~004).
- 제외: 카메라 조작, 픽킹·클릭, `TileClaimed`·`RingAdded` 구독, 복원 시작.

## 2. 기존 코드 분석 및 변경 범위

기존 코드 사실은 개요 문서 2장을 따른다. 이 VS에서 생성·수정하는 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Game/Map/ResourceSpawnRuleSettings.cs`](../../../Assets/_Project/01_Scripts/Game/Map/ResourceSpawnRuleSettings.cs) | 신규 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 신규 |
| [`Assets/_Project/01_Scripts/Game/Map/HexPrismMesh.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexPrismMesh.cs) | 신규 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Map/HexPrismMeshTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexPrismMeshTests.cs) | 신규 |
| [`Assets/_Project/01_Scripts/Game/Map/HexLayout.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexLayout.cs) | 신규 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Map/HexLayoutTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Map/HexLayoutTests.cs) | 신규 |
| [`Assets/_Project/01_Scripts/Game/Map/HexTileView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexTileView.cs) | 신규 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 신규 |
| [`Assets/_Project/01_Scripts/Game/Map/MapCameraRig.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapCameraRig.cs) | 신규 |
| `Assets/_Project/01_Scripts/Tests/EditMode/Hexpanse.Tests.EditMode.asmdef` | 수정(참조 추가) |
| `Assets/_Project/03_Art/Materials/Map/*.mat` 7개 | 신규 에셋 |
| `Assets/_Project/02_Prefabs/Map/HexTile.prefab` | 신규 에셋 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정 |

도메인 코드는 바꾸지 않는다. 기존 EditMode 테스트 91개에 영향이 없어야 한다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant Boot as MapBootstrap
    participant World as HexWorld (Domain)
    participant View as HexMapView
    participant Tile as HexTileView
    participant Rig as MapCameraRig
    Boot->>Boot: CreateConfig
    Boot->>World: CreateNew(seed, config)
    Boot->>View: Bind(world)
    View->>View: 공유 메시 생성 (HexPrismMesh.Create)
    View->>World: GetExpandableTiles
    loop 반지름 안 모든 좌표
        View->>View: CreateTile
        View->>World: TryGetTile / IsOwned / IsCapital
        View->>Tile: Initialize, SetBaseMaterial
    end
    Boot->>Rig: ResetView
```

흐름은 세 구간이다.

1. **시작과 새 게임 생성** — `MapBootstrap.Start`가 인스펙터 값으로 기획 데이터를 만들고 도메인 새 게임을 만든다. 시드·기획 데이터를 정하는 곳은 이 클래스 하나다(FR-018).
2. **지도 그리기** — `HexMapView.Bind`가 공유 육각 기둥 메시를 한 번 만들고, 확장 가능 집합을 조회한 뒤, 반지름 안 모든 좌표에 타일 프리팹을 만든다. 위치는 `HexLayout`으로, 바닥·표식 머티리얼은 도메인 조회 결과로 정한다. 초기 그리기는 조회로 한다(HexMap ADR-003).
3. **카메라 배치** — `MapCameraRig.ResetView`가 수도를 바라보는 사선 시점으로 카메라를 놓는다.

`Start`를 쓰는 이유: 같은 씬의 다른 컴포넌트 `Awake`가 끝난 뒤 실행되므로, 직렬화 참조만 쓰는 이 흐름에 별도 실행 순서 설정이 필요 없다.

실패 처리: 기획 데이터는 개발용 고정값이고, 잘못되면 도메인이 `ArgumentException`을 던진다. 잡지 않고 Unity 콘솔에 예외로 드러낸다. 이 경우 `Start`가 중단되어 지도와 카메라 배치가 일어나지 않으며, 손상된 상태로 진행하지 않는다. 씬·프리팹 참조는 Unity 구성 계약으로 보고 Null 검사를 두지 않는다.

## 4. 단계별 구현 가이드

### 4.1 시작과 새 게임 생성 (흐름 1)

#### `ResourceSpawnRuleSettings` (신규)

인스펙터에서 편집하는 자원 등장 규칙 한 줄이다. 도메인 `ResourceSpawnRule`은 `int?`·`double`을 쓰므로 Unity가 직렬화할 수 있는 형태로 받아 바꾼다.

```csharp
using System;
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    [Serializable]
    public sealed class ResourceSpawnRuleSettings
    {
        [SerializeField, Min(1)] private int _minRing;
        [SerializeField, Min(0)] private int _maxRing;          // 0이면 상한 없음
        [SerializeField] private ResourceTier _tier;
        [SerializeField] private double _chance;
        [SerializeField, Min(0)] private int _guaranteed;

        public ResourceSpawnRuleSettings(int minRing, int maxRing, ResourceTier tier, double chance, int guaranteed);

        public ResourceSpawnRule ToRule();
    }
}
```

확률은 도메인과 같은 배정밀도로 받는다. 단정밀도로 받으면 0.15가 0.15000000596…이 되어 서버 값·테스트 값과 드물게 다른 타일이 나올 수 있다. Unity의 `[Range]`는 배정밀도를 지원하지 않아 쓰지 않는다. 필드 초기화식은 두지 않는다(매개변수 있는 생성자만 있어 초기화식이 의미가 없다).

생성자는 기본 규칙 목록을 필드 초기화식으로 채우기 위한 것으로, 받은 다섯 값을 그대로 필드에 넣는다. `ToRule`은 최대 링이 0이면 상한 없음으로, 아니면 그 값을 상한으로 해서 도메인 규칙을 만들어 돌려준다. 값 검증은 도메인이 한다.

#### `MapBootstrap` (신규)

```csharp
using System.Collections.Generic;
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    public sealed class MapBootstrap : MonoBehaviour
    {
        [SerializeField] private int _seed = 12345;
        [SerializeField, Min(1)] private int _startRadius = 4;
        [SerializeField] private List<ResourceSpawnRuleSettings> _spawnRules = new List<ResourceSpawnRuleSettings>
        {
            new ResourceSpawnRuleSettings(1, 1, ResourceTier.Tier1, 0.15, 1),
            new ResourceSpawnRuleSettings(2, 3, ResourceTier.Tier1, 0.15, 0),
            new ResourceSpawnRuleSettings(3, 3, ResourceTier.Tier2, 0.10, 0),
            new ResourceSpawnRuleSettings(4, 0, ResourceTier.Tier1, 0.14, 0),
            new ResourceSpawnRuleSettings(4, 0, ResourceTier.Tier2, 0.10, 0),
            new ResourceSpawnRuleSettings(4, 0, ResourceTier.Tier3, 0.05, 0),
        };

        private HexWorld _world;

        private MapConfig CreateConfig();
        private void Start();
    }
}
```

기본 규칙은 HexMapSpec 5.2 표와 같다(링 1 나무 15% 최소 1개, 링 2~3 나무 15%, 링 3 돌 10%, 링 4 이상 나무 14%·돌 10%·금 5%).

도메인 지도는 지역 변수로도 충분하지만 필드로 보관한다. 개요 문서 3장의 소유권 결정(시작 담당이 `HexWorld`를 갖는다)에 따른 것이고, 이후 VS의 이벤트 연결과 S-04·S-05의 도메인 대조에 쓴다.

`CreateConfig`는 인스펙터 규칙을 하나씩 도메인 규칙으로 바꾸고(`ResourceSpawnRuleSettings.ToRule`), 시작 반지름과 함께 도메인 기획 데이터를 만들어 돌려준다. 서버 연동 때는 이 메서드와 시드 출처만 바꾼다.

`Start` (이 단계):

1. 기획 데이터를 만든다(`CreateConfig`).
2. 인스펙터 시드와 그 기획 데이터로 도메인 새 게임을 만들어 보관한다.

이 단계까지는 화면에 아무것도 그리지 않는다. 지도 그리기 호출은 4.2, 카메라 배치 호출은 4.3에서 `Start`에 추가한다.

### 4.2 지도 그리기 (흐름 2)

#### 테스트 어셈블리 참조

`Hexpanse.Tests.EditMode.asmdef`의 `references`에 `Hexpanse.Game`을 추가한다(ADR-002). 이 단계의 두 테스트 클래스가 이 참조를 쓴다.

#### `HexPrismMesh` (신규)

흐름상 타일을 배치하기 전에 공유 메시를 먼저 만들므로 메시부터 둔다.

```csharp
using UnityEngine;

namespace Hexpanse.Game.Map
{
    public static class HexPrismMesh
    {
        public static Mesh Create(float size, float height);
    }
}
```

`Create`는 바닥 중심을 피벗(원점)으로 하는 pointy-top 육각 기둥 메시를 만든다.

1. 꼭짓점 위치 6개를 중심에서 size만큼, 각도 −30°부터 60° 간격으로 정한다(x = size·cos, z = size·sin). 이 순서를 k = 0~5번이라 한다.
2. 윗면: 높이 height에 중심점과 꼭짓점 6개를 두고, 변마다 (중심, k+1번, k번) 순서로 삼각형 6개를 만든다. 각도가 커지는 순서(중심, k번, k+1번)로 감으면 법선이 아래를 향해 윗면이 뒷면 컬링으로 사라지므로 이 순서를 지킨다.
3. 옆면: 변마다 k번·k+1번의 아래(y = 0)·위(y = height) 점 네 개를 따로 두고, (k번 아래, k번 위, k+1번 위)와 (k번 아래, k+1번 위, k+1번 아래) 두 삼각형을 만든다. 이 순서면 법선이 바깥을 향한다.
4. 아랫면은 보이지 않으므로 만들지 않는다. 삼각형은 윗면 6 + 옆면 12 = 18개다.
5. 면마다 꼭짓점을 따로 두었으므로 노멀을 다시 계산하면 면 방향(윗면 위쪽, 옆면 바깥쪽)이 된다. 경계 상자를 다시 계산하고 메시 이름을 붙여 돌려준다.

Unity는 바깥에서 볼 때 시계 방향으로 감긴 면을 앞면으로 그린다. 위 순서는 두 삼각형 변의 외적이 바깥 방향을 향하는 것으로 확인했고, 아래 테스트로 증명한다.

#### `HexPrismMeshTests` (신규)

```csharp
using Hexpanse.Game.Map;
using NUnit.Framework;
using UnityEngine;

namespace Hexpanse.Tests.EditMode.Map
{
    public sealed class HexPrismMeshTests
    {
        private const float Size = 1f;
        private const float Height = 0.3f;

        private Mesh _mesh;

        [SetUp] public void SetUp();
        [TearDown] public void TearDown();

        [Test] public void Create_Has18Triangles();
        [Test] public void Create_EveryTriangleFacesOutward();
        [Test] public void Create_BoundsSpanGroundToHeight();
    }
}
```

준비 단계에서 크기 1, 높이 0.3으로 메시를 만들고, 정리 단계에서 그 메시를 즉시 파괴한다(EditMode에서 만든 메시가 남지 않게).

- 삼각형 인덱스 수가 18 × 3이다.
- 모든 삼각형에서 두 변의 외적이, 윗면 삼각형이면 위쪽(+y)과, 옆면 삼각형이면 삼각형 중심의 수평 방향(원점에서 바깥)과 내적이 0보다 크다. 윗면·옆면 구분은 삼각형 세 점의 높이가 모두 height인지로 한다.
- 경계 상자의 y 범위가 [0, 0.3], x·z 범위가 꼭짓점 위치와 맞는다(x 최대 size·√3/2, z 최대 size, 허용 오차 1e-4).

#### `HexLayout` (신규)

```csharp
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    public static class HexLayout
    {
        private static readonly float s_sqrt3 = Mathf.Sqrt(3f);

        public static Vector3 ToWorld(HexCoord coord, float size);
        public static HexCoord FromWorld(Vector3 position, float size);
        private static HexCoord RoundCube(float q, float r);
    }
}
```

`size`는 타일 중심에서 꼭짓점까지 거리다. pointy-top 배치이며 수도는 원점, 지면은 y = 0 평면이다.

`ToWorld`는 x = size·√3·(q + r/2), z = −1.5·size·r, y = 0인 위치를 돌려준다. r이 커질수록 화면 아래(카메라 쪽, −z)로 내려간다.

`RoundCube`는 분수 axial (q, r)과 s = −q − r을 각각 가장 가까운 정수로 반올림한 뒤, 반올림 오차가 가장 큰 성분을 나머지 두 성분으로 다시 계산해 q + r + s = 0을 맞춘다. q 오차가 가장 크면 q를, 그렇지 않고 r 오차가 s 오차보다 크면 r을 다시 계산하고, 그 밖에는 s만 버린다. 결과 q, r로 좌표를 만든다.

`FromWorld`는 높이를 무시하고, 좌표 → 월드 변환의 역식으로 분수 r = −z / (1.5·size), 분수 q = x / (√3·size) − r/2를 구한 뒤 가장 가까운 좌표로 반올림해 돌려준다(`RoundCube`). 같은 위치는 항상 같은 좌표가 된다.

#### `HexLayoutTests` (신규)

```csharp
using Hexpanse.Domain.Map;
using Hexpanse.Game.Map;
using NUnit.Framework;
using UnityEngine;

namespace Hexpanse.Tests.EditMode.Map
{
    public sealed class HexLayoutTests
    {
        private const float Size = 1f;

        [Test] public void FromWorld_RoundTripsEveryCoordWithinRadius6();
        [Test] public void ToWorld_SameRForSameRowAndDifferentRForDifferentRow();
        [TestCase(0, 0), TestCase(2, -1), TestCase(-3, 2)] public void ToWorld_NeighborCentersAreSqrt3TimesSizeApart(int q, int r);
        [Test] public void ToWorld_CapitalIsAtOrigin();
    }
}
```

- 반지름 6 이내 모든 좌표에 대해 월드로 바꿨다가 다시 좌표로 바꾸면 원래 좌표와 같다(AC-001).
- (0,0)과 (1,0)의 z가 같고, (0,0)과 (0,1)의 z가 다르다(AC-003).
- 좌표 (0,0), (2,−1), (−3,2) 각각에서 6개 이웃 중심까지의 거리가 모두 size·√3이다(허용 오차 1e-4).
- 수도의 월드 위치가 원점이다.

#### 머티리얼 7개 (Unity 에디터 작업)

`Assets/_Project/03_Art/Materials/Map/`에 URP `Universal Render Pipeline/Lit` 셰이더 머티리얼을 만든다. 모두 같은 셰이더를 써서 SRP Batcher가 유지되게 한다(ADR-001).

| 머티리얼 | Base Color | 용도 |
| --- | --- | --- |
| `TileDefault` | #8FA37A | 비소유 바닥 |
| `TileExpandable` | #D4E39B | 확장 가능 바닥 |
| `TileOwned` | #3F7FD9 | 국가 바닥 |
| `MarkerCapital` | #E53935 | 수도 표식 |
| `MarkerWood` | #2E7D32 | tier1 표식 |
| `MarkerStone` | #9E9E9E | tier2 표식 |
| `MarkerGold` | #FFC107 | tier3 표식 |

#### `HexTileView` (신규)

```csharp
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    public sealed class HexTileView : MonoBehaviour
    {
        [SerializeField] private MeshFilter _baseFilter;
        [SerializeField] private MeshRenderer _baseRenderer;
        [SerializeField] private MeshFilter _markerFilter;
        [SerializeField] private MeshRenderer _markerRenderer;

        public HexCoord Coord { get; private set; }

        public void Initialize(HexCoord coord, Mesh mesh, Material markerMaterial);
        public void SetBaseMaterial(Material material);
    }
}
```

타일 하나의 표시만 담당하고 게임 규칙을 계산하지 않는다(NFR-001). 바닥 머티리얼과 표식 머티리얼은 호출자가 정해서 넘긴다.

`SetBaseMaterial`은 바닥 렌더러의 공유 머티리얼을 받은 머티리얼로 바꾼다. 인스턴스 머티리얼이 생기지 않도록 공유 머티리얼 속성을 쓴다.

`Initialize`는 좌표를 기록하고, 바닥과 표식의 메시 필터에 받은 공유 메시를 넣는다. 표식 머티리얼이 없으면 표식 오브젝트를 끄고, 있으면 표식 렌더러의 공유 머티리얼로 넣고 표식 오브젝트를 켠다.

#### 타일 프리팹 (Unity 에디터 작업)

`Assets/_Project/02_Prefabs/Map/HexTile.prefab`을 만든다.

- 루트 `HexTile`: `MeshFilter`, `MeshRenderer`(머티리얼 `TileDefault`), `HexTileView`. 메시는 비워 둔다(런타임에 넣는다).
- 자식 `Marker`: 로컬 위치 (0, 0, 0), 로컬 스케일 (0.45, 1.4, 0.45). `MeshFilter`, `MeshRenderer`(머티리얼 `MarkerWood`). 바닥과 같은 메시를 높이 방향 1.4배로 쓰므로, 타일 높이를 바꿔도 표식이 윗면 위로 높이의 40%만큼 튀어나온다.
- `HexTileView`의 네 필드에 루트의 MeshFilter·MeshRenderer와 `Marker`의 MeshFilter·MeshRenderer를 연결한다.

#### `HexMapView` (신규)

```csharp
using System.Collections.Generic;
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    public sealed class HexMapView : MonoBehaviour
    {
        [SerializeField] private HexTileView _tilePrefab;

        [Header("Layout")]
        [SerializeField, Min(0.1f)] private float _tileSize = 1f;
        [SerializeField, Min(0.01f)] private float _tileHeight = 0.3f;
        [SerializeField, Range(0.5f, 1f)] private float _tileDrawScale = 0.95f;

        [Header("Base Materials")]
        [SerializeField] private Material _defaultMaterial;
        [SerializeField] private Material _expandableMaterial;
        [SerializeField] private Material _ownedMaterial;

        [Header("Marker Materials")]
        [SerializeField] private Material _capitalMarkerMaterial;
        [SerializeField] private Material _tier1MarkerMaterial;
        [SerializeField] private Material _tier2MarkerMaterial;
        [SerializeField] private Material _tier3MarkerMaterial;

        private readonly HashSet<HexCoord> _expandable = new HashSet<HexCoord>();
        private HexWorld _world;
        private Mesh _tileMesh;

        public void Bind(HexWorld world);
        private void CreateTile(HexCoord coord);
        private Material GetBaseMaterial(HexCoord coord);
        private Material GetMarkerMaterial(HexCoord coord);
        private void OnDestroy();
    }
}
```

타일 크기는 좌표 배치에, 타일 크기에 그리기 배율을 곱한 값은 메시 크기에 쓴다. 배율이 1보다 작아 타일 사이에 틈이 보인다. 좌표 → 타일 뷰 사전은 갱신이 시작되는 VS-003에서 추가한다. 이 VS에서는 만든 타일을 다시 찾을 일이 없다.

`GetBaseMaterial`은 도메인에서 그 좌표가 소유 타일이면 국가 머티리얼을, 아니고 마지막으로 조회한 확장 가능 집합에 있으면 확장 가능 머티리얼을, 그 밖에는 기본 머티리얼을 돌려준다.

`GetMarkerMaterial`은 그 좌표가 수도면 수도 표식 머티리얼을 돌려준다. 아니면 도메인에서 타일 종류를 조회해 tier1·tier2·tier3에 맞는 표식 머티리얼을, 빈 땅이면 없음을 돌려준다.

`CreateTile`:

1. 타일 프리팹을 이 오브젝트의 자식으로, 좌표를 월드 위치로 바꾼 곳(`HexLayout.ToWorld`)에 회전 없이 만든다. 월드 위치를 지정해 만들므로 배치 자체는 부모 위치와 무관하다. 다만 지면이 y = 0 평면이라는 판정과 VS-003 픽킹이 이 오브젝트가 원점·회전 0·스케일 1이라는 씬 구성 계약을 전제로 한다.
2. 하이어라키에서 찾을 수 있게 오브젝트 이름을 좌표가 드러나는 형식(`Tile (q, r)`)으로 정한다.
3. 좌표, 공유 메시, 그 좌표의 표식 머티리얼(`GetMarkerMaterial`)로 타일을 초기화한다(`HexTileView.Initialize`).
4. 그 좌표의 바닥 머티리얼(`GetBaseMaterial`)을 적용한다(`HexTileView.SetBaseMaterial`).

`Bind`:

1. 받은 도메인 지도를 보관한다.
2. 그리기 크기(타일 크기 × 그리기 배율)와 타일 높이로 공유 육각 기둥 메시를 한 번 만든다(`HexPrismMesh.Create`).
3. 도메인에 확장 가능 타일을 조회해 확장 가능 집합을 그 결과로 채운다.
4. 수도를 중심으로 현재 반지름 안의 모든 좌표에 대해 타일을 만든다(`CreateTile`).

`Bind`는 시작 시 한 번만 호출된다는 계약이다(호출자는 `MapBootstrap.Start` 하나). 다시 호출하는 경우를 처리하지 않는다.

`OnDestroy`는 런타임에 만든 공유 메시가 있으면 파괴한다. 타일 오브젝트는 자식이라 함께 파괴된다.

#### `MapBootstrap` 수정

필드를 추가한다.

```csharp
[SerializeField] private HexMapView _mapView;
```

`Start` (수정 후):

1. 기획 데이터를 만든다(`CreateConfig`).
2. 인스펙터 시드와 그 기획 데이터로 도메인 새 게임을 만들어 보관한다.
3. 그 지도로 화면을 그린다(`HexMapView.Bind`).

#### 씬 구성 (Unity 에디터 작업)

`SampleScene`에 빈 게임 오브젝트 `Map`을 위치 (0, 0, 0), 회전 0, 스케일 1로 만들고 `MapBootstrap`과 `HexMapView`를 붙인다. `HexMapView`에 타일 프리팹과 머티리얼 7개를 연결하고, `MapBootstrap`의 지도 뷰 필드에 같은 오브젝트의 `HexMapView`를 연결한다.

### 4.3 카메라 배치 (흐름 3)

#### `MapCameraRig` (신규)

```csharp
using UnityEngine;

namespace Hexpanse.Game.Map
{
    public sealed class MapCameraRig : MonoBehaviour
    {
        [SerializeField, Range(20f, 85f)] private float _pitch = 55f;
        [SerializeField, Min(1f)] private float _startDistance = 16f;

        private Vector3 _pivot;
        private float _distance;

        public void ResetView();
        private void Apply();
    }
}
```

피벗은 카메라가 바라보는 지면 위 점, 피치는 지면에서 내려다보는 각도(도), 거리는 피벗에서 카메라까지 거리다(ADR-003). 방위각은 0으로 고정한다. 카메라는 −z 쪽에서 +z 방향을 본다.

`Apply`는 피치만큼 아래로 기울인 회전을 만들고, 피벗에서 그 회전의 시선 반대 방향으로 거리만큼 떨어진 위치에 이 오브젝트를 그 회전으로 놓는다. 결과적으로 카메라는 항상 피벗을 화면 중앙에 둔다.

`ResetView`는 피벗을 원점(수도)에, 거리를 시작 거리에 둔 뒤 배치를 반영한다(`Apply`).

시작 거리 16은 FOV 60에서 반지름 4 지도(가로 약 15.6)가 화면에 들어오는 값이다. 사선 시점의 실제 화면은 Play 모드에서 확인한다.

#### `MapBootstrap` 수정

필드를 추가한다.

```csharp
[SerializeField] private MapCameraRig _cameraRig;
```

`Start` (최종):

1. 기획 데이터를 만든다(`CreateConfig`).
2. 인스펙터 시드와 그 기획 데이터로 도메인 새 게임을 만들어 보관한다.
3. 그 지도로 화면을 그린다(`HexMapView.Bind`).
4. 카메라를 수도를 바라보는 시작 시점으로 놓는다(`MapCameraRig.ResetView`).

#### 씬 구성 (Unity 에디터 작업)

`Main Camera`에 `MapCameraRig`를 붙이고, `Map` 오브젝트의 `MapBootstrap`의 카메라 리그 필드에 연결한다. Main Camera의 기존 위치·회전은 Play 시작 시 리그가 덮어쓴다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp(`script_recompile_status`, `test_run`, `editor_playmode_start`/`stop`, `script_eval`, `capture_game_view`, `console_get`).

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 모든 스크립트 작성 후 | 재컴파일 | 컴파일 오류 0 | `script_recompile_status`, `console_get` |
| S-02 | S-01 통과 | EditMode 전체 실행 | `HexPrismMeshTests` 3개와 `HexLayoutTests` 6개(TestCase 3개 포함)를 포함해 전체 통과(기존 91개 + 9개 = 100개) | `test_run` |
| S-03 | 씬 구성 완료 | Play 시작 후 1프레임 이상 대기 | `Map` 자식 `HexTileView`가 61개이고, 좌표 집합이 반지름 4 범위와 같다 | `script_eval`로 `HexTileView` 수와 `Coord` 집합 조회 |
| S-04 | S-03 상태 | 각 타일의 표식 상태 조회 | `Tile (0, 0)`만 표식이 수도 머티리얼이다. 나머지는 도메인 타일 종류가 빈 땅이면 표식이 꺼져 있고, tier1~3이면 각각 나무·돌·금 머티리얼이다 | `script_eval`로 `MapBootstrap`의 private 도메인 필드를 리플렉션으로 읽어, 각 타일의 표식 활성 상태와 공유 머티리얼 이름(정확히 일치, `(Instance)` 사본이면 실패)을 대조 |
| S-05 | S-03 상태 | 각 타일의 바닥 머티리얼 조회 | 국가 머티리얼은 (0,0) 1개, 확장 가능 머티리얼은 수도 이웃 6개와 정확히 같고, 나머지 54개는 기본 머티리얼이다 | `script_eval`로 리플렉션으로 얻은 도메인의 확장 가능 타일과, 바닥 공유 머티리얼 이름(정확히 일치)별 좌표 집합 대조 |
| S-06 | S-03 상태 | 카메라 상태 조회 | 카메라 회전의 x축 각도 55°(±0.01), 화면 중앙 광선과 y = 0 평면의 교점이 원점(±0.01) | `script_eval`로 `Camera.main` 회전과 `ViewportPointToRay(0.5, 0.5)` 교점 계산 |
| S-07 | S-03 상태, Game 뷰 16:9(예: 1920×1080) | 타일 위치의 화면 좌표 조회, Game 뷰 캡처 | 61개 타일 중심의 뷰포트 좌표가 모두 x·y ∈ [0, 1], z > 0이다. 스크린샷에 육각 타일 지도가 보인다 | `script_eval`로 `Camera.main.WorldToViewportPoint` 대조, `capture_game_view` |
| S-08 | Play 중·종료 후 | 콘솔 조회 | 오류·예외 0 | `console_get` |

자체 검증 범위 밖: 색 구분이 눈에 잘 띄는지, 사선 각도에서 타일 두께가 잘 보이는지는 사람이 판단해야 하므로 시나리오에서 뺐다. S-07 스크린샷을 사용자에게 보여 확인받는다.
