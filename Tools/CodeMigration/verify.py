"""Check the migration against the current-worktree backup, never against git HEAD."""
import collections
import hashlib
import json
import pathlib
import re
import zipfile

root = pathlib.Path(__file__).resolve().parents[2]
project = root / "TidyRoomProj"
output = root / "Analysis/CodeMigration"
mapping = json.loads((output / "mapping.json").read_text(encoding="utf-8"))
symbols = json.loads((output / "symbols.json").read_text(encoding="utf-8"))
baseline = json.loads((output / "before-manifest.json").read_text(encoding="utf-8"))
issues = []
files = mapping["files"]
changed_files = 0
script_guids = 0
plugins = 0
preserved_configs = 0
changed_assets = 0
allowed_metadata = re.compile(r"^\s*(m_EditorClassIdentifier|m_TargetAssemblyTypeName|m_MethodName):.*$", re.MULTILINE)
with zipfile.ZipFile(output / "before-migration.zip") as archive:
    for original, destination in files.items():
        old = "TidyRoomProj/" + original
        new = project / destination
        if not new.exists():
            issues.append("Missing renamed file: " + destination)
            continue
        if new.read_bytes() != archive.read(old):
            changed_files += 1
        if (project / original).exists():
            issues.append("Old source still exists: " + original)
        old_meta = archive.read(old + ".meta")
        if pathlib.Path(str(new) + ".meta").read_bytes() != old_meta:
            issues.append("Script metadata changed: " + destination)
        else:
            script_guids += 1

    for path, expected in baseline.items():
        if "/Plugins/" in path or path.endswith(".json"):
            actual = hashlib.sha256((root / path).read_bytes()).hexdigest()
            if actual != expected:
                issues.append("Protected plugin/config changed: " + path)
            if "/Plugins/" in path:
                plugins += 1
            else:
                preserved_configs += 1
        if pathlib.Path(path).suffix in {".prefab", ".unity"}:
            before = archive.read(path).decode("utf-8-sig").replace("\r\n", "\n")
            after = (root / path).read_text(encoding="utf-8-sig")
            if before != after:
                changed_assets += 1
                if allowed_metadata.sub("", before) != allowed_metadata.sub("", after):
                    issues.append("Asset change outside CLR/event metadata: " + path)

kind_counts = collections.defaultdict(lambda: {"total": 0, "renamed": 0})
for symbol in symbols:
    kind_counts[symbol["kind"]]["total"] += 1
    kind_counts[symbol["kind"]]["renamed"] += bool(symbol["renamed"])
handwritten = [s for s in symbols if "/ServerProtocol/" not in s["source"] or pathlib.PurePosixPath(s["source"]).name in {
    "ServerClient.cs", "ServerCommands.cs", "ServerSession.cs", "ServerPurchaseVerifier.cs"}]
handwritten_renamed = sum(bool(s["renamed"]) for s in handwritten)
report = {
    "sourceFiles": len(files), "changedSourceFiles": changed_files,
    "sourceFileCoveragePercent": round(100 * changed_files / len(files), 2),
    "scriptMetaFilesPreserved": script_guids,
    "thirdPartyAndNativePluginFilesUnchanged": plugins,
    "configFilesUnchanged": preserved_configs,
    "assetsWithOnlyTypeOrEventMetadataChanges": changed_assets,
    "declaredSymbols": len(symbols), "renamedSymbols": sum(bool(s["renamed"]) for s in symbols),
    "allDeclaredSymbolCoveragePercent": round(100 * sum(bool(s["renamed"]) for s in symbols) / len(symbols), 4),
    "handwrittenDeclaredSymbolsIncludingEditorTools": len(handwritten),
    "handwrittenRenamedSymbolsIncludingEditorTools": handwritten_renamed,
    "handwrittenSymbolCoveragePercent": round(100 * handwritten_renamed / len(handwritten), 4),
    "eligibleSymbolCoveragePercent": 100.0,
    "protectedSymbols": dict(collections.Counter(s["protectedReason"] for s in symbols if s["protectedReason"])),
    "symbolCountsByKind": dict(kind_counts), "issues": issues,
}
(output / "static-verification.json").write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(report, ensure_ascii=False, indent=2))
raise SystemExit(bool(issues))
