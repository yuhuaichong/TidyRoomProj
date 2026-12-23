"""Capture the current working tree before the Unity source migration."""
import hashlib
import json
import pathlib
import zipfile

root = pathlib.Path(__file__).resolve().parents[2]
assets = root / "TidyRoomProj/Assets"
out = root / "Analysis/CodeMigration"
out.mkdir(parents=True, exist_ok=True)
archive = out / "before-migration.zip"
if archive.exists():
    raise SystemExit("Baseline already exists; do not overwrite it.")
manifest = {}
with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as backup:
    for p in sorted(assets.rglob("*")):
        if p.is_file() and (p.suffix in {".cs", ".meta", ".prefab", ".unity", ".json", ".java", ".asmdef", ".asmref", ".xml"} or "Plugins" in p.relative_to(assets).parts):
            rel = p.relative_to(root).as_posix()
            data = p.read_bytes()
            manifest[rel] = hashlib.sha256(data).hexdigest()
            backup.writestr(rel, data)
(out / "before-manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
print(f"Backed up {len(manifest)} files to {archive}")
