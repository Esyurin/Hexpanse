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
# 올릴 레벨마다 쓰는 자원과 양. 그 앞 레벨에서 열린 시설이 만드는 자원이다
CAPITAL_MATERIALS = {2: ("wheat", 20), 3: ("wood", 20), 4: ("stone", 30), 5: ("iron", 30),
                     6: ("fish", 60), 7: ("leather", 90), 8: ("tools", 120)}
CAPITAL_KNOWLEDGE_LEVEL = 9    # 이 레벨로 올릴 때부터는 지식만 쓴다
CAPITAL_KNOWLEDGE_BASE_COST = 60
CAPITAL_KNOWLEDGE_COST_RATE = 2.0
# [등급][단계-1] = 해당 단계의 초당 수입 / 개발 비용
RESOURCE_INCOME = [[1, 3, 9], [4, 12, 36], [15, 45, 135]]
RESOURCE_COST = [[80, 320, 1280], [320, 1280, 5120], [1200, 4800, 19200]]
INFLUENCE_CLAIM_SECONDS = 60   # 이웃 6칸이 모두 내 타일일 때 영향도가 100%가 되는 시간
INFLUENCE_GROWTH_BASE = 60 ** (1 / 5)  # 이웃한 내 타일이 1칸 줄 때마다 시간이 늘어나는 배수. 1칸이면 60분이 걸린다
INFLUENCE_MAX = 6              # 이보다 많이 받아도 더 빨라지지 않는다
INFLUENCE_PER_TILE = 1.0       # 타일의 기본 영향력
INFLUENCE_FACILITY_BONUS = 0.5 # 시설이 있는 타일에 더하는 영향력
INFLUENCE_CAPITAL_LEVEL_BONUS = 0.05  # 수도 레벨마다 모든 내 타일에 더하는 영향력
INFLUENCE_CAPITAL_BONUS_MAX = 0.5
INFLUENCE_NEUTRAL_BONUS_RATE = 0.25  # 빈 타일을 점령할 때 특수 시설의 영향력 합에 곱하는 비율
INFLUENCE_NEUTRAL_BONUS_MAX = 0.5    # 그 상한. 시설과 수도의 영향력은 빈 타일에 쓰지 않는다
RIVAL_COUNT = 2
RIVAL_DISTANCE = 8             # 내 수도에서 다른 국가의 수도까지의 거리
RIVAL_CLAIM_SECONDS = 30       # 다른 국가가 타일 하나를 얻는 간격
RIVAL_MAX_TILES = 90
RIVAL_INFLUENCE_PER_TILE = 1.2

# 종류마다 하나만 짓는 특수 시설: 돈, 필요한 수도 레벨, 자원, 범위 안의 내 타일마다 더하는 영향력, 범위(0이면 영토 전체)
SPECIAL_FACILITIES = {
    "fortress": (12000, 6, {"wood": 150, "stone": 150, "iron": 80}, 2.0, 1),
    "lighthouse": (40000, 8, {"wood": 300, "tools": 60}, 1.0, 3),
    "pyramid": (150000, 10, {"stone": 600, "knowledge": 100}, 0.5, 0),
}
# 축제: 자원을 써서 한동안 클릭과 시설의 인구를 늘린다. 열 때마다 비용이 늘어난다
FESTIVAL_UNLOCK_LEVEL = 6
FESTIVAL_COSTS = {"wheat": 1000, "fish": 600, "leather": 300}
FESTIVAL_COST_RATE = 1.5
FESTIVAL_SECONDS = 300
FESTIVAL_POP_BONUS = 0.5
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


def neighbors(coord):
    return [(coord[0] + dq, coord[1] + dr) for dq, dr in DIRECTIONS]


def distance(a, b):
    dq, dr = a[0] - b[0], a[1] - b[1]
    return max(abs(dq), abs(dr), abs(dq + dr))


