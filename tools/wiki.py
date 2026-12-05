"""Checks the wiki, and makes a version of it for Thunderstore. It never posts anything.

    python -I tools/wiki.py check
    python -I tools/wiki.py build      (checks first, then writes release/wiki/)
    python -I tools/wiki.py selftest

The pages in wiki/ are the originals, and they work on GitHub as they are. wiki/pages.json lists them in order.

How Thunderstore's wikis work (from its API description and public source code, read 2026-11-29):
- Pages can't come from the mod's zip. Each one is added by itself, on the website or through the API, with a title and Markdown.
- They're sorted by title, so each title starts with a number: "01 Home". There's no sidebar file.
- A page's address has a number Thunderstore gives it (.../wiki/123-01-home/), so it isn't known until the page exists. Until
  its number is in pages.json ("id"), links to that page go to the GitHub copy, so they always work. Once the pages are on
  Thunderstore, put in their numbers, build again, and update each page there.
- A page can have up to 100,000 characters. Thunderstore's Markdown guide is written for READMEs, and we assume wikis follow
  it too: pictures need a full https address, only some HTML works, and these don't: #section links, task lists, footnotes
  and :emoji: codes.
"""
import json, os, re, shutil, sys, unicodedata
sys.stdout.reconfigure(encoding="utf-8")
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LIMIT = 100_000
LINK = re.compile(r"(!?)\[((?:[^\[\]]|\[[^\]]*\])*)\]\(([^)\s]+)\)")


def slug(title):
    """The same as Django's slugify, which Thunderstore uses."""
    s = unicodedata.normalize("NFKD", title).encode("ascii", "ignore").decode()
    return re.sub(r"[-\s]+", "-", re.sub(r"[^\w\s-]", "", s.lower())).strip("-_")


def filename(title):
    """A file name that works on Windows. A colon there can put the text in a hidden stream and leave an empty file."""
    return re.sub(r'[<>:"/\\|?*]', " -", title).strip().rstrip(".") + ".md"


def prose(text):
    """The text without code, where links and tags are only examples."""
    text = re.sub(r"^(```|~~~).*?^\1[^\n]*$", "", text, flags=re.S | re.M)
    return re.sub(r"`[^`\n]*`", "", text)


def check(cfg, texts, exists):
    """texts: {file name: text}. exists(path): is this file in the repo? Returns the problems."""
    bad, pages = [], cfg["pages"]
    files = [p["file"] for p in pages]
    titles = [p["title"] for p in pages]
    for f in set(texts) - set(files) - {"_Sidebar.md"}: bad.append(f"{f} isn't in pages.json")
    for f in set(files) - set(texts): bad.append(f"{f} is in pages.json, but not in wiki/")
    if len(set(files)) != len(files) or len(set(map(slug, titles))) != len(titles): bad.append("a page or title is listed twice")
    if len({filename(t).lower() for t in titles}) != len(titles): bad.append("two titles would make the same file name")
    if [slug(t) for t in titles] != sorted(slug(t) for t in titles): bad.append("Thunderstore would sort the titles differently")
    ids = [str(p["id"]) for p in pages if p.get("id")]
    if len(set(ids)) != len(ids) or not all(i.isdigit() for i in ids): bad.append("the page numbers in pages.json are wrong")
    raw = f"https://raw.githubusercontent.com/{cfg['repo']}/{cfg['branch']}/"
    for p in pages:
        if not 1 <= len(p["title"]) <= 512: bad.append(f"{p['file']}: the title is too short or too long")
    for f, text in texts.items():
        t = prose(text)
        if not text.strip(): bad.append(f"{f} is empty")
        if len(text) > LIMIT * 0.95: bad.append(f"{f} is too long ({len(text)})")   # links get longer when it's built
        for pic, label, to in LINK.findall(t):
            if pic:
                if not label.strip(): bad.append(f"{f}: a picture has no description: {to}")
                if not to.startswith("https://"): bad.append(f"{f}: a picture needs a full https address: {to}")
                elif to.startswith(raw) and not exists(to[len(raw):]): bad.append(f"{f}: there's no picture at {to}")
                elif "raw.githubusercontent.com" in to and not to.startswith(raw): bad.append(f"{f}: a picture is in another repo or branch: {to}")
            elif "#" in to: bad.append(f"{f}: section links don't work on Thunderstore: {to}")
            elif not re.match(r"https://", to) and to not in files: bad.append(f"{f}: this link goes nowhere: {to}")
        if re.search(r"^\[[^\]]+\]:\s", t, re.M): bad.append(f"{f}: write links in place, not at the bottom")
        if re.search(r"^\s*[-*+] \[[ xX]\] ", t, re.M): bad.append(f"{f}: task lists don't work on Thunderstore")
        if re.search(r"\[\^[^\]]+\]", t): bad.append(f"{f}: footnotes don't work on Thunderstore")
        if re.search(r"(?<![\w:]):[a-z][a-z0-9_+-]*:(?![\w:])", t): bad.append(f"{f}: :emoji: codes don't work on Thunderstore")
        # <details> and <summary> are spoilers (for joy-of-discovery content); the store pages use them too
        for tag in re.findall(r"</?[a-zA-Z][^<>\n]*>", t):
            if not re.fullmatch(r"</?(details|summary)>", tag): bad.append(f"{f}: there's HTML (put it in `code` if it's an example): {tag}")
    # Thunderstore has no sidebar, so every page has to be reachable from the first one (the sidebar's links don't count)
    seen, todo = set(), files[:1]
    while todo:
        f = todo.pop()
        if f in seen or f not in texts: continue
        seen.add(f)
        todo += [to for pic, _, to in LINK.findall(prose(texts[f])) if not pic and to in files]
    for p in cfg["pages"]:
        # Renumbering the titles once cut letters off two of them ("14 ature: Pegasus"), and they went up like that
        bare = lambda t: re.sub(r"^(item|creature)-", "", slug(re.sub(r"^\d\d ", "", t)))
        if not bare(p["title"]).startswith(bare(p["file"][:-3].replace("-", " ")).split("-")[0]): bad.append(f"the title {p['title']!r} doesn't start like its file's name, {p['file']}")
    for f in files:
        if f in texts and f not in seen: bad.append(f"you can't get to {f} from {files[0]}")
    return bad


