window.MDF_MODS = [
  {
    "id": "greenhell-assistant",
    "title": "GreenHell Assistant",
    "game": "Green Hell",
    "type": "生存辅助",
    "summary": "右下角小地图常显朝向和物资，关图后跟着金色标记回营地。Windows 测试版已完成离线检查，游戏内效果待验证。",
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
    "description": "F6 选择要找的物资。F7 点地图、记营地或输入 W 和 S，原版 M 地图保留。白色箭头表示朝向，金线指向目标，绿色是已选物资。F8 调小地图大小、范围和透明度，也能查配方、缺料和营养，F9 控制整个助手。另有搬运、负重、保鲜、合成、画面调节、死亡标记、队友距离和手动标点码。图片为交互示意。",
    "images": [
      "files/greenhell-assistant/greenhell-assistant-c2e2fd2f3681b2c5.jpg",
      "files/greenhell-assistant/greenhell-assistant-ce362135b6f8848d.jpg"
    ],
    "versions": [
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
