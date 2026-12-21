"""Generate or query a local float migration queue. Run with --help for filters."""

import argparse
import csv
import json
import re
import subprocess
import sys
import tempfile
from collections import Counter
from functools import cache
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CACHE = ROOT / "artifacts/float-audit/queue.tsv"
REVISION = "f5c00f3fa3ee39511185515802647246c807f759"
# Definition exceptions verified in docs/FLOAT_COMPARISONS.md. These take
# precedence over label matching, including when a delegate is already bound.
INTEGER = {
    "ARMO.ArmorRating",
    "INFO.Flags.ResetHours",
    "SNCT.StaticVolumeMultiplier",
    "SNCT.DefaultMenuVolume",
    "WTHR.TransDelta",
    "WTHR.WindDirection",
    "WTHR.WindDirectionRange",
    "REVB.DecayHfRatio",
    "SNDR.StaticAttenuation",
    "MUSC.Data.DuckingDecibel",
    "NPC_.TintLayers[].InterpolationValue",
}
PERCENT_BYTES = {
    "LVLI.ChanceNone",
    "LVLN.ChanceNone",
    "LVSP.ChanceNone",
    "REVB.DensityPercent",
    "REVB.DiffusionPercent",
    "WTHR.WindSpeed",
    "WTHR.SunGlare",
    "WTHR.SunDamage",
    "WTHR.PrecipitationBeginFadeIn",
    "WTHR.PrecipitationEndFadeOut",
    "WTHR.ThunderLightningBeginFadeIn",
    "WTHR.ThunderLightningEndFadeOut",
    "WTHR.ThunderLightningFrequency",
    "WTHR.VisualEffectBegin",
    "WTHR.VisualEffectEnd",
}
SPECIAL = {
    "LIGH.FlickerPeriod": "T10480 x0.01",
    "LIGH.FOV": "T3644 after-load default",
    "LIGH.FalloffExponent": "T3644 after-load default",
    "LIGH.FadeValue": "T3644 after-load default",
    "MOVT.RotateInPlaceWalk": "T10035 angle",
    "MOVT.RotateInPlaceRun": "T10036 angle",
    "MOVT.RotateWhileMovingRun": "T10037 angle",
    "MOVT.AnimationChangeThresholds": "T10040 mixed units",
    "REFR.Primitive": "T12252 scaled bounds and RGB",
    "REFR.RoomPortal": "T12285 ignored, scaled size",
    "REFR.OcclusionPlane": "T12279 scaled size",
}
HEADER = ["Group", "Record", "Property or method", "Source", "Evidence"]


def run(*args):
    result = subprocess.run(
        args, check=False, cwd=ROOT, stdout=subprocess.PIPE, stderr=subprocess.STDOUT
    )
    if result.returncode:
        sys.exit(result.stdout.decode(errors="replace"))
    return result.stdout


def read_rows(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.reader(stream, delimiter="\t"))


def refresh(folder):
    tes = folder / "wbDefinitionsTES5.pas"
    tes.write_bytes(
        run(
            "git", "-C", "XEditSource", "show", REVISION + ":Core/wbDefinitionsTES5.pas"
        )
    )
    run(
        "dotnet",
        "run",
        "--project",
        "tools/RecordHandlerCoverage",
        "--",
        ROOT,
        folder / "coverage.md",
        folder / "record-handler-coverage.json",
        "tools/RecordHandlerCoverage/coverage-overrides.json",
    )
    run("dotnet", "run", "--project", "tools/FloatAudit", "--", tes, folder)
    return tes.read_text(encoding="utf-8-sig").splitlines()


def normalized(label):
    return re.sub("[^a-z0-9]", "", label.lower())


REVIEWED = {
    (getter, path): policy if policy == "default" else "FloatComparison." + policy
    for _, getter, policy, paths in read_rows(ROOT / "docs/float-scalars.tsv")[1:]
    for path in paths.split(",")
}


