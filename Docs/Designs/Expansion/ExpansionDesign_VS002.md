# Expansion Design — VS-002 다음 확장까지 남은 인구 보기

Level 2

공유 구조는 개요 문서 `ExpansionDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

화면 상단에서 다음 확장까지 남은 인구를 보고, 기준을 채우면 "확장 가능"을 본다.

- 요구사항: FR-008, FR-009(HUD) / EC-003, EC-006, EC-007, EC-008 / NFR-002
- 완료 조건: AC-008, AC-009, AC-010·AC-011·AC-014(HUD), AC-012, AC-013
- 시작 조건: Play 시작
- 정상 동작: 새 게임은 `다음 확장까지 20`이다. 수도를 20번 클릭하면 `확장 가능`, 이웃 하나를 얻으면 `다음 확장까지 55`로 바뀐다.
- 제외: 문구의 색 구분, 확장 횟수 표시, 연출, UI Kit 스타일

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (2026-12-22, VS-001 구현 뒤):

- `TerritoryExpansion`은 기준 인구와 조건을 조회할 때마다 계산하고, 인구나 영토가 바뀌면 값 없이 `Changed`를 알린다. 남은 인구 조회는 없다.
- `EconomyNumberFormat.FormatAmount`는 정수로 버린 뒤 표기하고, 1,000 이상은 단위를 붙인다. 올림은 없다.
- `EconomyHudView`는 `Hud` 오브젝트에 붙어 있다. `Hud`의 캔버스는 기준 해상도 1920×1080에 맞춰 크기가 바뀐다(너비·높이 반영 비율 0.5). 텍스트 6개가 한 줄에 있고, 마지막인 초당 수입 값은 가로 970~1190을 쓴다.
- `MapBootstrap.Start`는 지도나 경제가 거부되면 HUD를 연결하기 전에 끝난다.
- `NotoSansKR-Bold SDF`는 Static이고 `다음확장까지가능` 8자가 없다. 기존 글자와 새 글자를 메모리에서 새 폰트 에셋에 담아 보니 1024×1024 아틀라스 한 장에 모두 들어갔다. 크기 48에서 `다음 확장까지 999.9bm`의 폭은 492.8이다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Expansion/TerritoryExpansion.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/TerritoryExpansion.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Economy/EconomyNumberFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/EconomyNumberFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Expansion/ExpansionHudView.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/ExpansionHudView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Expansion/TerritoryExpansionTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Expansion/TerritoryExpansionTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/EconomyNumberFormatTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/EconomyNumberFormatTests.cs) | 수정 |
| `Assets/_Project/ThirdParty/NotoSansKR/NotoSansKR-Bold SDF.asset` | 수정(글자 추가) |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(텍스트, 컴포넌트, 참조) |

`EconomyHudView`, `HexMapView`, `NationEconomy`는 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant B as MapBootstrap
    participant H as ExpansionHudView
    participant X as TerritoryExpansion
    B->>H: Bind(확장 규칙)
    H->>X: 조건·남은 인구 조회
    Note over H: 문구 표시
    X-->>H: 확장 상태 바뀜
    H->>X: 조건·남은 인구 다시 조회
    Note over H: 문구 갱신
```

흐름은 세 구간이며 4장의 단계와 하나씩 대응한다.

1. **남은 인구 조회와 표기** — 도메인이 남은 인구를 주고, 표기 클래스가 올림해 글자로 바꾼다.
2. **시작할 때 표시** — 확장 규칙을 HUD에 연결하면서 현재 상태를 바로 표시한다.
3. **바뀔 때 갱신** — 확장 상태 알림을 받으면 다시 조회해 문구를 바꾼다.

책임과 의존성:

- 조건과 남은 인구는 도메인이 계산한다. HUD는 두 조회 결과로 문구만 고른다(FR-009).
- 경제 화면이 확장 규칙을 알지 않도록 HUD 컴포넌트를 나눈다. 두 컴포넌트는 같은 `Hud`에 붙고 서로 참조하지 않는다.
- 문구가 통째로 바뀌므로 라벨과 숫자를 텍스트 하나에 쓴다. 씬에는 빈 글자로 저장해, 시작이 거부되면 확장 표시가 비어 있게 한다(EC-006).

