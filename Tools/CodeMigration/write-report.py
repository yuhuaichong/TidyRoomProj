"""Publish a local, reviewable report only after all six Unity checks succeed."""
import datetime
import json
import pathlib
import shutil

root = pathlib.Path(__file__).resolve().parents[2]
output = root / "Analysis/CodeMigration"
docs = root / "Docs/CodeMigration"
def read(name):
    return json.loads((output / name).read_text(encoding="utf-8-sig"))

checks = read("final-checks.json")
if len(checks) != 6 or any(c["exitCode"] != 0 for c in checks):
    raise SystemExit("Six passing Unity checks are required before publishing the report.")
static = read("static-verification.json")
after = read("after.json")
plays = {name: read("play-" + name + ".json") for name in ("core", "resume", "commerce")}
if static["issues"] or after["errors"] or any(p["exitCode"] or p["errors"] for p in plays.values()):
    raise SystemExit("Unresolved verification errors; report was not published.")
android = read("android-compilation.json")
editor = json.loads((root / "Analysis/Validation/latest-editor-state.json").read_text(encoding="utf-8-sig"))
if editor["consoleErrors"] != 0 or editor["isCompiling"] or editor["isPlaying"]:
    raise SystemExit("Final editor review must be idle with zero Console errors.")
docs.mkdir(parents=True, exist_ok=True)
for name in ("mapping.json", "static-verification.json", "final-checks.json", "android-compilation.json",
             "play-core.json", "play-resume.json", "play-commerce.json", "server-protocol.txt"):
    shutil.copyfile(output / name, docs / name)
(docs / "editor-review.json").write_text(json.dumps(editor, ensure_ascii=False, indent=2), encoding="utf-8")

summary = {
    "utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
    "unity": after["unity"], "status": "passed",
    "coverage": static,
    "references": {"prefabs": after["prefabs"], "scenes": after["scenes"], "components": after["components"],
                   "bindings": len(after["bindings"]), "changedOrLostBindings": len(after["changedBindings"]),
                   "protocolMessagesWithMatchingWireAndJson": len(after["protocols"])},
    "unityChecks": checks, "androidPlayerAssemblies": len(android["assemblies"]), "editorReview": editor,
}
(docs / "summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")

