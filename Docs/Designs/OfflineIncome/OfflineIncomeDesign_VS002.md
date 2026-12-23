# OfflineIncome Design — VS-002 얼마를 받았는지 팝업으로 알기

Level 2

공유 구조는 개요 문서 `OfflineIncomeDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

1분 넘게 비웠다가 접속하면 비운 시간과 받은 돈을 팝업으로 알린다. 확인을 누르면 게임을 이어 간다.

- 요구사항: FR-006~008 / EC-001~003 / NFR-002, NFR-003
- 완료 조건: AC-006~010
- 정상 동작: 지급과 저장은 팝업과 상관없이 이미 끝나 있다. 팝업이 떠 있는 동안에도 수입과 저장은 계속된다.
- 제외: 카운트업과 UI Kit 스타일(HEX-14). 배경은 단색이다.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실 (VS-001 구현 뒤의 코드):

- `MapBootstrap.GrantOfflineIncome`이 게임을 시작할 때 한 번 계산하고 지급한다. 받을 돈이 0이면 바로 끝난다.
- `MapPointerInput`은 포인터가 UI 위에 있으면 클릭, 드래그, 줌, 타일 미리보기를 무시한다. 화면을 덮는 이미지 하나로 지도와 뒤의 버튼이 모두 막힌다. `LogoutSavingScreen`이 같은 방식을 쓴다.
- 정적 폰트에 `간대리분쌓안운최`가 없다. 나머지 글자는 있다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Economy/OfflineIncome.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/OfflineIncome.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/OfflineIncomeFormat.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/OfflineIncomeFormat.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/OfflineIncomePopup.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/OfflineIncomePopup.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Economy/OfflineIncomeTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Economy/OfflineIncomeTests.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/PlayerData/OfflineIncomeFormatTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/PlayerData/OfflineIncomeFormatTests.cs) | 생성 |
| `Assets/_Project/00_Scenes/SampleScene.unity`, `NotoSansKR-Bold SDF.asset` | 수정 |

## 3. 전체 실행 흐름 및 설계 구조

1. **알릴지 판정** — 계산 결과가 비운 시간, 상한 초과 여부, 알릴지 여부를 함께 갖는다. 화면은 조건을 계산하지 않는다(NFR-002).
2. **표기와 팝업** — 시간, 돈, 상한을 글자로 바꿔 보여 주고 확인을 누르면 닫는다.
3. **지급 뒤에 표시** — 돈을 더하고 저장을 요청한 다음 팝업을 띄운다.

## 4. 단계별 구현 가이드

### 4.1 알릴지 판정 (흐름 1)

#### `OfflineIncome` 수정

```csharp
private const double MinAnnouncedSeconds = 60d;
private const double MinAnnouncedMoney = 1d;

/// <summary>자리를 비운 시간. 상한을 적용하지 않은 값이다.</summary>
public double ElapsedSeconds { get; }

/// <summary>상한을 넘어 그만큼은 받지 못했다.</summary>
public bool IsCapped { get; }

/// <summary>유저에게 알릴 만큼 오래 비웠고 받을 돈도 있다.</summary>
public bool ShouldAnnounce { get; }
```

생성자: 받을 돈과 함께 비운 시간(0보다 작으면 0)과 상한을 넘었는지를 갖는다. 상한과 같으면 넘지 않은 것이다.

`ShouldAnnounce`: 비운 시간과 받을 돈이 모두 기준 이상이면 참이다.

### 4.2 표기와 팝업 (흐름 2)

#### `OfflineIncomeFormat` 생성

```csharp
namespace Hexpanse.Game.PlayerData
{
    public static class OfflineIncomeFormat
    {
        private const long SecondsPerMinute = 60;
        private const long MinutesPerHour = 60;

        private static string FormatDuration(double elapsedSeconds);
        public static string FormatElapsed(double elapsedSeconds);
        public static string FormatMoney(double money);
        public static string FormatCap(double maxHours);
    }
}
```

`FormatDuration`: 분 미만을 버리고 시간과 분으로 나눈다. 1시간이 안 되면 분만, 분이 0이면 시간만 쓴다.

`FormatElapsed`, `FormatMoney`, `FormatCap`: Spec 5.3의 문구를 만든다. 시간은 `FormatDuration`으로, 돈은 HUD와 같은 표기로 쓴다. 상한 시간은 소수점 뒤의 0을 뺀다.

#### `OfflineIncomePopup` 생성

```csharp
namespace Hexpanse.Game.PlayerData
{
    public sealed class OfflineIncomePopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text _elapsedText;
        [SerializeField] private TMP_Text _moneyText;
        [SerializeField] private TMP_Text _capText;
        [SerializeField] private Button _confirmButton;

