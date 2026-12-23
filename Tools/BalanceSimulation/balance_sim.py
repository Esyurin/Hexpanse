"""Hexpanse 30분 페이싱 시뮬레이션.

노션 「경제·성장 밸런스 설계서」의 수치로 플레이를 1초 단위로 흉내 내고,
1분/5분/15분/30분 시점의 보유 타일 수를 페이싱 목표(4/15/60/125)와 비교한다.

실행: python Tools/BalanceSimulation/balance_sim.py

가정(실제 게임과 다른 단순화):
- 플레이어는 처음 5분 초당 CLICKS_EARLY회, 이후 CLICKS_LATE회 클릭한다.
- 살 수 있는 항목 중 가장 싼 것부터 바로 산다. 확장은 기준에 닿는 즉시 한다.
- 확장한 타일이 자원일 확률은 링과 상관없이 평균 등장 비율을 쓴다.
- 인접 보너스는 평균값으로 근사한다(ADJ_* 상수). 광산 1개는 자원 2개를 강화한다고 본다.
- 시설은 수도와 자원 타일을 뺀 빈 영토에만 놓는다.
"""

import random

# ---- 경제·성장 밸런스 설계서 수치 ----
CLICK_BASE = 1                 # 클릭당 인구
TEMPLE_CLICK = 1               # 신전 1개당 클릭당 인구 +1
MONEY_PER_POP = 0.02           # 인구 1명당 초당 돈
EXPANSION_BASE = 20            # 확장 기준 인구 = BASE × n^POW (n = 보유 타일 수)
EXPANSION_POW = 1.9
FARM_POP = 1.0                 # 농장 1개당 초당 인구
MARKET_MULT = 0.25             # 시장 1개당 전체 돈 수입 +25%
MINE_BONUS = 0.5               # 광산 인접 자원 수입 +50%
FACILITY_BASE_COST = {"farm": 100, "temple": 200, "market": 400, "mine": 600}
FACILITY_COST_RATE = 1.5
FACILITY_UNLOCK_LEVEL = {"farm": 1, "temple": 2, "market": 3, "mine": 4}  # 필요한 수도 레벨
CAPITAL_BASE_COST = 150        # 업그레이드 비용 = BASE × RATE^(레벨 - 1)
CAPITAL_COST_RATE = 2.5
CAPITAL_POP_BONUS = 0.1        # 레벨마다 클릭과 농장 인구 +10% (합산)
WHEAT_COST = {"farm": 0, "temple": 30, "market": 60, "mine": 90}  # 시설을 짓는 데 쓰는 밀. 돈과 같은 비율로 늘어난다
WHEAT_PER_FARM = 1.0           # 농장 1개당 초당 밀. 인접 보너스를 곱한다
IRON_PER_MINE = 1.0            # 광산 1개당 초당 철
RIVER_SHARE = 0.07             # 보유 타일 중 농장을 지은 강 타일의 비율(강 약 20% 중 자원과 다른 시설을 뺀 가정)
MOUNTAIN_SHARE = 0.05          # 보유 타일 중 광산을 지은 산 타일의 비율
FARM_TERRAIN_BONUS = 0.5       # 강 위 농장의 효과와 밀에 더하는 비율
MINE_TERRAIN_BONUS = 1.0       # 산 위 광산의 효과와 철에 더하는 비율
CAPITAL_IRON_LEVEL = 4         # 이 레벨에서 올릴 때부터 철을 쓴다
CAPITAL_IRON_BASE_COST = 30    # 철 비용 = BASE × RATE^(레벨 - CAPITAL_IRON_LEVEL)
CAPITAL_IRON_COST_RATE = 2.0
# [등급][단계-1] = 해당 단계의 초당 수입 / 개발 비용
RESOURCE_INCOME = [[1, 3, 9], [4, 12, 36], [15, 45, 135]]
RESOURCE_COST = [[80, 320, 1280], [320, 1280, 5120], [1200, 4800, 19200]]
RESOURCE_SHARE = [0.15, 0.08, 0.03]  # 나무, 돌, 금 평균 등장 비율

# ---- 인접 보너스 근사 (자원·시설 설계서) ----
ADJ_FARM_BONUS = 0.25          # 인접 농장 1개당 농장 효과 +25%
ADJ_FARM_AVG_NEIGHBORS = 2     # 농장마다 평균 이웃 농장 수
ADJ_TEMPLE_CAPITAL_SLOTS = 4   # 수도 옆에 놓이는 신전 수 (효과 ×2)
ADJ_MARKET_MULT = 0.30         # 인접 개발 자원 1개를 가정한 시장 효과

# ---- 플레이어 가정 ----
CLICKS_EARLY = 4
CLICKS_LATE = 2
EARLY_SECONDS = 300

CHECKPOINTS = (60, 300, 900, 1800)
TARGET_TILES = {60: 4, 300: 15, 900: 60, 1800: 125}


def expansion_threshold(owned):
    return EXPANSION_BASE * owned ** EXPANSION_POW


