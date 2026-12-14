# 游戏 0.115.0 测试版维护说明

本分支使用 RitsuLib 0.6.21。官方 variant pack 的最高兼容目标为 0.114.0，本次使用其中的运行库与 0.115.0 的游戏程序集进行接口检查。实际运行仍需确认前置库的加载和初始化。

- 由游戏负责初始化 Godot。禁用独立游戏入口生成器，保留脚本绑定和 RitsuLib 脚本注册。
- 蛆模式通过 ModStorage 保存。没有新设置文件时，使用 RitsuLib 导入旧值。保留旧数据，独立处理读取和写入失败。
- 首次进入主菜单时通过 ModHelper 获取实际加载来源。手动版读取版本 JSON，点击提示时只通过 ModHelper.OpenLink 打开固定 GitHub 发布页面。工坊版沿用 RitsuLib 的 Steam 更新流程。
- 保留六个伤害预览钩子，预览时不消费次数或记录待结算的伤害。春秋蝉沿用游戏的对局序列化接口和 RitsuLib 存档桥接。
- 工坊内容只包含 GuZhenRen.dll、GuZhenRen.pck 和 GuZhenRen.json。前置单独声明，限制 public-beta。不得把验证工具、前置库或安装 ZIP 放进 content。

## 上传前检查

构建时设置 STS2_DIR 指向隔离游戏副本，DeployMod=false 和 RitsuLibAutoCopy=false，避免导出时写入本机游戏目录。生成 Release DLL，并用 Godot 4.5.1 Mono 导出 Windows Desktop PCK。

1. 在仓库根目录运行 `python tools/check_content.py`，检查历次归档。
2. 运行 `dotnet run --project tools/ApiCompatibilityCheck -p:Sts2Dir="<游戏目录>" -- "<模组 DLL>" "<游戏数据目录>" "<前置程序集目录>"`。前置程序集目录需同时包含 shared 和当前 compat 目录的 DLL。检查器仅在开发机运行，覆盖本模组的常见受限调用、Godot 绑定、补丁目标和回档接口。
3. 将 tools/check_pack.gd 复制到空白 Godot 项目，在该项目中运行 `godot --headless --script check_pack.gd -- "<PCK 绝对路径>"`，避免读取源文件。
4. 运行 `python tools/check_workshop.py "<含 workshop.json 的目录>" "<手动安装 ZIP>"` 核对工坊 ID、前置、游戏分支、文件清单和压缩包。
5. 按 GUIDE.md 单人和联机回归，另测切换蛆模式后重启、逆流河反射、伤害预览、更新提示及工坊安装来源。离线检查不能代替官方审核。
