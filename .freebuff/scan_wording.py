import re, os

ROOT = "Assets"
LANGS = ["en", "ja", "ko", "es", "zh_hans", "zh_hant"]
WORDING_DIR = "Assets/Resources/wording"

def load_keys(path):
    keys = {}
    if not os.path.exists(path):
        return keys
    with open(path, encoding="utf-8-sig") as f:
        for line in f:
            line = line.rstrip("\r\n")
            if not line or "," not in line:
                continue
            k, v = line.split(",", 1)
            keys[k] = v
    return keys

def load_lang_only(lang):
    d = {}
    d.update(load_keys(os.path.join(WORDING_DIR, "wording_%s.txt" % lang)))
    d.update(load_keys(os.path.join(WORDING_DIR, "master_wording_%s.txt" % lang)))
    d.update(load_keys(os.path.join(WORDING_DIR, "custom_wording_%s.txt" % lang)))
    return d

ja = load_lang_only("ja")
dicts = {lang: load_lang_only(lang) for lang in LANGS}

ref = {}
pat = re.compile(r'\b(WORD_[A-Z0-9_]+|MSG_[A-Z0-9_]+)\b')
for base, _, files in os.walk(ROOT):
    for fn in files:
        if not fn.endswith((".cs", ".prefab", ".asset", ".unity", ".txt")):
            continue
        if base.endswith("Resources\\wording") or base.endswith("Resources/wording"):
            continue
        p = os.path.join(base, fn)
        try:
            with open(p, encoding="utf-8", errors="ignore") as f:
                text = f.read()
        except Exception:
            continue
        for m in pat.finditer(text):
            ref.setdefault(m.group(1), set()).add(p.replace("\\", "/"))

print("Referenced keys:", len(ref))
for lang in LANGS:
    if lang == "ja":
        continue
    missing = []
    same_as_ja = []
    for k in sorted(ref):
        if k not in dicts[lang]:
            missing.append(k)
        elif k in ja and dicts[lang][k] == ja[k] and re.search(r"[\u3040-\u30ff\u4e00-\u9fff]", ja[k]):
            same_as_ja.append(k)
    print("\n== %s: %d referenced keys missing (fall back to Japanese), %d keep Japanese text ==" % (lang, len(missing), len(same_as_ja)))
    groups = {}
    for k in missing:
        areas = set()
        for loc in ref[k]:
            if "CustomMusicScoreManager" in loc:
                areas.add("CustomMusicScoreManager")
            elif "MusicScoreMaker" in loc:
                areas.add("MusicScoreMaker")
            elif "/Live" in loc or "/live" in loc:
                areas.add("Live")
            else:
                areas.add(os.path.dirname(loc))
        for a in areas:
            groups.setdefault(a, []).append(k)
    for area, keys in sorted(groups.items()):
        print(" -- %s (%d): %s" % (area, len(keys), ", ".join(keys[:80])))