def run(seed, clicks_early=CLICKS_EARLY, clicks_late=CLICKS_LATE, duration=1800):
    rng = random.Random(seed)
    population = 0.0
    money = 0.0
    owned = 1  # 수도
    facilities = {key: 0 for key in FACILITY_BASE_COST}
    resources = []  # [등급, 단계]
    wheat = 0.0
    iron = 0.0
    capital_level = 1
    firsts = {}
    snapshots = {}

    for second in range(duration):
        clicks = clicks_early if second < EARLY_SECONDS else clicks_late

        temples = facilities["temple"]
        click_pop = CLICK_BASE + TEMPLE_CLICK * (temples + min(temples, ADJ_TEMPLE_CAPITAL_SLOTS))
        farms = facilities["farm"]
        farm_mult = 1 + ADJ_FARM_BONUS * min(max(farms - 1, 0), ADJ_FARM_AVG_NEIGHBORS)
        capital_mult = 1 + CAPITAL_POP_BONUS * (capital_level - 1)
        river_farms = min(farms, RIVER_SHARE * owned)
        mountain_mines = min(facilities["mine"], MOUNTAIN_SHARE * owned)
        farm_output = farms * farm_mult + FARM_TERRAIN_BONUS * river_farms
        population += (clicks * click_pop + FARM_POP * farm_output) * capital_mult

        wheat += WHEAT_PER_FARM * farm_output
        iron += IRON_PER_MINE * (facilities["mine"] + MINE_TERRAIN_BONUS * mountain_mines)

        money_mult = 1 + ADJ_MARKET_MULT * facilities["market"]
        boosted = min(len(resources), (facilities["mine"] + MINE_TERRAIN_BONUS * mountain_mines) * 2)
        resource_income = 0.0
        for index, (tier, level) in enumerate(resources):
            if level == 0:
                continue
            income = RESOURCE_INCOME[tier][level - 1]
            if index < boosted:
                income *= 1 + MINE_BONUS
            resource_income += income
        income_per_second = (population * MONEY_PER_POP + resource_income) * money_mult
        money += income_per_second

        while population >= expansion_threshold(owned):
            owned += 1
            roll = rng.random()
            accumulated = 0.0
            for tier, share in enumerate(RESOURCE_SHARE):
                accumulated += share
                if roll < accumulated:
                    resources.append([tier, 0])
                    break

        while True:
            # 자원이 모자란 항목은 건너뛰고 돈으로 살 수 있는 다른 항목을 찾는다.
            options = []
            iron_cost = 0.0
            if capital_level >= CAPITAL_IRON_LEVEL:
                iron_cost = CAPITAL_IRON_BASE_COST * CAPITAL_IRON_COST_RATE ** (capital_level - CAPITAL_IRON_LEVEL)
            if iron >= iron_cost:
                options.append((CAPITAL_BASE_COST * CAPITAL_COST_RATE ** (capital_level - 1), "capital", None))
            free_tiles = owned - 1 - sum(facilities.values()) - len(resources)
            if free_tiles > 0:
                for key, base in FACILITY_BASE_COST.items():
                    has_wheat = wheat >= WHEAT_COST[key] * FACILITY_COST_RATE ** facilities[key]
                    if capital_level >= FACILITY_UNLOCK_LEVEL[key] and has_wheat:
                        options.append((base * FACILITY_COST_RATE ** facilities[key], "facility", key))
            for index, (tier, level) in enumerate(resources):
                if level < 3:
                    options.append((RESOURCE_COST[tier][level], "resource", index))
            if not options:
                break
            cost, kind, target = min(options, key=lambda option: option[0])
            if cost > money:
                break
            money -= cost
            if kind == "capital":
                iron -= iron_cost
                capital_level += 1
                firsts.setdefault(f"capital{capital_level}", second)
            elif kind == "facility":
                firsts.setdefault(target, second)
                wheat -= WHEAT_COST[target] * FACILITY_COST_RATE ** facilities[target]
                facilities[target] += 1
            else:
                firsts.setdefault("develop", second)
                resources[target][1] += 1

        if second + 1 in CHECKPOINTS:
            snapshots[second + 1] = {
                "tiles": owned,
                "population": int(population),
                "income": int(income_per_second),
                "capital": capital_level,
                "money": int(money),
                "wheat": int(wheat),
                "iron": int(iron),
                "facilities": dict(facilities),
            }

    return snapshots, firsts


def main():
    for clicks_early, clicks_late, label in ((CLICKS_EARLY, CLICKS_LATE, "기본"),
                                             (CLICKS_EARLY // 2, CLICKS_LATE // 2, "클릭 절반"),
                                             (CLICKS_EARLY * 3 // 2, CLICKS_LATE * 3 // 2, "클릭 1.5배")):
        print(f"== {label} (초당 {clicks_early}회 → {clicks_late}회)")
        for seed in (1, 2, 3):
            snapshots, firsts = run(seed, clicks_early, clicks_late)
            tiles = " / ".join(str(snapshots[t]["tiles"]) for t in CHECKPOINTS)
            last = snapshots[CHECKPOINTS[-1]]
            print(f"  seed {seed}: 타일 {tiles} (목표 4 / 15 / 60 / 125), "
                  f"30분 인구 {last['population']:,}, 수입 {last['income']:,}/초, 수도 {last['capital']}레벨, 첫 구매(초) {firsts}")


if __name__ == "__main__":
    main()
