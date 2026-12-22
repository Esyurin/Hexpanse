# DesignData Design — VS-002 수치를 받지 못하면 알맞게 알리기

Level 2

공유 구조는 개요 문서 `DesignDataDesign.md`를 따른다.

## 1. 기능 개요 및 요구사항

기획 데이터의 실패를 저장 데이터의 실패와 다른 문구로 알린다. 유저가 진행을 잃었다고 오해하지 않게 한다.

- 요구사항: FR-004, FR-007 / EC-004
- 완료 조건: AC-003, AC-005
- 제외: 버튼과 화면 배치의 변경

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- `MapBootstrap`은 기획 데이터와 유저 데이터의 실패를 이미 따로 구분하지만, 화면에는 같은 문구를 보여 준다.
- 불러오는 중의 문구 「저장 데이터를 불러오는 중」이 기획 데이터를 받는 동안에도 나온다.
- 두 버튼과 「다시 시도」의 흐름은 실패 원인과 관계없이 동작한다.
- 정적 폰트에 「게」와 「임」이 없다. 글자는 지금 184개다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerLoadScreen.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerLoadScreen.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| `Assets/_Project/ThirdParty/NotoSansKR/NotoSansKR-Bold SDF.asset` | 수정(글자 2개) |

## 3. 전체 실행 흐름 및 설계 구조

1. **문구** — 폰트에 글자를 더하고, 화면이 기획 데이터의 두 실패를 따로 표시할 수 있게 한다.
2. **연결** — 게임을 시작하는 쪽이 실패한 데이터에 맞는 안내를 고른다.

설계 결정:

- 불러오는 중의 문구는 두 단계 모두 「게임 데이터를 불러오는 중」으로 합친다. 단계마다 문구가 바뀌면 짧은 시간에 깜빡인다.
- 저장 데이터의 실패 문구는 바꾸지 않는다.

## 4. 단계별 구현 가이드

### 4.1 문구 (흐름 1)

#### 폰트 수정 (Unity 에디터 작업)

기존 방식(Economy ADR-003)대로 「게」와 「임」을 더해 정적 아틀라스를 다시 만든다. 기존 글자는 모두 남고 크기는 1024×2048 한 장을 유지한다.

#### `PlayerLoadScreen` 수정

```csharp
private const string LoadingText = "게임 데이터를 불러오는 중"; // 수정
private const string DesignUnavailableText = "게임 데이터를 불러오지 못했습니다.";
private const string DesignUnreadableText = "게임 데이터를 읽을 수 없습니다.";

public void ShowDesignUnavailable();
public void ShowDesignUnreadable();
```

두 메서드는 각자의 문구로 실패를 표시한다(`ShowFailure`).

### 4.2 연결 (흐름 2)

#### `MapBootstrap.LoadAndBeginAsync` 수정

기획 데이터를 받지 못했으면 `PlayerLoadScreen.ShowDesignUnavailable`, 쓸 수 없으면 `PlayerLoadScreen.ShowDesignUnreadable`로 바꾼다. 유저 데이터의 분기는 바꾸지 않는다.

## 5. 검증 기준 및 테스트 시나리오

| # | 실행 조건 | 수행 행동 | 예상 결과 | 확인 방법 |
| --- | --- | --- | --- | --- |
| S-01 | 구현 완료 | 재컴파일, 형식 검사, EditMode 전체 | 오류 0, 위반 0, 전체 통과 | 재컴파일, `dotnet format`, 테스트 실행 |
| S-02 | 폰트 수정 뒤 | 글자표와 아틀라스 확인 | 글자 186개, 기존 184개 포함, 빈 글리프 0, 정적 모드, 1024×2048 한 장. 기존 문구의 너비가 같다 | `script eval` |
| S-03 | 로그인됨. `/tables`가 계속 503 | 기다림. 이어서 정상으로 바꾸고 「다시 시도」 | 약 90초 동안 「게임 데이터를 불러오는 중」이고 버튼이 없다. 그 뒤 「게임 데이터를 불러오지 못했습니다.」와 두 버튼이 보인다. 누르면 게임이 시작된다(AC-003) | `script eval`, 화면 캡처 |
| S-04 | `/tables`가 500 | 게임 씬 열기, 「로그아웃」 | 재시도 없이 같은 안내가 나온다. 로그인 화면이 나오고 저장된 토큰이 없다(AC-003) | `script eval`, 요청 기록 |
| S-05 | `/tables`의 `start_radius`가 0 | 게임 씬 열기 | 「게임 데이터를 읽을 수 없습니다.」(AC-005) | `script eval` |
| S-06 | `/tables`는 정상, `/player`가 ① 500 ② `save_version` 2 | 게임 씬 열기, 정상으로 바꾸고 「다시 시도」 | ① 「저장 데이터를 불러오지 못했습니다.」 ② 「저장 데이터를 읽을 수 없습니다.」 다시 시도하면 `/tables`, `/player` 순서로 다시 받는다(AC-005, EC-004) | `script eval`, 요청 기록 |