## 4. 단계별 구현 가이드

### 4.1 남은 인구 조회와 표기 (흐름 1)

#### `TerritoryExpansion` 수정

```csharp
/// <summary>다음 확장까지 남은 인구. 조건을 채웠으면 0이다.</summary>
public double RemainingPopulation { get; }
```

값을 저장하지 않는 계산 프로퍼티다. 기준 인구에서 현재 인구를 뺀 값이고, 0보다 작으면 0이다. 반올림하지 않는다.

#### `EconomyNumberFormat` 수정

```csharp
public static string FormatAmountCeiling(double value);
```

1. 값을 정수로 올린다. 조금이라도 남은 양이 `0`으로 보이지 않게 하기 위해서다(Expansion Spec 5.4).
2. 올린 값을 기존 인구 표기로 바꿔 돌려준다(`EconomyNumberFormat.FormatAmount`). 1,000 이상은 단위 표기에서 기존처럼 버린다.

클래스 요약 주석은 표시하지 않는 자리를 항상 버린다고 적혀 있으므로, 남은 양은 올림한다는 예외를 덧붙인다.

#### EditMode 테스트

5장의 S-02~S-04를 기존 테스트 클래스에 추가한다.

### 4.2 시작할 때 표시 (흐름 2)

#### 폰트에 글자 추가 (Unity 에디터 작업)

기존 `NotoSansKR-Bold SDF.asset`을 그 자리에서 고친다. 새로 만들면 씬의 폰트와 머티리얼 참조가 끊긴다.

1. 채우기 방식을 Dynamic으로 바꾸고 글자와 아틀라스를 비운다(`ClearFontAssetData`). 읽을 수 없던 아틀라스 텍스처도 이때 읽기 가능으로 바뀐다.
2. 기존 글자 `0123456789.abcdefghijklmnopqrstuvwxyzKMBT인구돈초당수입`과 공백에 `다음확장까지가능`을 더해 한 번에 담는다(`TryAddCharacters`). 빠진 글자가 없고 아틀라스가 한 장인지 확인한다. 아니면 저장하지 않고, 디스크의 에셋을 다시 불러와 되돌린 뒤 멈춘다.
3. 읽기 불가로 바꾸기 전에, 공백을 뺀 모든 글자의 아틀라스 영역에 0이 아닌 픽셀이 있는지 확인한다.
4. 채우기 방식을 Static으로, 아틀라스 텍스처를 읽기 불가로 되돌린다. TMP 인스펙터와 같은 `FontEngineEditorUtilities.SetAtlasTextureIsReadable`(비공개)을 쓴다. `Texture2D.Apply`로 바꾸면 저장 전에 픽셀이 지워질 수 있다. 런타임 원본 폰트 참조가 비어 있어야 한다.
5. 폰트 에셋과 아틀라스 텍스처를 각각 변경됨으로 표시한 뒤 저장한다. TMP는 이 과정에서 에셋을 변경됨으로 표시하지 않는다.

#### `ExpansionHudView` 생성

```csharp
namespace Hexpanse.Game.Expansion
{
    public sealed class ExpansionHudView : MonoBehaviour
    {
        private const string ReadyText = "확장 가능";
        private const string RemainingLabel = "다음 확장까지";

        [SerializeField] private TMP_Text _expansionText;

        private TerritoryExpansion _expansion;

        public void Bind(TerritoryExpansion expansion);
        private void ShowExpansion();
    }
}
```

`ShowExpansion`:

1. 확장 조건을 채웠으면 확장할 수 있다는 문구를 표시하고 종료한다.
2. 라벨 뒤에 공백 하나와 올림해 표기한 남은 인구를 붙여 표시한다(`EconomyNumberFormat.FormatAmountCeiling`).

`Bind`:

