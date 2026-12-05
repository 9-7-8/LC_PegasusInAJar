"""Keeps the wiki and the code in step. It only reads the code.

    python -I tools/wiki_facts.py check       (exits 1 if the wiki needs updating)
    python -I tools/wiki_facts.py settings    (rewrites wiki/Settings.md's tables from the code, and keeps the text above them)
    python -I tools/wiki_facts.py list        (prints every setting, message, item and creature in the code)

check fails if:
- a setting, message, prompt, item or creature in the code isn't in tools/wiki_coverage.json, or its page doesn't exist or
  doesn't mention it (or something listed there isn't in the code any more)
- a number on a page doesn't match the code
- an item or creature doesn't have its own page, or that page has no picture and isn't in "pictures_needed"
Every new feature needs its pages, numbers and coverage added in the same commit.
"""
import json, os, re, sys
sys.stdout.reconfigure(encoding="utf-8")
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC, WIKI = os.path.join(ROOT, "src", "Pegasus"), os.path.join(ROOT, "wiki")


def load():
    # every source file, by its name (each name is used once across the folders); the self-test isn't part of the mod
    code = {}
    for d, dirs, files in os.walk(SRC):
        dirs[:] = [x for x in dirs if x not in ("bin", "obj", "SelfTest")]
        for f in files:
            if f.endswith(".cs"):
                assert f not in code, "two source files are called " + f
                code[f] = open(os.path.join(d, f), encoding="utf-8").read().replace("\r\n", "\n")
    wiki = {f: open(os.path.join(WIKI, f), encoding="utf-8").read().replace("\r\n", "\n") for f in os.listdir(WIKI) if f.endswith(".md")}
    return code, wiki


def settings(code):
    p = code["Cfg.cs"]
    sections = dict(re.findall(r'const string (\w) = "([^"]+)";', p))
    rows = []
    for m in re.finditer(r'F\((\w), "(\w+)", ([\d.]+)f, [\d.]+f?, [\d.]+f?, "([^"]+)"\)|c\.Bind\((\w), "(\w+)", (""|[\w.]+), (?:new ConfigDescription\()?"([^"]+)"', p):
        a = m.groups(); a = a[:4] if a[0] else a[4:]
        rows.append((sections[a[0]], a[1], "(empty)" if a[2] == '""' else a[2].replace("Key.", ""), a[3]))
    made = len(re.findall(r"= (?:F\(|c\.Bind\()", p))
    assert rows and len(rows) == made, f"read {len(rows)} settings, but the code makes {made}"
    return rows


def found(code):
    """Everything in the code that a player can see or change. Returns {kind: set of names}."""
    text = "\n".join(code.values())
    say = set(re.findall(r'Hud\.Say\("([^"]+)"\)', text))
    assert len(re.findall(r"Hud\.Say\(", text)) == text.count('Hud.Say("'), "a message isn't plain text, so this script can't read it"
    # tips that show the player's own key are written with Key("Action", "default key"): the wiki shows the default key
    keyed = set(re.sub(r'\{(?:RideTips\.)?Key\("\w+", "([^"]+)"\)\}', r'[\1]', x) for x in re.findall(r'\b\w*Tip => \$"(.*)";', text))
    assert all("{" not in x for x in keyed), keyed
    prompts = keyed | set(re.findall(r'\b\w*Tip = "([^"]+)"', text)) | set(x for g in re.findall(r"toolTips = new\[\] \{([^}]+)\}", text) for x in re.findall(r'"([^"]+)"', g)) | set(re.findall(r'"(Jump: [^"]+)"', text))
    warnings = set(re.sub(r"\{[^{}]*\}", "*", w) for w in re.findall(r'LogWarning\(\$?"([^"]+)"', text))
    return {"settings": {r[1] for r in settings(code)}, "messages": say, "prompts": prompts, "warnings": warnings,
            "items": set(re.findall(r'\.itemName = "([^"]+)"', text)), "creatures": {n for n in re.findall(r'CreateNetworkPrefab\("Pegasus_(\w+)"\)', text)} - {"Jar", "Figurine"}}  # the figurine is an item (Item-Pegasus-Figurine.md)


