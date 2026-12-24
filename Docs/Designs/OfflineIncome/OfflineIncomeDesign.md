# OfflineIncome Design (개요)

Level 2

## 1. 기능 개요

게임을 끈 동안 쌓인 돈을 다시 접속할 때 지급하고 팝업으로 알린다. 이 문서는 VS 문서들이 공유하는 구조만 정리한다.

- Spec: `Docs/Specs/OfflineIncomeSpec.md` (Approved)
- ADR: `Docs/ADR/OfflineIncome/001-OfflineIncomeGrant.md` (Accepted)
- Tasks: `Docs/Tasks/OfflineIncomeTasks.md`

## 2. 기존 코드 분석

확인된 사실 (2026-12-22, 구현 전):

- 서버의 `GET /player`는 `data`와 `offline_seconds`를 준다. `offline_seconds`는 마지막 저장부터 지난 초이고 0 이상의 정수다. 새 계정은 0이다.
- 서버의 `constants`에 `offline_max_hours`(8)와 `offline_efficiency`(1)가 있다. 클라이언트는 아직 읽지 않는다.
- `PlayerDataSerializer.TryRead`는 응답에서 `data`만 읽는다. `PlayerSaveData`는 저장할 게임 상태만 담고, 저장할 때도 쓰인다.
- `NationEconomy.IncomePerSecond`에는 인구, 개발한 자원, 시장과 광산의 효과가 들어 있다. `ResourceDevelopment`와 `NationFacilities`를 만들 때 각 효과가 경제에 반영된다.
- 돈은 `NationEconomy`만 바꾼다. 늘리는 길은 시간 반영뿐이고, 그때 농장의 인구도 늘어난다.
- `MapBootstrap.BeginGame`은 화면, 자동 저장, 입력을 차례로 연결한 뒤 마지막에 첫 자동 확장을 요청한다. 로그인을 생략하면 자동 저장을 연결하지 않는다.
- `PlayerDataSaver`는 즉시 저장 요청을 표시만 해 두고 프레임 끝에 한 번 보낸다.
- 정적 폰트에 간, 대, 리, 분, 쌓, 안, 운, 최가 없다.

## 3. 목표 구조와 상태 소유권

```mermaid
classDiagram
    class MapBootstrap {
        한 번 계산, 지급, 저장 요청
    }
    class PlayerLoadResult {
        저장 데이터, 경과 시간
    }
    class GameDesignData {
        기획 수치 묶음
    }
    class OfflineIncomeConfig {
        <<Domain>>
        상한, 효율
    }
    class OfflineIncome {
        <<Domain>>
        받을 돈
    }
    class NationEconomy {
        <<Domain>>
        돈, 초당 수입
    }
    class PlayerAutoSave {
        즉시 저장
    }
    MapBootstrap --> PlayerLoadResult : 경과 시간
    MapBootstrap --> OfflineIncome : 계산
    MapBootstrap --> NationEconomy : 수입 조회, 지급
    MapBootstrap --> PlayerAutoSave : 즉시 저장 요청
    GameDesignData --> OfflineIncomeConfig
    OfflineIncome --> OfflineIncomeConfig
```

- 돈은 계속 `NationEconomy`만 소유한다. `OfflineIncome`은 계산 결과를 담는 값이고 상태를 바꾸지 않는다.
- 경과 시간은 저장할 게임 상태가 아니므로 `PlayerSaveData`에 넣지 않는다.

## 4. VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 다시 접속하면 쌓인 돈 받기 | `OfflineIncomeDesign_VS001.md` | 구현 완료 |
| VS-002 얼마를 받았는지 팝업으로 알기 | `OfflineIncomeDesign_VS002.md` | 구현 완료 |
