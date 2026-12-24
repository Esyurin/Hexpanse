# 처음부터 시작 설계

설계 수준: Level 2

## 1. 기능 개요 및 요구사항

- 설정 창의 "처음부터 시작"을 누르면 한 번 더 확인한 뒤 진행을 모두 지우고 새 지도에서 시작한다. 되돌릴 수 없다.
- 새 시드와 초기 데이터는 서버가 새 계정과 같은 방법으로 만든다(`POST /player/reset`).
- 요청이 실패하면 진행은 그대로 남고 게임과 저장이 이어진다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Game/PlayerData/ResetProgressPanel.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/ResetProgressPanel.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSaver.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSaver.cs) | 수정 |

## 3. 실행 흐름

1. `ResetProgressPanel`이 확인을 받고 초기화를 요청한다(`PlayerDataSaver.ResetProgressAsync`).
2. 진행 중인 저장이 있으면 끝날 때까지 기다린다. 늦게 도착한 저장이 초기화한 데이터를 덮어쓰지 않게 하기 위해서다. 기다리는 동안 새로 저장하지 않는다.
3. 성공하면 저장을 멈추고 게임 씬을 다시 불러온다. 씬이 새 데이터를 받아 처음처럼 시작한다.
4. 실패하면 저장을 다시 시작하고 안내와 버튼을 보여 준다.

## 4. 검증

- EditMode: 성공하면 더 저장하지 않음, 진행 중인 저장 뒤에 요청, 실패 뒤 저장 재개와 재시도, 멈추면 취소.
- Play 모드(가짜 서버): 실패 응답 뒤 진행 유지, 성공 뒤 새 시드와 영토 1칸으로 시작.
