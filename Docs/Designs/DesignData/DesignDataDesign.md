# DesignData Design (개요)

Level 2

## 1. 기능 개요

게임을 시작할 때 서버에서 기획 데이터를 받아 도메인 설정으로 바꿔 쓴다. 이 문서는 VS 문서들이 공유하는 구조만 정리한다.

- Spec: `Docs/Specs/DesignDataSpec.md` (Approved)
- ADR: `Docs/ADR/DesignData/001-DomainConfigConversion.md`, `002-LoadEveryGameStart.md` (Accepted)
- Tasks: `Docs/Tasks/DesignDataTasks.md`

## 2. 기존 코드 분석

확인된 사실 (2026-12-22, `feature/design-data` 브랜치, 구현 전):

- `MapBootstrap`은 씬의 값으로 `MapConfig`, `EconomyConfig`, `ExpansionConfig`를 만든다. 로그인했으면 `PlayerDataLoader`로 유저 데이터를 불러와 복원하고, 실패하면 `PlayerLoadScreen`에 이유별 안내와 버튼을 보여 준다. 「다시 시도」는 처음부터 다시 불러온다.
- 세 도메인 설정은 만들 때 스스로 검증하고, 잘못된 값이면 `ArgumentException`을 던진다. `MapConfig`는 등장 규칙이 비어 있어도 받아들인다.
- `HexWorld.Restore`는 저장된 반지름이 시작 반지름보다 작으면 시작 반지름까지 넓힌다.
- `StartupRetry`는 일시 오류(0, 502, 503, 504)를 약 90초까지 다시 보낸다. `IServerTransport`는 토큰 없는 요청을 보낼 수 있다. 앱의 전송 객체는 `AuthServices` 안에만 있다.
- 서버의 `/tables`는 테이블 목록이 비어 있어 `{"version":1,"tables":{}}`를 준다. 공개 키로 읽고, 데이터베이스 오류를 약속한 형식으로 바꾸지 않는다.
- 서버의 초기 데이터는 코드에 고정한 시작 반지름 4를 쓴다.

## 3. 목표 구조와 상태 소유권

```mermaid
classDiagram
    class MapBootstrap {
        받기·복원·시작 순서
    }
    class DesignDataLoader {
        <<Network>>
        요청과 결과 구분
    }
    class DesignDataParser {
        <<Network static>>
        JSON을 도메인 설정으로 변환
    }
    class GameDesignData {
        <<Network>>
        도메인 설정 묶음
    }
    class PlayerDataLoader {
        <<Network>>
    }
    MapBootstrap --> DesignDataLoader : 먼저 받기
    MapBootstrap --> PlayerDataLoader : 이어서 불러오기
    MapBootstrap --> GameDesignData : 보관하고 사용
    DesignDataLoader --> StartupRetry : 자동 재시도
    DesignDataLoader --> IServerTransport : GET /tables
    DesignDataLoader --> DesignDataParser : 응답 읽기
    DesignDataParser --> GameDesignData : 생성
```

- 수치의 원본은 서버의 테이블이다. 기획상의 원본인 「경제·성장 밸런스 설계서」를 고치면 테이블도 함께 고친다.
- 받은 수치는 `MapBootstrap`이 게임 씬이 살아 있는 동안만 들고 있다. 바뀌지 않는 값이다.
- JSON 키는 `Hexpanse.Network` 안에서만 안다.
- 씬의 수치는 에디터에서 로그인을 생략했을 때만 쓴다.

## 4. VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 서버가 준 수치로 게임 시작하기 | `DesignDataDesign_VS001.md` | 구현 완료(서버 배포 대기) |
| VS-002 수치를 받지 못하면 알맞게 알리기 | `DesignDataDesign_VS002.md` | 구현 완료 |
| VS-003 새 계정도 서버의 시작 반지름으로 시작하기 | `DesignDataDesign_VS003.md` | 구현 완료(서버 배포 대기) |
