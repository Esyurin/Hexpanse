# PlayerData Design (개요)

Level 2

## 1. 기능 개요

로그인한 계정의 지도, 영토, 인구, 돈을 서버에 저장하고 다시 접속하면 이어서 플레이하게 한다. 저장 형식과 통신 규칙은 `Hexpanse.Network`에 두고, 화면과 조립은 `Hexpanse.Game`이 맡는다. 이 문서는 VS 문서들이 공유하는 구조만 정리한다.

- Spec: `Docs/Specs/PlayerDataSpec.md` (Approved)
- ADR: `Docs/ADR/PlayerData/001-LoadInGameScene.md`, `002-SaveScheduling.md`, `003-SeedIssuance.md` (모두 Accepted)
- 기존 ADR: `Docs/ADR/Auth/001-LoginSceneSeparation.md`, `002-NetworkLayerStructure.md`, `004-ErrorResponseContract.md`
- Tasks: `Docs/Tasks/PlayerDataTasks.md`

제외 범위: 기획 데이터(HEX-5), 자원과 시설의 저장(HEX-6, HEX-7), 오프라인 수익(HEX-16), 동시 플레이 병합.

## 2. 기존 코드 분석

확인된 사실 (2026-12-22, `feature/player-data` 브랜치, VS-001 구현 전 기준. 이후 상태는 각 VS 문서 2장을 따른다):

- `MapBootstrap.Start`는 로그인 여부를 확인한 뒤 고정 시드와 개발용 저장 데이터 입력으로 지도와 경제를 만들고 뷰를 연결한다. 데이터가 거부되면 오류를 남기고 지도 입력을 끈다.
- 도메인은 저장된 값으로 복원하는 방법을 이미 제공하고, 잘못된 값은 `ArgumentException`으로 거부한다. 좌표가 계산 범위를 넘으면 `OverflowException`이 난다. 반지름은 필요하면 스스로 늘린다.
- `AuthSession`은 토큰을 담은 GET과 POST를 보내고 만료된 토큰을 갱신한다. 세션이 끝나면 401을 돌려주며, 플레이 중 만료는 `SessionExpiryHandler`가 로그인 씬으로 보낸다.
- `Hexpanse.Network`는 `Hexpanse.Domain`과 `UniTask`를 참조하고 Newtonsoft.Json을 쓴다.
- 서버의 `GET /player`는 저장된 줄이 없으면 `data`에 `{}`를 준다. `POST /player`는 받은 JSON을 그대로 저장한다. 두 요청 모두 데이터베이스 오류를 500으로 응답한다.
- 테이블 `player_data`의 기본 키는 `user_id`이고 `data`(jsonb)의 기본값은 `{}`다.

## 3. 목표 구조와 상태 소유권

| 구분 | 폴더 | 네임스페이스 |
| --- | --- | --- |
| 저장 데이터와 통신 | `Assets/_Project/01_Scripts/Network/` | `Hexpanse.Network` |
| 불러오기 화면과 자동 저장 연결 | `Assets/_Project/01_Scripts/Game/PlayerData/` | `Hexpanse.Game.PlayerData` |
| 조립 | `Assets/_Project/01_Scripts/Game/Map/` | `Hexpanse.Game.Map` |
| 테스트 | `Assets/_Project/01_Scripts/Tests/EditMode/Network/` | `Hexpanse.Tests.EditMode.Network` |

```mermaid
classDiagram
    class MapBootstrap {
        불러오기·복원·시작 순서
    }
    class PlayerLoadScreen {
        가림막과 안내
    }
    class PlayerDataLoader {
        <<Network>>
        요청과 결과 구분
    }
    class PlayerDataSerializer {
        <<Network static>>
        JSON 변환
    }
    class PlayerDataSaver {
        <<Network>>
        저장 시점과 재시도 규칙
    }
    class PlayerAutoSave {
        도메인 알림 전달
        실패 안내
    }
    class SaveAndLogoutButton {
        저장 뒤 로그아웃
        실패했을 때의 선택
    }
    class PlayerSaveData {
        <<Network>>
        저장된 상태의 값
    }
    class StartupRetry {
        <<Network>>
    }
    class AuthSession {
        <<Network>>
    }
    MapBootstrap --> PlayerLoadScreen : 표시
    MapBootstrap --> PlayerDataLoader : 불러오기
    MapBootstrap --> PlayerSaveData : 복원에 사용
    MapBootstrap --> PlayerAutoSave : 연결
    MapBootstrap --> PlayerDataSaver : 생성
    PlayerAutoSave --> PlayerDataSaver : 변경 알림·판단 요청
    SaveAndLogoutButton --> PlayerAutoSave : 마지막 저장
    PlayerDataSaver --> AuthSession : POST /player
    PlayerDataSaver --> PlayerDataSerializer : 쓰기
    PlayerDataLoader --> AuthSession : GET /player
    PlayerDataLoader --> StartupRetry : 자동 재시도
    PlayerDataLoader --> PlayerDataSerializer : 응답 읽기
    PlayerDataSerializer --> PlayerSaveData : 생성
```

상태 소유권:

- 플레이 중의 지도, 영토, 인구, 돈은 도메인이 소유한다. `PlayerSaveData`는 불러오거나 저장하는 순간의 값이며, 플레이 중 상태의 원본이 아니다.
- 바뀐 내용이 있는지, 저장에 실패한 상태인지는 `PlayerDataSaver`가 소유한다. 복원에 성공한 뒤에만 만들고 게임 씬이 끝나면 멈춘다.
- 저장 형식(JSON 키, 버전)은 `Hexpanse.Network` 안에서만 안다. 도메인과 `Hexpanse.Game`은 모른다.
- 시드는 서버만 발급한다. 클라이언트는 새 시드를 만들지 않는다.
- 씬의 고정 시드와 개발용 저장 데이터 입력은 에디터에서 로그인을 생략했을 때만 쓴다.

## 4. VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 서버가 준 지도에서 시작하기 | `PlayerDataDesign_VS001.md` | 구현 완료(서버 배포 대기) |
| VS-002 진행을 저장하고 이어서 플레이하기 | `PlayerDataDesign_VS002.md` | 구현 완료 |
| VS-003 불러오지 못하면 다시 시도하거나 로그아웃하기 | `PlayerDataDesign_VS003.md` | 구현 완료 |
| VS-004 저장하고 로그아웃하기 | `PlayerDataDesign_VS004.md` | 설계 완료 |