def one(code, file, pattern):
    m = re.findall(pattern, code[file])
    assert len(m) == 1, f"{file}: {pattern!r} was found {len(m)} times"
    return float(m[0])


def facts(code):
    """(page, the text it has to have), with every number read from the code."""
    s = {r[1]: r[2] for r in settings(code)}
    n = lambda k: f"{float(s[k]):g}"
    num = {k: one(code, f, p) for k, (f, p) in {
        "reach": ("Jar.cs", r"Reach = ([\d.]+)f"), "item": ("Jar.cs", r"Item\.weight = ([\d.]+)f"), "ahead": ("NetHost.cs", r"ahead \* ([\d.]+)f"),
        "edge": ("Area.cs", r"Edge = ([\d.]+)f"), "graze": ("Mind.cs", r"waitFrom \+ ([\d.]+)f"), "scan": ("Hud.cs", r"ScanUntil = Time\.time \+ ([\d.]+)f"),
        "takeoff": ("Riding.cs", r"k\.Up && !down && p\.Stamina > ([\d.]+)f"), "sink": ("Riding.cs", r"want\.y = -([\d.]+)f"),
        "off": ("Riding.cs", r"Ground\(p\.transform\.position, 0\.5f, ([\d.]+)f"), "radius": ("Pegasus.cs", r"Radius = ([\d.]+)f"),
        "tall": ("Pegasus.cs", r"float Radius = [\d.]+f, Tall = ([\d.]+)f"), "ridden": ("Pegasus.cs", r"TallRidden = ([\d.]+)f"), "step": ("Pegasus.cs", r"StepUp = ([\d.]+)f"),
    }.items()}
    per = float(s["WeightEffect"])
    RF, WS, JAR, PEG = "Riding-and-Flying.md", "Wandering-and-Scanning.md", "Item-Pegasus-Jar.md", "Creature-Pegasus.md"
    out = [
        ("Getting-Started.md", f"It costs {s['Price']} credits"),
        (JAR, f"| Price | {s['Price']} credits |"), (JAR, f"| Weight | {round((num['item'] - 1) * 105)} lb |"),
        (JAR, f"within {num['reach']:g} m"), (JAR, f"about {num['ahead']:g} m in front of you"),
        (RF, f"1 + {per:g} x pounds / 105"), (RF, f"at {float(s['ClimbSpeed']):.0%} of that speed"), (RF, f"about {n('SecondsToFullSpeed')} seconds to full speed"),
        (RF, f"about {n('SecondsToStopOnGround')} seconds on the ground, or {n('SecondsToStopInAir')} seconds in the air"),
        (RF, f"up to {n('TurnOnGround')} degrees a second on the ground, and {n('TurnInAir')} in the air"),
        (RF, f"lasts {n('FlyingSeconds')} seconds in the air"), (RF, f"takes {n('RestSeconds')} seconds on the ground"),
        (RF, f"more than {num['takeoff']:.0%} to take off"), (RF, f"at about {num['sink']:g} m a second"), (RF, f"within about {num['off']:g} m of the ground"),
        (RF, f"{num['edge']:g} m past the moon's outermost outdoor monster points"), (RF, f"{n('MaxHeight')} m above the highest of them"),
        (WS, f"up to {n('Distance')} m from its jar"), (WS, f"every {n('ReturnAfterAtLeast')} to {n('ReturnAfterAtMost')} seconds"), (WS, f"stays about {n('WaitAtJar')} seconds"),
        (WS, f"more than about {num['graze']:g} seconds"), (WS, f"for {num['scan']:g} seconds"),
        (PEG, f"| Collision shape | {2 * num['radius']:g} m wide and {num['tall']:g} m tall ({num['ridden']:g} m with a rider) |"),
        (PEG, f"| Steps it can walk up | Up to about {num['step']:g} m |"),
    ]
    f = lambda file, p: one(code, file, p)
    BAG, CAR, HAY, WILD, HP = "Item-Saddlebag.md", "Item-Carrot.md", "Food-and-Haynet.md", "Wild-Pegasi.md", "Health-and-Danger.md"
    bagweight = f("Goods.cs", r'"Saddlebag"; i\.weight = ([\d.]+)f')
    ride, heavy = float(s["RidingHunger"]), f("Care.cs", r"HeavyPounds = ([\d.]+)f")
    most, ship, reach = f("Cargo.cs", r"MostBags = (\d+)"), f("Cargo.cs", r"ShipNear = ([\d.]+)f"), f("Goods.cs", r"Reach = ([\d.]+)f")
    out += [
        (BAG, f"| Price | {s['SaddlebagPrice']} credits each, so {int(s['SaddlebagPrice']) * most:g} for all {most:g} |"), (BAG, f"can wear up to {most:g}"),
        (BAG, f"| Weight | {round((bagweight - 1) * 105)} lb while"), (BAG, f"within {reach:g} m of a tame pegasus"),
        (BAG, f"within {ship:g} m of the ship"), (BAG, f"more than {ship:g} m from the ship"), (BAG, f"within about {f('Cargo.cs', r'Near = ([0-9.]+)f;      //'):g} m"),
        (BAG, f"| {s['BagKey']}, while holding"), (BAG, f"| {s['UnloadKey']} ("), ("Getting-Started.md", f"({s['SaddlebagPrice']} credits each)"),
        (CAR, f"| Price | {s['CarrotPrice']} credits |"), ("Getting-Started.md", f"({s['CarrotPrice']} credits)"), (CAR, f"it gets {n('CarrotFood')}% food"), (CAR, f"within {reach:g} m of a pegasus"),
        (HAY, f"with no weight | Loses {ride:g}% a minute"), (HAY, f"with {heavy:g} lb"), (HAY, f"Loses {ride * 2:g}% a minute"), (HAY, f"Gains {n('GrazingPerTrip')}% over a whole trip"),
        (HAY, f"| Loses {n('IdleHunger')}% a minute |"), (HAY, f"It costs {s['HayPrice']} credits"), (HAY, f"at least {f('Riding.cs', r'LeastFood = ([0-9.]+)f'):.0%}"),
        (HAY, f"below {f('Haynet.cs', r'p.Data.Food < ([0-9.]+)f && sor'):.0%} food, within {f('Haynet.cs', r'Near = ([0-9.]+)f, EatSeconds'):g} m"),
        (HAY, f"its {n('Distance')} m wandering distance"), (HAY, f"about {f('Haynet.cs', r'EatSeconds = ([0-9.]+)f'):g} second,"),
        (WILD, f"| D | {n('ChanceOnSafestMoons')}% |"), (WILD, f"| S+++ | {n('ChanceOnRiskiestMoons')}% |"),
        (WILD, f"climbs {n('ThrowHeightAtLeast')} to {n('ThrowHeightAtMost')} m"), (WILD, f"first try has a {n('TameChance')}% chance"), (WILD, f"goes up by {n('TameChanceAfterEachThrow')}%"),
        (WILD, f"bucks for about {f('Wild.cs', r'BuckSeconds = ([0-9.]+)f'):g} seconds"), (WILD, f"less than about {f('Wild.cs', r'BailHeight = ([0-9.]+)f'):g} m up"),
        (WILD, f"it needs {f('Wild.cs', r'Rest = ([0-9.]+)f'):g} seconds"),
        (HP, f"| Lightning strikes it | It loses {n('LightningDamage')}% |"), (HP, f"**It heals {n('HealingPerMinute')}% a minute**"),
    ]
    out += [(WS, f"about {f('Hazard.cs', r'Margin = ([0-9.]+)f'):g} m away from hazards when it chooses"), (WS, f"no more than about {f('Hazard.cs', r'Drop = ([0-9.]+)f'):g} m up or down"),
            (WS, f"hovers about {f('Hazard.cs', r'Above = ([0-9.]+)f'):g} m above that hazard")]
    out.append((RF, f"Your head turns up to {f('Riding.cs', r'MostTwist = ([0-9.]+)f'):g} degrees"))
    low, high = float(s["ChanceOnSafestMoons"]), float(s["ChanceOnRiskiestMoons"])
    for i, risk in enumerate(("C", "B", "A", "S", "S+", "S++"), 1):
        out.append((WILD, f"| {risk} | {low + (high - low) * i / 7:.1f}% |"))
    out.append((WILD, f"| Anything else | {(low + high) / 2:g}% |"))
    for lb in (0, 105, 200, 300):
        out.append(("Riding-and-Flying.md", f"| {lb} lb | {100 / (1 + per * lb / 105):.0f}% | {100 / (1 + lb / 105):.0f}% |"))
    names = re.search(r"static readonly string\[\] names = \{([^}]+)\}", code["Store.cs"]).group(1)
    out += [("Creature-Pegasus.md", x) for x in re.findall(r'"([^"]+)"', names)]
    # The chances in Coat.cs are running totals, so each one is the difference between two of them
    coat = code["Coat.cs"]
    def steps(var, names):
        line = re.search(r"= " + var + r" < .*", coat).group(0)
        tops = [float(x) for x in re.findall(var + r" < ([\d.]+)", line)] + [1.0]
        assert len(tops) == len(names), (var, tops, names)
        return {n: round((b - a) * 100) for n, a, b in zip(names, [0.0] + tops, tops)}
    # 34% + 40% + 26%; the pages list them by how common they are
    for n, pc in {**steps("c", ["Chestnut", "Bay", "Black"]), **steps("d", ["None", "Cream", "Double cream", "Champagne", "Dun", "Silver"])}.items():
        out.append(("Coats.md", re.compile(rf"^\| {n}\b[^\n]*\| {pc}% \|$", re.M)))
    for n, pc in steps("w", ["None", "Tobiano", "Splash", "Sabino", "Leopard", "Roan"]).items():
        out.append(("Coats.md", re.compile(rf"^\| {n}\b[^\n]*\| {pc}% \|$", re.M)))
    pc = lambda p: f"{float(re.search(p, coat).group(1)):.0%}"
    out += [("Coats.md", f"**Grey:** a {pc(r'Grey = g < ([0-9.]+)')} chance"), ("Coats.md", f"**Magical:** a {pc(r'Magic = r.Next.. < ([0-9.]+)')} chance"),
            ("Coats.md", f"a star ({pc(r'Star = face < ([0-9.]+)')}), a stripe ({pc(r'Stripe = r.Next.. < ([0-9.]+)')}) and a white nose ({pc(r'Snip = r.Next.. < ([0-9.]+)')})"),
            ("Coats.md", f"a {pc(r'Sock.i. = a < ([0-9.]+)')} chance for each leg"), ("Coats.md", f"On {pc(r'lighter = shade < ([0-9.]+)')} of coats"),
            ("Coats.md", f"{pc(r'Flaxen = r.Next.. < ([0-9.]+)')} of these have a pale")]
    return out


