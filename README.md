# Network Expansion 3 — shell mod source

Network Expansion 3 (NE3) is a **shell mod** for Cities: Skylines 1. It ships no artwork of its own.
It scans every `NetInfo` prefab after a map loads, matches the ones that belong to the NE3 road set by
`publishedFileId`, and rewrites only their menu titles as `NE3 · Road Name`.

This repository contains **only the code** (the shell mod). The 76 road assets themselves are
third-party content and are not included here — see [Assets](#assets).

- Workshop page: <https://steamcommunity.com/sharedfiles/filedetails/?id=3850475008>
- Game: Cities: Skylines 1 (Steam, appid 255710)
- Requires: [CitiesHarmony 2.2.2](https://steamcommunity.com/sharedfiles/filedetails/?id=2040656402)

## 它做什么 / What it does

- 按 `publishedFileId` 精确识别 NE3 路面资产，不靠名字模糊匹配
- 只覆盖本地化标题，**不改预制体名**，不写入存档，取消订阅后原有道路照常加载
- 菜单标题前缀可在 `brand.txt` 里改（默认 `NE3 · `），重启游戏生效
- 地面 / 高架 / 桥梁 / 匝道 / 隧道变体一并命名，共 339 条

## 文件 / Layout

```
Branding.cs        资产识别、标题覆盖、加载报告
Locale.cs          (在 Branding.cs 内) 通过反射注入 NET_TITLE / NET_DESC
ModInfo.cs         IUserMod 入口（名称与描述）
LoadingExt.cs      OnCreated / OnLevelLoaded 触发一次命名
ThreadingExt.cs    预制体晚到时每帧重试，直到完成
brand.txt          标题前缀，可手改
build.ps1          构建脚本
```

## 构建 / Build

需要 .NET Framework 的 `csc.exe`（Visual Studio 2022 自带）和本机安装的 Cities: Skylines。
必须用游戏自带的程序集编译（`/nostdlib`），否则运行时会 `TypeLoadException`。

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
# 游戏不在默认路径时：
powershell -ExecutionPolicy Bypass -File .\build.ps1 -GameDir "D:\Steam\steamapps\common\Cities_Skylines"
```

产物：`bin\Release\NetworkExpansion3.dll`。

安装：把 `NetworkExpansion3.dll` 和 `brand.txt` 放进
`%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\NetworkExpansion3\`，
并在游戏内容管理器里启用。

## Assets

The road models, textures and original designs come from the community set
**Network Extensions 2 Roads Replacement Complete List** (Steam collection
[2585558081](https://steamcommunity.com/sharedfiles/filedetails/?id=2585558081)).
They are **not** part of this repository and remain the property of their original authors.
NE3 only re-packages them and adds the naming shell. If an original author wants attribution
adjusted or content removed, open an issue.

## License

The code in this repository is released under the MIT License — see [LICENSE](LICENSE).
The MIT license covers **this code only**. It does not apply to the third-party road assets
distributed through the Workshop item, nor to any Cities: Skylines game file.
