"""python -I tools/package_release.py
Builds the mod in Release (no test code), checks the DLL has no test classes, then makes the Thunderstore package
release/PegasusInAJar-<version>.zip. It never posts anything, and never replaces a package that already exists."""
import glob, json, os, re, struct, subprocess, sys, zipfile

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
at = lambda *p: os.path.join(R, *p)
src = at("src", "Pegasus")

# Test code that must never ship (Thunderstore's rule): the self-test and everything only it uses, all compiled only in
# Debug builds. Searched for in the whole decompiled DLL, not just its class list.
TEST_CODE = [r"\bSelfTest", r"selftest", r"--pegasus-", r"\bPretend\b", r"\bReturns\b", r"\bHurry\b", r"\bOnDisk\b",
             r"\bPlayed\b", r"\bDescribe\b", r"\bclass Expected\b"]

def test_code_in(dll):
    """Every test-code pattern found in the decompiled DLL."""
    ilspy = os.path.join(os.path.expanduser("~"), ".dotnet", "tools", "ilspycmd")
    code = subprocess.run([ilspy, dll], capture_output=True, text=True, check=True).stdout
    assert "class Plugin" in code, "couldn't decompile " + dll
    return [p for p in TEST_CODE if re.search(p, code, re.I if p.islower() else 0)]

if len(sys.argv) == 3 and sys.argv[1] == "--check":   # python -I tools/package_release.py --check <dll>: only the test-code check
    found = test_code_in(sys.argv[2])
    if found: sys.exit("test code in " + sys.argv[2] + ": " + ", ".join(found))
    print("no test code in", sys.argv[2]); sys.exit(0)
version = re.search(r"<Version>([0-9.]+)</Version>", open(os.path.join(src, "Pegasus.csproj"), encoding="utf-8").read()).group(1)
assert f'Version = "{version}"' in open(os.path.join(src, "Plugin.cs"), encoding="utf-8").read(), "Plugin.cs has another version"
assert re.search(rf"^## {re.escape(version)}$", open(at("release", "CHANGELOG.md"), encoding="utf-8").read(), re.M), "no changelog entry for " + version
# Saved pegasi only keep their coat number, so the coats can't change once the mod is out
assert 'const string Known = "";' not in open(at("tools", "coat_preview", "Program.cs"), encoding="utf-8").read(), "the coats haven't been locked"

manifest = {
    "name": "PegasusInAJar",
    "version_number": version,
    "website_url": "https://github.com/9-7-8/LC_PegasusInAJar",
    "description": "Tame a wild pegasus, keep it in a jar, and fly your scrap back to the ship. Saddlebags, hunger, a different coat for every pegasus, and a chance of being thrown off. Works with Company R&D.",
    "dependencies": ["BepInEx-BepInExPack-5.4.2305", "Evaisa-LethalLib-1.2.0"],
}
assert len(manifest["description"]) <= 250, len(manifest["description"])

with open(at("release", "icon.png"), "rb") as f:
    assert struct.unpack(">II", f.read(24)[16:24]) == (256, 256), "the icon must be 256x256"

subprocess.run(["dotnet", "build", "-c", "Release", "-nologo", "-v", "q", src], check=True)
dll = os.path.join(src, "bin", "Release", "netstandard2.1", "PegasusInAJar.dll")
found = test_code_in(dll)
if found: sys.exit("test code in the release DLL, not packaging: " + ", ".join(found))
print("release DLL: no test code")
for s in glob.glob(os.path.join(src, "**", "*.cs"), recursive=True) + [os.path.join(src, "Pegasus.csproj")] + glob.glob(os.path.join(src, "Resources", "*")):
    assert os.path.getmtime(dll) >= os.path.getmtime(s), "build again: " + os.path.basename(s) + " is newer than the DLL"

out = at("release", f"PegasusInAJar-{version}.zip")
if os.path.exists(out): sys.exit(f"{out} already exists (it may be uploaded): raise the version first")
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
    z.writestr("manifest.json", json.dumps(manifest, indent=2))
    for name in ("icon.png", "README.md", "CHANGELOG.md"): z.write(at("release", name), name)
    for name in ("LICENSE", "CREDITS.md"): z.write(at(name), name)
    z.write(dll, "BepInEx/plugins/PegasusInAJar/PegasusInAJar.dll")
    # Coroner death lines: Coroner reads every Strings_<lang>_<suffix>.xml in this folder (only used if Coroner is installed)
    z.write(at("release", "coroner", "Strings_en-us_pegasusinajar.xml"), "BepInEx/config/EliteMasterEric-Coroner/Strings_en-us_pegasusinajar.xml")
print("PACKAGE", out, os.path.getsize(out) // 1024, "KB; description", len(manifest["description"]), "characters")
expected = {"manifest.json", "icon.png", "README.md", "CHANGELOG.md", "LICENSE", "CREDITS.md", "BepInEx/plugins/PegasusInAJar/PegasusInAJar.dll",
            "BepInEx/config/EliteMasterEric-Coroner/Strings_en-us_pegasusinajar.xml"}
with zipfile.ZipFile(out) as z:
    assert set(z.namelist()) == expected, z.namelist()   # nothing from the game or other mods
    for i in z.infolist():
        print("  ", i.filename, i.file_size)
        data = z.read(i).lower()
        for word in (b"is" + b"abe", b"ix" + b"ora", b"herr" + b"ick"):
            assert word not in data and word.decode().encode("utf-16-le") not in data, (i.filename, "contains a private name")
print("no private names in the package")
