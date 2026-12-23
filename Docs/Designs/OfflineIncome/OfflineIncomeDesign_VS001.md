# OfflineIncome Design — VS-001 다시 접속하면 쌓인 돈 받기

Level 2

공유 구조는 개요 문서 `OfflineIncomeDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

게임을 시작할 때 서버가 잰 경과 시간으로 돈을 계산해 한 번 지급하고, 바로 저장한다.

- 요구사항: FR-001~005 / EC-001~008 / NFR-001, NFR-002
- 완료 조건: AC-001~005, AC-006의 지급과 즉시 저장 부분, AC-009의 지급 부분
- 정상 동작: HUD의 돈에 보상이 바로 들어 있다. 받은 돈이 없으면 아무 일도 없다.
- 제외: 팝업, 시간 표기, 폰트(VS-002). 서버와 저장 형식은 바꾸지 않는다.

## 2. 기존 코드 분석 및 변경 범위

기존 구조는 개요 2장과 같다. 이 VS에만 해당하는 사실:

- 시험용 기획 데이터(`TestDesignData`)에는 `offline_max_hours`만 있고 `offline_efficiency`가 없다.
- 유저 데이터 테스트의 응답 본문 중 일부에는 `offline_seconds`가 없다. 필수가 되므로 더해야 한다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Economy/OfflineIncomeConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/OfflineIncomeConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Economy/OfflineIncome.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/OfflineIncome.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/GameDesignData.cs`](../../../Assets/_Project/01_Scripts/Network/GameDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerLoadResult.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerLoadResult.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataLoader.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataLoader.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/OfflineIncomeTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/OfflineIncomeTests.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/TestDesignData.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/TestDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataParserTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/DesignDataParserTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataLoaderTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSerializerTests.cs) | 수정 |

씬은 바꾸지 않는다. 새 개발용 입력은 코드의 기본값을 쓴다.

## 3. 전체 실행 흐름 및 설계 구조

1. **기획 수치 읽기** — 상한과 효율을 도메인 설정으로 바꾼다. 잘못되면 게임을 시작하지 않는다.
2. **경과 시간 읽기** — 유저 데이터 응답에서 경과 초를 읽어 불러온 결과에 담는다.
3. **계산과 지급** — 도메인을 복원하고 화면과 자동 저장을 연결한 뒤, 받을 돈을 한 번 계산해 경제에 더하고 즉시 저장을 요청한다.

불러오기에 실패해 다시 시도하면 1번부터 새로 진행한다. 지급은 게임이 시작될 때만 하므로 앞서 받은 응답의 시간은 쓰이지 않는다(EC-005).

지급은 첫 자동 확장 요청보다 먼저 한다. 저장된 상태의 수입으로 계산한다는 규칙(FR-004)이 확장 규칙과 상관없이 지켜진다.

## 4. 단계별 구현 가이드

### 4.1 기획 수치 읽기 (흐름 1)

#### `OfflineIncomeConfig` 생성

```csharp
namespace Hexpanse.Domain.Economy
{
    /// <summary>오프라인 수익의 상한과 효율. 생성할 때 검증하고 이후 바뀌지 않는다.</summary>
    public sealed class OfflineIncomeConfig
    {
        public OfflineIncomeConfig(double maxHours, double efficiency);

        /// <summary>돈이 쌓이는 최대 시간.</summary>
        public double MaxHours { get; }

        /// <summary>켜 두었을 때의 수입에 곱하는 비율. 1이면 100%다.</summary>
        public double Efficiency { get; }

        private static void ValidateAmount(double amount, string paramName);
    }
}
```

`ValidateAmount`: 0 이상의 유한한 수가 아니면 인자 예외를 낸다. NaN도 걸러지도록 허용 범위 안인지로 판정한다.

생성자: 두 값을 검증하고(`ValidateAmount`) 갖는다.

#### `GameDesignData` 수정

```csharp
public GameDesignData(MapConfig map, EconomyConfig economy, ExpansionConfig expansion, DevelopmentConfig development, FacilityConfig facilities, OfflineIncomeConfig offlineIncome); // 매개변수 추가

public OfflineIncomeConfig OfflineIncome { get; }
```

#### `DesignDataParser` 수정

```csharp
private const string OfflineMaxHoursKey = "offline_max_hours";
private const string OfflineEfficiencyKey = "offline_efficiency";
```

`Convert`: 다른 상수와 같은 방법으로 두 값을 찾아 설정을 만든다(`OfflineIncomeConfig` 생성자). 없거나 잘못된 값은 기존 예외 처리로 전체가 거부된다.

#### `MapBootstrap` 수정 (개발용 수치)

```csharp
[SerializeField, Header("Offline Income")] private double _offlineMaxHours = 8d;
[SerializeField] private double _offlineEfficiency = 1d;
```

