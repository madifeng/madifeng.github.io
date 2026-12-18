# GreenHell Assistant 开发与发布

## Windows 接手

- Windows 上收到本项目实测、拉取后继续验证或执行待办的任务，先读 [WINDOWS-TODO.md](WINDOWS-TODO.md)，对照 [WINDOWS.md](WINDOWS.md) 和 [CHANGELOG.md](CHANGELOG.md)，直接从待办中未通过的最高优先级开始。先查工作区和远端状态，只做无冲突的快进同步。不得丢弃已有工作。
- 在可操作的桌面上主动完成单人测试和完全退出后的重启验证。不能确认测试槽、备份或真实交互时，停下相应的高风险操作，继续独立检查。测试只读原档，所有写入仅限新建的可丢弃测试槽和独立备份。
- 提交前更新 WINDOWS-TODO.md 的逐项状态与 WINDOWS.md 的四列记录。新版本追加待测变化，重置受影响项目，保留仍未通过的旧项。只跑脚本或读到旧摘要不算游戏实测。

## 发布与记录

- 开始前同步个人 GitHub 的 main，先看本目录的 WINDOWS.md 和 CHANGELOG.md，保留已验证的 Windows 修改。
- 每次 Windows 实测或调试后，把当次本地摘要与实际观察对照，向 WINDOWS.md 追加一条脱敏记录。只保留版本、接口结论、修复、验证结果。区分用户实测、自动观测和离线模拟，未知内容写明待验证。
- 摘要默认按启动保存到 BepInEx/config/GreenHellAssistant/Diagnostics。F8 → 诊断可立即保存。不要提交原始摘要、日志、游戏文件、路径、个人信息或存档。
- 每次发布在 CHANGELOG.md 顶部增加版本和日期，按功能简述、入口、用法列出变更。把同一组说明写入 MOD 工坊对应版本的 changes，保留旧版和下载记录。
- 验证 DLL 加载依赖、光标恢复、HUD 边界及本次改动。构建、离线测试和 Windows 实测分别记录。随此 MOD 的源码更新提交经过检查的两份文档，使用个人 GitHub 身份。