def table(code):
    out = ""
    rows = settings(code)
    for sec in dict.fromkeys(r[0] for r in rows):
        out += f"\n## {sec}\n| Setting | Default | What it does |\n|---|---|---|\n" + "".join(f"| `{k}` | {v} | {t} |\n" for s, k, v, t in rows if s == sec)
    return out


def check(code, wiki, cover):
    bad = []
    for kind, names in found(code).items():
        listed = cover.get(kind, {})
        for x in sorted(names - set(listed)): bad.append(f"{kind}: {x!r} isn't in wiki_coverage.json")
        for x in sorted(set(listed) - names): bad.append(f"{kind}: {x!r} is in wiki_coverage.json, but not in the code")
        for x, page in listed.items():
            if page not in wiki: bad.append(f"{kind}: {x!r} is meant to be on {page}, which doesn't exist")
            elif (x.replace("*", "").strip(" :,") if kind == "warnings" else x) not in wiki[page]: bad.append(f"{kind}: {page} doesn't mention {x!r}")
    for kind, start in (("items", "Item-"), ("creatures", "Creature-")):
        for x, page in cover.get(kind, {}).items():
            if not page.startswith(start): bad.append(f"{x} needs its own page ({start}...)")
            elif "![" not in wiki.get(page, "") and page not in cover.get("pictures_needed", {}): bad.append(f"{page} has no picture, and isn't listed as needing one")
    for page, why in cover.get("pictures_needed", {}).items():
        if "![" in wiki.get(page, ""): bad.append(f"{page} has a picture now, so take it off pictures_needed")
    for page, text in facts(code):
        if not (text.search(wiki.get(page, "")) if hasattr(text, "search") else text in wiki.get(page, "")): bad.append(f"{page} should say {text!r}")
    if not wiki.get("Settings.md", "").endswith(table(code)): bad.append("Settings.md's tables are out of date: run wiki_facts.py settings")
    return bad