def scalar_group(code, getter, path, comparer, lines, tes):
    key = f"{code}.{path}"
    expected = REVIEWED.get((getter, path))
    if expected and comparer != expected:
        return "verify", f"expected {expected}, found {comparer}"
    if expected and SPECIAL.get(key, "").endswith("after-load default"):
        return "bound", "ordinary single, T3644 repair excluded"
    if expected:
        return "bound", "ordinary single" if comparer == "default" else comparer
    if key in INTEGER or key in SPECIAL:
        return (
            "special" if key in SPECIAL else "integer",
            SPECIAL.get(key, "stored integer") + f", {comparer}",
        )
    if comparer != "default":
        return (
            "bound" if comparer == "FloatComparison.AreEqual" else "custom",
            comparer,
        )
    # A unique, unscaled label is a lead only. Do not treat callbacks, extra
    # arguments, angle helpers or a nearby match on another sibling as proof.
    matches = []
    for number in lines:
        if not number:
            continue
        match = re.search(
            r"\bwbFloat\((?:\w{4},\s*)?'([^']+)'(?:,\s*cpNormal,\s*(?:True|False))?\)",
            tes[number - 1],
        )
        if match and normalized(match[1]) == normalized(path.split(".")[-1]):
            matches.append(number)
    if len(matches) == 1:
        return "candidate", f"T{matches[0]} ordinary label"
    return "verify", "check definition and storage"


# Only classify reviewed owner/registration pairs. New vector fields remain visible.
GEOMETRY_DELEGATES = {
    "REFR.Primitive": "Primitive",
    "REFR.RoomPortal": "Bounding",
    "REFR.OcclusionPlane": "Bounding",
    "REFR.TeleportDestination": "Teleport",
    "REFR.WaterVelocity": "WaterVelocity",
    "RACE.MountData": "Mount",
    "NAVM.Data": "Navmesh",
}
GEOMETRY_HANDLERS = {
    "ACHR.Placement": "PlacementPropertyHandler",
    "REFR.Placement": "PlacementPropertyHandler",
    "REFR.LightData": "LightDataHandler",
    "CELL.WaterVelocity": "WaterVelocityHandler",
    "REGN.RegionAreas": "RegionAreasHandler",
    "BPTD.Parts": "BodyPartRowsHandler",
    **{
        key: "SimpleReflectionPropertyHandler"
        for key in (
            "REFR.BoundHalfExtents",
            "LSCR.InitialTranslationOffset",
            "MATO.ProjectionVector",
            "WATR.LinearVelocity",
            "WATR.AngularVelocity",
        )
    },
    **{
        f"{code}.{prop}": "TransformPropertyHandler"
        for code in ["PARW", "PBAR", "PBEA", "PCON", "PFLA", "PGRE", "PHZD", "PMIS"]
        for prop in ("Placement", "Scale")
    },
}


AGGREGATE_HANDLERS = {
    "IPCT.Decal": "ImpactDecalBoundsHandler",
    "NPC_.FaceMorph": "NpcAppearanceHandler",
    "NPC_.Weight": "NpcAppearanceHandler",
    "NPC_.TintLayers": "NpcAppearanceHandler",
    "LENS.Sprites": "NestedAssetPropertyHandler",
    "RACE.Starting": "RaceStartingHandler",
    "RACE.Regen": "RaceRegenHandler",
    "SHOU.WordsOfPower": "WordsOfPowerHandler",
}


@cache
def source_text(path):
    return (ROOT / "DreadsMashedPatch" / path).read_text(encoding="utf-8-sig")


