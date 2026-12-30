"""Plays through the shop on paper and prints when each item is bought and when $1Qn is reached.
Run after changing prices or stats: py Tools/Economy/simulate.py [easy|medium|hard]

The pretend player always saves for the purchase that pays off soonest, needs ACTION seconds to buy and place
something, and runs all ore through one line: first stepped upgraders, then additive ones, then multipliers, because that
pays most. Ore goes around a stepped upgrader until it reaches the cap, which one machine can do for all ore. Real players are slower: they build, look around and experiment.
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
GOAL = 1e18
START = 1000
ACTION = 12         # Seconds to buy, place and connect one thing.
MINES_PER_TYPE = 8  # More than this is a hassle to connect.
MODES = {"easy": 1, "medium": 1.25, "hard": 1.5}
PLATES = [100000, 9e+07, 2.2e+12, 3.5e+16]  # Same as BaseplateUpgrades in the Forge scene.
TAGS = ["Conveyor", "Mine", "Upgrader", "Processor", "Decoration", "Mobility"]
MULTIPLIER, ADDITIVE, STEPPED = range(3)  # UpgradeKind in ItemDefinition.cs.


def load():
    items = []
    for path in sorted((ROOT / "Assets/Resources/Items").glob("*.asset")):
        text = path.read_text(encoding="utf8")
        get = lambda key, default=0: float(m[1]) if (m := re.search(rf"^  {key}: (\S+)$", text, re.M)) else default
        items.append(dict(id=re.search(r"^  id: (\S+)", text, re.M)[1], tag=TAGS[int(get("itemTag"))], tier=int(get("tier")),
                          price=get("shopPrice"), value=get("oreValue"), every=get("secondsPerOre"),
                          mult=get("valueMultiplier"), limit=int(get("useLimit", 1)), kind=int(get("upgradeKind")),
                          added=get("addedValue"), cap=get("valueCap"), sell=get("sellMultiplier", 1)))
    return items


def income(items, owned):
    upgraders = [i for i in items if i["tag"] == "Upgrader" and owned[i["id"]]]
    cap = max((i["cap"] for i in upgraders if i["kind"] == STEPPED), default=0)
    added = sum(i["added"] * min(owned[i["id"]], i["limit"]) for i in upgraders if i["kind"] == ADDITIVE)
    ore = sum(owned[i["id"]] * (max(i["value"], cap) + added) / i["every"] for i in items if i["tag"] == "Mine")
    for i in upgraders:
        if i["kind"] == MULTIPLIER:
            ore *= i["mult"] ** min(owned[i["id"]], i["limit"])
    return ore * max(i["sell"] for i in items if i["tag"] == "Processor" and owned[i["id"]])


def play(items, price_factor, report):
    owned = {i["id"]: 0 for i in items}
    owned["ore_mine"] = owned["small_furnace"] = 1
    money, time, plate, first = START, 0.0, 0, {}
    limits = {"Mine": lambda i: MINES_PER_TYPE, "Upgrader": lambda i: 1 if i["kind"] == STEPPED else i["limit"], "Processor": lambda i: 1}
    while time < 100 * 3600:
        now = income(items, owned)
        best = None
        for i in items:
            if i["tag"] not in limits or owned[i["id"]] >= limits[i["tag"]](i):
                continue
            # Every tier from the second on needs the baseplate size made for it.
            room = sum(PLATES[plate:i["tier"] - 1])
            cost = i["price"] * price_factor + room
            owned[i["id"]] += 1
            gain = income(items, owned) - now
            owned[i["id"]] -= 1
            if gain <= 0:
                continue
            score = max(0, cost - money) / now + cost / gain
            if best is None or score < best[0]:
                best = (score, i, cost)
        finish = max(0, GOAL - money) / now
        wait = max(ACTION, (best[2] - money) / now) if best else 0
        if best is None or finish < wait + max(0, GOAL - (money + wait * now - best[2])) / (now * 1.0001) and finish < best[0]:
            return time + finish, first, owned
        time += wait
        money += wait * now - best[2]
        plate = max(plate, best[1]["tier"] - 1)
        owned[best[1]["id"]] += 1
        if best[1]["id"] not in first:
            first[best[1]["id"]] = time
            if report:
                print(f"{time / 60:7.1f} min  {best[1]['id']:<20} ${best[1]['price'] * price_factor:<10.3g} income ${income(items, owned):.3g}/s")
    return time, first, owned


if __name__ == "__main__":
    args = sys.argv[1:]
    table = json.loads(Path(args.pop()).read_text()) if args and args[-1].endswith(".json") else load()
    for mode in args or MODES:
        end, _, owned = play(table, MODES[mode], report=mode == "easy" or bool(args))
        print(f"{mode}: $1Qn after {end / 60:.1f} min, {sum(owned.values())} machines")
