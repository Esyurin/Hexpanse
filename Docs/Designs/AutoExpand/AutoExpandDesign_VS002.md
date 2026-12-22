# AutoExpand Design — VS-002 다시 접속해도 자동 확장 설정 유지하기

Level 2

공유 구조는 개요 문서 `AutoExpandDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

켜 둔 설정을 유저 데이터에 저장하고, 다음 접속에 켜진 채로 시작한다. 시작할 때 조건을 이미 채웠으면 바로 확장한다.

- 요구사항: FR-008, FR-006의 시작 부분 / EC-005, EC-006 / NFR-004
- 완료 조건: AC-005의 시작 부분, AC-008~010
- 정상 동작: 설정만 바꾸면 30초 저장에 담긴다. 자동으로 얻은 타일은 직접 얻은 타일처럼 바로 저장한다.
- 제외: 서버 변경. 형식 버전은 1 그대로다.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (VS-001 구현 뒤의 코드):

- `AutoExpansion`은 항상 꺼진 채로 만들어지고, 설정이 바뀌어도 알리지 않는다. 시작 담당은 이것을 지역 변수로만 갖는다.
- 저장 형식의 `auto_expand`는 `false`를 쓰기만 하고 읽을 때 무시한다. 지금까지 저장된 계정에는 모두 `false`가 들어 있다.
- 자동 배치 설정(`auto_place`)이 같은 형식, 저장 시점, 개발용 입력을 이미 쓰고 있다. 이 구조를 그대로 따른다.
- `PlayerAutoSave`는 타일 획득 알림에 즉시 저장을 요청하고, `PlayerDataSaver`는 프레임 끝(`LateUpdate`)에 한 번 보낸다. 한 프레임에 여러 타일을 얻어도 요청은 하나다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Expansion/AutoExpansion.cs`](../../../Assets/_Project/01_Scripts/Domain/Expansion/AutoExpansion.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Expansion/AutoExpansionTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Expansion/AutoExpansionTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs) | 수정 |

씬은 바꾸지 않는다. 새 개발용 입력은 기본값(꺼짐)을 쓴다.

## 3. 전체 실행 흐름 및 설계 구조

1. **설정의 복원과 알림** — 저장된 설정으로 만들고, 바뀌면 알린다.
2. **저장 형식** — 설정을 서버의 키로 쓰고 읽는다.
3. **시작과 저장 시점** — 화면과 자동 저장이 모두 연결된 뒤에 첫 확장을 한 번 요청한다. 설정이 바뀌면 다음 저장에 담는다.

만들 때 확장하지 않는 이유는 ADR-001과 같다. 그때는 획득 알림을 받을 화면과 자동 저장이 아직 없어, 얻은 타일이 화면과 저장에서 빠진다.

## 4. 단계별 구현 가이드

### 4.1 설정의 복원과 알림 (흐름 1)

#### `AutoExpansion` 수정

```csharp
public AutoExpansion(HexWorld world, NationEconomy economy, TerritoryExpansion expansion, Func<int, int> pickIndex, bool isEnabled); // 매개변수 추가

/// <summary>자동 확장 설정이 바뀌었음을 알린다.</summary>
public event Action EnabledChanged;

public void ExpandWhileReady(); // private에서 변경
```

생성자: 저장된 설정을 그대로 갖는다. 확장도 알림도 하지 않는다.

`SetEnabled`:

1. 값이 같으면 아무 일도 하지 않는다.
2. 설정을 바꾸고 설정 알림을 낸다.
3. 조건을 채운 만큼 확장한다(`ExpandWhileReady`).

`ExpandWhileReady`의 처리는 그대로다. 꺼져 있으면 아무 일도 하지 않으므로 시작 담당은 설정을 확인하지 않고 부른다.

### 4.2 저장 형식 (흐름 2)

#### `PlayerDataDtos` 수정

```csharp
// PlayerSettingsDto. 읽을 때 무시하던 고정값을 대신한다
[Preserve, JsonProperty("auto_expand", Required = Required.Always)] public bool AutoExpand { get; set; }
```

#### `PlayerSaveData` 수정

