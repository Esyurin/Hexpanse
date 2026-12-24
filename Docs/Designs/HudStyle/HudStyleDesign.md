# HudStyle Design

Level 2

## 1. 기능 개요 및 요구사항

게임 화면과 로그인 화면의 UI에 어두운 석판과 금색 글자 스타일을 입히고, 로그아웃을 설정 창으로 옮긴다(HEX-14). 자동 확장과 자동 자원 강화 토글, 배속 버튼은 화면 왼쪽 자원 목록 아래에 둔다. 업적 버튼과 창은 [AchievementsDesign.md](../Achievements/AchievementsDesign.md)를 따른다.

- 금색은 돈, "확장 가능", 살 수 있는 시설, 주요 버튼, 제목에만 쓴다. 나머지 글자는 밝은 회색이다.
- 설정 창이 열려 있는 동안 지도와 뒤의 버튼은 눌리지 않는다. 수입과 저장은 계속된다.
- 자동 시설 건설과 자동 배치 토글은 건설 목록 아래에 둔다. 필요한 특수 시설이 없는 자동 토글은 글자가 회색이고 시설 이름을 함께 보여 준다.
- 건설 목록은 `시설`, `특수`, `행사` 탭으로 나눈다. 탭을 바꾸면 목록의 맨 위부터 보여 준다. 수도 카드는 탭과 상관없이 맨 위에 고정한다.
- 제외: 돈 카운트업, 아이콘, 소리.

## 2. 기존 코드 분석 및 변경 범위

확인된 사실:

- `MapPointerInput`은 포인터가 UI 위에 있으면 지도 입력을 무시한다. 화면을 덮는 이미지로 지도와 뒤의 버튼을 막을 수 있다.
- UI Kit은 저장소에 커밋하지 않는다. 씬은 스프라이트를 GUID로만 참조하므로, 패키지를 가져오지 않은 환경에서는 석판과 테두리 그림이 빠진다.

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Game/Settings/SettingsPanel.cs`](../../../Assets/_Project/01_Scripts/Game/Settings/SettingsPanel.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Expansion/ExpansionHudView.cs`](../../../Assets/_Project/01_Scripts/Game/Expansion/ExpansionHudView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs) | 수정 |

씬은 `SampleScene`, `LoginScene`을 바꾼다. 정적 폰트 `NotoSansKR-Bold SDF`에 `설정닫기`를 추가하고, 같은 글자를 담은 `NotoSerifKR-Bold SDF`와 `HEXPANSE`만 담은 `Cinzel-Bold SDF`를 만든다. UI 문구에 새 글자를 쓰면 두 Noto 폰트에 모두 추가한다. `NotoSerifKR-Bold SDF`에는 영문 소문자가 없다.

## 3. 전체 실행 흐름 및 설계 구조

색을 바꾸는 판단은 이미 문구나 버튼 상태를 정하는 뷰가 맡고, 색 값은 씬에서 정한다. 설정 창은 열고 닫기만 한다. 로그아웃의 동작은 기존 컴포넌트가 그대로 맡는다.

1. 상단 수치판의 확장 문구가 바뀔 때 글자색도 바뀐다.
2. 살 수 있는지가 바뀔 때 시설 버튼의 글자색도 바뀐다.
3. "설정"을 누르면 창이 열리고 "닫기"를 누르면 닫힌다.

## 4. 단계별 구현 가이드

### 4.1 확장 문구와 시설 버튼의 색

```csharp
// ExpansionHudView
[SerializeField] private Color _readyColor = Color.white;
[SerializeField] private Color _remainingColor = Color.white;

// FacilityBuyButton
[SerializeField] private Color _purchasableLabelColor = Color.white;
[SerializeField] private Color _unavailableLabelColor = Color.white;
```

문구나 누를 수 있는 상태를 바꾸는 자리에서 색을 함께 바꾼다.

### 4.2 설정 창

```csharp
public sealed class SettingsPanel : MonoBehaviour
{
    [SerializeField] private GameObject _content;
    [SerializeField] private Button _openButton;
    [SerializeField] private Button _closeButton;

    private void Awake();
}
```

시작할 때 열기 버튼과 닫기 버튼에 내용을 켜고 끄는 동작을 연결한다. 컴포넌트는 항상 켜진 `Hud/SettingsPanel`에 붙이고, 꺼 둔 자식 `Content`에 화면을 덮는 이미지와 창을 둔다. 형제 순서는 `SettingsPanel`, `OfflineIncomePopup`, `LogoutSavingScreen`, `PlayerLoadScreen`이다.

해상도 버튼은 지도를 그리는 세로 픽셀 수를 바꾼다. 누를 때마다 자동, 1080p, 900p, 720p, 540p 순서로 바뀐다.

- Web에서는 창의 크기를 페이지가 정하므로 창을 바꾸지 않고 URP의 렌더 배율(`renderScale`)을 바꾼다. 배율은 고른 높이를 화면 높이로 나눈 값이고, 자동은 1이다(`RenderResolution.GetScale`).
- 글자와 버튼은 배율과 상관없이 화면 크기대로 그려 언제나 또렷하다.
- 화면 높이가 바뀌면 배율을 다시 계산해 고른 해상도를 유지한다.
- 고른 값은 기기의 성능에 맞춘 것이라 서버가 아니라 `PlayerPrefs`에 기억한다.
- 내용이 꺼져 있어도 시작할 때 적용하도록 `ResolutionSetting`을 `Hud/SettingsPanel`에 붙인다. 에디터에서 Play를 끝내면 에셋의 배율을 되돌린다.

