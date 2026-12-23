# ExpansionEffects Design

Level 2

## 1. 기능 개요 및 요구사항

영토를 얻는 순간과 얻을 수 있게 되는 순간을 움직임과 소리로 알리고, 영토가 25/50/100타일에 닿으면 축하한다(HEX-12).

- 얻은 타일은 이웃 영토 쪽 변에서 국가 색이 번지며(0.3초) 살짝 튀어 오른다.
- 한 프레임에 여러 타일을 얻으면 얻은 순서대로 0.05초씩 늦게 시작한다. 많으면 간격을 줄여 약 1초 안에 색이 모두 번진다.
- 기준 인구를 새로 채우면 얻을 수 있는 타일이 한 번 튀어 오른다. 배치 모드이거나 자동 확장이 바로 얻으면 하지 않는다.
- 축하할 타일 수에 닿으면 금색 문구를 2초 보여 주고, 색이 모두 번진 뒤 수도부터 영토 전체가 물결친다. 조작은 막지 않는다.
- 축하할 타일 수는 서버의 `milestone_tiles_1`~`3`을 쓴다. 다른 상수처럼 없거나 잘못되면 기획 데이터 전체를 거부한다.
- 저장된 영토를 복원할 때는 연출과 축하를 하지 않는다. 복원 뒤 자동 확장으로 얻은 타일에는 한다.
- 제외: hover 강조, 거부 연출, 자원 개발과 시설 배치의 연출·효과음, 음량 설정.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- `HexMapView`는 `TileClaimed`와 `ClaimableTilesChanged`를 받아 타일 색을 즉시 바꾼다. 도메인 이벤트는 구독한 순서대로 온다.
- 자동 확장은 한 번의 인구 알림 안에서 조건이 남는 동안 이어서 얻는다.
- 타일 선택은 고정된 평면으로 계산하므로 타일이 떠올라도 클릭 위치가 달라지지 않는다.
- 자원 글자는 타일과 따로 떠 있어, 타일이 튀어 오르면 글자가 타일에 가려진다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Expansion/MilestoneConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/MilestoneConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TerritoryMilestones.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TerritoryMilestones.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Expansion/TerritoryEffectsView.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/TerritoryEffectsView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Expansion/MilestoneBanner.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/MilestoneBanner.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/HexTileView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexTileView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/HexMapView.cs`](../../../Assets/_Project/01_Scripts/Game/Map/HexMapView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/GameDesignData.cs`](../../../Assets/_Project/01_Scripts/Network/GameDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Expansion/TerritoryMilestonesTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Expansion/TerritoryMilestonesTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataParserTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataParserTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/TestDesignData.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/TestDesignData.cs) | 수정 |

## 3. 전체 실행 흐름 및 설계 구조

축하할 수에 닿았는지는 도메인(`TerritoryMilestones`)이 판정한다. 연출은 도메인 상태를 바꾸지 않고, 게임 진행은 연출을 기다리지 않는다.

1. 영토를 얻으면 `HexMapView`가 타일 색을 정하고, 이어서 `TerritoryEffectsView`가 이전 색으로 되돌려 번짐을 준비한다. 그래서 `HexMapView`를 먼저 연결한다.
2. 프레임 끝에 그 프레임에 모인 획득, 강조, 축하를 차례로 시작한다.
3. 진행 중인 타일만 매 프레임 갱신한다. 한 타일에 연출이 겹치면 가장 높은 쪽을 쓴다.
4. 번지는 동안 타일 색이 바뀌면 `HexTileView`가 목표 색만 바꾸고, 다 번진 뒤 밑의 색에 적용한다.

번짐은 셰이더 없이 만든다. 같은 육각 메시를 이웃 쪽 변의 중점을 기준으로 0배에서 1배로 키운다. 볼록한 도형이라 커지는 동안 타일 밖으로 나가지 않는다.

## 4. 단계별 구현 가이드

### 4.1 축하할 타일 수

```csharp
public sealed class MilestoneConfig
{
    public MilestoneConfig(IEnumerable<int> tileCounts);
    public bool Contains(int tileCount);
}

public sealed class TerritoryMilestones
{
    public TerritoryMilestones(HexWorld world, MilestoneConfig config);
    public event Action<int> Reached;
}
```

설정은 1 이상이고 점점 커지는 수만 받는다. 파서는 세 상수를 정수로 읽어 설정을 만든다.

### 4.2 타일의 번짐과 높이

```csharp
// HexTileView
public float Lift { get; set; }
public void BeginSpread(Material previousMaterial, Vector3 localOrigin);
public void SetSpreadProgress(float progress);

// HexMapView
public HexTileView GetTileView(HexCoord coord);
```

`HexTile` 프리팹에 꺼 둔 자식 `Spread`를 추가한다. 자원 글자 머티리얼은 타일에 가려지지 않도록 `Distance Field Overlay` 셰이더를 쓴다.

### 4.3 연출 재생

`TerritoryEffectsView.Bind`는 `HexMapView.Bind` 다음에 부른다. 번짐의 시작 변은 이미 색이 찬 이웃을 먼저 고르고, 없으면 같은 프레임에 얻은 이웃을 쓴다. 획득 효과음은 0.08초보다 가까우면 건너뛰고, 이어지면 음을 조금씩 올린다.

### 4.4 축하 문구

`MilestoneBanner`는 `SettingsPanel` 바로 앞 형제로 둔다. 레이캐스트를 모두 꺼서 조작을 막지 않는다. 한 번에 여러 수를 넘으면 마지막 수만 남는다.

문구에 쓰는 `영토타달`을 두 Noto 폰트에 추가한다. `NotoSerifKR-Bold SDF`는 아틀라스가 가득 차서, 그 글꼴의 문구에 쓰지 않는 영문 소문자를 뺐다.

효과음 `TileClaim.wav`와 `Milestone.wav`는 스크립트로 합성한 소리다.

## 5. 검증 기준 및 테스트 시나리오

S-01~S-06은 Play 모드에서 시간 배율을 낮춰 상태를 조회하고 화면을 캡처한다.

| ID | 조건과 행동 | 예상 결과 |
| --- | --- | --- |
| S-01 | 조건을 채우고 확장 가능 타일을 클릭한다 | 이웃 영토 쪽부터 파란색이 번지고 최대 0.3만큼 떠오른다. 끝나면 높이 0, 소유 색이다 |
| S-02 | 인구 161(필요 161.3)에서 타일을 클릭한다 | 얻을 수 있는 타일만 최대 0.15만큼 한 번 떠오른다 |
| S-03 | 3타일에서 자동 확장을 켜 24타일을 한 번에 얻는다 | 안쪽부터 차례로 번지고, 끝나면 27타일이 모두 소유 색, 높이 0, 진행 중인 연출 0개다 |
| S-04 | S-03에서 25타일을 넘는다 | "영토 25타일 달성"이 2초 보인 뒤 사라지고, 번짐이 끝난 뒤 물결이 시작된다 |
| S-05 | 25타일 이상인 저장 데이터로 시작한다 | 번짐과 문구가 없다 |
| S-06 | 문구가 보이는 동안 그 뒤의 타일을 클릭한다 | 클릭이 처리된다 |
| S-07 | EditMode 테스트와 형식 검사를 실행한다 | 모두 통과 |
