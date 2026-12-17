# GreenHell Assistant 开发与发布

- 开始前同步个人 GitHub 的 main，先看本目录的 WINDOWS.md 和 CHANGELOG.md，保留已验证的 Windows 修改。
- 每次 Windows 实测或调试后，把当次本地摘要与实际观察对照，向 WINDOWS.md 追加一条脱敏记录。只保留版本、接口结论、修复、验证结果。区分用户实测、自动观测和离线模拟，未知内容写明待验证。
- 摘要默认按启动保存到 BepInEx/config/GreenHellAssistant/Diagnostics。F8 → 诊断可立即保存。不要提交原始摘要、日志、游戏文件、路径、个人信息或存档。
- 每次发布在 CHANGELOG.md 顶部增加版本和日期，按功能简述、入口、用法列出变更。把同一组说明写入 MOD 工坊对应版本的 changes，保留旧版和下载记录。
- 验证 DLL 加载依赖、光标恢复、HUD 边界及本次改动。构建、离线测试和 Windows 实测分别记录。随此 MOD 的源码更新提交经过检查的两份文档，使用个人 GitHub 身份。
