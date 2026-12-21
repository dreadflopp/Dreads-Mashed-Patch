"""Read-only SSE comparison against the pre-migration DMP 7076492 baseline. Run with Data directory and plugins.txt as positional arguments."""

import math
import struct
import sys
import zlib
from collections import Counter
from pathlib import Path

data, profile = map(Path, sys.argv[1:])
files = {p.name.lower(): p for p in data.iterdir()}
order = [
    "skyrim.esm",
    "update.esm",
    "dawnguard.esm",
    "hearthfires.esm",
    "dragonborn.esm",
]
order += [
    s[1:].lower()
    for s in profile.read_text(encoding="utf-8-sig").splitlines()
    if s.startswith("*")
]
fields = {
    "CELL": ("XCLL", [12, 16, 28, 32, 36, 76, 80, 84], 0),
    "LGTM": ("DATA", [12, 16, 28, 32, 36, 76, 80, 84], 0.0001),
    "CSTY": ("CSGD", range(0, 40, 4), 0.0001),
    "NPC_": ("NAM6", [0], 0.0001),
    "LIGH": ("FNAM", [0], 0.0001),
    "STAT": ("DNAM", [0], 0.0001),
    "DIAL": ("PNAM", [0], 0.0001),
    **{r: ("DATA", [4], 0.001) for r in ["WEAP", "ARMO", "MISC"]},
    "REFR": ("DATA", range(0, 12, 4), 0.000001),
    "ACHR": ("DATA", range(0, 12, 4), 0.000001),
}


def records(b, start, end):
    while start < end:
        sig, n, flags, fid = struct.unpack_from("<4sIII", b, start)
        if sig == b"GRUP":
            assert n >= 24
            yield from records(b, start + 24, start + n)
            start += n
            continue
        start += 24
        r = sig.decode("ascii")
        if r in fields or r in ("TES4", "SNCT"):
            payload = b[start : start + n]
            if flags & 0x40000:
                payload = zlib.decompress(payload[4:])
            yield r, fid, payload
        start += n
    assert start == end


def parts(b):
    pos = 0
    size = None
    while pos < len(b):
        sig, n = struct.unpack_from("<4sH", b, pos)
        pos += 6
        if sig == b"XXXX":
            size = int.from_bytes(b[pos : pos + 4], "little")
        else:
            if size is not None:
                n, size = size, None
            yield sig, b[pos : pos + n]
        pos += n
    assert pos == len(b)


def single(x):
    return struct.unpack("<f", struct.pack("<f", x))[0]


def ordinary(v):
    magnitude = abs(v) * 1_000_000
    if magnitude % 1 == 0.5 and math.frexp(magnitude)[0] * 2 > (1 << 19) / 350_592:
        return math.trunc(v * 1_000_000)
    return round(v * 1_000_000)


def angle(v):
    # I:5274,23767 uses single Pi for wrapping and extended Pi for scaling.
    turn = single(math.tau)
    a = v % turn
    if (
        abs(v) <= single(5e-7)
        or single(a) <= single(5e-7)
        or abs(single(a) - turn) <= min(single(a), turn) * single(5e-7)
    ):
        return 0
    return round(math.degrees(a) / 1e-4)


base = {}
previous = {}


def spatial(r, key, payload, mod):
    for sig, v in parts(payload):
        if sig not in (b"DATA", b"XLIG", b"XSCL"):
            continue
        label = r + "." + sig.decode()
        k = (key, sig)
        old = previous.get(k)
        previous[k] = (mod, v)
        if old is None:
            continue
        name, u = old
        stats[label, "adjacent"] += 1
        old_equal = new_equal = True
        valid = True
        for i in range(0, {b"DATA": 24, b"XLIG": 16, b"XSCL": 4}[sig], 4):
            if i + 4 > min(len(u), len(v)):
                valid = False
                break
            a, b = [struct.unpack_from("<f", x, i)[0] for x in (u, v)]
            if a == b:
                continue
            if not all(math.isfinite(x) and abs(x) < 9e12 for x in (a, b)):
                valid = False
                break
            if i >= 12 and sig == b"DATA":
                if max(abs(a), abs(b)) > 600:
                    valid = False
                    break
                d = abs(math.degrees(a) % 360 - math.degrees(b) % 360)
                current = min(d, 360 - d) <= 0.0001
                x, y = angle(a), angle(b)
            else:
                current = single(abs(a - b)) < single(
                    {b"DATA": 1e-6, b"XLIG": 1e-5, b"XSCL": 1e-4}[sig]
                )
                x, y = ordinary(a), ordinary(b)
            old_equal &= current
            new_equal &= x == y
            if current == (x == y):
                continue
            kind = "strict" if x == y else "loose"
            stats[label, kind] += 1
            if examples[label, kind] < 5:
                print(
                    label,
                    kind,
                    key,
                    name,
                    mod,
                    i,
                    a,
                    b,
                    x,
                    y,
                    u[:i] + u[i + 4 :] == v[:i] + v[i + 4 :],
                )
            examples[label, kind] += 1
        if valid and sig == b"DATA" and old_equal != new_equal:
            kind = "placement loose" if old_equal else "placement strict"
            if stats[label, kind] < 2:
                print(label, kind, key, name, mod, u.hex(), v.hex())
            stats[label, kind] += 1


