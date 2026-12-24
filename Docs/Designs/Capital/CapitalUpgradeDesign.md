# CapitalUpgrade Design

Level 2

## 1. 기능 개요 및 요구사항

돈과 자원으로 수도 레벨을 올려 인구를 더 빨리 늘리고, 레벨에 따라 지을 수 있는 시설을 늘린다.

- 레벨을 올리는 비용은 `기본 비용 × 증가율^(레벨 - 1)`이다. 레벨의 상한은 없다.
- 돈과 함께 자원을 쓴다. 9레벨까지는 레벨마다 자원이 하나씩 더해지고, 새 자원은 그 앞 레벨에서 열린 시설이 만든다.
- 한번 쓰기 시작한 자원은 계속 쓰고, 레벨마다 1.5배로 늘어난다.

| 올릴 레벨 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 더해지는 자원 | 밀 20 | 목재 20 | 석재 30 | 철 30 | 생선 60 | 가죽 90 | 도구 120 | 지식 60 |

- 레벨마다 클릭과 시설로 얻는 인구가 늘어난다. 배율은 `1 + 보너스 × (레벨 - 1)`로 더한다. 돈 수입에는 곱하지 않는다.
- 시설마다 필요한 수도 레벨이 있다. 잠긴 시설의 버튼은 숨기지 않고 필요한 레벨을 보여 준다.
- 수도 타일의 클릭은 인구를 늘리는 데 쓰므로 업그레이드는 화면 아래 버튼으로 한다.
- 수도 레벨이 없는 기존 저장 데이터는 이미 지은 시설을 모두 지을 수 있는 가장 낮은 레벨로 시작한다.
- 해금 레벨이 나중에 올라도 이미 지은 시설은 그대로 일한다.

| 기획 데이터 | 값 |
| --- | --- |
| `constants.capital_base_cost` | 150 |
| `constants.capital_cost_rate` | 2.5 |
| `constants.capital_population_bonus` | 0.1 |
| `constants.capital_(자원)_start_level`, `_base_cost`, `_cost_rate` | 위 표. 자원마다 세 값이고, 시작 레벨부터 계속 쓴다. 증가율은 모두 1.5다 |
| `facilities.unlock_level` | [시설 확장 설계](../Materials/FacilityExpansionDesign.md)의 표 |

## 2. 변경 범위

