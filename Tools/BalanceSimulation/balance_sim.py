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
FISHERY_POP = 5.0              # 어장 1개당 초당 인구
RANCH_POP = 3.0                # 목장 1개당 초당 인구
SMITHY_MULT = 0.05             # 대장간 1개당 전체 돈 수입 +5%
LIBRARY_POP = 5.0              # 도서관 1개당 초당 인구
FACILITY_BASE_COST = {"farm": 100, "lumberyard": 150, "temple": 200, "quarry": 300, "market": 400, "mine": 600,
                      "fishery": 900, "ranch": 1800, "smithy": 3500, "library": 7500}
FACILITY_COST_RATE = 1.5
FACILITY_UNLOCK_LEVEL = {"farm": 1, "lumberyard": 2, "temple": 2, "quarry": 3, "market": 3, "mine": 4,
                         "fishery": 5, "ranch": 6, "smithy": 7, "library": 8}  # 필요한 수도 레벨
CAPITAL_BASE_COST = 150        # 업그레이드 비용 = BASE × RATE^(레벨 - 1)
CAPITAL_COST_RATE = 2.5
CAPITAL_POP_BONUS = 0.1        # 레벨마다 클릭과 농장 인구 +10% (합산)
# 시설을 짓는 데 돈과 함께 쓰는 자원. 돈과 같은 비율로 늘어나고, 시설마다 조합이 다르다
MATERIAL_COST = {
    "farm": {},
    "lumberyard": {"wheat": 20},
    "temple": {"wood": 30},
    "quarry": {"wheat": 30, "wood": 30},
    "market": {"wood": 40, "stone": 20},
    "mine": {"stone": 60},
    "fishery": {"wood": 60, "iron": 20},
    "ranch": {"wheat": 200, "fish": 60},
    "smithy": {"stone": 200, "iron": 100},
    "library": {"leather": 120, "tools": 80},
}
# 시설 1개가 1초에 만드는 자원 1개. 인접·지형 보너스를 곱한다
MATERIAL_OF = {"farm": "wheat", "lumberyard": "wood", "quarry": "stone", "mine": "iron",
               "fishery": "fish", "ranch": "leather", "smithy": "tools", "library": "knowledge"}
RIVER_SHARE = 0.07             # 보유 타일 중 농장을 지은 강 타일의 비율(강 약 20% 중 자원과 다른 시설을 뺀 가정)
MOUNTAIN_SHARE = 0.05          # 보유 타일 중 광산을 지은 산 타일의 비율
ADJ_OTHER_RATE = 1.25          # 벌목장, 목장, 대장간, 도서관이 어울리는 이웃 하나를 두었다고 본 배율
TERRAIN_OTHER_RATE = 1.25      # 채석장과 어장의 절반이 어울리는 지형에 있다고 본 배율
FARM_TERRAIN_BONUS = 0.5       # 강 위 농장의 효과와 밀에 더하는 비율
MINE_TERRAIN_BONUS = 1.0       # 산 위 광산의 효과와 철에 더하는 비율
CAPITAL_IRON_LEVEL = 4         # 이 레벨에서 올릴 때부터 철을 쓴다
CAPITAL_IRON_BASE_COST = 30    # 철 비용 = BASE × RATE^(레벨 - CAPITAL_IRON_LEVEL)
CAPITAL_IRON_COST_RATE = 2.0
CAPITAL_KNOWLEDGE_LEVEL = 8    # 이 레벨에서 올릴 때부터 지식도 쓴다
CAPITAL_KNOWLEDGE_BASE_COST = 60
CAPITAL_KNOWLEDGE_COST_RATE = 2.0
# [등급][단계-1] = 해당 단계의 초당 수입 / 개발 비용
RESOURCE_INCOME = [[1, 3, 9], [4, 12, 36], [15, 45, 135]]
RESOURCE_COST = [[80, 320, 1280], [320, 1280, 5120], [1200, 4800, 19200]]
INFLUENCE_CLAIM_SECONDS = 60   # 이웃 6칸이 모두 내 타일일 때 영향도가 100%가 되는 시간
INFLUENCE_GROWTH_BASE = 60 ** (1 / 5)  # 이웃한 내 타일이 1칸 줄 때마다 시간이 늘어나는 배수. 1칸이면 60분이 걸린다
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


DIRECTIONS = ((1, 0), (1, -1), (0, -1), (-1, 0), (-1, 1), (0, 1))


def add_tile(tiles, frontier, coord):
    """타일을 영토에 넣고, 이웃한 빈 타일이 받는 영향력을 늘린다."""
    tiles.add(coord)
    frontier.pop(coord, None)
    for dq, dr in DIRECTIONS:
        near = (coord[0] + dq, coord[1] + dr)
        if near not in tiles:
            state = frontier.setdefault(near, [0, 0.0])  # [이웃한 내 타일 수, 영향도]
            state[0] += 1


