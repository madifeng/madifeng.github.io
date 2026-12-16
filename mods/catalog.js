window.MDF_MODS = [
  {
    "id": "greenhell-assistant",
    "title": "GreenHell Assistant",
    "game": "Green Hell",
    "type": "生存辅助",
    "summary": "按需高亮物资、标点导航、查看异常状态和营养缺口。Windows 测试版已通过离线检查，尚未实机验证。",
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
    "description": "F6 分类寻找，F7 打开地图，F8 设置各项功能，F9 统一开关。可单独开启背包负重、食物保鲜、统一搬运倍率、一刀伐木、基础合成、建筑摆放、死亡保留背包和光照调节。联机提供队友距离和手动标点码。地图展示已加载的物资，支持自备底图和 Steam 攻略入口。封面为功能示意。",
    "images": [
      "files/greenhell-assistant/greenhell-assistant-d412e89452456652.jpg"
    ],
    "versions": [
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