`CreateDevDesignData`: 씬의 상한과 효율로 만든 설정을 함께 넘긴다(`OfflineIncomeConfig` 생성자).

시험용 기획 데이터에 `offline_efficiency`를 더한다. 쓰지 않는 상수를 무시하는지 계속 확인하도록 `milestone_tiles_1`도 더하고, 주석을 지금 내용에 맞춘다.

### 4.2 경과 시간 읽기 (흐름 2)

#### `PlayerDataDtos` 수정

```csharp
// PlayerResponseDto
[Preserve, JsonProperty("offline_seconds", Required = Required.Always)] public int OfflineSeconds { get; set; }
```

서버가 정수로 주므로 정수로 받는다. 없음, null, 정수로 바꿀 수 없는 값은 역직렬화 단계에서 거부된다.

#### `PlayerDataSerializer` 수정

```csharp
public static bool TryRead(string responseBody, out PlayerSaveData saveData, out int offlineSeconds); // 매개변수 추가
```

`TryRead`:

1. 두 결과를 비운다.
2. 응답을 역직렬화한다. 형식이 틀리거나 응답 또는 저장 데이터가 비어 있거나 버전이 다르면 거짓을 돌려준다.
3. 기존 순서대로 영토, 자원, 시설을 읽고 저장 데이터를 만든다.
4. 경과 초를 넘기고 참을 돌려준다. 음수도 그대로 넘긴다. 의미는 계산하는 쪽이 정한다.

#### `PlayerLoadResult` 수정

```csharp
public PlayerLoadResult(PlayerLoadStatus status, PlayerSaveData saveData, int offlineSeconds); // 매개변수 추가

/// <summary>마지막 저장부터 지난 시간. 서버가 잰다.</summary>
public int OfflineSeconds { get; }
```

#### `PlayerDataLoader` 수정

`LoadAsync`: 성공하면 읽은 경과 초를 결과에 담는다(`PlayerDataSerializer.TryRead`, `PlayerLoadResult` 생성자). 실패한 결과에는 0을 담는다.

기존 테스트의 `TryRead` 호출에 새 매개변수를, 응답 본문에 `offline_seconds`를 더한다.

### 4.3 계산과 지급 (흐름 3)

#### `OfflineIncome` 생성

```csharp
namespace Hexpanse.Domain.Economy
{
    /// <summary>게임을 끈 동안 번 돈의 계산 결과. 지급은 하지 않는다 (OfflineIncome ADR-001).</summary>
    public readonly struct OfflineIncome
    {
        private const double SecondsPerHour = 3600d;

        /// <param name="elapsedSeconds">서버가 잰 경과 시간. 0보다 작으면 0으로 본다.</param>
        /// <param name="incomePerSecond">복원한 상태의 초당 돈 수입.</param>
        public OfflineIncome(OfflineIncomeConfig config, double elapsedSeconds, double incomePerSecond);

        /// <summary>받을 돈.</summary>
        public double Money { get; }
    }
}
```

생성자: 경과 시간을 0과 상한 시간 사이로 맞춘 다음, 초당 수입과 효율을 곱해 받을 돈으로 갖는다.

#### `NationEconomy` 수정

```csharp
/// <summary>시간 반영과 별개로 번 돈을 더한다.</summary>
public void Earn(double amount);
```

`Earn`: 돈을 더하고 돈 알림을 낸다. 인구와 수입은 바뀌지 않는다.

#### `PlayerAutoSave` 수정

```csharp
/// <inheritdoc cref="PlayerDataSaver.RequestImmediateSave"/>
public void RequestImmediateSave();
```

`RequestImmediateSave`: 저장 규칙이 연결돼 있으면 즉시 저장을 요청한다. 로그인을 생략하면 연결되지 않으므로 아무 일도 하지 않는다. 기존의 마지막 저장과 같은 방식이다.

#### `MapBootstrap` 수정 (지급)

```csharp
[SerializeField, Min(0)] private int _savedOfflineSeconds; // 개발용 저장 데이터 입력 옆에 둔다

private void GrantOfflineIncome(int offlineSeconds);
private void BeginGame(int offlineSeconds); // 매개변수 추가
```

`GrantOfflineIncome`:

1. 기획 수치, 경과 시간, 지금의 초당 수입으로 받을 돈을 계산한다(`OfflineIncome` 생성자).
2. 받을 돈이 0이면 끝낸다. 처음 접속한 계정이 시작하자마자 저장하지 않게 한다(EC-001).
3. 경제에 더하고(`NationEconomy.Earn`) 즉시 저장을 요청한다(`PlayerAutoSave.RequestImmediateSave`).

`BeginGame`: 기존 연결을 모두 끝내고 불러오기 화면을 숨긴 다음, 첫 자동 확장을 요청하기 직전에 지급한다(`GrantOfflineIncome`).