def convert(cfg, text):
    """One page's text with its links changed for Thunderstore. Code is left alone."""
    by = {p["file"]: p for p in cfg["pages"]}
    def change(m):
        pic, label, to = m.groups()
        if pic or to not in by: return m.group(0)
        p = by[to]
        if p.get("id"): url = f"https://thunderstore.io/c/{cfg['community']}/p/{cfg['package']}/wiki/{p['id']}-{slug(p['title'])}/"
        else: url = f"https://github.com/{cfg['repo']}/blob/{cfg['branch']}/wiki/{to}"
        return f"[{label}]({url})"
    parts = re.split(r"(^(?:```|~~~).*?^(?:```|~~~)[^\n]*$|`[^`\n]*`)", text, flags=re.S | re.M)
    return "".join(x if i % 2 else LINK.sub(change, x) for i, x in enumerate(parts))


def selftest():
    cfg = dict(repo="o/r", branch="main", community="c", package="o/p", pages=[dict(file="Home.md", title="01 Home"), dict(file="Two.md", title="02 Two's page", id="12")])
    good = {"Home.md": "# Hi\n[two](Two.md) and `[x](Nowhere)` and `<b>`\n![a jar](https://raw.githubusercontent.com/o/r/main/docs/a.jpg)\n", "Two.md": "Back [home](Home.md), 10:30:00"}
    here = lambda p: p == "docs/a.jpg"
    run = lambda **k: len(check(cfg, {**good, **k}, here)) > 0
    add = lambda t: {"Two.md": good["Two.md"] + "\n" + t}
    tests = {
        "good pages pass": check(cfg, good, here) == [],
        "a broken link": run(**add("[x](Nope.md)")), "a link with no .md": run(**add("[x](Home)")), "a section link": run(**add("[x](Home.md#hi)")),
        "a picture that isn't there": run(**add("![p](https://raw.githubusercontent.com/o/r/main/docs/b.jpg)")), "a relative picture": run(**add("![p](docs/a.jpg)")),
        "a picture in another repo": run(**add("![p](https://raw.githubusercontent.com/o/other/main/docs/a.jpg)")), "a picture with no description": run(**add("![](https://example.com/a.png)")),
        "HTML": run(**add("<script>x</script>")), "a task list": run(**add("- [ ] do it")), "a footnote": run(**add("so[^1]")), "an emoji code": run(**add("hi :smile:")),
        "a page that isn't listed": run(**{"Three.md": "x"}), "a page that's too long": run(**add("x" * LIMIT)), "a page you can't get to from Home": run(**{"Home.md": "# Hi"}), "a sidebar link isn't enough": run(**{"Home.md": "# Hi", "_Sidebar.md": "[two](Two.md)"}),
        "a page linked from another page is fine": check({**cfg, "pages": cfg["pages"] + [dict(file="Three.md", title="Item: Three")]}, {**good, **add("[three](Three.md)"), "Three.md": "x"}, here) == [],
        "a title with its first letters cut off": len(check({**cfg, "pages": [cfg["pages"][0], {**cfg["pages"][1], "title": "02 o's page"}]}, good, here)) > 0,
        "titles in the wrong order": len(check({**cfg, "pages": [{**cfg["pages"][0], "title": "09 Home"}, cfg["pages"][1]]}, good, here)) > 0,
        "file names work on Windows": filename("Item: Arc / Rifle?") == "Item - Arc  - Rifle -.md" and not any(ch in filename('a<b>c:d"e/f\\g|h?i*j') for ch in '<>:"/\\|?*'),
        "two titles with the same file name": len(check({**cfg, "pages": [cfg["pages"][0], {**cfg["pages"][1], "title": "Item: X"}, dict(file="Three.md", title="Item/ X")]}, {**good, **add("[three](Three.md)"), "Three.md": "x"}, here)) > 0,
        "links to pages with a number": "(https://thunderstore.io/c/c/p/o/p/wiki/12-02-twos-page/)" in convert(cfg, good["Home.md"]),
        "links to pages without one go to GitHub": "(https://github.com/o/r/blob/main/wiki/Home.md)" in convert(cfg, good["Two.md"]),
        "code and pictures aren't changed": "`[x](Nowhere)`" in convert(cfg, good["Home.md"]) and "![a jar](https://raw" in convert(cfg, good["Home.md"]) and convert(cfg, "`[x](Home.md)`") == "`[x](Home.md)`",
    }
    wrong = [k for k, ok in tests.items() if not ok]
    print(f"wiki.py's own tests: {len(tests) - len(wrong)} of {len(tests)} passed", wrong or "")
    return not wrong