| 파일 | 구분 |
| --- | --- |
| [`Assets/_Project/01_Scripts/Domain/Capital/CapitalConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Capital/CapitalConfig.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Capital/CapitalMaterialCost.cs`](../../../Assets/_Project/01_Scripts/Domain/Capital/CapitalMaterialCost.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Capital/NationCapital.cs`](../../../Assets/_Project/01_Scripts/Domain/Capital/NationCapital.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityConfig.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/GameDesignData.cs`](../../../Assets/_Project/01_Scripts/Network/GameDesignData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Capital/CapitalUpgradeButton.cs`](../../../Assets/_Project/01_Scripts/Game/Capital/CapitalUpgradeButton.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Capital/CapitalMaterialCostSettings.cs`](../../../Assets/_Project/01_Scripts/Game/Capital/CapitalMaterialCostSettings.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Capital/CapitalTooltipFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Capital/CapitalTooltipFormat.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilitySettings.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilitySettings.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |

수도 카드는 돈을 첫 줄에 쓰고, 자원이 3종을 넘으면 글자를 줄여 한 줄에 3개씩 열을 맞춘다(`BuildCardView.FormatGrid`). 8종이면 3줄이라 카드 높이는 136이다. 툴팁은 비용을 한 줄에 4개씩 쓴다(`MaterialFormat.FormatCost`).

`SampleScene`의 `Hud`에 `CapitalUpgradeButton`을 두고 아래쪽 버튼 줄을 다시 배치한다. 버튼 글꼴 `NotoSerifKR-Bold SDF`에 새 글자를 추가한다. `NotoSansKR-Bold SDF`는 아틀라스가 가득 차서, 툴팁 본문은 이미 들어 있는 글자로 쓴다.

서버 저장소는 `facilities.unlock_level` 열과 `constants` 세 줄을 추가하고, 새 계정의 데이터에 `capital_level: 1`을 넣는다. 새 값이 없으면 게임을 시작하지 않으므로 **서버의 기획 데이터를 새 클라이언트보다 먼저 배포한다.** 이전 클라이언트는 모르는 열과 키를 무시하므로 먼저 바꿔도 된다.

## 3. 실행 흐름

레벨, 비용, 배율은 `NationCapital`이 소유한다. 해금은 `NationFacilities`가 판정하므로 버튼이 아닌 길로도 잠긴 시설을 놓을 수 없다.

1. `MapBootstrap`은 경제 다음, 시설보다 먼저 수도를 만든다. 저장된 레벨이 없으면 지은 시설에서 구한다(`FacilityConfig.GetRequiredCapitalLevel`).
2. 버튼을 누르면 그때까지의 시간을 이전 배율로 반영하고(`EconomyTicker.ApplyElapsed`) 업그레이드한다(`NationCapital.TryUpgrade`).
3. 수도는 돈을 쓰고 레벨을 올린 뒤 기본 클릭의 배율을 넘기고(`NationEconomy.SetClickRate`) 알린다(`LevelChanged`).
4. `NationFacilities`가 가장 먼저 알림을 받아 인구를 늘리는 시설의 효과를 다시 계산한다. 그래서 뒤에 알림을 받는 뷰가 무엇을 조회해도 새 값이다.
5. 버튼과 툴팁이 새 레벨과 해금 상태를 보여 주고, `PlayerAutoSave`는 바로 저장한다.

시설 효과를 조회하면 배율이 적용된 값이 나온다. 그래서 툴팁, 배치 미리보기, 실제 증가량이 모두 같다.

## 4. 수치 근거

`Tools/BalanceSimulation/balance_sim.py`로 시드 8개를 비교했다. 표의 광산 시각은 가장 늦은 시드의 값이다.

| 구성 | 타일 수 1 / 5 / 15 / 30분 | 광산을 처음 사는 시각 |
| --- | --- | --- |
| 업그레이드 없음 | 4 / 20 / 44 / 76 | 382초 |
| 150 × 2.5, +10% (선택) | 4 / 22 / 63 / 126 | 318초 |
| 150 × 2.5, +20% | 4 / 25 / 83 / 168 | 286초 |

- 처음 5분의 속도는 거의 그대로고, 해금이 있어도 광산을 더 일찍 산다.
- 15분 뒤의 속도는 기존 목표(40 / 80타일)보다 빠르다. 후반에 남던 돈을 인구로 바꾸는 효과다.

자원 비용의 증가율은 시드 8개의 평균으로 정했다. 2배를 쓰면 9레벨로 올리기 어려워 15분 뒤의 성장이 멈춘다.

| 자원 비용 | 30분 타일 수 | 30분 수도 레벨 |
| --- | --- | --- |
| 레벨마다 자원 하나, 2배 (이전) | 170 | 12.4 |
| 자원을 더해 가며 2배 | 157 | 8.2 |
| 자원을 더해 가며 1.75배 | 161 | 9.6 |
| 자원을 더해 가며 1.5배 (선택) | 161 | 11.4 |

## 5. 검증 시나리오

규칙, 기획 데이터, 저장 형식, 툴팁 문구는 EditMode 테스트로, 나머지는 Play 모드에서 가상 마우스 입력과 상태 조회로 확인한다.

| ID | 실행 조건과 행동 | 예상 결과 |
| --- | --- | --- |
| S-01 | 새 게임에서 오른쪽 건설 목록을 본다 | 농장만 비용이 보이고 나머지는 필요한 수도 레벨이 보인다 |
| S-02 | 돈 160으로 업그레이드한다 | 돈 10, 2레벨, 클릭당 인구 1.1. 신전 버튼이 비용으로 바뀐다 |
| S-03 | 업그레이드 전후에 버튼에 마우스를 올린다 | 인구 보너스, 새로 지을 수 있는 시설, 비용이 보인다. 4레벨부터는 시설 줄이 없다 |
| S-04 | 레벨이 없고 신전이 있는 저장 데이터로 로그인한다 | 2레벨로 시작한다 |
| S-05 | 업그레이드하고 씬을 다시 연다 | 바로 저장 요청이 가고, 올린 레벨로 복원된다 |