class Nations:
    """내 영토와 다른 국가의 영토, 타일마다 쌓인 영향도."""

    def __init__(self, rng, rival_count):
        self.rng = rng
        self.mine = {(0, 0)}
        self.facility_tiles = set()
        self.specials = {}  # 특수 시설 -> 타일
        self.capital_bonus = 0.0
        self.progress = {}
        self.capitals = [(RIVAL_DISTANCE, -RIVAL_DISTANCE // 2), (-RIVAL_DISTANCE, RIVAL_DISTANCE // 2)][:rival_count]
        self.rivals = [{capital} for capital in self.capitals]
        self.gained = self.captured = self.lost = 0

    def special_influence(self, coord):
        special = 0.0
        for key, tile in self.specials.items():
            _, _, _, bonus, reach = SPECIAL_FACILITIES[key]
            if reach == 0 or distance(tile, coord) <= reach:
                special += bonus
        return special

    def influence(self, coord):
        return INFLUENCE_PER_TILE + self.capital_bonus + self.special_influence(coord) + (INFLUENCE_FACILITY_BONUS if coord in self.facility_tiles else 0)

    def is_rival(self, coord):
        return any(coord in tiles for tiles in self.rivals)

    def expandable(self):
        near = {n for coord in self.mine for n in neighbors(coord)}
        return sorted(n for n in near if n not in self.mine and not self.is_rival(n))

    def grow_rivals(self, second):
        if (second + 1) % RIVAL_CLAIM_SECONDS != 0:
            return
        for tiles in self.rivals:
            if len(tiles) >= RIVAL_MAX_TILES:
                continue
            near = {n for coord in tiles for n in neighbors(coord) if n not in self.mine and not self.is_rival(n)}
            count = {n: sum(x in tiles for x in neighbors(n)) for n in near}
            options = sorted(n for n in near if count[n] > sum(x in self.mine for x in neighbors(n)))
            compact = [n for n in options if count[n] >= 2] or options
            if compact:
                tiles.add(self.rng.choice(compact))

    def advance(self):
        """1초 동안 영향도를 바꾸고 100%가 된 타일의 주인을 바꾼다."""
        done = []
        for coord in {n for tile in self.mine for n in neighbors(tile)} | self.mine:
            near = neighbors(coord)
            my_sum = sum(self.influence(n) for n in near if n in self.mine)
            rival_sums = [RIVAL_INFLUENCE_PER_TILE * sum(n in tiles for n in near) for tiles in self.rivals]
            strongest = max(rival_sums, default=0)
            owner = next((i for i, tiles in enumerate(self.rivals) if coord in tiles), None)
            if coord in self.mine:
                net = strongest - my_sum - self.influence(coord) if coord != (0, 0) else -1
                if net <= 0 and coord not in self.progress:
                    continue
            elif owner is not None:
                net = my_sum - rival_sums[owner] - RIVAL_INFLUENCE_PER_TILE if coord not in self.capitals else -1
            else:
                owned_near = [n for n in near if n in self.mine]
                special = sum(self.special_influence(n) for n in owned_near)
                net = (INFLUENCE_PER_TILE * len(owned_near)
                       + min(INFLUENCE_NEUTRAL_BONUS_RATE * special, INFLUENCE_NEUTRAL_BONUS_MAX) - strongest)
                if net <= 0:
                    continue
            rate = 1 / (INFLUENCE_CLAIM_SECONDS * INFLUENCE_GROWTH_BASE ** (6 - min(abs(net), INFLUENCE_MAX)))
            value = max(0, self.progress.get(coord, 0) + (rate if net > 0 else -rate))
            self.progress[coord] = value
            if value >= 1:
                done.append((coord, owner, rival_sums))
        for coord, owner, rival_sums in done:
            self.progress.pop(coord)
            if coord in self.mine:
                self.mine.discard(coord)
                self.facility_tiles.discard(coord)
                self.rivals[rival_sums.index(max(rival_sums))].add(coord)
                self.lost += 1
                continue
            self.mine.add(coord)
            self.gained += 1
            if owner is not None:
                self.rivals[owner].discard(coord)
                self.captured += 1


def expansion_threshold(owned):
    return EXPANSION_BASE * owned ** EXPANSION_POW


def run(seed, clicks_early=CLICKS_EARLY, clicks_late=CLICKS_LATE, duration=1800, rival_count=RIVAL_COUNT):
    rng = random.Random(seed)
    population = 0.0
    money = 0.0
    owned = 1  # 수도
    nations = Nations(random.Random(seed + 1000), rival_count)
    facilities = {key: 0 for key in FACILITY_BASE_COST}
    resources = []  # [등급, 단계]
    materials = {name: 0.0 for name in MATERIAL_OF.values()}
    capital_level = 1
    festival_count = 0
    festival_seconds = 0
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
        festival_mult = 1 + FESTIVAL_POP_BONUS if festival_seconds > 0 else 1
        festival_seconds = max(0, festival_seconds - 1)
        population += (clicks * click_pop + facility_pop) * capital_mult * festival_mult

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

        nations.capital_bonus = min(INFLUENCE_CAPITAL_LEVEL_BONUS * (capital_level - 1), INFLUENCE_CAPITAL_BONUS_MAX)
        nations.grow_rivals(second)
        nations.advance()
        while population >= expansion_threshold(len(nations.mine)):
            # 자동 확장과 같이 얻을 수 있는 타일에서 아무거나 고른다
            nations.mine.add(rng.choice(nations.expandable()))

        # 빼앗긴 타일의 시설과 자원은 빼지 않는다. 빼앗기는 타일이 적어 결과가 거의 같다
        while owned < len(nations.mine):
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
            next_level = capital_level + 1
            if next_level >= CAPITAL_KNOWLEDGE_LEVEL:
                capital_costs = {"knowledge": (CAPITAL_KNOWLEDGE_BASE_COST
                                               * CAPITAL_KNOWLEDGE_COST_RATE ** (next_level - CAPITAL_KNOWLEDGE_LEVEL))}
            else:
                capital_costs = dict([CAPITAL_MATERIALS[next_level]])
            if all(materials[name] >= amount for name, amount in capital_costs.items()):
                options.append((CAPITAL_BASE_COST * CAPITAL_COST_RATE ** (capital_level - 1), "capital", None))
            free_tiles = owned - 1 - sum(facilities.values()) - len(nations.specials) - len(resources)
            if free_tiles > 0:
                for key, base in FACILITY_BASE_COST.items():
                    scale = FACILITY_COST_RATE ** facilities[key]
                    has_materials = all(materials[name] >= amount * scale for name, amount in MATERIAL_COST[key].items())
                    if capital_level >= FACILITY_UNLOCK_LEVEL[key] and has_materials:
                        options.append((base * FACILITY_COST_RATE ** facilities[key], "facility", key))
                for key, (cost, unlock_level, costs, _, _) in SPECIAL_FACILITIES.items():
                    has_materials = all(materials[name] >= amount for name, amount in costs.items())
                    if key not in nations.specials and capital_level >= unlock_level and has_materials:
                        options.append((cost, "special", key))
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
                free = sorted(nations.mine - nations.facility_tiles - {(0, 0)})
                if free:
                    nations.facility_tiles.add(rng.choice(free))
            elif kind == "special":
                firsts.setdefault(target, second)
                for name, amount in SPECIAL_FACILITIES[target][2].items():
                    materials[name] -= amount
                # 국경에서 쓰도록 수도에서 가장 먼 빈 타일에 짓는다
                free = sorted(nations.mine - nations.facility_tiles - {(0, 0)}, key=lambda coord: distance((0, 0), coord))
                nations.specials[target] = free[-1]
                nations.facility_tiles.add(free[-1])
            else:
                firsts.setdefault("develop", second)
                resources[target][1] += 1

        # 살 것을 먼저 사고 남은 자원으로 축제를 연다
        festival_costs = {name: amount * FESTIVAL_COST_RATE ** festival_count for name, amount in FESTIVAL_COSTS.items()}
        if (festival_seconds == 0 and capital_level >= FESTIVAL_UNLOCK_LEVEL
                and all(materials[name] >= amount for name, amount in festival_costs.items())):
            for name, amount in festival_costs.items():
                materials[name] -= amount
            festival_count += 1
            festival_seconds = FESTIVAL_SECONDS
            firsts.setdefault("festival", second)

        if second + 1 in CHECKPOINTS:
            snapshots[second + 1] = {
                "tiles": len(nations.mine),
                "influence": nations.gained,
                "captured": nations.captured,
                "lost": nations.lost,
                "rivals": [len(tiles) for tiles in nations.rivals],
                "population": int(population),
                "income": int(income_per_second),
                "capital": capital_level,
                "festivals": festival_count,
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
                  f"30분 인구 {last['population']:,}, 수입 {last['income']:,}/초, 수도 {last['capital']}레벨, 축제 {last['festivals']}번, 첫 구매(초) {firsts}")
            print(f"    영향력으로 얻은 타일 {' / '.join(str(snapshots[t]['influence']) for t in CHECKPOINTS)}")
            print(f"    다른 국가: 타일 {last['rivals']}, 내가 빼앗은 타일 {last['captured']}, 빼앗긴 타일 {last['lost']}")
            print(f"    30분 자원 {last['materials']}, 시설 {last['facilities']}")


if __name__ == "__main__":
    main()
