# 시설 자원 설계

설계 수준: Level 2

시설 4종과 자원 2종일 때의 설계다. 시설별 비용, 자원 종류, 화면 배치는 [시설 확장 설계](FacilityExpansionDesign.md)에서 바뀌었다. 자원을 `NationMaterials`가 소유하고 돈과 함께 반영하는 흐름은 그대로다.

## 1. 기능 개요 및 요구사항

- 농장은 밀, 광산은 철을 초마다 만든다. 신전, 시장, 광산은 돈과 밀로 짓고, 농장은 돈만으로 짓는다.
- 수도를 올릴 때도 돈과 자원을 함께 쓴다. 레벨마다 쓰는 자원은 [수도 업그레이드 설계](../Capital/CapitalUpgradeDesign.md)를 따른다.
- 밀 비용은 같은 종류를 놓을 때마다 돈과 같은 비율로 늘어난다.
- 농장의 밀에는 이웃한 농장의 보너스를 곱한다. 광산의 철은 이웃과 상관없이 일정하다. 수도의 인구 배율은 어느 쪽에도 곱하지 않는다.
- 밀과 철은 보유량과 초당 생산을 화면 왼쪽 위에 보여 준다.
- 접속하지 않은 동안에는 지금처럼 돈만 받는다. 밀과 철은 쌓이지 않는다.

| 수치 | 값 | 위치 |
|---|---|---|
| 밀 비용(농장 / 신전 / 시장 / 광산) | 0 / 30 / 60 / 90 | `facilities.wheat_cost` |
| 1초 생산(농장 / 광산) | 밀 1 / 철 1 | `facilities.material_output` |
| 철을 쓰기 시작하는 수도 레벨 | 5 | `constants.capital_iron_start_level` |
| 그때의 철 비용 | 30 | `constants.capital_iron_base_cost` |
| 레벨마다 철 비용에 곱하는 값 | 2 | `constants.capital_iron_cost_rate` |

`Tools/BalanceSimulation/balance_sim.py`로 시드 1~8을 계산하면 1 / 5 / 15 / 30분의 타일이 평균 4 / 22 / 62 / 120으로, 자원이 없을 때(4 / 22 / 63 / 126)와 거의 같다. 시설 4종을 처음 짓는 시각은 바뀌지 않고, 30분에 짓는 신전, 시장, 광산이 약 20개에서 10~13개로 줄고 농장이 24개에서 26개로 는다.

## 2. 변경 범위

| 파일 | 구분 |
|---|---|
| [`Assets/_Project/01_Scripts/Domain/Economy/MaterialKind.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/MaterialKind.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationMaterials.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationMaterials.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Economy/MaterialFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/MaterialFormat.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Game/Economy/MaterialHudView.cs`](../../../Assets/_Project/01_Scripts/Game/Economy/MaterialHudView.cs) | 생성 |
| [`Assets/_Project/01_Scripts/Domain/Capital/CapitalConfig.cs`](../../../Assets/_Project/01_Scripts/Domain/Capital/CapitalConfig.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Capital/NationCapital.cs`](../../../Assets/_Project/01_Scripts/Domain/Capital/NationCapital.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Economy/FacilityEffects.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/FacilityEffects.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs`](../../../Assets/_Project/01_Scripts/Domain/Economy/NationEconomy.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/FacilityStats.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs`](../../../Assets/_Project/01_Scripts/Domain/Facilities/NationFacilities.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Capital/CapitalTooltipFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Capital/CapitalTooltipFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Capital/CapitalUpgradeButton.cs`](../../../Assets/_Project/01_Scripts/Game/Capital/CapitalUpgradeButton.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityBuyButton.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityOutputFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityOutputFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityPreviewView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityPreviewView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilitySettings.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilitySettings.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipFormat.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs`](../../../Assets/_Project/01_Scripts/Game/Facilities/FacilityTooltipView.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs`](../../../Assets/_Project/01_Scripts/Game/Map/MapBootstrap.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs`](../../../Assets/_Project/01_Scripts/Game/PlayerData/PlayerAutoSave.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/DesignDataParser.cs`](../../../Assets/_Project/01_Scripts/Network/DesignDataParser.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataDtos.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerDataSerializer.cs) | 수정 |
| [`Assets/_Project/01_Scripts/Network/PlayerSaveData.cs`](../../../Assets/_Project/01_Scripts/Network/PlayerSaveData.cs) | 수정 |

`SampleScene`의 `Hud`에 `WheatPlate`와 `IronPlate`를 두고 저장 실패 안내를 그 아래로 옮긴다.

두 한글 폰트 에셋은 아틀라스가 가득 차서 새 글자를 담은 `NotoSansKR-Bold Extra SDF`와 `NotoSerifKR-Bold Extra SDF`(각 1024×512)를 만들고 원래 폰트의 fallback으로 연결한다. 앞으로 새 글자는 이 두 에셋에 추가한다. 특수 지형과 사건에서 쓸 글자도 함께 넣었다.

서버 저장소는 `facilities`에 열 2개, `constants`에 3줄을 추가하고 새 계정의 데이터에 `wheat`와 `iron`을 넣는다. 새 값이 없으면 게임을 시작하지 않으므로 **서버의 기획 데이터를 새 클라이언트보다 먼저 배포한다.**

## 3. 실행 흐름

밀과 철은 `NationEconomy`가 가진 `NationMaterials`가 소유한다. 돈과 같은 순간에 시간을 반영해야 하므로 따로 두지 않는다.

1. `NationFacilities`가 시설 전체의 생산을 다시 합해 효과와 함께 넘기고(`NationEconomy.SetFacilityEffects`), 경제가 자원의 초당 생산을 바꾼다(`NationMaterials.SetOutputs`).
2. `NationEconomy.Advance`가 인구, 돈과 함께 지난 시간의 자원을 더한다(`NationMaterials.Advance`).
3. 시설을 놓을 때는 돈과 밀이 모두 충분한지 먼저 확인하고(`NationFacilities.CanAfford`) 둘 다 쓴다. 한쪽이 모자라면 아무것도 바꾸지 않는다.
4. 수도를 올릴 때도 돈과 자원을 함께 확인한 뒤 쓴다(`NationCapital.CanUpgrade`, `TryUpgrade`).
5. 자원이 바뀌면(`NationMaterials.Changed`) 화면의 보유량과 버튼을 다시 그리고 저장할 변경으로 표시한다.

## 4. 예외

- **첫 농장:** 밀은 농장만 만들기 때문에 농장이 밀을 요구하면 더 진행할 수 없다. `FacilityStats`는 농장의 밀 비용이 0이 아니면 거부한다.
- **이전 저장 데이터:** `wheat`와 `iron`이 없으면 0에서 시작한다. 이미 지은 농장과 광산은 바로 생산한다.
- **잘못된 저장 데이터:** 음수이거나 유한하지 않은 값은 다른 값과 같이 거부한다.

## 5. 검증

- EditMode: 비용과 증가율, 밀이나 철이 모자랄 때 상태가 바뀌지 않음, 이웃 농장 보너스, 시간 반영, 저장과 복원, 이전 저장 데이터, 기획 데이터의 필수 값.
- Play 모드: 배치 미리보기와 툴팁의 자원 표시, 광산을 놓은 뒤 밀 감소와 철 생산, 철 30으로 4 → 5레벨, 가짜 서버 저장과 다시 불러오기.