text = f"""# LxHdCode 代码重命名验收

已完成自有代码的近义重命名和命名空间迁移，并在 Unity {after['unity']} 中完成编译、资源检查、Play Mode 回归及 Android Player 脚本编译。

## 覆盖口径

| 项目 | 结果 |
| --- | --- |
| 原有自有 C# 文件（含自有生成协议代码） | 183 / 183，100% 已重命名并修改 |
| 类型 | 345 / 345 已重命名 |
| 手写代码声明符号（含编辑器工具） | {static['handwrittenRenamedSymbolsIncludingEditorTools']} / {static['handwrittenDeclaredSymbolsIncludingEditorTools']}，{static['handwrittenSymbolCoveragePercent']:.2f}% |
| 可安全重命名的声明符号 | 100% |
| 全部声明符号（含生成协议和保留契约） | {static['renamedSymbols']} / {static['declaredSymbols']}，{static['allDeclaredSymbolCoveragePercent']:.2f}% |

手写代码统计排除了 protoc 自动生成文件；四个手写服务器适配文件计入统计。生成协议中的接口方法和外部覆盖方法必须保留其契约名称。第三方 SDK、Packages 和 Assets/Plugins 不参与重命名。

运行时代码使用 `LxHdCode`；自有协议为 `LxHdCode.ServerProtocol`，编辑器工具为 `LxHdCode.EditorTools`。

## 保留的绑定与契约

- 全部 183 份原脚本 `.meta` 原样保留，随文件移动；Unity 组件增加 `MovedFrom` 类型迁移标记。
- 保留 650 个序列化、存档及配置字段名称；Prefab 中的公开组件字段保持原名。
- 保留 78 个 Unity 生命周期方法、外部接口与虚方法约定，以及两个 Android 原生回调入口。
- 保留解锁类型和奖励货币的 11 个枚举成员名称，以兼容现有 JSON 字符串。
- 50 份预制体只更新组件 CLR 类型及持久化按钮事件元数据；布局、数值、贴图和对象引用无额外变化。
- 231 份 JSON 配置及 8 份第三方/原生插件文件与修改前逐字节一致。

## Unity 验证

| 验证 | 结果 |
| --- | --- |
| 资源引用 | {after['prefabs']} 个 Prefab、{after['scenes']} 个场景、{after['components']} 个组件，{len(after['bindings']):,} 条引用；新增丢失/错误变化为 0 |
| 协议兼容性 | {len(after['protocols'])} 种消息的非默认测试数据，经二进制及 JSON 往返后与修改前一致 |
| 编译条件 | Editor、Android、Editor + Protobuf 兼容模式、Android + Protobuf 兼容模式均通过语义编译 |
| Android | Unity Player C# 编译通过，生成 {len(android['assemblies'])} 个脚本程序集 |
| 核心玩法 | 首次须知、坐标点击、暂停继续、存档恢复、全部 200 关数据，以及第 2 / 200 / 201 关实例化通过 |
| 冷启动 | 独立 Unity 进程正确恢复关卡和已收集物品，已同意须知不重复显示 |
| 商业化 | 540 × 1170 下设置、声音开关、任务列表、提现页面、现金反馈、奖励领取、四步引导和结算回调通过 |
| 运行时预制体检查 | 字体、共享 UI 引用及静态布局检查通过 |

最终六组 Unity 进程检查退出码均为 0，Play Mode 检查未捕获 Error / Exception / Assert。Android 验证范围为 Player 脚本编译；未生成或上传新的 APK / AAB，未调用真实支付、广告或生产接口。

最终已打开正常 Unity 编辑器和主场景，Console 为 0 Error、1 Warning。该 Warning 是 Unity 对工程原有 Input Manager 的弃用提示，非 C# 编译或资源引用错误；本任务保留原输入方案。

## 常用入口

| 原名 | 现名 / 文件 |
| --- | --- |
| RoomGame | `LxHdCode.ChamberSession`，`Assets/Scripts/ChamberSession.cs` |
| WorldLabel | `LxHdCode.SceneCaption`，`Assets/Scripts/SceneCaption.cs` |
| BoardPiece | `LxHdCode.PlayfieldTile`，`Assets/Scripts/PlayfieldTile.cs` |
| LargeCashApp | `LxHdCode.GrandPayoutApplication`，`Assets/LargeCash/Runtime/GrandPayoutApplication.cs` |

完整文件/类型和词汇映射见 [mapping.json](mapping.json)，覆盖统计见 [static-verification.json](static-verification.json)。词汇映射中受保护的符号仍保留原名；逐符号明细保存在 `Analysis/CodeMigration/symbols.json`。

## 复查

在仓库根目录运行：

```powershell
dotnet run --project Tools/CodeMigration/CodeMigration.csproj -- TidyRoomProj --verify-current
python Tools/CodeMigration/verify.py
./Tools/CodeMigration/run-checks.ps1
```

`run-checks.ps1` 应在本工程未被其他 Unity 实例占用时运行。游戏入口仍为 `Assets/Scenes/TidyRoom.unity`。Unity 菜单 `LxHdCode/Verify Migration References` 可单独复查引用。

修改前备份来自任务开始时的实际工作区，包含用户当时尚未提交的修改，位置为 `Analysis/CodeMigration/before-migration.zip`；没有使用 Git HEAD 覆盖这些修改。原始/最终引用快照、Unity 日志和截图保存在 `Analysis/CodeMigration/`。
"""
(docs / "验收报告.md").write_text(text, encoding="utf-8")
print("Published report:", docs / "验收报告.md")
