"""Stage a tested Xaiver ZIP and its Dalamud index in an existing distribution checkout."""
import argparse
import hashlib
import json
import re
import shutil
import struct
import time
import zipfile
from pathlib import Path, PurePosixPath


def version_tuple(value):
    if not isinstance(value, str) or not re.fullmatch(r"(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){3}", value):
        raise ValueError(f"Expected a four-part assembly version, got {value!r}")
    return tuple(map(int, value.split(".")))


def stage_package(archive, dist, source_commit, run_id, repository="Xeagate/XaiverRotation", *, icon=None):
    if repository != "Xeagate/XaiverRotation":
        raise ValueError("Publishing is restricted to the XaiverRotation repository")
    if not re.fullmatch(r"[0-9a-f]{40}", source_commit) or not re.fullmatch(r"[0-9]+", run_id):
        raise ValueError("A concrete source commit and CI run are required")
    if not dist.is_dir() or not (dist / "repo.json").is_file():
        raise ValueError("An existing distribution checkout is required")
    with zipfile.ZipFile(archive) as package:
        members = package.namelist()
        if len(set(members)) != len(members) or any(
            not name or "\\" in name or ":" in name or PurePosixPath(name).is_absolute()
            or ".." in PurePosixPath(name).parts for name in members
        ):
            raise ValueError("Unexpected archive paths")
        required = {"XaiverRotation.dll", "XaiverRotation.json", "XaiverRotation.deps.json", "RotationEngine.dll"}
        if not required <= set(members) or package.testzip() is not None:
            raise ValueError("The standalone plugin package is incomplete or corrupted")
        if any(package.getinfo(filename).file_size == 0 for filename in required):
            raise ValueError("Required archive members are empty")
        manifest = json.loads(package.read("XaiverRotation.json"))
        bundled_icon = package.read("XaiverRotation-Icon.png") if icon is not None and "XaiverRotation-Icon.png" in members else None
        embedded_icon_present = bool(bundled_icon) and bundled_icon in package.read("XaiverRotation.dll")
    if manifest.get("InternalName") != "XaiverRotation" or manifest.get("DalamudApiLevel") != 15:
        raise ValueError("Only XaiverRotation API 15 packages belong on this feed")

    version = manifest["AssemblyVersion"]
    current = json.loads((dist / "repo.json").read_text(encoding="utf-8"))
    if len(current) != 1 or current[0].get("InternalName") != "XaiverRotation":
        raise ValueError("Unexpected destination feed")
    if version_tuple(version) <= version_tuple(current[0]["AssemblyVersion"]):
        return False  # Older or rebuilt commits cannot overwrite published versions.

    relative = Path("packages") / version / "XaiverRotation.zip"
    destination = dist / relative
    if destination.exists():
        raise ValueError("An immutable versioned ZIP is already present")
    prefix = f"https://raw.githubusercontent.com/{repository}/plugin-dist"
    url = f"{prefix}/{relative.as_posix()}"
    icon_bytes = None
    if icon is not None:
        icon_bytes = icon.read_bytes()
        if (
            len(icon_bytes) < 33
            or icon_bytes[:16] != b"\x89PNG\r\n\x1a\n\x00\x00\x00\x0dIHDR"
            or struct.unpack(">II", icon_bytes[16:24]) != (512, 512)
        ):
            raise ValueError("The installer icon must be a 512 × 512 PNG")
    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    index = [{
        **manifest,
        "Description": manifest["Description"] + " 預覽版：國際服遊戲內驗收尚未完成。",
        "IsHide": False, "IsTestingExclusive": False,
        "DownloadLinkInstall": url, "DownloadLinkUpdate": url,
        "LastUpdate": int(time.time()),
    }]
    proof = {"version": version, "sourceCommit": source_commit,
             "workflowRun": f"https://github.com/{repository}/actions/runs/{run_id}", "sha256": digest}

    if icon_bytes is not None:
        icon_relative = relative.with_name("icon.png")
        icon_url = f"{prefix}/{icon_relative.as_posix()}"
        if manifest.get("IconUrl") != icon_url:
            raise ValueError("The installed manifest icon URL does not match the published version")
        if bundled_icon != icon_bytes:
            raise ValueError("The installer ZIP does not contain the exact published icon")
        if not embedded_icon_present:
            raise ValueError("The plugin assembly does not contain the embedded branding resource")
        index[0]["IconUrl"] = icon_url
        proof["iconSha256"] = hashlib.sha256(icon_bytes).hexdigest()

    destination.parent.mkdir(parents=True, exist_ok=True)
    if icon_bytes is not None:
        (dist / icon_relative).write_bytes(icon_bytes)
    shutil.copyfile(archive, destination)
    for name, data in (("repo.json", index), ("latest.json", proof)):
        (dist / name).write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return True


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--archive", type=Path, required=True)
    parser.add_argument("--dist", type=Path, required=True)
    parser.add_argument("--commit", required=True)
    parser.add_argument("--run", required=True)
    parser.add_argument("--icon", type=Path, required=True)
    args = parser.parse_args()
    changed = stage_package(args.archive, args.dist, args.commit, args.run, icon=args.icon)
    print("Preview staged for publish." if changed else "No new assembly version; feed left unchanged.")


if __name__ == "__main__":
    main()