def aggregate_policy(code, root, paths, reg, source):
    key = f"{code}.{root}"
    audio = {
        "MUSC.Data": (
            "GeneratedCopyReflectionPropertyHandler",
            "Comparisons/AggregateComparison",
            "DuckingDecibel",
        ),
        "REVB.DecayHfRatio": (
            "ReverbDataHandler",
            "ByRecord/ReverbParameters/ReverbDataHandler",
            "DecayHfRatio",
        ),
        "SNDR.StaticAttenuation": (
            "SoundDescriptorVolumeHandler",
            "ByRecord/SoundDescriptor/BnamHandlers",
            "StaticAttenuation",
        ),
    }.get(key)
    if audio:
        handler, file, member = audio
        expected = ".DuckingDecibel:Single" if code == "MUSC" else ":Single"
        body = source_text(f"PropertyHandlers/{file}.cs")
        if (
            paths == [expected]
            and handler + ":" in reg
            and (code != "MUSC" or "AggregateComparison.MusicTypeDataEqual" in source)
            and f"FloatComparison.StoredIntegersEqual(left.{member}, right.{member}, 100)"
            in body
        ):
            return "bound", "stored integer hundredths"
        return "verify", "check audio owner and storage"
    if code == "EFSH" and paths == [":Single"]:
        shader = source_text("PropertyHandlers/ByRecord/EffectShader/EffectShaderDataHandler.cs")
        if (
            f"{root} = false" in shader
            and f"FloatComparison.AreEqual(value1.{root}, value2.{root})" in shader
        ):
            return "bound", "masked shader float"
        return "verify", "check shader mask and key"
    if code in {"VOLI", "TREE", "PROJ"} and paths in ([":Single"], ["?:Single"]):
        path = {
            "VOLI": "ByRecord/VolumetricLighting/LightingPresetHandler",
            "TREE": "ByRecord/Tree/TreeDataHandler",
            "PROJ": "ByRecord/Projectile/ProjectileAtomicGroupHandlers",
        }[code]
        body = source_text(f"PropertyHandlers/{path}.cs")
        member = {
            "ExplosionAltTriggerProximity": "Proximity",
            "ExplosionAltTriggerTimer": "Timer",
            "MuzzleFlashDuration": "Duration",
            "CollisionRadius": "Radius",
        }.get(root, root)
        method = (
            "ColorChannelsEqual"
            if root in {"ColorR", "ColorG", "ColorB"}
            else "AreEqual"
        )
        if re.search(
            rf"FloatComparison\.{method}\(\w+\.{member}, \w+\.{member}\)", body
        ):
            return "bound", method
        return "verify", f"check {member}"
    if key in {"RACE.Height", "RACE.Weight"}:
        if re.search(
            rf'GenderedItemHandler<float, float, [^>]+>\("{root}".*FloatComparison.AreEqual',
            source,
        ):
            return "bound", "gendered scalar keys"
        return "verify", "check male and female keys"
    if key in AGGREGATE_HANDLERS:
        handler = AGGREGATE_HANDLERS[key]
        if handler + ":" in reg:
            return "bound", "reviewed group handler"
        return "verify", f"check {handler}"
    if "GeneratedCopyReflectionPropertyHandler:" not in reg:
        return None
    delegate = re.search(
        rf'"{re.escape(root)}",\s*value => value.DeepCopy\(\),\s*AggregateComparison\.(\w+)',
        source,
    )
    if not delegate:
        return None
    body = source_text("PropertyHandlers/Comparisons/AggregateComparison.cs")
    method = delegate[1]
    definition = body.partition(f"bool {method}(")[2].partition(";")[0]
    phoneme = body.partition("bool PhonemeEqual(")[2].partition(";")[0]
    for path in paths:
        members = path.split(":")[0].strip(".").split(".")
        if f"left.{members[0]}," not in definition:
            return "verify", f"check {method} {path}"
        if (
            len(members) > 1
            and method == "FaceFxPhonemesEqual"
            and f"left.{members[1]}," not in phoneme
        ):
            return "verify", f"check phoneme {path}"
    return "bound", method


# A reviewed owner must still expose the expected number of float paths.
# Delegates are checked at the registration, shared handlers by registered owner.
COLLECTION_DELEGATES = {
    "ActivateParents": ("CollectionEntryComparison.ActivateParentsEqual", 1),
    "DistantLodData": ("CollectionComparisonHelper.FloatsEqual", 1),
    "MovementTypes": ("CollectionEntryComparison.MovementTypesEqual", 11),
    "Quests": ("CollectionEntryComparison.StoryQuestsEqual", 1),
    "Objects": ("CollectionEntryComparison.RegionObjectsEqual", 6),
    "Sounds": ("CollectionEntryComparison.RegionSoundsEqual", 1),
}
COLLECTION_HANDLERS = {
    "Actions": ("SceneActionsHandler", 3),
    "Aliases": ("AliasesHandler", 2),
    "Attacks": ("AttacksHandler", 8),
    "Clouds": ("CloudLayersHandler", 6),
    "Conditions": ("ConditionsHandler", 1),
    "CuePoints": ("CuePointsHandler", 1),
    "DialogConditions": ("DialogConditionsHandler", 1),
    "Entries": ("EntriesHandler", 1),
    "EventConditions": ("EventConditionsHandler", 1),
    "HeadData": ("RaceHeadDataHandler", 1),
    "MenuButtons": ("MenuButtonsHandler", 1),
    "Objectives": ("ObjectivesHandler", 1),
    "PerkTree": ("PerkTreeHandler", 2),
    "Phases": ("ScenePhasesHandler", 2),
    "Stages": ("StagesHandler", 1),
}


