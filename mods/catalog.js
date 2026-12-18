window.MDF_MODS = [
  {
    "id": "greenhell-assistant",
    "title": "GreenHell Assistant",
    "game": "Green Hell",
    "type": "生存辅助",
    "summary": "0.4.1 移除昼夜时长调整，改为本机可见度增强。探索模式夜间补光，建造模式全天提亮。超额物资存读档未验证，请先独立备份，勿覆盖主档。",
    "install": [
      "退出游戏，先把 Steam 安装目录下 userdata/\u003c账号编号>/815370/remote 整个目录复制到 Steam 以外的位置。Steam 库中右键 Green Hell，选择管理 → 浏览本地文件，找到 GH.exe。",
      "首次安装请将官方 BepInEx_win_x64_5.4.23.2.zip 解压到 GH.exe 同级，启动到主菜单后退出。已有可用的 BepInEx 5 x64 可跳过。",
      "把本包里的 BepInEx 文件夹合并到同一目录，确认插件在 BepInEx/plugins/GreenHellAssistant/GreenHellAssistant.dll。",
      "升级时退出游戏，只替换原插件 DLL。旧版昼夜倍率不再生效。按 F8 → 功能 → 画面与提示 → 可见度增强选择模式。",
      "存档、降档或停用前，先放下肩扛物资，把用过扩容的那类材料全部转入原版储物箱。总数降回原上限仍可能占用扩展格。关闭扩容后再按原版上限取回，另存到空槽。",
      "首次读超额档保留原配置，检查插件已加载。F8 → 诊断可开关旧档备份，默认开启，独立于 F9。备份有条件且失败不会阻止保存，异常时切勿覆盖原档。"
    ],
    "dependencies": [
      "Steam《绿色地狱》Windows 64 位普通版，暂不支持 VR。",
      "需另装 BepInEx 5 x64（Mono）。官方版本见 https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.2"
    ],
    "description": "F7 → 攻略点，按存档选择模式，分别显示关键物资、蓝图、地标和事件。坐标来自社区资料，指向格中心，无法判断是否已拾取或解锁。F6 仍只高亮勾选的附近物资。F8 → 功能 → 生存与采集可开启装备耐久保护。画面与提示 → 可见度增强可选探索和建造两档，默认关闭。F9 开关助手。配图使用模拟数据，Windows 实际效果待验证。",
    "source": "https://github.com/madifeng/madifeng.github.io/tree/main/mods/source/greenhell-assistant",
    "images": [
      "files/greenhell-assistant/greenhell-assistant-90adbb3dbcc4898d.jpg",
      "files/greenhell-assistant/greenhell-assistant-965231ccbf390530.png",
      "files/greenhell-assistant/greenhell-assistant-e46c7698724ac650.png",
      "files/greenhell-assistant/greenhell-assistant-06e37898fa4792bb.jpg",
      "files/greenhell-assistant/greenhell-assistant-0e9111541d7d4d25.png"
    ],
    "versions": [
      {
        "version": "0.4.1",
        "date": "2026-12-18",
        "compatibility": "Windows x64 · Steam 普通版 Build 21698250 · 0.4.1 已离线验证，待 Windows 实测",
        "changes": [
          "探索模式 · F8 → 功能 → 画面与提示 → 可见度增强。开启后选择「探索模式」。夜间逐渐增加暖色补光，模拟黄昏亮度，白天自动淡出。",
          "建造模式 · F8 → 功能 → 画面与提示 → 可见度增强。选择「建造模式」。全天补光并适当减轻远处雾感，尽量接近正午的可见度。保留相机视角和物体遮挡。",
          "移除昼夜时长调整 · 升级后自动生效。不再挂接时钟，旧版白天和夜晚倍率失效。新功能默认关闭，仅调节本机主相机画面。关闭可见度增强即可停用补光。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-e422ab590afc4f53.zip",
        "size": 95246,
        "sha256": "e422ab590afc4f533b5f4663a8a0669a9dcff7ed4a8a72115890912e13099e44"
      },
      {
        "version": "0.4.0",
        "date": "2026-12-18",
        "compatibility": "Windows x64 · Steam 普通版 Build 21698250 · 0.4.0 已离线验证，待 Windows 实测",
        "changes": [
          "分模式攻略点 · F7 → 攻略点。选生存、剧情或亚马逊之魂，开启关键物资、蓝图、地标或事件，搜索名称后点导航。40 个坐标格均为参考，剧情默认隐藏。",
          "装备不耗耐久 · F8 → 功能 → 生存与采集。打开「装备不耗耐久」尝试保护当前手持或装备的工具、武器及已穿护甲。保留现有耐久，关闭恢复原版损耗。",
          "昼夜时长 · F8 → 功能 → 生存与采集。开启后分别调整白天和夜晚，25%～400%，默认各 100%。白天 200%、夜晚 50% 表示白天延长一倍、夜晚减半。限确认单人模式。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-d5f1192852dfa50d.zip",
        "size": 94726,
        "sha256": "d5f1192852dfa50d7a640342b68d51a9c9ea8fe9fdcc8e68fbefe8d5ffd0e5f8"
      },
      {
        "version": "0.3.9",
        "date": "2026-12-18",
        "compatibility": "Windows x64 · Steam 普通版 Build 21698250 · 0.3.9 已离线验证，待 Windows 实测",
        "changes": [
          "功能分组 · F8 → 功能。从左栏切换六组设置。常规宽度下显示每组已开启数与总数。右侧调整参数，底部查看当前快捷键。",
          "搬运与材料倍率 · F8 → 功能 → 背包与搬运。点左侧开关启用，右侧分别预选 2～10 倍。只选倍率不会开启增强。扩容期间留意顶部存档提示，超额存读档仍待实测。",
          "寻物和小地图 · F6 寻找、F8 → 功能 → 小地图。点分类可清除搜索词并浏览该类，点物资切换开关。小地图尺寸、距离和透明度集中在同一组，原版 M 地图不变。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-30f7384eea645b48.zip",
        "size": 87590,
        "sha256": "30f7384eea645b4889ec0d0806cbabc9c34535001cf7d69265f08a6faabbafb8"
      },
      {
        "version": "0.3.8",
        "date": "2026-12-18",
        "compatibility": "Windows x64 · Steam 普通版 Build 21698250 · 0.3.8 已离线验证，待 Windows 实测",
        "changes": [
          "读档补位 · 读取旧档时自动处理。插件成功加载后，即使 F9 或材料扩容关闭、倍率降低，也会尝试按旧档请求重建材料格。只在识别到游戏读档且需要附加位置时为肩扛和堆叠补位。",
          "旧档本地备份 · F8 → 诊断 → 读写前备份旧档。默认开启，独立于 F9。匹配到存读档接口时尝试复制已有的单人或房主档，核对字节后保留。查看最近一次检查结果，未确认前务必手动备份。",
          "物资风险提示 · F8 → 诊断。检查扩展位置占用和格位异常。若少物、重复或提示异常，请不要覆盖原档。先卸下重物，把用过扩容的整类材料移入原版储物箱，再关闭扩容。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-b619096d8b1a2f31.zip",
        "size": 84969,
        "sha256": "b619096d8b1a2f31584f9951b32bb95177bb326e14778d527a8f0a003fdd7054"
      },
      {
        "version": "0.3.7",
        "date": "2026-12-18",
        "compatibility": "Windows x64 · Steam 普通版 Build 21698250 · 0.3.7 已离线验证，待 Windows 实测",
        "changes": [
          "竹材搬运倍率 · F8 → 功能 → 搬运增强 · 竹材等。点左侧开关，右侧任选 2～10 倍整数档。竹材与木材等共用这一档。原来能扛 3 根时，选 4 倍的目标是 12 根。",
          "绳子扩容倍率 · F8 → 功能 → 背包材料扩容 · 绳子等。单独选择 2～10 倍整数档。绳子与树枝等背包材料共用这一档。原上限 10 根时，选 6 倍的目标是 60 根。下方可看绳子实际根数。",
          "保留倍率 · F8 → 功能顶部。关闭时可预选倍率，开启后生效。关闭恢复原版容量，重新开启沿用上次选择。降档或关闭前先放下重物并移出超额材料。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-4f5acf227fcc1820.zip",
        "size": 78915,
        "sha256": "4f5acf227fcc182018abd5e7c72998c1c061cf755f9edd943da3f2b466fefdbc"
      },
      {
        "version": "0.3.6",
        "date": "2026-12-18",
        "compatibility": "Windows x64 · Steam 普通版 Build 21698250 · 0.3.6 已离线验证，待 Windows 实测",
        "changes": [
          "竹材搬运 · F8 → 功能 → 搬运增强。打开后把「搬运统一倍率」设为 2。放下重物，分别试拿同一种长竹棍或竹节。原来最多 3 根时，目标为 6 根。",
          "绳子原位扩容 · F8 → 功能 → 背包材料扩容。打开后把「背包材料倍率」设为 2。多出的绳子沿用原来的显示位置。捡起第 11 根后，在倍率下方看实际根数，再用掉一根并补回。",
          "对照搬运和入包结果 · F8 → 诊断。分别查看木材、竹材的最近数量和峰值，以及绳子是否进入背包清单。仍卡在上限时，点「保存本次摘要」。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-b1b496136bedf2dd.zip",
        "size": 78574,
        "sha256": "b1b496136bedf2ddb33079657338d7ce9b0c6cb2811f84f6b31007db4c92237f"
      },
      {
        "version": "0.3.5",
        "date": "2026-12-18",
        "compatibility": "Windows x64 · Steam 普通版 Build 21698250 · 0.3.5 已离线验证，待 Windows 实测",
        "changes": [
          "竹材等重物搬运 · F8 → 功能 → 搬运增强。打开开关，把「搬运统一倍率」设为 2。先放下手中重物，再连续拾取同一种竹材。原上限为 3 根时，目标为 6 根。",
          "绳子格位扩容 · F8 → 功能 → 背包材料扩容。打开开关，把「背包材料倍率」设为 2。已有 10 根绳子时直接尝试放入第 11 根。采绳增强只管产量，背包负重只管重量。",
          "查看实际持有数量 · F8 → 诊断。分别查看肩扛和绳子观测值、格位容量与本次启动的峰值。遇到上限时点「保存本次摘要」。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-f377bb443a0dfcda.zip",
        "size": 76082,
        "sha256": "f377bb443a0dfcda6b18b36226a67977cd5c1f1087fd11d3bc90b29b7092bbd2"
      },
      {
        "version": "0.3.4",
        "date": "2026-12-17",
        "compatibility": "Windows x64 · Steam 普通版 Build 21698250 · 0.3.4 已实机启动加载并挂接接口，游戏内效果待实测",
        "changes": [
          "快捷丢包 · 默认 Q 键，F8 → 功能 → 快捷丢包。准星瞄准地面后按 Q，从背包移出一件物品丢到瞄准点。背包界面里鼠标指向过的物品优先，其次按 F8 填写的优先物品 ID，留空丢背包第一件。键位在 cfg 的 [Keys] DropItem 修改。",
          "采绳增强 · F8 → 功能 → 采绳增强。采集藤蔓时一次得到多份绳子，默认 2 倍（1～10 可调）；范围默认 5 米（0～20 可调），大于 0 时同时收起附近同款藤蔓，每个也按倍率补发。背包放满时多余份数不生成。范围调到 0 只保留多倍。",
          "诊断补充 · F8 → 诊断。显示最近丢出的物品、额外绳子与范围采集数量。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-01e8330d4d670fc1.zip",
        "size": 73969,
        "sha256": "01e8330d4d670fc12056cb303ee773533dc4a2379c087165e3f3166e9e41ff3f"
      },
      {
        "version": "0.3.3",
        "date": "2026-12-17",
        "compatibility": "Windows x64 · Steam 普通版 Build 21698250 · 0.3.3 已离线验证，待 Windows 实测",
        "changes": [
          "调整小地图大小 · F8 → 功能顶部，或 F7 → 图层。开启常驻小地图后，用预设、滑块或 ±10 调到 100～480 像素。默认 184，上限随屏幕空间调整。",
          "扩展肩扛物资 · F8 → 功能 → 搬运增强。开启后调 1～10 倍，放下重物再拾取。适用于使用原生重物挂接接口的各类物资，包括竹材。",
          "增加树枝和绳子容量 · F8 → 功能 → 背包材料扩容。开启后单独调 1～10 倍，默认 2 倍。满格先取出一件再试。背包负重只调公斤数，武器位和原版快捷键不变。",
          "调整一刀伐木 · F8 → 功能 → 一刀伐木。开启后用斧头砍可伐树木。到 F8 → 诊断查看伤害调整次数，实际倒树效果待实测。",
          "保存本地调试摘要 · F8 → 诊断。查看肩扛和背包格位变化。默认自动记录，可关闭，也可点“保存本次摘要”。文件仅存本机。"
        ],
        "download": "files/greenhell-assistant/greenhell-assistant-19f700c870c20791.zip",
        "size": 69070,
        "sha256": "19f700c870c2079152d263820bde887541fe1e11fb5781cf7f7b3d6be1eb5e4a"
      },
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
