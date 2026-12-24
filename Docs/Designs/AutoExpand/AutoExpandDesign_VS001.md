# AutoExpand Design — VS-001 켜 두면 영토가 저절로 넓어지기

Level 2

공유 구조는 개요 문서 `AutoExpandDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

토글을 켜면 인구가 기준에 닿는 순간 자원 타일을 우선으로 얻고, 조건을 채운 만큼 이어서 넓힌다.

- 요구사항: FR-001~007, FR-009 / EC-001~004, EC-007 / NFR-001~003
- 완료 조건: AC-001~004, AC-005의 켜는 부분, AC-006, AC-007, AC-010의 표시 부분, AC-011, AC-012
- 시작 조건: 항상 꺼진 채로 시작한다.
- 제외: 저장과 복원, 켜진 설정으로 시작하기(VS-002). 그 전까지 다시 접속하면 꺼진다. 확장 연출(HEX-12)

## 2. 기존 코드 분석 및 변경 범위

기존 코드는 개요 문서 2장과 같다. `TerritoryExpansion`, `HexWorld`, `NationEconomy`, `HexMapView`는 바꾸지 않는다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Expansion/AutoExpansion.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/AutoExpansion.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Expansion/AutoExpandToggle.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/AutoExpandToggle.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Expansion/AutoExpansionTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Expansion/AutoExpansionTests.cs) | 생성 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정 |

## 3. 전체 실행 흐름 및 설계 구조

1. **자동 확장 규칙** — 인구가 바뀌거나 설정을 켜면, 조건을 채운 동안 후보를 골라 얻기를 반복한다.
2. **토글과 연결** — 게임을 시작할 때 규칙을 만들어 토글에 연결한다.

```mermaid
sequenceDiagram
    participant E as NationEconomy
    participant A as AutoExpansion
    participant T as TerritoryExpansion
    participant W as HexWorld
    E->>A: 인구 바뀜
    loop 조건을 채운 동안
        A->>T: 얻을 수 있는 타일 조회
        A->>T: 고른 타일 획득 요청
        T->>W: 획득
        W-->>W: 획득 알림, 필요하면 링 추가
    end
```

획득 알림에는 반응하지 않는다. 그 시점에는 링이 아직 추가되지 않았을 수 있어서다(ADR-001). 반복문은 한 번의 획득이 링 추가까지 끝난 뒤에 다음 후보를 구한다.

얻을 때마다 보유 타일이 늘어 기준이 올라가고 인구는 그대로이므로 반복은 끝난다.

## 4. 단계별 구현 가이드

### 4.1 자동 확장 규칙 (흐름 1)

#### `AutoExpansion` 생성

```csharp
namespace Hexpanse.Domain.Expansion
{
    /// <summary>자동 확장 설정과 대상 선택. 조건 판정과 획득은 TerritoryExpansion에 맡긴다.</summary>
    public sealed class AutoExpansion
    {
        private readonly HexWorld _world;
        private readonly TerritoryExpansion _expansion;
        private readonly Func<int, int> _pickIndex; // 후보 수를 받아 0 이상 후보 수 미만의 번호를 돌려준다

        public AutoExpansion(HexWorld world, NationEconomy economy, TerritoryExpansion expansion, Func<int, int> pickIndex);

        public bool IsEnabled { get; private set; }

        public void SetEnabled(bool isEnabled);