```csharp
public PlayerSaveData(int seed, int radius, IReadOnlyList<HexCoord> ownedTiles, double population, double money, IReadOnlyList<DevelopedTile> developedTiles, IReadOnlyList<PlacedFacility> placedFacilities, bool isAutoPlaceEnabled, bool isAutoExpandEnabled); // 매개변수 추가

public bool IsAutoExpandEnabled { get; }

public static PlayerSaveData Capture(HexWorld world, NationEconomy economy, ResourceDevelopment development, NationFacilities facilities, FacilityPlacement placement, AutoExpansion autoExpansion); // 매개변수 추가
```

#### `PlayerDataSerializer` 수정

`TryRead`와 `Write`가 설정을 함께 읽고 쓴다. 없음, null, 다른 형식은 역직렬화 단계에서 거부된다.

### 4.3 시작과 저장 시점 (흐름 3)

#### `PlayerAutoSave` 수정

```csharp
private AutoExpansion _autoExpansion;

public void Bind(HexWorld world, NationEconomy economy, ResourceDevelopment development, NationFacilities facilities, FacilityPlacement placement, AutoExpansion autoExpansion, PlayerDataSaver saver); // 매개변수 추가
```

`Bind`: 자동 확장의 설정 알림도 기존 설정 처리(`OnSettingChanged`)에 연결하고, 파괴될 때 해제한다.

#### `MapBootstrap` 수정

```csharp
[SerializeField] private bool _savedAutoExpand;
private AutoExpansion _autoExpansion; // BeginGame의 지역 변수를 대신한다
```

`TryRestore`: 확장 규칙과 자동 확장도 다른 도메인 객체와 함께 만든다. 자동 확장에는 저장된 설정을 넘긴다. `BeginGame`에서 만들던 코드는 없앤다.

`BeginGame`: 저장 규칙과 자동 저장에 자동 확장을 넘긴다. 연결이 모두 끝나고 입력을 켠 다음, 마지막에 첫 확장을 요청한다(`AutoExpansion.ExpandWhileReady`).

`CreateDevSaveData`: 개발용 설정을 함께 넘긴다.

## 5. 검증 기준 및 테스트 시나리오

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 실행 | 오류 0, 형식 위반 0, 모두 통과 | 컴파일 상태, `dotnet format`, `test run` |
| S-02 | 인구 75, 켜진 설정과 꺼진 설정으로 만들기 | 첫 확장 요청 | 만든 직후에는 1타일이다. 요청하면 켜짐은 3타일, 꺼짐은 1타일이다(AC-005) | EditMode 테스트 |
| S-03 | 꺼진 게임 | 같은 값으로 두 번 켜기 → 끄기 | 설정 알림이 켤 때 1회, 끌 때 1회다 | EditMode 테스트 |
| S-04 | 저장 형식 | 켜짐과 꺼짐을 쓰고 읽기 / `auto_expand` 없음, null, 문자열, 목록 | 값이 유지되고 `auto_place`와 섞이지 않는다 / 모두 읽기 실패(AC-008, EC-005) | EditMode 테스트 |
| S-05 | 가짜 서버, 인구 10 | 저장이 끝난 직후 토글만 켜기 → 3초 대기 → 모두 32초 대기 → 다시 불러오기 | 3초까지 `POST /player` 0회, 30초 저장에 `auto_expand: true`가 담긴다. 다시 시작하면 토글이 켜져 있다(AC-009, AC-010) | C# 실행, 가짜 서버의 기록 |
| S-06 | 가짜 서버, 1타일, 인구 75, `auto_expand: true` | 게임 시작 | 바로 3타일이고 화면의 색과 `다음 확장까지`가 맞다. 3초 안에 `POST /player` 1회이고 3타일이 담긴다(AC-005, AC-009) | C# 실행, 가짜 서버의 기록 |
| S-07 | 가짜 서버가 저장에 500으로 응답, 1타일, 인구 75 | 토글 켜기 → 응답을 200으로 바꾸고 재시도 대기 | 실패하는 동안 3타일과 켜짐이 그대로고, 재시도에 둘 다 담긴다(EC-006) | C# 실행, 가짜 서버의 기록 |
| S-08 | 로그인 생략, 개발용 설정 켜짐, 1타일, 인구 75 | 게임 시작 | 바로 3타일이다(EC-007) | C# 실행 |
| S-09 | Web 빌드, 가짜 서버 | 토글을 켜고 저장된 뒤 새로 고침 | 토글이 켜져 있다(NFR-004) | 브라우저 자동 조작, 가짜 서버의 기록 |