stats = Counter()
examples = Counter()
focus = {0x165AA, 0x16DF2, 0x30313}
chains = {fid: [] for fid in focus}


def lighting_owner(chain, normalize):
    # Narrow replay of AbstractPropertyHandler and ReversionHistory for three
    # inspected XCLL chains. Only the fade-begin residual needs normalization.
    def key(raw):
        if normalize and abs(struct.unpack_from("<f", raw, 80)[0]) <= single(5e-7):
            return raw[:80] + bytes(4) + raw[84:]
        return raw

    owner, chosen, _ = chain[0]
    baseline = key(chosen)
    history = []
    for source, incoming, deps in chain[1:]:
        if key(incoming) == key(chosen):
            continue
        if key(incoming) != baseline:
            if key(chosen) != baseline:
                history.append((owner, chosen))
            owner, chosen = source, incoming
        elif owner in deps:
            while history:
                owner, chosen = history.pop()
                if owner not in deps:
                    break
            else:
                owner, chosen = source, incoming
    return owner, chosen


seen = 0
for mod in dict.fromkeys(order):
    if mod not in files:
        print("missing", mod)
        continue
    seen += 1
    buf = files[mod].read_bytes()
    stream = records(buf, 0, len(buf))
    masters = [
        v.rstrip(b"\0").decode("cp1252").lower()
        for k, v in parts(next(stream)[2])
        if k == b"MAST"
    ] + [mod]
    for r, fid, payload in stream:
        if r == "SNCT":
            if mod != "mashedpatch.esp":
                for tag, v in parts(payload):
                    if tag not in (b"VNAM", b"UNAM") or len(v) != 2:
                        continue
                    k = (masters[fid >> 24], hex(fid & 0xFFFFFF), tag)
                    b = int.from_bytes(v, "little")
                    if k in previous:
                        name, a = previous[k]
                        stats[r, "adjacent"] += 1
                        if a != b and single(
                            abs(single(a / 65535) - single(b / 65535))
                        ) < single(0.0001):
                            print("SNCT loose", k, name, mod, a, b)
                            stats[r, "loose"] += 1
                    previous[k] = (mod, b)
            continue
        if r in ("REFR", "ACHR") and mod != "mashedpatch.esp":
            spatial(r, (masters[fid >> 24], hex(fid & 0xFFFFFF)), payload, mod)
        if masters[fid >> 24] != "skyrim.esm":
            continue
        key = (r, fid & 0xFFFFFF)
        sig, offsets, tol = fields[r]
        raw = next((v for k, v in parts(payload) if k == sig.encode()), None)
        if not raw:
            continue
        if r == "CELL" and key[1] in focus:
            chains[key[1]].append((mod, raw, masters[:-1]))
            print(
                "chain", hex(key[1]), mod, raw.hex(), "true light.esp" in masters[:-1]
            )
        if mod == "skyrim.esm":
            base[key] = raw
            continue
        if key not in base or mod == "mashedpatch.esp":
            continue
        orig = base[key]
        stats[r, "pairs"] += 1
        strict = False
        for i in offsets:
            if i + 4 > min(len(orig), len(raw)):
                continue
            a, b = [struct.unpack_from("<f", x, i)[0] for x in (orig, raw)]
            if a == b:
                continue
            if not all(math.isfinite(x) and abs(x) < 9e12 for x in (a, b)):
                stats[r, "excluded"] += 1
                continue
            same = ordinary(a) == ordinary(b)
            current = single(abs(a - b)) < single(tol) if tol else False
            if current == same:
                continue
            label = "strict" if same else "loose"
            stats[r, label] += 1
            if same:
                strict = True
            if examples[r, label] < 3:
                print(
                    r,
                    label,
                    hex(key[1]),
                    mod,
                    i,
                    a,
                    b,
                    ordinary(a),
                    ordinary(b),
                )
            examples[r, label] += 1
        if (
            strict
            and r == "CELL"
            and len(raw) == len(orig)
            and raw[:80] + raw[84:] == orig[:80] + orig[84:]
        ):
            stats[r, "only80"] += 1
            print("isolated", hex(key[1]), mod)
for fid, chain in sorted(chains.items()):
    inputs = [row for row in chain if row[0] != "mashedpatch.esp"]
    patch = next((raw for mod, raw, _ in chain if mod == "mashedpatch.esp"), None)
    if (
        inputs
        and inputs[0][0] == "skyrim.esm"
        and all(len(row[1]) >= 84 for row in inputs)
    ):
        for normalized in (False, True):
            owner, chosen = lighting_owner(inputs, normalized)
            print(
                "replay",
                hex(fid),
                "normalized" if normalized else "exact",
                owner,
                "matches patch",
                chosen == patch,
            )

print("files", seen)
for k, v in sorted(stats.items()):
    print(*k, v)
