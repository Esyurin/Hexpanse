# Auth Design (개요)

Level 2

## 1. 기능 개요

이메일과 비밀번호로 가입·로그인한 뒤 게임을 시작한다. 세션과 통신 규칙은 `Hexpanse.Network`에 두고, 화면과 씬 이동은 `Hexpanse.Game`이 맡는다. 이 문서는 VS 문서들이 공유하는 구조만 정리한다.

- Spec: `Docs/Specs/AuthSpec.md` (Approved)
- ADR: `Docs/ADR/Auth/001-LoginSceneSeparation.md`, `002-NetworkLayerStructure.md`, `003-SessionStorage.md`, `004-ErrorResponseContract.md` (모두 Accepted)
- 기존 ADR: `Docs/ADR/Economy/003-HudFramework.md`
- Tasks: `Docs/Tasks/AuthTasks.md`

제외 범위: 유저 데이터 저장(HEX-4), 기획 데이터(HEX-5), 화면 스타일, 비밀번호 찾기, 게스트·소셜 로그인.

## 2. 기존 코드 분석

확인된 사실 (2026-12-22, `feature/auth` 브랜치, VS-001 구현 전 기준. 이후 상태는 각 VS 문서 2장을 따른다):

- 빌드 씬은 `SampleScene` 하나다. 씬의 루트는 `Main Camera`, `Directional Light`, `Global Volume`, `Map`, `Hud`이고 `EventSystem`은 없다.
- `MapBootstrap.Start`가 지도, 경제, 확장을 만들고 뷰를 연결한다. 저장 데이터가 거부되면 `MapPointerInput`을 끄고 끝나며, 연결되지 않은 뷰와 `EconomyTicker`는 아무 일도 하지 않는다.
- `Hexpanse.Network`에는 스크립트가 없다. asmdef는 `Hexpanse.Domain`과 `UniTask`를 참조한다. `Hexpanse.Game`은 `Hexpanse.Network`와 `UniTask`를 이미 참조한다.
- `Hexpanse.Tests.EditMode`는 `Hexpanse.Network`와 `UniTask`를 참조하지 않고, 미리 컴파일된 DLL은 목록에 적은 것만 쓴다.
- `com.unity.nuget.newtonsoft-json` 3.2.2가 간접 의존성으로 설치돼 있다.
- 입력은 Input System만 쓴다. Play를 시작할 때 도메인을 다시 불러온다.
- `http://127.0.0.1:8000` 요청은 지금의 Player 설정에서 거부되지 않고 시작된다. 서버가 꺼져 있어 응답은 확인하지 못했다.
- 서버(배포된 버전)의 로그인은 성공하면 `email`, `access_token`, `refresh_token`을, 틀린 정보면 401을 준다. 그 밖의 인증 오류는 500이다.

## 3. 목표 구조와 상태 소유권

| 구분 | 폴더 | 네임스페이스 |
| --- | --- | --- |
| 통신과 세션 | `Assets/_Project/01_Scripts/Network/` | `Hexpanse.Network` |
| 화면과 조립 | `Assets/_Project/01_Scripts/Game/Auth/` | `Hexpanse.Game.Auth` |
| 테스트 | `Assets/_Project/01_Scripts/Tests/EditMode/Network/` | `Hexpanse.Tests.EditMode.Network` |

```mermaid
classDiagram
    class LoginScreen {
        입력·잠금·안내
        게임 씬 열기
    }
    class MapBootstrap {
        진입 확인
        게임 시작
    }
    class AuthServices {
        <<static>>
        앱에서 하나뿐인 세션
    }
    class AuthSession {
        <<Network>>
        토큰
    }
    class IServerTransport {
        <<Network interface>>
    }
    class UnityWebRequestTransport {
        <<Network>>
    }
    LoginScreen --> AuthServices : 세션·진입 조건
    LoginScreen --> AuthSession : 로그인
    MapBootstrap --> AuthServices : 진입 조건
    AuthServices --> AuthSession : 생성·보관
    AuthServices --> UnityWebRequestTransport : 생성
    AuthSession --> IServerTransport : 요청
    UnityWebRequestTransport ..|> IServerTransport
```

상태 소유권:

- `AuthSession`이 토큰을 소유한다. 토큰은 밖으로 내보내지 않고, 다른 클래스는 로그인 여부만 조회한다.
- `AuthServices`가 `AuthSession` 인스턴스를 하나만 만들고 씬이 바뀌어도 유지한다. 게임에 들어갈 수 있는지의 판단도 여기 한 곳이다.
- `LoginScreen`은 요청 중인지만 소유한다. 비밀번호를 필드에 따로 보관하지 않는다.
- 지도와 경제의 상태는 게임 씬이 소유한다. 씬을 떠나면 사라진다(ADR-001).

## 4. VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 로그인해서 게임 시작하기 | `AuthDesign_VS001.md` | 구현 완료 |
| VS-002 가입하고 바로 플레이하기 | `AuthDesign_VS002.md` | 구현 완료 |
| VS-003 서버가 깨어날 때까지 기다리기 | `AuthDesign_VS003.md` | 구현 완료 |
| VS-004 자동 로그인과 로그아웃 | `AuthDesign_VS004.md` | 구현 완료 |
| VS-005 만료된 토큰을 갱신하고 이어 가기 | `AuthDesign_VS005.md` | 구현 완료 |
| 타이틀 화면과 이메일 기억 | `TitleScreenDesign.md` | 구현 완료 |