def collection_policy(code, root, paths, reg, source):
    pending = "collection", "check identity and contents"
    if root in COLLECTION_DELEGATES:
        method, count = COLLECTION_DELEGATES[root]
        return (
            ("bound", method) if method in source and len(paths) == count else pending
        )
    if root == "VirtualMachineAdapter":
        if code in {"PERK", "PACK"}:
            method = "PerkAdapterEqual" if code == "PERK" else "PackageAdapterEqual"
            return (
                ("bound", method)
                if f"CollectionEntryComparison.{method}" in source and len(paths) == 2
                else pending
            )
        if code == "QUST":
            if "QuestFragmentAliasHandler" not in source:
                return pending
            handler, count = "QuestScriptsHandler", 4
        elif reg.startswith(
            (
                "SimpleReflectionVirtualMachineAdapterHandler:",
                "VirtualMachineAdapterHandler:",
            )
        ):
            handler, count = reg.split(":")[0], 2
        else:
            return pending
    elif root == "Effects":
        handler = "EffectHandler" if code in {"ALCH", "INGR"} else "EffectsHandler"
        count = 20 if code == "PERK" else 2
    elif root == "Items":
        handler, count = ("ItemsHandler" if code == "COBJ" else "ItemHandler"), 1
    elif root in COLLECTION_HANDLERS:
        handler, count = COLLECTION_HANDLERS[root]
    else:
        return pending
    if len(paths) != count or handler + ":" not in reg:
        return pending
    if code == "QUST" and root == "Aliases":
        return "partial", "CTDA bound, alias inventory compares item and count only"
    return "bound", "reviewed collection owner"


def classify_root(code, root, paths, reg, source):
    key = f"{code}.{root}"
    if code in {"IMAD", "LAND", "DOBJ"}:
        return "dormant", "handler only"
    if reg == "IntentionalExclusion":
        return "excluded", reg
    if reg == "AliasOrDuplicate":
        if (
            key == "SCEN.VirtualMachineAdapter"
            and len(paths) == 2
            and "new SceneScriptsHandler()" in source
        ):
            return "bound", "alias via SceneScriptsHandler"
        if (
            key == "WRLD.WorldMapCellOffset"
            and paths == [":P3Float"]
            and "new WorldMapOffsetHandler()" in source
        ):
            return "bound", "alias via WorldMapOffsetHandler"
        return "alias", "check owning group"
    if reg in {"MissingCandidate", "PartialCandidate"}:
        return "unmapped", reg
    aggregate = aggregate_policy(code, root, paths, reg, source)
    if aggregate:
        return aggregate
    if key in GEOMETRY_DELEGATES:
        method = GEOMETRY_DELEGATES[key]
        if (
            f'"{root}", value => value.DeepCopy(), GeometryComparison.{method})'
            in source
        ):
            return (
                "raw" if key == "NAVM.Data" else "bound"
            ), f"GeometryComparison.{method}"
        return "verify", f"check GeometryComparison.{method}"
    if key in GEOMETRY_HANDLERS:
        handler = GEOMETRY_HANDLERS[key]
        if handler + ":" in reg:
            return "bound", "reviewed geometry handler"
        return "verify", f"check {handler}"
    if key == "CELL.MaxHeightData":
        return "raw", "MHDT simple mode"
    if (
        key == "MOVT.AnimationChangeThresholds"
        and "value.DeepCopy(), ThresholdsEqual" in source
        and all(
            f"FloatComparison.{method}(left.{leaf}, right.{leaf})" in source
            for leaf, method in [
                ("Directional", "AngularSpeedsEqual"),
                ("RotationSpeed", "AngularSpeedsEqual"),
                ("MovementSpeed", "AreEqual"),
            ]
        )
    ):
        return "bound", SPECIAL[key]
    if len(paths) == 1:
        leaf = key + paths[0].split(":")[0].replace("?", "")
        handler = {
            "NPC_.PlayerSkills.FarAwayModelDistance": "PlayerSkillsFarAwayModelDistanceHandler",
            "ENCH.ChargeTime": "ChargeTimeHandler",
            "WRLD.DistantLodMultiplier": "DistantLodMultiplierHandler",
            "WRLD.LodWaterHeight": "LodDataHandler",
            "WRLD.WorldMapOffsetScale": "WorldMapOffsetHandler",
        }.get(leaf)
        if leaf.endswith(".Weight"):
            handler = "WeightHandler"
        if handler and handler + ":" in reg:
            return "bound", "reviewed scalar handler"
    if key in SPECIAL:
        return "special", SPECIAL[key]
    if (
        paths == [":Percent"]
        and key in PERCENT_BYTES
        or (key == "SOPM.Data" and paths == [".ReverbSendPercent:Percent"])
    ):
        return "percent", "integer-backed Percent wrapper, retain typed equality"
    if all(
        p.endswith(":Percent") or key + p.split(":")[0].replace("?", "") in INTEGER
        for p in paths
    ):
        return "integer", "check storage"
    if key in {"CELL.Lighting", "LGTM.AmbientColors", "LGTM.DirectionalAmbientColors"}:
        # Keep partial migrations visible if any reviewed binding disappears.
        general = (
            ROOT
            / "DreadsMashedPatch/PropertyHandlers/Comparisons/AmbientColorsComparison.cs"
        )
        scale = (
            general.exists()
            and "FloatComparison.AreEqual(left.Scale, right.Scale)"
            in general.read_text()
        )
        if code == "CELL":
            body = (
                ROOT / "DreadsMashedPatch/PropertyHandlers/ByRecord/Cell/LightingHandler.cs"
            ).read_text()
            wired = "AmbientColorsComparison.AreEqual" in body and all(
                f"FloatComparison.AreEqual(value1.{leaf}, value2.{leaf})" in body
                for leaf in [p.split(":")[0].lstrip(".") for p in paths]
                if leaf != "AmbientColors.Scale"
            )
        else:
            wired = bool(
                re.search(f'"{root}",[^;{{}}]*AmbientColorsComparison.AreEqual', source)
            )
        if wired and scale:
            return "bound", "reviewed lighting bindings"
    if (
        any("P3Float" in p or "P2Float" in p for p in paths)
        or "TransformPropertyHandler" in reg
    ):
        return "geometry", "check axes and units"
    if any("[]" in p for p in paths):
        return collection_policy(code, root, paths, reg, source)
    return "aggregate", "check owner and masks"