        public void Show(OfflineIncome income, double maxHours);
        private void Awake();
    }
}
```

`Show`: 세 문구를 채우고(`OfflineIncomeFormat`), 상한 안내는 상한을 넘었을 때만 켠 다음 팝업을 켠다.

`Awake`: 확인 버튼을 누르면 팝업을 끄도록 연결한다. 처음 켜질 때 한 번 실행된다.

#### 폰트와 씬 (Unity 에디터 작업)

- `간대리분쌓안운최`를 정적 폰트에 더한다. 절차는 `ExpansionDesign_VS002.md` 4.2와 같다.
- `Hud` 아래, `LogoutSavingScreen` 바로 앞에 꺼진 `OfflineIncomePopup`을 둔다. 다른 HUD 버튼은 덮고 불러오기 화면과 저장 화면보다는 뒤에 있다. 화면 전체를 덮는 이미지(`LogoutSavingScreen`과 같은 색)가 뒤의 조작을 막는다.
- 가운데에 `ElapsedText`(48), `MoneyText`(64), `CapText`(32), `ConfirmButton`을 차례로 둔다. 상한 안내가 꺼져도 나머지 위치는 그대로다.

### 4.3 지급 뒤에 표시 (흐름 3)

#### `MapBootstrap` 수정

```csharp
[SerializeField] private OfflineIncomePopup _offlineIncomePopup;
```

`GrantOfflineIncome`: 돈을 더하고 즉시 저장을 요청한 다음, 알릴 결과면 팝업을 띄운다(`OfflineIncomePopup.Show`).

## 5. 검증 기준 및 테스트 시나리오

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 실행 | 오류 0, 형식 위반 0, 모두 통과 | 컴파일 상태, `dotnet format`, `test run` |
| S-02 | 상한 8시간, 효율 1 | 59초와 60초, 받을 돈 0, 0.6, 1.2, 600으로 계산 | 60초 이상이고 1 이상일 때만 알린다(AC-006) | EditMode 테스트 |
| S-03 | 상한 8시간 | 8시간, 8시간 1초 | 1초 넘었을 때만 상한 초과이고 비운 시간은 실제 값이다(AC-007) | EditMode 테스트 |
| S-04 | 표기 | 1분, 45분, 59분 59초, 2시간, 10시간 5분, 정수 최댓값 | Spec 5.3의 표기다(AC-007) | EditMode 테스트 |
| S-05 | 로그인 생략, 소유 2타일, 돈 5,000, 경과 10시간 5분 | 게임 시작 | 세 문구가 모두 나오고 글자가 빠지거나 겹치지 않는다(AC-007, AC-008, AC-009) | 화면 캡처 |
| S-06 | S-05의 팝업 | 가상 마우스로 수도, 농장 버튼, 자동 확장 토글 누르기 → 확인 → 수도와 농장 버튼 누르기 | 확인 전에는 인구, 선택, 토글이 그대로고 돈은 늘어난다. 확인 뒤에는 닫히고 인구가 1 늘고 배치 모드가 켜진다(AC-008) | 가상 입력, C# 실행 |
| S-07 | 로그인 생략, 경과 59초 / 60초 | 게임 시작 | 돈만 늘고 팝업이 없다 / 팝업이 나오고 상한 안내는 없다(AC-006) | C# 실행 |
| S-08 | 가짜 서버, 경과 1시간 | 게임 시작 → 확인을 누르지 않고 경과 5초로 다시 불러오기 | 팝업이 뜬 동안 받은 돈이 저장된다. 다시 불러오면 그 돈에서 이어지고 팝업이 없다(EC-002, EC-003) | C# 실행, 가짜 서버의 기록 |
| S-09 | 가짜 서버, 경과 10분 | 확인 → 로그아웃 | 저장한 뒤 로그인 씬으로 간다 | 가상 입력, 가짜 서버의 기록 |
| S-10 | Web 빌드, 가짜 서버, 경과 10시간 5분 | 로그인 → 확인 | 팝업의 글자가 모두 나오고 저장된 돈에 보상이 들어 있다. 확인을 누르면 닫힌다(AC-010, NFR-003) | 브라우저 자동 조작, 화면 캡처, 가짜 서버의 기록 |