1. 확장 규칙을 보관한다.
2. 현재 상태를 표시한다(`ShowExpansion`). 복원된 데이터로 시작해도 첫 화면부터 맞다(EC-003).

#### `MapBootstrap` 수정

`Hexpanse.Game.Expansion`을 추가로 쓴다. 새 필드는 기존 경제 HUD 필드 뒤에 둔다.

```csharp
[SerializeField] private ExpansionHudView _expansionHud;
```

`Start` 수정: 경제 HUD를 연결한 바로 뒤에 확장 규칙을 확장 HUD에 연결한다(`ExpansionHudView.Bind`). 지도나 경제가 거부되면 기존 조기 종료 때문에 연결하지 않고, 텍스트는 씬에 저장된 빈 글자로 남는다(EC-006).

#### 씬 구성 (Unity 에디터 작업)

1. `Hud` 아래에 TextMeshPro 텍스트 `ExpansionStatus`를 만든다. 앵커와 피벗은 왼쪽 위 (0, 1), 위치 (1220, −30), 크기 (500, 70)이다.
2. 폰트, 크기 48, 흰색, 왼쪽 가운데 정렬, 줄바꿈 없음, Raycast Target 꺼짐은 기존 텍스트와 같다(EC-007). 글자는 비워 둔다.
3. `Hud`에 `ExpansionHudView`를 추가하고 `ExpansionStatus`를 연결한다.
4. `Map`의 `MapBootstrap`에 `Hud`의 `ExpansionHudView`를 연결하고 씬을 저장한다.

### 4.3 바뀔 때 갱신 (흐름 3)

#### `ExpansionHudView`에 추가

```csharp
private void OnDestroy();
```

`Bind` 수정: 현재 상태를 표시한 뒤, 확장 상태가 바뀌면 다시 표시하도록 구독한다(`ShowExpansion`).

`OnDestroy`: 확장 규칙이 연결돼 있으면 구독을 해제한다. 시작이 거부되면 연결 없이 파괴될 수 있다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구: unity-editor-mcp 또는 같은 명령을 부르는 `unity command`(`script eval`, `editor.playmode start`/`stop`, `console get`, 테스트 실행, Game 뷰 캡처), `dotnet format`.