def selftest(code, wiki, cover):
    """Makes one change at a time to copies of the real code and pages. Each one has to be noticed."""
    import copy
    def change(where, f, a, b):
        c, w, v = dict(code), dict(wiki), copy.deepcopy(cover)
        if where == "cover": f(v)
        else:
            d = c if where == "code" else w
            assert a in d[f], (f, a); d[f] = d[f].replace(a, b, 1)
        try: return len(check(c, w, v)) > len(base)
        except AssertionError: return True
    base = check(code, wiki, cover)
    tests = {
        "a changed default": change("code", "Cfg.cs", '"FlyingSeconds", 90f', '"FlyingSeconds", 80f'),
        "a changed fixed number": change("code", "Jar.cs", "Reach = 6f", "Reach = 7f"),
        "a new message": change("code", "Jar.cs", 'Hud.Say("Get off first");', 'Hud.Say("Get off first"); Hud.Say("Something new");'),
        "a new item": change("code", "Jar.cs", 'Item.itemName = "Pegasus jar";', 'Item.itemName = "Pegasus jar"; X.itemName = "Horseshoe";'),
        "a new creature": change("code", "Pegasus.cs", 'CreateNetworkPrefab("Pegasus_Pegasus")', 'CreateNetworkPrefab("Pegasus_Pegasus"); Y("x"); CreateNetworkPrefab("Pegasus_Foal")'),
        "a changed coat chance": change("code", "Coat.cs", "w < 0.68", "w < 0.71"),
        "a coat chance changed on its page": change("wiki", "Coats.md", "of its own colour. It can cover part of the body, or nearly all of it | 8% |", "of its own colour. It can cover part of the body, or nearly all of it | 9% |"),
        "a changed number on a page": change("wiki", "Riding-and-Flying.md", "| 200 lb | 68% |", "| 200 lb | 69% |"),
        "a removed message": change("cover", lambda v: v["messages"].pop("Land first"), None, None),
        "a missing page": change("cover", lambda v: v["messages"].update({"Land first": "Nope.md"}), None, None),
    }
    wrong = [k for k, ok in tests.items() if not ok]
    print(f"wiki_facts.py's own tests: {len(tests) - len(wrong)} of {len(tests)} passed", wrong or "")
    return not wrong


def main():
    what = sys.argv[1] if len(sys.argv) > 1 else ""
    code, wiki = load()
    if what == "list":
        for k, v in found(code).items(): print(k, sorted(v))
    elif what == "settings":
        s = wiki["Settings.md"]
        open(os.path.join(WIKI, "Settings.md"), "w", encoding="utf-8", newline="").write(s[:s.index("\n## ")] + table(code))
        print("Settings.md updated")
    elif what == "check":
        cover = json.load(open(os.path.join(ROOT, "tools", "wiki_coverage.json"), encoding="utf-8"))
        if not selftest(code, wiki, cover): sys.exit(3)
        bad = check(code, wiki, cover)
        for b in bad: print("PROBLEM", b)
        f = found(code)
        print(f"{', '.join(f'{len(v)} {k}' for k, v in f.items())}; {len(facts(code))} facts checked; {len(bad)} problems; pictures still needed: {list(cover.get('pictures_needed', {})) or 'none'}")
        sys.exit(1 if bad else 0)
    else: sys.exit(__doc__)


if __name__ == "__main__": main()