`LoadAndBeginAsync`: 로그인을 생략했으면 개발용 경과 시간을, 아니면 불러온 결과의 경과 시간을 게임 시작에 넘긴다(`BeginGame`).

## 5. 검증 기준 및 테스트 시나리오

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 실행 | 오류 0, 형식 위반 0, 모두 통과 | 컴파일 상태, `dotnet format`, `test run` |
| S-02 | 초당 수입 10, 상한 8시간, 효율 1과 0.5 | 0초, 1시간, 8시간, 10시간, -5초로 계산 | 효율 1에서 0, 36,000, 288,000, 288,000, 0이고, 효율 0.5에서 절반이다(AC-001, AC-003, EC-006) | EditMode 테스트 |
| S-03 | 상한 또는 효율이 0, -1, NaN, 무한대 | 설정 만들기 | 0은 만들어지고 받을 돈이 0이다. 나머지는 인자 예외다 | EditMode 테스트 |
| S-04 | 개발한 나무와 시설 4종, 인구 100 | 초당 수입으로 1시간을 계산해 더하기 | 돈이 초당 수입 × 3,600만큼 늘고, 인구, 타일 수, 초당 수입이 그대로다. 돈 알림은 1회, 인구 알림은 0회다(AC-002) | EditMode 테스트 |
| S-05 | 기획 데이터 | 두 상수를 바꿔 읽기 / 각각 없애기, -1로 바꾸기 | 바꾼 값이 설정에 들어 있다 / 읽기 실패와 이유가 나온다(AC-004) | EditMode 테스트 |
| S-06 | 유저 데이터 응답 | `offline_seconds`가 10, -5 / 없음, null, `"x"`, 목록 | 10과 -5가 그대로 결과에 담긴다 / 읽기 실패다(AC-003) | EditMode 테스트 |
| S-07 | 가짜 서버, 농장과 시장, 개발한 나무가 있고 자동 확장이 꺼진 계정, 경과 3,600초 | 게임 시작 → 3초 대기 | `POST /player`가 1회다. 그 본문의 돈에서 저장된 돈을 뺀 값이 저장된 상태의 초당 수입 × 3,600 이상이고, 넘는 만큼이 초당 수입 1초분보다 적다. HUD의 돈이 도메인 값과 같고 타일 수가 그대로다(AC-002, AC-005) | C# 실행, 가짜 서버의 기록 |
| S-08 | S-07에서 저장된 본문을 가짜 서버가 그대로 돌려주고 경과 0초 | 게임 씬을 다시 불러오기 | 돈이 저장된 값 이상이고, 넘는 만큼이 불러온 뒤 흐른 시간의 수입 이내다. 3초 안에 `POST /player` 0회다(AC-005, AC-006) | C# 실행, 가짜 서버의 기록 |
| S-09 | 가짜 서버가 저장에 500으로 응답, 경과 1시간 | 게임 시작 → 응답을 200으로 바꾸고 재시도 대기 | 약 10초 뒤의 재시도 본문에서 늘어난 돈이 초당 수입 × 3,600 이상이고, 넘는 만큼이 시작 뒤 흐른 시간의 수입 이내다(EC-004) | C# 실행, 가짜 서버의 기록 |
| S-10 | 가짜 서버가 기획 데이터에서 `offline_efficiency`를 뺌 | 게임 시작 | 기획 데이터를 읽을 수 없다는 안내가 나오고 `GET /player`는 0회다(AC-004) | C# 실행, 화면 캡처 |
| S-11 | 로그인 생략, 인구 100, 돈 0, 개발용 경과 시간 3,600 / 0 | 게임 시작 | 돈이 7,200 이상 7,300 미만이다 / 100 미만이다. 서버 요청은 0회다(AC-009) | C# 실행, 가짜 서버의 기록 |
| S-12 | 구현 완료 | 계산 결과 타입을 만드는 곳과 효율을 읽는 곳 검색 | 만드는 곳은 `Game/`에서 `MapBootstrap` 한 곳이고, 효율을 곱하는 코드는 `Domain/`에만 있다(NFR-001, NFR-002) | 코드 검색 |
| S-13 | 가짜 서버가 첫 `GET /player`에 400으로 응답 | 안내가 나오면 응답을 경과 3,600초의 200으로 바꾸고 다시 시도 | 안내가 자동 재시도 없이 나온다. 다시 시도한 뒤 늘어난 돈이 S-07의 범위 안이고 `POST /player`는 1회다(EC-005) | C# 실행, 가짜 서버의 기록 |
| S-14 | 가짜 서버, 1타일, 인구 75, 자동 확장 켜짐, 경과 3,600초 | 게임 시작 → 3초 대기 | 3타일이 되고, 늘어난 돈이 1.5 × 3,600 = 5,400 이상 5,402 미만으로 저장된다. `POST /player`는 1회다(EC-007) | C# 실행, 가짜 서버의 기록 |
