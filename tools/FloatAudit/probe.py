"""Create a synthetic standalone master in an empty scratch folder, never in game Data."""

import argparse
import math
from struct import pack, unpack


def sub(sig, b):
    return pack("<4sH", sig, len(b)) + b


def rec(sig, i, b):
    return pack("<4sIIIIHH", sig, len(b), int(i == 0), i, 0, 44, 0) + b


def scaled():
    vals = [
        0,
        5e-7,
        1e-6,
        1.5e-6,
        4.99e-5,
        5e-5,
        5.01e-5,
        0.001,
        1,
        1.000012,
        1.00006,
        math.pi,
        -math.pi / 2,
        2 * math.pi,
        2 * math.pi - 2.2e-6,
        2 * math.pi - 4e-6,
        12.5,
        10,
        -10,
        650,
        1e8,
        # Placement regression samples. SPED uses the same wbFloatAngle definition.
        -0.9324064,
        5.3507795,
        6.176385879516602,
        6.176386833190918,
        3.0500011,
        3.0500014,
    ]
    vals.extend(i / 32 for i in range(1, 1024, 2))
    out = rec(b"TES4", 0, sub(b"HEDR", pack("<fII", 1.7, len(vals) * 2 + 2, 5000)))
    for sig in (b"LIGH", b"MOVT"):
        group = b""
        for i, v in enumerate(vals):
            edid = sub(
                b"EDID",
                sig
                + ("{:08X}".format(unpack("<I", pack("<f", v))[0])).encode()
                + b"\0",
            )
            data = (
                sub(b"DATA", pack("<4I6fIf", 0, 10, 0, 0, 1, 90, 1, v, 1, 1, 5, 1))
                + sub(b"FNAM", pack("<f", 1))
                if sig == b"LIGH"
                else sub(b"MNAM", b"Sample\0")
                + sub(b"SPED", pack("<11f", *([v] * 11)))
                + sub(b"INAM", pack("<3f", v, v, v))
            )
            group += rec(sig, 2048 + i + 1000 * (sig == b"MOVT"), edid + data)
        out += pack("<4sI4sIII", b"GRUP", len(group) + 24, sig, 0, 0, 0) + group
    return out


def quest_timers():
    # Raw RNAM = 3 * odd / 16 gives exact six-place ties after division by 24.
    values = [0, 1, 24, 0.000011, 0.000013] + [3 * i / 16 for i in range(1, 1024, 2)]
    group = b"".join(
        rec(
            b"SMQN",
            2048 + i,
            sub(
                b"EDID",
                f"Timer{unpack('<I', pack('<f', value))[0]:08X}".encode() + b"\0",
            )
            + sub(b"DNAM", bytes(4))
            + sub(b"QNAM", pack("<I", 1))
            + sub(b"NNAM", bytes(4))
            + sub(b"FNAM", bytes(4))
            + sub(b"RNAM", pack("<f", value)),
        )
        for i, value in enumerate(values)
    )
    return (
        rec(b"TES4", 0, sub(b"HEDR", pack("<fII", 1.7, len(values) + 1, 3000)))
        + pack("<4sI4sIII", b"GRUP", len(group) + 24, b"SMQN", 0, 0, 0)
        + group
    )


def ordinary():
    values = [
        0,
        1,
        14,
        99,
        1891,
        0x80000000,
        0x7F7FFFFF,
        0xFF7FFFFF,
        0x7FC00000,
        0x7F800000,
        0xFF800000,
    ]
    for x in [0.0546875, 0.0078125, 0.1171875, 5e-7, 1.5e-6, 1.0, -0.0546875, 1.00001]:
        values.extend(unpack("<I", pack("<f", x))[0] + j for j in [-1, 0, 1])
    for x in [1e10, 1e12, 1e13, 1e20, -1e20, 1e30]:
        values.append(unpack("<I", pack("<f", x))[0])
    values.extend(unpack("<I", pack("<f", i / 128))[0] for i in range(1, 2048, 2))
    g = b"".join(
        rec(
            b"GLOB",
            2048 + i,
            sub(b"EDID", (f"Test{v:08X}").encode() + b"\0")
            + sub(b"FNAM", b"f")
            + sub(b"FLTV", pack("<I", v)),
        )
        for i, v in enumerate(values)
    )
    return (
        rec(b"TES4", 0, sub(b"HEDR", pack("<fII", 1.7, len(values) + 1, 3000)))
        + pack("<4sI4sIII", b"GRUP", len(g) + 24, b"GLOB", 0, 0, 0)
        + g
    )


parser = argparse.ArgumentParser(description=__doc__)
mode = parser.add_mutually_exclusive_group()
mode.add_argument("--timers", action="store_true", help="probe SMQN reset times")
mode.add_argument(
    "--scaled", action="store_true", help="probe LIGH and MOVT instead of GLOB"
)
args = parser.parse_args()
with open("FloatProbe.esm", "xb") as master:
    master.write(
        quest_timers() if args.timers else scaled() if args.scaled else ordinary()
    )
