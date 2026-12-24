# Title Screen Design

설계 수준: Level 1

## 1. 기능 개요 및 요구사항

- 게임을 열면 게임 지도 위에 제목과 "게임 시작" 버튼이 있는 타이틀 화면이 나온다. 서버 연결과 자동 로그인은 이 화면에서 한다.
- 저장된 로그인이 있으면 "게임 시작"으로 바로 들어가고, 없으면 로그인 창이 열린다.
- 마지막에 로그인한 이메일을 기기에 저장해 로그인 창에 채운다. 비밀번호는 저장하지 않는다.
- Spec: `Docs/Specs/AuthSpec.md` FR-003, FR-007, FR-011, FR-018. ADR: `Docs/ADR/Auth/003-SessionStorage.md`

## 2. 클래스별 책임

| 클래스 | 책임 |
|---|---|
| [`ConnectionScreen`](../../../Assets/_Project/01_Scripts/Game/Auth/ConnectionScreen.cs) | 타이틀 화면. 연결 상태에 따라 안내, "다시 시도", "게임 시작"을 바꿔 보여 주고 다음 화면을 정한다. |
| [`LoginScreen`](../../../Assets/_Project/01_Scripts/Game/Auth/LoginScreen.cs) | 받은 이메일을 채워 로그인 창을 켠다. 이메일이 있으면 비밀번호 칸부터 입력받는다. |
| [`AuthSession`](../../../Assets/_Project/01_Scripts/Network/AuthSession.cs) | 로그인에 성공했을 때만 이메일을 저장한다. |
| [`PlayerPrefsSessionStore`](../../../Assets/_Project/01_Scripts/Network/PlayerPrefsSessionStore.cs) | refresh token과 이메일을 저장한다. 로그아웃하면 refresh token만 지운다. |

## 3. 설계 원칙

- 배경은 게임 화면을 찍어 어둡게 처리한 그림 한 장(`TitleBackground.png`)이다. 로그인 씬에서 지도를 만들지 않아 첫 화면이 빨리 뜬다. 화면 비율이 달라도 빈 곳이 생기지 않게 화면을 덮도록 늘린다.
- "다른 계정으로 로그인"을 눌러도 새로 로그인하기 전까지 저장된 세션을 지우지 않는다. 잘못 눌렀으면 새로 고쳐 원래 계정으로 시작할 수 있다.
- 플레이 중에 세션이 만료되면 타이틀을 건너뛰고 안내가 있는 로그인 창을 바로 보여 준다.
