window.MDF_MODS = [
  {
    "id": "greenhell-assistant",
    "title": "GreenHell Assistant",
    "game": "Green Hell",
    "type": "生存辅助",
    "summary": "右侧小地图用红点提示危险动物、蓝菱形标记队友，可切换地标和剧情图层。0.3.2 合并了 0.3.1 的 Windows 修复并公开源码。",
    "install": [
      "先备份存档。Steam 库中右键 Green Hell，选择管理 → 浏览本地文件，找到 GH.exe。",
      "首次安装请将官方 BepInEx_win_x64_5.4.23.2.zip 解压到 GH.exe 同级，启动到主菜单后退出。已有可用的 BepInEx 5 x64 可跳过。",
      "把本包里的 BepInEx 文件夹合并到同一目录，确认插件在 BepInEx/plugins/GreenHellAssistant/GreenHellAssistant.dll。",
      "先在单人测试存档按 F8 → 诊断确认接口。改变玩法的功能默认关闭。联机前请与队友确认，卸载时退出游戏后移走插件目录。"
    ],
    "dependencies": [
      "Steam《绿色地狱》Windows 64 位普通版，暂不支持 VR。",
      "需另装 BepInEx 5 x64（Mono）。官方版本见 https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.2"
    ],
    "description": "F6 选择要找的物资，绿色小方块只标所选。F7 → 图层可以筛选动物，查找地标和剧情地点，也能直接在助手地图上标记营地、水源、洞穴和事件。白箭头表示朝向，金线指向目的地。F8 调整小地图、查看生存建议和营地功能，F9 开关整个助手。原版 M 地图保留。配图使用模拟数据。动物仅限已加载且能识别的个体，地点取攻略坐标格中心，无法判断事件进度。",
    "source": "https://github.com/madifeng/madifeng.github.io/tree/main/mods/source/greenhell-assistant",
    "images": [
      "files/greenhell-assistant/greenhell-assistant-5afc5c40dd83d1e6.jpg",
      "files/greenhell-assistant/greenhell-assistant-e65d5b15b9a95a61.png",
      "files/greenhell-assistant/greenhell-assistant-06e37898fa4792bb.jpg"
    ],
    "versions": [
      {
        "version": "0.3.2",
        "date": "2026-12-16",
        "compatibility": "Windows x64 · Steam 普通版 Build 21698250 · 0.3.2 已离线验证，0.3.1 已实机测试",
        "changes": [
          "合并 0.3.1 的 Windows 运行库适配和光标控制，小地图保留在屏幕右侧中段，避开原生提示。",
          "公开 C# 插件源码、构建工具和离线测试。0.3.2 的 296 个方法与 0.3.1 对照，除版本文字外指令一致。",
          "已有 0.3.1 可继续使用。升级前请退出游戏，只替换原插件 DLL，原有设置和标点可保留。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-e80bb8abe730e456.zip",
        "size": 60250,
        "sha256": "e80bb8abe730e456b4e6ebfd6f2322e0cbc949d9ac83a6a56bbf93acf271cf51"
      },
      {
        "version": "0.3.1",
        "date": "2026-12-16",
        "compatibility": "Windows x64 · Steam 普通版 Build 21698250 · 已实机加载",
        "changes": [
          "修复在 Build 21698250 游戏内无法实例化的问题：原 DLL 依赖 netstandard 2.0，改为使用游戏自带的 mscorlib / System.Core，实测插件可正常加载并显示 F8 面板与小地图。",
          "修复按 F8 后鼠标点不到面板选项：原反射调用误命中 ShowCursor(Vector2, TYPE) 重载，光标被游戏隐藏；现提高插件脚本执行顺序，面板打开期间保持光标可见并解锁。",
          "常驻小地图从右下角上移到屏幕右侧中段，不再遮挡原生“攻击/阻挡/冲刺/跳跃”提示和右下角圆形图标。",
          "退出游戏后替换原 BepInEx/plugins/GreenHellAssistant/GreenHellAssistant.dll 即可，原有设置和标点继续使用。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-87f9e100450af25e.zip",
        "size": 60615,
        "sha256": "87f9e100450af25ef95ee2d315779134c61684b0abb672eae8c09fafabca55fb"
      },
      {
        "version": "0.3.0",
        "date": "2026-12-16",
        "compatibility": "目标为 Windows x64 · Steam 普通版 Build 21698250 · 待实测",
        "changes": [
          "小地图和 F7 共用标记。危险动物用红点，普通动物用橙圈，队友用较大的浅蓝菱形，上次死亡用白叉。可按 10 组动物分别筛选。",
          "增加 8 个地标和 4 个剧情或传说参考地点。普通动物和两个攻略图层默认关闭。F7 可手动标记事件、地标与洞穴。",
          "退出游戏后替换原有 DLL，保留设置和标点。请先使用单人测试存档。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-7b0369390c086749.zip",
        "size": 60184,
        "sha256": "7b0369390c08674936c173673356c9f3e6d83c7dee8ed3376cd752e17cef737f"
      },
      {
        "version": "0.2.1",
        "date": "2026-12-16",
        "compatibility": "目标为 Windows x64 · Steam 普通版 Build 21698250 · 待实测",
        "changes": [
          "移除小地图上向前延伸的白色虚线。白色箭头表示朝向，金色引导线和边缘标记指向目标。物资点和按键保持不变。",
          "升级时退出游戏，替换原目录的 GreenHellAssistant.dll，已有标点和设置可继续使用。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-9ec5c5fae8d5a2e3.zip",
        "size": 52369,
        "sha256": "9ec5c5fae8d5a2e31faba09686c046306991cc61c38f9e34ba30f3d1caf0b17f"
      },
      {
        "version": "0.2.0",
        "date": "2026-12-16",
        "compatibility": "目标为 Windows x64 · Steam 普通版 Build 21698250 · 待实测",
        "changes": [
          "常驻小地图可独立关闭。导航支持记下营地、返回营地、W/S 坐标格定位、掉头提示和到达后自动收起。只显示直线方向。",
          "新增自动整理、F10 同类入箱、蓝图缺料、附近仓库取材和直接拆除全返。手持重物可导航到货架。",
          "探索时异常只显示一行。配方和营养建议移至 F8 生存页。侧边按键提示可折叠和关闭。",
          "旧版用户退出游戏后只替换原目录的 DLL。请先备份，用单人新档验证接口，详情见包内说明。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-7e4f18c1918cbdf8.zip",
        "size": 52400,
        "sha256": "7e4f18c1918cbdf8d5f246e1361e378b222d86557ae27b6929d9557dd21c36a9"
      },
      {
        "version": "0.1.0",
        "date": "2026-12-16",
        "compatibility": "目标为 Windows x64 · Steam 普通版 Build 21698250 · 待实测",
        "changes": [
          "寻物预设 49 种物资，支持现场发现。视野只标出所选目标，可独立显示地图物资与历史记录。",
          "独立地图提供定位、导航、死亡点记录、队友距离与手动共享坐标码。未附带第三方地图。",
          "提供 12 种游戏状态提示与四类营养缺口建议。三类搬运共用 1～10 倍整数设置。",
          "已完成 C# 编译和离线校验。游戏接口、存档行为和联机效果待实机验证，详见包内说明。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-0465197adc2d26bd.zip",
        "size": 35785,
        "sha256": "0465197adc2d26bd00d92b7961de42c889a610c086fbf386456d3a544b1caae8"
      }
    ]
  }
];
