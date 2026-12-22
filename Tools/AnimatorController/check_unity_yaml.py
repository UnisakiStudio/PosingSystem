"""Validate serialized Unity text assets without importing or changing them."""
import argparse
from collections import Counter
from pathlib import Path
import re
import sys

import yaml

# Unity writes the tag directive only once, and uses a non-YAML "stripped"
# suffix on prefab headers. Normalize just that line, keeping source line numbers.
HEADER = re.compile(r"^--- !u!\d+ &(-?\d+)(?: stripped)?[ \t]*$", re.M)
REQUIRED_TEXT = {".controller", ".prefab", ".anim", ".preset", ".overridecontroller", ".unity"}
CORE = "jp.unisakistudio.posingsystem"
HEAD = "Resources/PosingSystem_AutoLockHead.controller"
FINGER = "Resources/PosingSystem_FingerGesture.controller"


class UnityLoader(getattr(yaml, "CBaseLoader", yaml.BaseLoader)):
    """Leave scalars as strings (Unity IDs and names are not YAML booleans)."""

    def construct_mapping(self, node, deep=False):
        result = super().construct_mapping(node, deep=deep)
        if len(result) != len(node.value):
            seen = set()
            for key, _ in node.value:
                if key.value in seen:
                    raise ValueError(f"line {key.start_mark.line + 1}: duplicate key {key.value!r}")
                seen.add(key.value)
        return result


def parse_asset(text):
    ids = HEADER.findall(text)
    if not ids or len(ids) != len(set(ids)):
        raise ValueError("missing Unity header or duplicate object ID")
    docs = list(yaml.load_all(HEADER.sub("---", text), Loader=UnityLoader))
    if len(docs) != len(ids) or any(not isinstance(d, dict) or len(d) != 1 for d in docs):
        raise ValueError("invalid Unity object document")
    return dict(zip(ids, docs))


def local_refs(node):
    if isinstance(node, dict):
        if "fileID" in node and "guid" not in node and node["fileID"] != "0":
            yield node["fileID"]
        for value in node.values():
            yield from local_refs(value)
    elif isinstance(node, list):
        for value in node:
            yield from local_refs(value)


def check_controller(objects):
    if sum("AnimatorController" in obj for obj in objects.values()) != 1:
        raise ValueError("expected exactly one AnimatorController")
    refs = set(local_refs(objects))
    missing = refs - objects.keys()
    if missing:
        raise ValueError(f"unknown local object IDs: {sorted(missing)}")


def check_finger(objects, folder):
    # A stray clip in the developer's Assets can mask a missing package dependency.
    # Only the gesture initializer must use a wait clip shipped with this package.
    clips = set()
    for meta in folder.rglob("*.anim.meta"):
        if meta.with_suffix("").is_file():
            clips.add(yaml.load(meta.read_text("utf-8-sig"), Loader=UnityLoader)["guid"])
    machines = [obj["AnimatorStateMachine"] for obj in objects.values()
                if obj.get("AnimatorStateMachine", {}).get("m_Name") == "USSPS_FingerGestureDisable_Init"]
    if len(machines) != 1 or not machines[0]["m_ChildStates"]:
        raise ValueError("missing gesture initialization states")
    missing = []
    for child in machines[0]["m_ChildStates"]:
        state = objects[child["m_State"]["fileID"]]["AnimatorState"]
        if state["m_Motion"].get("guid") not in clips or state["m_Motion"]["fileID"] == "0":
            missing.append(state["m_Name"])
    if missing:
        raise ValueError("gesture initialization clips absent from package: " + ", ".join(missing))


def check_head(objects):
    def state(name):
        found = [(key, obj["AnimatorState"]) for key, obj in objects.items()
                 if obj.get("AnimatorState", {}).get("m_Name") == name]
        if len(found) != 1:
            raise ValueError(f"expected one {name} state")
        return found[0]

    tracking, _ = state("Tracking")
    _, locked = state("Lock")
    # Check actual links, not the existence of detached transition definitions.
    required = {("LocomotionType", "7", 32), ("USSPS_AutoLockHead", "2", 0),
                ("USSPS_RolloverHeadRelease", "1", 0)}
    for ref in locked["m_Transitions"]:
        exit_ = objects[ref["fileID"]]["AnimatorStateTransition"]
        conditions = exit_["m_Conditions"]
        if (exit_["m_DstState"]["fileID"] == tracking and len(conditions) == 1
                and exit_["m_Mute"] == "0" and exit_["m_HasExitTime"] == "0"
                and float(exit_["m_TransitionDuration"]) == 0):
            c = conditions[0]
            required.discard((c["m_ConditionEvent"], c["m_ConditionMode"], float(c["m_EventTreshold"])))
    if required:
        raise ValueError("missing independent Lock → Tracking transitions: " +
                         ", ".join(sorted(item[0] for item in required)))


def check_file(path):
    suffix = path.suffix.lower()
    with path.open("rb") as f:
        header = f.read(16).removeprefix(b"\xef\xbb\xbf")
        if suffix != ".meta" and not header.startswith(b"%YAML"):
            if suffix in REQUIRED_TEXT:
                raise ValueError("expected a text-serialized Unity asset")
            return False
        f.seek(0)
        text = f.read().decode("utf-8-sig").replace("\r\n", "\n")
    if suffix == ".meta":
        if not isinstance(yaml.load(text, Loader=UnityLoader), dict):
            raise ValueError("invalid .meta document")
    else:
        objects = parse_asset(text)
        if suffix == ".controller":
            if path.name == Path(HEAD).name:
                check_head(objects)
            if path.name == Path(FINGER).name:
                check_finger(objects, path.parent.parent)
            check_controller(objects)
    return True


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("packages", type=Path, nargs="*", default=[Path("Packages") / CORE])
    args = parser.parse_args(argv)
    errors = 0
    for folder in args.packages:
        if not (folder / "package.json").is_file():
            parser.error(f"not a package directory: {folder}")
        if folder.name == CORE:
            for required in (HEAD, FINGER):
                if not (folder / required).is_file():
                    parser.error(f"missing {folder / required}")
        counts = Counter()
        for path in sorted(folder.rglob("*")):
            if not path.is_file():
                continue
            try:
                if check_file(path):
                    counts[path.suffix] += 1
            except (yaml.YAMLError, ValueError, KeyError, TypeError, OSError) as exc:
                errors += 1
                print(f"{path}: {exc}", file=sys.stderr)
        if not counts:
            parser.error(f"no Unity YAML found: {folder}")
        print(f"{folder.name}: {sum(counts.values())} passed {dict(counts)}", flush=True)
    print(f"Unity YAML errors: {errors}")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