### 4.3 씬 스타일

| 요소 | 구성 |
| --- | --- |
| 버튼 | `03 Buttons/bg` 위에 `03 Buttons/frame`을 `Sliced`로 얹는다. 모서리 장식이 높이에 맞게 줄어들도록 `Pixels Per Unit Multiplier`를 `176 / 버튼 높이`로 둔다. 버튼의 상태 색은 테두리에 적용한다. |
| 패널, 카드, 알림, 창 | 어두운 단색 판 위에 `04 info panel/frame-08`을 `Sliced`로 얹고 판의 끝선에 딱 맞춘다. 누르는 것(석판 버튼)과 담는 것(단색 판)이 구별되고, 비율이 달라도 모서리 장식이 늘어나지 않는다. |
| 살 수 있는 건설 카드 | 지금 살 수 있으면 테두리에 금색 빛(`FrameGlow`)을 켜고 1.6초 주기로 밝기를 바꾼다. 수도와 시설 카드에 똑같이 쓴다. 렌더러의 알파만 바꿔 카드의 레이아웃을 다시 계산하지 않는다. |
| 입력 칸 | 단색 테두리와 어두운 안쪽. 글자를 읽기 쉽게 그림을 쓰지 않는다. |
| 배치 안내 | 화면 아래 가운데 한 줄에 시설 이름, 미리보기, 자동 배치, 취소를 둔다. |
| 글꼴 | 게임 제목은 Cinzel, 제목·버튼·안내 문구는 Noto Serif KR, 계속 바뀌는 상단 숫자와 입력 칸, 타일 위 글자는 Noto Sans KR |
| 저장 실패 안내 | 미니맵 오른쪽 |
| 영토를 빼앗김 알림 | 미니맵 오른쪽 위. 여러 개면 뒤에 어두운 카드를 두 장까지 겹친다 |
| 상단 한 줄, 자원 목록, 건설 카드 | [시설 확장 설계](../Materials/FacilityExpansionDesign.md)의 화면 배치를 따른다 |

### 4.4 레이아웃과 구분선

- 줄이나 열로 놓이는 내용은 좌표를 적지 않고 `HorizontalLayoutGroup`, `VerticalLayoutGroup`으로 놓는다. 크기는 자식의 `LayoutElement`가 정하고, 배경판과 테두리는 `Ignore Layout`으로 뺀다.
  - 가로: 상단 줄, 건설 탭, 자원 한 줄, 건설 카드, 배치 안내, 창의 버튼 묶음, 비밀번호 줄
  - 세로: 자원 목록, 자동 확장과 자동 자원 강화 토글과 배속 버튼, 건설 목록, 카드의 글자, 설정·오프라인 수익·처음부터 시작·로그인 창
- 화면의 큰 덩어리(상단 줄, 자원 패널, 자동 토글 묶음, 건설 목록, 배치 안내, 알림)는 화면 가장자리에 앵커로 고정한다.
- 설정 창과 오프라인 수익 창의 높이는 `ContentSizeFitter`가 내용에 맞춘다.
- 구분선은 두께 2의 금색 선이고, 성격이 다른 내용 사이에만 둔다. 제목 아래와 상단 줄의 항목 사이는 진하게(60% 이상), 자원 줄 사이와 카드의 아이콘 옆처럼 되풀이되는 곳은 옅게(약 25%) 그린다. 창의 닫기 위에도 옅은 선을 둔다.

## 5. 검증 기준 및 테스트 시나리오

모두 Play 모드에서 가상 클릭과 상태 조회, 화면 캡처로 확인한다.

| ID | 조건과 행동 | 예상 결과 |
| --- | --- | --- |
| S-01 | 인구가 확장 비용보다 많거나 적은 상태로 시작한다 | "확장 가능"은 금색, "다음 확장까지 N"은 밝은 회색 |
| S-02 | 돈 150으로 시작한다 | 농장만 금색, 나머지 시설은 어두운 회색 |
| S-03 | "설정"을 누르고 지도 위치를 클릭한다 | 창이 열리고 인구와 영토가 그대로다 |
| S-04 | 개척소를 지은 뒤 화면 왼쪽에서 자동 확장을 켠다 | 토글이 켜지고 영토가 자동으로 넓어진다 |
| S-05 | "닫기"를 누른다 | 창이 닫히고 게임이 이어진다 |
| S-06 | 저장이 실패하는 서버에서 창의 로그아웃을 누른다 | 저장 실패 화면이 창을 가리고 버튼 두 개가 보인다 |
| S-07 | 시설을 골라 놓을 수 있는 타일을 가리킨다 | 배치 안내 한 줄에 이름, 미리보기, 버튼 두 개가 겹치지 않는다 |
| S-08 | 건설 목록에서 탭을 차례로 누른다 | 고른 카테고리의 카드만 보이고 목록이 맨 위에서 시작한다 |
| S-08 | 8시간 자리를 비운 데이터로 접속한다 | 팝업 창에 받은 돈이 금색으로 보인다 |
| S-09 | 회원가입에서 짧은 비밀번호로 제출한다 | 창 아래에 안내 문구가 겹치지 않고 보인다 |
| S-10 | EditMode 테스트와 형식 검사를 실행한다 | 모두 통과 |
| S-11 | 창에서 해상도를 누른다 | 값이 바뀌고 렌더 배율이 고른 높이에 맞는다. 글자는 그대로 또렷하다 |