def advance_influence(frontier, seconds=1):
    """영향도를 올리고 100%가 된 타일을 돌려준다."""
    ready = []
    for coord, state in frontier.items():
        state[1] += seconds / (INFLUENCE_CLAIM_SECONDS * INFLUENCE_GROWTH_BASE ** (6 - state[0]))
        if state[1] >= 1:
            ready.append(coord)
    return ready


def expansion_threshold(owned):
    return EXPANSION_BASE * owned ** EXPANSION_POW


def run(seed, clicks_early=CLICKS_EARLY, clicks_late=CLICKS_LATE, duration=1800):
    rng = random.Random(seed)
    population = 0.0
    money = 0.0
    owned = 1  # 수도
    tiles = set()
    frontier = {}
    add_tile(tiles, frontier, (0, 0))
    by_influence = 0
    facilities = {key: 0 for key in FACILITY_BASE_COST}
    resources = []  # [등급, 단계]
    materials = {name: 0.0 for name in MATERIAL_OF.values()}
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
        # 재료 생산량과 인구 효과는 같은 배율을 쓴다
        output = {
            "farm": farm_output,
            "mine": facilities["mine"] + MINE_TERRAIN_BONUS * mountain_mines,
            "quarry": facilities["quarry"] * TERRAIN_OTHER_RATE,
            "fishery": facilities["fishery"] * TERRAIN_OTHER_RATE,
        }
        for key in ("lumberyard", "ranch", "smithy", "library"):
            output[key] = facilities[key] * ADJ_OTHER_RATE
        facility_pop = (FARM_POP * output["farm"] + FISHERY_POP * output["fishery"]
                        + RANCH_POP * output["ranch"] + LIBRARY_POP * output["library"])
        population += (clicks * click_pop + facility_pop) * capital_mult

        for key, name in MATERIAL_OF.items():
            materials[name] += output[key]

        money_mult = 1 + ADJ_MARKET_MULT * facilities["market"] + SMITHY_MULT * output["smithy"]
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

        claimed = advance_influence(frontier)
        by_influence += len(claimed)
        for coord in claimed:
            add_tile(tiles, frontier, coord)
        while population >= expansion_threshold(len(tiles)):
            # 자동 확장과 같이 얻을 수 있는 타일에서 아무거나 고른다
            add_tile(tiles, frontier, rng.choice(sorted(frontier)))

        while owned < len(tiles):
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
            capital_costs = {}
            if capital_level >= CAPITAL_IRON_LEVEL:
                capital_costs["iron"] = CAPITAL_IRON_BASE_COST * CAPITAL_IRON_COST_RATE ** (capital_level - CAPITAL_IRON_LEVEL)
            if capital_level >= CAPITAL_KNOWLEDGE_LEVEL:
                capital_costs["knowledge"] = (CAPITAL_KNOWLEDGE_BASE_COST
                                              * CAPITAL_KNOWLEDGE_COST_RATE ** (capital_level - CAPITAL_KNOWLEDGE_LEVEL))
            if all(materials[name] >= amount for name, amount in capital_costs.items()):
                options.append((CAPITAL_BASE_COST * CAPITAL_COST_RATE ** (capital_level - 1), "capital", None))
            free_tiles = owned - 1 - sum(facilities.values()) - len(resources)
            if free_tiles > 0:
                for key, base in FACILITY_BASE_COST.items():
                    scale = FACILITY_COST_RATE ** facilities[key]
                    has_materials = all(materials[name] >= amount * scale for name, amount in MATERIAL_COST[key].items())
                    if capital_level >= FACILITY_UNLOCK_LEVEL[key] and has_materials:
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
                for name, amount in capital_costs.items():
                    materials[name] -= amount
                capital_level += 1
                firsts.setdefault(f"capital{capital_level}", second)
            elif kind == "facility":
                firsts.setdefault(target, second)
                for name, amount in MATERIAL_COST[target].items():
                    materials[name] -= amount * FACILITY_COST_RATE ** facilities[target]
                facilities[target] += 1
            else:
                firsts.setdefault("develop", second)
                resources[target][1] += 1

        if second + 1 in CHECKPOINTS:
            snapshots[second + 1] = {
                "tiles": owned,
                "influence": by_influence,
                "population": int(population),
                "income": int(income_per_second),
                "capital": capital_level,
                "money": int(money),
                "materials": {name: int(amount) for name, amount in materials.items()},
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
            print(f"    영향력으로 얻은 타일 {' / '.join(str(snapshots[t]['influence']) for t in CHECKPOINTS)}")
            print(f"    30분 자원 {last['materials']}, 시설 {last['facilities']}")


if __name__ == "__main__":
    main()