- "좌표 클릭"은 `Docs/Designs/Map/HexMapViewDesign_VS003.md` 5장의 정의를 따른다.
- 시작값은 편집 모드에서 바꾸고 씬은 저장하지 않는다. 각 시나리오가 끝나면 Play를 멈추고 저장된 씬을 다시 연다.
- Play 시작과 정지는 비동기다. 에디터 상태가 바뀐 것을 확인하고 이어 간다.
- 따로 적지 않으면 계수 20, 지수 1.9, 클릭당 인구 1이다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 4장까지 작성, 씬 저장 | 재컴파일, 새 스크립트가 `.csproj`에 들어간 뒤 형식 검사, 씬 변경 확인 | 컴파일 오류 0, 형식 위반 0. 씬에는 새 텍스트, 컴포넌트, 참조만 추가됐다 | 재컴파일, `dotnet format Hexpanse.sln --verify-no-changes --severity warn --include Assets/_Project/01_Scripts/`, `git diff` |
| S-02 | 1타일 인구 0 / 19 / 20 / 75, 2타일 인구 20 | 남은 인구 조회 | 20 / 1 / 0 / 0 / 54.6(오차 0.05 이내) | EditMode 테스트 |
| S-03 | 3타일 인구 100 / 200, 10타일 인구 100(복원) | 남은 인구 조회 | 61.3 / 0 / 1,488.7(오차 0.05 이내) | EditMode 테스트 |
| S-04 | 0, 0.3, 54.6, 55, 999.2, 1,234 | 올림 표기 | `0`, `1`, `55`, `55`, `1.0K`, `1.2K`(AC-009) | EditMode 테스트 |
| S-05 | S-01 통과 | EditMode 전체 실행 | 기존 테스트 187개와 새 테스트 전체 통과 | 테스트 실행 |
| S-06 | 폰트 저장 뒤 | 폰트 에셋을 디스크에서 강제로 다시 가져온 뒤 폰트와 씬 텍스트 조회 | Static, 아틀라스 1장·읽기 불가, 런타임 원본 폰트 참조 없음. 4.2의 글자가 모두 있고, 새 글자 8개의 유니코드가 에셋 파일에 추가됐다. 저장 전 픽셀 확인에서 빈 글자가 없었다. 폰트 에셋의 GUID와 HUD 텍스트 7개의 폰트·머티리얼 참조가 유지된다 | `script eval`, `git diff` |
| S-07 | 저장된 씬 | 콘솔을 비우고 Play 시작 → 수도 19번 클릭 → 1번 클릭 → (1, 0) 클릭 → 수도 54번 클릭 → 1번 클릭 | 문구가 `다음 확장까지 20` → `다음 확장까지 1` → `확장 가능` → `다음 확장까지 55` → `다음 확장까지 1` → `확장 가능`이다. 인구, 돈, 초당 수입은 도메인 값의 표기와 같다. 콘솔 오류와 경고 0건(AC-008) | `script eval`, `console get`, Game 뷰 캡처 |
| S-08 | 저장 반지름 4, 소유 (0, 0)·(1, 0)·(2, 0), 시작 인구 200 / 100 | 각각 Play 시작 | `확장 가능` / `다음 확장까지 62`(AC-010) | `script eval` |
| S-09 | `ExpansionDesign_VS001.md` S-14의 10타일 저장 데이터, 시작 인구 100 | Play 시작 | `다음 확장까지 1.4K`, 오류 0건(AC-014) | `script eval`, `console get` |
| S-10 | 저장 반지름 5와 소유 (1, 0)·(2, 0) / 시작 인구 −1 | 각각 콘솔을 비우고 Play 시작, 종료 | 기존 오류 로그 1건 외에 오류가 없고, 확장 문구가 빈 글자다(AC-011) | `script eval`, `console get` |
| S-11 | 저장된 씬, 수도가 화면 중앙에 있음, Game 뷰에 포커스가 있음 | 확장 문구를 화면 중앙으로 옮기고 `Docs/Designs/Economy/EconomyDesign_VS001.md` S-12의 방법(임시 UI 입력 오브젝트와 가상 마우스)으로 클릭한다. 확장 문구의 Raycast Target을 잠시 켜고, 다시 끈 뒤 한 번 더 한다 | 켰을 때는 UI 판정이 1건 이상이고 인구가 그대로다. 껐을 때는 0건이고 인구가 1 늘어난다. 저장된 씬에서는 텍스트 7개 모두 Raycast Target이 꺼져 있다(AC-012) | `script eval`(`EventSystem.RaycastAll`, Input System 가상 마우스) |
| S-12 | Play 중 | 확장 문구에 `다음 확장까지 999.9bm`을 넣어 폭과 글자 조회 | 폭이 500 이하이고 모든 글자가 폰트 에셋에 있다. 1920×1080에서 오른쪽 끝이 화면 안이다 | `script eval`, Game 뷰 캡처 |
| S-13 | 구현 완료 | 코드 확인 | `ExpansionHudView`에 `RequiredPopulation`, `NationEconomy`, `HexWorld`, `OwnedTiles`가 없다. 확장 규칙에서는 `CanExpand`, `RemainingPopulation`, `Changed`만 쓴다(AC-013) | 코드 검색 |

수동 확인 (사용자 결정에 따라 포함):

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| M-01 [수동 확인] | 저장된 씬 | Play하고 수도를 20번 클릭해 이웃을 얻고, 다시 `확장 가능`이 될 때까지 내 영토를 클릭한다. 문구 위에서 드래그하고 휠도 굴린다 | 문구가 읽기 쉽고 바뀌는 순간을 알아볼 수 있다. 문구 위에서도 지도가 움직이고 확대·축소된다 | Game 뷰 관찰 |