        private HexCoord PickTarget();
        private void ExpandWhileReady();
        private void OnPopulationChanged(double population);
    }
}
```

`PickTarget`: 조건을 채운 상태에서만 부른다. 후보가 하나 이상 있다. 지도는 가장자리에 닿기 전에 링이 늘어나므로 얻을 타일이 없어지지 않는다.

1. 지금 얻을 수 있는 타일을 조회한다.
2. 그중 등급이 있는 타일만 모은다. 하나도 없으면 전체를 후보로 쓴다.
3. 뽑기 함수에 후보 수를 넘겨 받은 번호의 타일을 돌려준다.

`ExpandWhileReady`:

1. 꺼져 있으면 끝낸다.
2. 확장 조건을 채운 동안, 대상을 골라(`PickTarget`) 획득을 요청하기를 반복한다.

`OnPopulationChanged`: 조건을 채운 만큼 확장한다(`ExpandWhileReady`).

`SetEnabled`: 설정을 바꾸고 조건을 채운 만큼 확장한다(`ExpandWhileReady`). 끈 경우에는 아무 일도 일어나지 않는다.

생성자: 값을 보관하고 "인구 바뀜" 알림을 구독한다(`OnPopulationChanged`). 만들 때는 확장하지 않는다. 확장 규칙이 먼저 만들어져 같은 알림을 먼저 받으므로, 자동 확장은 조건이 갱신된 뒤에 실행된다.

### 4.2 토글과 연결 (흐름 2)

#### `AutoExpandToggle` 생성

```csharp
namespace Hexpanse.Game.Expansion
{
    /// <summary>자동 확장 설정을 보여 주고 바꾼다.</summary>
    [RequireComponent(typeof(Toggle))]
    public sealed class AutoExpandToggle : MonoBehaviour
    {
        public void Bind(AutoExpansion autoExpansion);
    }
}
```

`Bind`: 지금 설정을 알림 없이 토글에 넣은 다음, 토글이 바뀌면 설정을 바꾸도록 연결한다(`AutoExpansion.SetEnabled`).

#### `MapBootstrap` 수정

```csharp
[SerializeField] private AutoExpandToggle _autoExpandToggle;
```

`BeginGame`: 확장 규칙을 만든 바로 다음에 자동 확장을 만든다(`AutoExpansion` 생성자). 이 메서드 안에서만 쓰므로 필드로 두지 않는다. Unity의 난수로 번호를 고르는 함수를 넘긴다. 자동 배치 토글을 연결한 다음 자동 확장 토글을 연결한다(`AutoExpandToggle.Bind`).

**Unity 에디터 작업:** `Hud/AutoPlaceToggle`을 복제해 `AutoExpandToggle`을 만든다. 라벨은 `자동 확장`이고, 위치는 [화면 스타일 설계](../HudStyle/HudStyleDesign.md)를 따른다. 복제된 `AutoPlaceToggle` 컴포넌트를 떼고 `AutoExpandToggle`을 붙인 뒤 `MapBootstrap`에 연결한다. 배치 안내 패널은 가운데에서 폭 940이라 겹치지 않는다.

## 5. 검증 기준 및 테스트 시나리오

지도에 적힌 것이 없으면 자원이 없는 시험용 지도와 계수 20, 지수 1.9를 쓴다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 실행 | 오류 0, 형식 위반 0, 모두 통과 | 컴파일 상태, `dotnet format`, `test run` |
| S-02 | 새 게임, 돈 10 | 끈 채로 수도 20번 클릭 / 새 게임에서 켜고 19번, 이어서 1번 클릭 | 1타일 그대로다 / 19번까지 1타일이고 뽑기 호출 0회, 20번째에 2타일이다. 인구 20, 돈 10이다(AC-001, AC-012) | EditMode 테스트 |
| S-03 | 링 1이 등급 1과 등급 3만으로 채워진 지도 / 기본 지도(시드 12345, 링 1에 나무 2개와 빈 타일 4개), 인구 20 | 뽑기 값을 바꿔 가며 켜기 | 뽑기가 받은 수가 6 / 2이고, 후보가 한 번씩 선택된다. 기본 지도에서는 나무 (-1, 0)과 (-1, 1)만 선택된다(AC-002) | EditMode 테스트 |
| S-04 | 인구 20 | 뽑기 값 0~5로 켜기 | 뽑기가 받은 수가 6이고 수도의 이웃 6개가 한 번씩 선택된다(AC-003) | EditMode 테스트 |
| S-05 | 인구 75 | 켜기 → 같은 값으로 한 번 더 켜기 | 바로 3타일이고 뽑기 호출은 2회다. 다시 켜도 그대로다(AC-004, AC-005) | EditMode 테스트 |
| S-06 | 시작 반지름 4, 인구 22,000. 뽑기는 항상 마지막 번호 | 켜기 | 보유 타일이 40개다. 39타일의 기준은 약 21,089, 40타일의 기준은 약 22,128이다. 거리가 4보다 먼 소유 타일이 있고, 수도에서 이웃을 따라가면 40개에 모두 닿는다. 반지름은 가장 먼 타일의 거리보다 2 이상 크다(AC-004, EC-001) | EditMode 테스트 |
| S-07 | 켠 뒤 끄기 | 인구 100까지 클릭 → (1, 0) 직접 확장 | 클릭 동안 타일이 늘지 않고, 직접 확장은 된다(AC-006) | EditMode 테스트 |
| S-08 | 2타일(수도와 농장 (1, 0)), 인구 0, 켜짐 | 1시간을 한 번에 반영 / 60번에 나눠 반영 | 두 경우 모두 16타일이고, 멈춘 뒤 조건을 못 채운다(AC-011, EC-002) | EditMode 테스트 |
| S-09 | Play 모드. 개발용 자원 등장 규칙을 비운 지도, 소유 (0, 0), (1, 0), (0, 1), 농장 (1, 0), 인구 155, 돈 1,000, 자동 배치 꺼짐, 자동 확장 켜짐. 바꾼 입력은 씬에 저장하지 않는다 | 신전의 배치 모드로 들어가 인구가 3타일의 기준 약 161.3을 넘을 때까지 대기 | 4타일이 되고, 새 타일이 놓을 수 있는 타일로 강조되며, 신전의 배치 모드가 유지된다(AC-007) | C# 실행, 화면 캡처 |
| S-10 | Play 모드, 인구 75, 1타일 | 토글을 마우스로 켜기 → 끄기 → 인구를 162 이상으로 올리기 → 확장 가능 타일 클릭 | 켜면 3타일이 되고 색, 강조, `다음 확장까지` 문구가 맞는다. 토글을 누르는 동안 `TileClicked`는 0회다. 표시가 켜짐과 꺼짐에 따라 바뀌고 다른 UI와 겹치지 않으며 글자가 빠지지 않는다. 끈 뒤에는 3타일 그대로 `확장 가능`이 보이고, 클릭하면 4타일이 된다(AC-005, AC-006, AC-010) | 가상 마우스, C# 실행, 화면 캡처 |
| S-11 | 2타일(수도와 농장 (1, 0)), 인구 74, 켜짐, 뽑기 번호 고정 | 1초를 반영한 다음, 그때 얻은 타일을 클릭 처리에 넘기기 | 반영 뒤 3타일이다. 클릭은 소유 타일의 클릭으로 성공해 인구가 1 늘고, 타일은 3개 그대로다(AC-011, EC-004) | EditMode 테스트 |
| S-12 | 구현 완료 | 규칙의 어셈블리와 화면 코드 읽기 | 규칙이 `Hexpanse.Domain`에 있고 `UnityEngine`을 쓰지 않는다. 화면 코드에 대상 선택과 조건 계산이 없다. 조건을 후보 조회보다 먼저 확인한다(AC-012, NFR-001~003) | 코드 검색, 코드 리뷰 |