def queue(folder, tes):
    coverage = json.loads(
        (folder / "record-handler-coverage.json").read_text(encoding="utf-8-sig")
    )
    files = {x["Getter"]: x["Handler"] for x in coverage}
    bindings = read_rows(folder / "bindings.tsv")
    found = {(getter, path) for getter, path, *_ in bindings}
    for getter, path in sorted(REVIEWED.keys() - found):
        yield "verify", "*", path, "docs/float-scalars.tsv", f"{getter} binding missing"
    used = set()
    for code, getter, anchor, root, reg, leaves, labels in read_rows(
        folder / "float-fields.tsv"
    )[1:]:
        pending = leaves.split(",")
        for i, (owner, path, kind, loc, comparer) in enumerate(bindings):
            if owner != getter or path.split(".")[0] != root:
                continue
            used.add(i)
            group, reason = scalar_group(
                code, getter, path, comparer, map(int, labels.split(",")), tes
            )
            if group == "verify":
                reason += f" from T{anchor}"
            yield group, code, path, loc, f"{kind} {reason}"
            pending = [
                p for p in pending if root + p.split(":")[0].replace("?", "") != path
            ]
        if pending:
            filename = files[getter]
            handler_path = "RecordHandlers/ByRecord/" + filename
            source = source_text(handler_path)
            group, reason = classify_root(code, root, pending, reg, source)
            lines = ",".join(dict.fromkeys(re.findall(r":(\d+)", reg)))
            where = handler_path + (":" + lines if lines else "")
            owners = list(dict.fromkeys(re.findall(r"(\w+):\d+", reg)))
            evidence = ", ".join(owners[:3])
            if len(owners) > 3:
                evidence += ", ..."
            if len(pending) == 1 and pending[0].startswith("."):
                root += pending[0].split(":")[0]
            yield (
                group,
                code,
                root,
                where,
                f"{reason}, T{anchor}, paths={len(pending)} {evidence}".rstrip(),
            )
    for i, (getter, path, kind, loc, comparer) in enumerate(bindings):
        if i not in used:
            group = "unmapped"
            if getter == "TRecordGetter":
                group = (
                    "bound" if REVIEWED.get((getter, path)) == comparer else "shared"
                )
            yield (
                group,
                "*",
                path,
                loc,
                f"{getter} {kind} {comparer}",
            )
    reviewed_sites = {
        ("RecordHandlers/ByRecord/RaceRecordHandler.cs", "-"): "aggregate-site",
        ("PropertyHandlers/ByRecord/Cell/MaxHeightDataHandler.cs", "AreValuesEqual"): "raw-site",
        (
            "PropertyHandlers/General/ReferenceGroupHandlers.cs",
            "AreValuesEqual",
        ): "geometry-site",
        (
            "PropertyHandlers/Reflection/SimpleReflectionPropertyHandler.cs",
            "AreValuesEqual",
        ): "geometry-site",
    }
    for file, method, lines in read_rows(folder / "float-sites.tsv")[1:]:
        if method.startswith("Format") or method in {
            "SetValue",
            "ProjectMeshes",
            "HasSpatialDependencies",
            "NeedsXEditDirectionFlip",
        }:
            group = "context"
        elif file.endswith(
            (
                "/AbstractPropertyHandler.cs",
                "/LodDataHandler.cs",
                "/MovementTypeRecordHandler.cs",
            )
        ):
            group = "scalar-site"
        elif file.endswith(
            (
                "/GeometryComparison.cs",
                "/PlacementPropertyHandler.cs",
                "/BodyPartRowsHandler.cs",
                "/WorldMapOffsetHandler.cs",
                "/WaterVelocityHandler.cs",
                "/LightDataHandler.cs",
                "/RegionAreasHandler.cs",
            )
        ):
            group = "geometry-site"
        elif file.endswith(
            (
                "/AggregateComparison.cs",
                "/BnamHandlers.cs",
                "/ReverbDataHandler.cs",
                "/EffectShaderDataHandler.cs",
                "/ImageSpaceAdapterAtomicHandlers.cs",
                "/DecalHandlers.cs",
                "/FlareDefinitionHandler.cs",
                "/NpcAppearanceHandler.cs",
                "/ProjectileAtomicGroupHandlers.cs",
                "/RaceRegenHandler.cs",
                "/RaceStartingHandler.cs",
                "/WordsOfPowerHandler.cs",
                "/TreeDataHandler.cs",
                "/LightingPresetHandler.cs",
            )
        ):
            group = "aggregate-site"
        elif file.endswith(
            (
                "/AbstractConditionsHandler.cs",
                "/ConditionComparison.cs",
                "/AbstractEffectsHandler.cs",
                "/AbstractInventoryItemsHandler.cs",
                "/AbstractScriptListPropertyHandler.cs",
                "/PerkTreeHandler.cs",
                "/AttacksHandler.cs",
                "/CollectionEntryComparison.cs",
                "/OwnerTargetUtility.cs",
                "/CuePointsHandler.cs",
                "/Perk/EffectsHandler.cs",
                "/RaceHeadDataHandler.cs",
                "/SceneStructuralHandlers.cs",
                "/CloudLayersHandler.cs",
            )
        ):
            group = "collection-site"
        elif file in {"Comparisons/FloatComparison.cs", "Comparisons/P3FloatComparison.cs"}:
            group = "helper"
        elif file.endswith(("/LightingHandler.cs", "/AmbientColorsComparison.cs")):
            group = "lighting-site"
        else:
            group = reviewed_sites.get((file, method), "site")
        yield group, "*", method, file + ":" + lines, "typed operands"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--cached",
        action="store_true",
        help="reuse the last local scan without rebuilding",
    )
    parser.add_argument(
        "--group", help="show a single group, e.g. candidate, integer or site"
    )
    parser.add_argument("--record", type=str.upper, help="show a signature, e.g. WEAP")
    parser.add_argument(
        "--limit", type=int, default=20, help="maximum detail rows, 0 for all"
    )
    args = parser.parse_args()
    if args.limit < 0:
        parser.error("--limit must be zero or positive")
    if args.cached:
        if not CACHE.exists():
            parser.error("run once without --cached to build the queue")
        rows = read_rows(CACHE)[1:]
    else:
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)
            rows = sorted(queue(folder, refresh(folder)))
        CACHE.parent.mkdir(parents=True, exist_ok=True)
        with CACHE.open("w", encoding="utf-8", newline="") as stream:
            csv.writer(stream, delimiter="\t", lineterminator="\n").writerows(
                [HEADER, *rows]
            )
    if args.record:
        rows = [r for r in rows if r[1] == args.record]
    if args.group:
        rows = [r for r in rows if r[0] == args.group]
    print(
        " ".join(f"{g}={n}" for g, n in sorted(Counter(r[0] for r in rows).items()))
        or "No matches"
    )
    if args.record or args.group:
        for row in rows[: args.limit or None]:
            print("\t".join(row))
        if 0 < args.limit < len(rows):
            print(f"{len(rows) - args.limit} more. Use --limit 0 for all.")
    else:
        print(
            f"Details in {CACHE.relative_to(ROOT)}. Query with --cached --group partial or --cached --record WEAP."
        )
        print("Candidates require verification. Method sites overlap field rows.")


if __name__ == "__main__":
    main()
