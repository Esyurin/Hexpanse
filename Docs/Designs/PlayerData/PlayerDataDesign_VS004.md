# PlayerData Design — VS-004 저장하고 로그아웃하기

Level 2

공유 구조는 개요 문서 `PlayerDataDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

로그아웃하기 전에 최신 상태를 저장하고, 저장하지 못하면 유저가 고르게 한다.

- 요구사항: FR-008 / EC-004, EC-008 / NFR-002
- 완료 조건: AC-010
- 시작 조건: 플레이 중 로그아웃 버튼을 누름
- 정상 동작: 바뀐 내용이 있으면 "저장 중"을 표시하고 저장한 뒤 로그인 화면으로 간다. 바뀐 내용도 진행 중인 저장도 없으면 바로 간다.
- 제외: 탭을 닫을 때의 저장(보장하지 않음), 로그아웃 취소하고 게임으로 돌아가기(요구사항에 없음)

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- `PlayerDataSaver`는 매 프레임의 `Tick`에서 저장할지 정하고, 요청을 한 번에 하나만 보낸다. 요청을 보내는 순간의 상태를 담으며, 실패하면 10초 뒤 다시 저장한다. 세션이 끝나거나 씬이 끝나면 멈춘다.
- 플레이 중에는 수입 때문에 바뀐 내용이 거의 항상 있다. 저장 요청을 기다리는 동안에도 계속 생긴다.
- `LogoutButton`은 저장하지 않고 세션을 지운 뒤 로그인 씬을 연다. 게임 화면의 로그아웃 버튼과 불러오기 실패 화면의 로그아웃 버튼에 붙어 있다.
- `MapPointerInput`은 포인터가 UI 위에 있으면 누르기와 줌을 시작하지 않는다. 화면을 덮는 UI로 지도 조작을 막을 수 있다.
- 유니티 UI는 마지막에 누른 버튼을 선택된 상태로 두어, 화면이 덮여 있어도 Enter 키로 다시 누를 수 있다.
- 로그인을 생략하면 `PlayerAutoSave`에 저장 규칙이 연결되지 않는다.
- 새 문구의 글자는 폰트에 이미 있다.

생성·수정 파일:

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSaver.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSaver.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/SaveAndLogoutButton.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/SaveAndLogoutButton.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Auth/LogoutButton.cs`](../../../Assets/_Project/01_Scripts/Game/Auth/LogoutButton.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs`](../../../Assets/_Project/01_Scripts/Tests/EditMode/Network/PlayerDataSaverTests.cs) | 수정 |
| `Assets/_Project/00_Scenes/SampleScene.unity` | 수정(저장 화면, 로그아웃 버튼) |

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
flowchart TD
    A[로그아웃 버튼] --> Q{바뀐 내용이나 진행 중인 저장이 있나}
    Q -->|없음| L[로그인 화면]
    Q -->|있음| W[저장 중 표시]
    W --> P{진행 중인 요청}
    P -->|있음| E[끝날 때까지 기다림]
    E --> C{저장할 내용이 남았나}
    C -->|없음| L
    C -->|있음| S[최신 상태 저장]
    P -->|없음| S
    S -->|성공| L
    S -->|실패| F[안내와 두 버튼]
    W -->|10초 지남| F
    F -->|다시 시도| Q
    F -->|저장하지 않고 로그아웃| L
```

1. **마지막 저장** — 저장 규칙이 기다림, 전송, 10초 제한을 처리하고 성공 여부를 알린다.
2. **로그아웃 화면** — 저장하는 동안 조작을 막고, 결과에 따라 로그아웃하거나 고르게 한다.

설계 결정:

- 마지막 저장도 저장 규칙 안에서 처리한다. 요청을 한 번에 하나만 보내는 규칙과 바뀐 내용의 유무를 `PlayerDataSaver`만 알기 때문이다.
- 마지막 저장을 위해 보낸 요청이 성공하면 끝난 것으로 본다. 그 요청을 기다리는 동안 생긴 수입은 저장하지 않는다. 수입이 계속 생겨 끝없이 저장하는 일을 막는다.
- 앞선 요청이 실패로 끝나도 마지막 저장은 바로 보낸다. 자동 저장의 10초 재시도를 기다리지 않는다.
- 10초가 지나도 진행 중인 요청은 취소하지 않는다. 늦게 성공하면 그만큼 저장된 것이고, 「다시 시도」를 누르면 그 요청이 끝난 뒤 최신 상태를 저장한다. 고르는 동안 자동 저장의 재시도도 계속된다.
- 저장하는 동안 세션이 끝나면 실패로 알리지 않는다. 기존 만료 처리가 로그인 화면으로 보낸다.
- 저장할 내용이 없어도 화면을 먼저 덮는다. 로그인 화면으로 바뀌기 전까지 한 프레임 동안 "저장 중"이 보일 수 있지만 받아들인다.
- 로그아웃 버튼은 한 번 누르면 다시 누를 수 없게 한다. 이후에는 로그아웃하거나 두 버튼 중 하나를 고르는 길만 있다.

## 4. 단계별 구현 가이드

### 4.1 마지막 저장 (흐름 1)

#### `PlayerDataSaver` 수정

```csharp
private const double FinalSaveTimeLimitSeconds = 10d;

private UniTaskCompletionSource<bool> _finalSave;
private double _finalSaveDeadlineSeconds;

public void Stop(); // 수정
private void CompleteFinalSave(bool isSaved);
private async UniTaskVoid SaveAsync(); // 수정
public UniTask<bool> SaveFinalAsync();
public void Tick(); // 수정
```

`_finalSave`는 기다리는 마지막 저장이 있을 때만 값이 있다.

`Stop`: 요청을 취소한 뒤, 기다리는 마지막 저장이 있으면 취소로 끝낸다.

`CompleteFinalSave`: 기다리는 마지막 저장이 없는 상태로 바꾼 뒤 결과를 알린다. 결과를 받은 쪽이 바로 다시 저장을 요청할 수 있으므로 이 순서를 지킨다.

`SaveAsync`: 요청을 보내기 전에 이 요청이 어느 마지막 저장을 위한 것인지 기억한다. 응답을 반영한 뒤(`ApplyResponse`), 그 마지막 저장을 아직 기다리는 중이면 성공 여부로 끝낸다(`CompleteFinalSave`). 앞서 보낸 자동 저장이나 시간이 지난 마지막 저장의 응답은 지금 기다리는 마지막 저장을 끝내지 않는다.

`SaveFinalAsync`: 바뀐 내용도 진행 중인 요청도 없으면 바로 성공을 돌려준다. 아니면 지금부터 10초를 기한으로 정하고 결과를 기다리게 한다. 전송은 다음 판단에서 한다.

`Tick`:

1. 멈췄으면 끝낸다.
2. 기다리는 마지막 저장의 기한이 지났으면 실패로 끝낸다(`CompleteFinalSave`). 이후 평소 규칙으로 돌아간다.
3. 요청이 진행 중이면 끝낸다.
4. 바뀐 내용이 없으면, 기다리는 마지막 저장이 있을 때 성공으로 끝낸다(`CompleteFinalSave`). 앞선 요청에 모두 담긴 경우다. 어느 쪽이든 저장하지 않고 끝낸다.
5. 기다리는 마지막 저장이 있거나 평소 규칙으로 저장할 때가 됐으면 저장한다(`SaveAsync`).

#### EditMode 테스트

확인할 내용은 5장 S-01~S-06이다.

### 4.2 로그아웃 화면 (흐름 2)

#### `LogoutButton` 수정

```csharp
public static void LogOut(); // 수정
```

저장한 뒤에도 같은 처리를 쓰도록 공개한다. 동작은 바꾸지 않는다.

#### `PlayerAutoSave` 수정

```csharp
public UniTask<bool> SaveFinalAsync();
```

저장 규칙이 연결되지 않았으면 바로 성공을, 아니면 마지막 저장의 결과를 돌려준다(`PlayerDataSaver.SaveFinalAsync`).

#### `SaveAndLogoutButton` 생성

네임스페이스는 `Hexpanse.Game.PlayerData`다.

```csharp
[RequireComponent(typeof(Button))]
public sealed class SaveAndLogoutButton : MonoBehaviour
{
    private const string SavingText = "저장 중";
    private const string FailureText = "저장하지 못했습니다.";

    [SerializeField] private PlayerAutoSave _autoSave;
    [SerializeField] private GameObject _savingScreen;
    [SerializeField] private TMP_Text _statusText;
    [SerializeField] private GameObject _failureButtons;
    [SerializeField] private Button _retryButton;

    private async UniTaskVoid SaveAndLogOutAsync();
    private void Awake();
}
```

`SaveAndLogOutAsync`:

1. 저장 중임을 표시하고, 실패했을 때의 버튼을 끄고, 화면을 덮는다.
2. 마지막 저장의 결과를 기다린다(`PlayerAutoSave.SaveFinalAsync`).
3. 저장했으면 로그아웃한다(`LogoutButton.LogOut`).
4. 저장하지 못했으면 안내로 바꾸고 버튼을 켠다.

`Awake`: 로그아웃 버튼을 누르면 버튼을 더 누를 수 없게 한 뒤 시작하고(`SaveAndLogOutAsync`), 「다시 시도」를 누르면 다시 시작하게 한다(`SaveAndLogOutAsync`).

#### 게임 씬 수정 (Unity 에디터 작업)

- `Hud` 아래, `PlayerLoadScreen` 바로 앞에 `LogoutSavingScreen`을 만들고 꺼 둔다. 화면 전체를 덮고 클릭을 받는 `Image`이며, 색은 `PlayerLoadScreen`과 같고 불투명도는 0.9다.
- 그 아래에 안내 글자와 `LogoutFailureButtons`를 `PlayerLoadScreen`과 같은 위치에 둔다. 버튼은 `RetrySaveButton`(「다시 시도」)과 `LogoutWithoutSavingButton`(「저장하지 않고 로그아웃」)이고, 뒤쪽에는 기존 `LogoutButton`을 붙인다.
- 게임 화면의 로그아웃 버튼에서 `LogoutButton`을 떼고 `SaveAndLogoutButton`을 붙인 뒤 참조를 연결한다.

## 5. 검증 기준 및 테스트 시나리오

확인 도구는 `PlayerDataDesign_VS001.md` 5장과 같다. Web 빌드는 브라우저 자동화로 열고, 배포 서버로 가는 요청을 가로채 가짜로 응답한다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 바뀐 내용과 진행 중인 요청이 없음 | 마지막 저장 | 바로 성공하고 요청은 0회다 | EditMode 테스트 |
| S-02 | 바뀐 내용이 있음. ① 평소 ② 저장에 실패해 재시도를 기다리는 중 | 마지막 저장 | 기다리지 않고 1회 보내고 성공한다. 응답을 기다리는 동안 바뀐 내용이 생겨도 더 보내지 않는다 | EditMode 테스트 |
| S-03 | 요청이 진행 중. ① 그 뒤 바뀐 내용이 있음 ② 없음 ③ 그 요청이 실패 | 마지막 저장 | ①③ 끝난 뒤 최신 상태로 1회 더 보내고, 그 응답으로 성공한다 ② 더 보내지 않고 성공한다 | EditMode 테스트 |
| S-04 | 0, 400, 503 응답 | 마지막 저장, 이어서 정상 응답으로 다시 | 실패를 알린다. 다시 하면 바로 보내고 성공한다 | EditMode 테스트 |
| S-05 | ① 응답이 없음 ② 앞선 요청이 6초 뒤 끝나고 마지막 요청은 응답이 없음 | 마지막 저장, 10초가 지난 뒤 내용을 바꾸고 다시 | 처음부터 10초에 실패한다. 다시 하면 진행 중인 요청이 끝난 뒤 최신 상태를 보낸다. 늦은 응답이 두 번째 결과를 끝내지 않는다 | EditMode 테스트 |
| S-06 | 응답을 기다리는 중 ① 401과 갱신 거부 ② 멈춤 | 마지막 저장 | 취소로 끝나고 실패를 알리지 않는다 | EditMode 테스트 |
| S-07 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 | 오류 0, 위반 0, 전체 통과 | 재컴파일, `dotnet format`, 테스트 실행 |
| S-08 | 로그인하고 플레이 중. `/player` 응답을 1초 늦춤 | 로그아웃, 이어서 다시 로그인 | 1초 동안 「저장 중」이 보이고, 지도 클릭, 드래그, 휠과 Enter 키가 효과가 없다. `POST /player`는 1회고 로그인 화면이 나온다. 다시 로그인하면 영토와 인구가 같다(AC-010) | `script eval`, 화면 캡처, 요청 기록 |
| S-09 | `/player` 저장의 응답을 20초 늦춤 | 로그아웃, 「저장하지 않고 로그아웃」, 다른 계정으로 로그인하고 늦은 응답의 시각이 지날 때까지 기다림 | 약 10초 뒤 「저장하지 못했습니다.」와 두 버튼이 보인다. 새 계정의 상태와 안내는 바뀌지 않는다(AC-010, AC-013) | `script eval`, 화면 캡처 |
| S-10 | 저장이 503 | 로그아웃, 「다시 시도」, 서버를 정상으로 바꾸고 「다시 시도」 | 실패 안내가 두 번 나오고, 정상이 되면 저장한 뒤 로그인 화면이 나온다(AC-010) | `script eval`, 요청 기록 |
| S-11 | 저장이 503 | 로그아웃, 「저장하지 않고 로그아웃」 | 로그인 화면이 나오고 저장된 토큰이 없다. 다른 계정으로 로그인하면 그 계정의 데이터로 시작한다(AC-010) | `script eval`, 요청 기록 |
| S-12 | ① 인구가 0이라 바뀐 내용이 없음 ② 로그인 생략 | 로그아웃 | 바로 로그인 씬을 연다. ②는 로그인 씬이 곧바로 새 게임으로 넘긴다. 로그아웃이 보낸 요청은 0회다 | `script eval`, 요청 기록 |
| S-13 | ① 저장 중. `/player`가 401이고 갱신이 401 ② 불러오기 실패 화면 | 로그아웃 | ① 만료 안내가 있는 로그인 화면이 나온다 ② 저장 요청 없이 안내 없는 로그인 화면이 나온다 | `script eval` |
| S-14 | Web 빌드. 가로챈 요청 | 로그인, 확장, 새로고침, 로그아웃 | 확장하면 토큰을 담은 `POST /player`가 나간다. 새로고침하면 저장한 영토로 시작한다. 401이면 갱신한 토큰으로 다시 보낸다. 로그아웃하면 저장한 뒤 로그인 화면이 나온다(NFR-002) | 브라우저 자동화, 화면 캡처 |
| S-15 | `[수동 확인]` 서버 배포(T-003) 뒤, Web 빌드, 실제 계정 | 가입, 플레이, 새로고침, 로그아웃, 다시 로그인 | 진행이 이어진다(NFR-002) | 사용자가 확인 |