def main():
    what = sys.argv[1] if len(sys.argv) > 1 else ""
    if what not in ("check", "build", "selftest"): sys.exit(__doc__)
    if not selftest(): sys.exit(3)
    if what == "selftest": return
    wiki = os.path.join(ROOT, "wiki")
    cfg = json.load(open(os.path.join(wiki, "pages.json"), encoding="utf-8"))
    texts = {f: open(os.path.join(wiki, f), encoding="utf-8").read() for f in sorted(os.listdir(wiki)) if f.endswith(".md")}
    bad = check(cfg, texts, lambda p: os.path.isfile(os.path.join(ROOT, *p.split("/"))))
    for b in bad: print("PROBLEM", b)
    print(f"{len(cfg['pages'])} pages, {len(bad)} problems; {sum(1 for p in cfg['pages'] if p.get('id'))} have Thunderstore numbers")
    if bad: sys.exit(1)
    if what == "check": return
    out = os.path.join(ROOT, "release", "wiki")
    if os.path.isdir(out): shutil.rmtree(out)
    os.makedirs(out)
    made = []
    for p in cfg["pages"]:
        text = convert(cfg, texts[p["file"]])
        assert len(text) <= LIMIT, (p["file"], "is too long once its links are changed", len(text))
        name = filename(p["title"])
        with open(os.path.join(out, name), "w", encoding="utf-8", newline="\n") as f: f.write(text)
        made.append({"title": p["title"], "file": name, "id": p.get("id")})
    with open(os.path.join(out, "titles.json"), "w", encoding="utf-8", newline="\n") as f: json.dump(made, f, indent=1, ensure_ascii=False)
    # Read everything back: each page has to be a file of its own, with all its text
    there = sorted(os.listdir(out))
    assert there == sorted([m["file"] for m in made] + ["titles.json"]), ("the files aren't the ones expected", len(there), len(made))
    for p, m in zip(cfg["pages"], made):
        assert open(os.path.join(out, m["file"]), encoding="utf-8", newline="").read() == convert(cfg, texts[p["file"]]), ("a page wasn't written properly", m["file"])
    print(f"made release/wiki: {len(made)} pages, all read back. titles.json has each page's exact title (file names can't have colons)")


if __name__ == "__main__": main()
