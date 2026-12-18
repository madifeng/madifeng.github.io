using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using BepInEx.Configuration;
namespace GreenHellAssistant
{
    public sealed partial class Plugin
    {
        int page,group;
        string search="";
        Vector2 scroll;
        bool cursorWas;
        Component held;
        bool heldRotation,heldMovement;
        bool Hold(string part){
            var method=Game.Method("Player","Block"+part,0);
            var undo=Game.Method("Player","Unblock"+part,0);
            if(method==null||undo==null||method.IsStatic||undo.IsStatic)return false;
            try{method.Invoke(held,null);return true;}catch{return false;}
        }
        CursorLockMode lockWas;
        GUIStyle wrap;
        GUIStyle Wrap=>wrap??(wrap=new GUIStyle(GUI.skin.label){wordWrap=true,richText=false,fontSize=15,padding=new RectOffset(6,6,5,5)});
        readonly string[] titles={"","功能","地图","寻找","生存","参考","诊断","营地","图层"};
        void Panel(int next){
            if(page==next){Close();return;}
            if(page==0){
                cursorWas=Cursor.visible;lockWas=Cursor.lockState;
                held=player;
                if(held){
                    heldRotation=Hold("Rotation");heldMovement=Hold("Moves");
                    object cm=Game.Instance("CursorManager");
                    Game.Call(cm,"SetCursorLockState",CursorLockMode.None);
                    Game.Call(cm,"ShowCursor",true,false);
                }
            }
            page=next;scroll=Vector2.zero;nextScan=0;if(page==7)campRefresh=0;
        }
        void Close(){
            if(page==0)return;page=0;
            if(held){
                if(heldMovement)Game.Call(held,"UnblockMoves");
                if(heldRotation)Game.Call(held,"UnblockRotation");
                object cm=Game.Instance("CursorManager");
                Game.Call(cm,"ShowCursor",cursorWas,false);
                Game.Call(cm,"SetCursorLockState",lockWas);
            }
            held=null;heldRotation=heldMovement=false;
            Cursor.lockState=lockWas;Cursor.visible=cursorWas;
        }
        void Title(string label){
            GUILayout.Space(6);
            GUILayout.Label(label,focus,GUILayout.MinHeight(26));
        }
        void MiniSettings(){
            if(!On(Feature.Mini))return;
            int max=Math.Max(100,MiniLimit());
            GUILayout.BeginHorizontal();
            GUILayout.Label("尺寸  "+Math.Min(miniSize.Value,max)+" px",detail,GUILayout.Width(119),GUILayout.Height(32));
            foreach(int size in new[]{120,184,260,360}){
                if(size>=max)continue;
                if(Chip(size==184?"默认 184":size+"",miniSize.Value==size))miniSize.Value=size;
                GUILayout.Space(4);
            }
            if(Chip("最大 "+max,miniSize.Value==max))miniSize.Value=max;
            GUILayout.EndHorizontal();
            if(max>100){
                GUILayout.Space(5);
                GUILayout.BeginHorizontal();
                int current=Math.Min(max,miniSize.Value);
                if(Chip("−10",false,56))miniSize.Value=current=Math.Max(100,current-10);
                int n=Range(current,100,max);
                if(Chip("+10",false,56))n=Math.Min(max,current+10);
                if(n!=current)miniSize.Value=n;
                GUILayout.EndHorizontal();
            }
            if(miniSize.Value>max)Hint("已保存 "+miniSize.Value+" px。为避开快捷键和原生界面，当前显示 "+max+" px。");
        }
        void CapacityRow(Feature feature,ConfigEntry<int> factor,string sample){
            GUILayout.BeginHorizontal();
            if(Switch(names[(int)feature]+" · "+sample,On(feature),232))Toggle(feature);
            // A preset alone never enables either enhancement.
            for(int n=Rules.MinBoost;n<=Rules.MaxBoost;n++){
                GUILayout.Space(4);
                if(Chip(n+"×",factor.Value==n,0,40,!On(feature))&&factor.Value!=n){
                    factor.Value=n;
                    nextSlow=nextScan=0;
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
        }
        void CapacitySettings(){
            CapacityRow(Feature.Haul,multiplier,"竹材等");
            CapacityRow(Feature.Materials,materialScale,"绳子等");
            if(!On(Feature.Haul)&&!On(Feature.Materials))
                Hint("左侧开关启用增强，右侧只预选倍率。两项关闭时使用原版容量。");
            if(On(Feature.Haul))
                Hint("竹材、木材和香蕉叶共用 "+multiplier.Value+" 倍。竹材原限 3 根时，目标 "+3*multiplier.Value+" 根。");
            if(On(Feature.Materials)){
                Hint("绳子、树枝和竹棍共用 "+materialScale.Value+" 倍。绳子原限 10 根时，目标 "+10*materialScale.Value+" 根。");
                Hint("绳子  "+ropeStatus+" · 多出的绳子叠放在原位，负重上限单独设置。");
            }
        }
        static readonly string[] introductions={
            "分别调整肩扛物资、材料格位和背包重量。武器位保持原样。",
            "身体状况和治疗配方在「生存」查看。采绳倍率只影响产量。",
            "在「营地」查看蓝图缺料、入箱和取材。默认搜索附近 15 米。",
            "「寻找」选择物资，「图层」筛选动物和地点。剧情图层含剧透。",
            "白箭头表示朝向，金线指向目标。绿方块为所选物资，红点为危险动物，蓝菱形为队友。",
            "收起侧边快捷键后只保留面板入口。异常简报需要开启「异常状态与处理」。"
        };
        void Options(){
            if(loadAlerts>0)Hint("读档存在风险，请勿覆盖原档。打开「诊断」查看详情。",true);
            if(On(Feature.Haul)||On(Feature.Materials)||ExtendedInUse())
                Hint("超额存读档待实测。存档、降档或关闭前先卸货，移出整类扩容材料。另存空槽，保留原档。",true);
            GUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));
            GUILayout.BeginVertical(GUILayout.Width(narrow?112:165));
            for(int i=0;i<Sections.Length;i++){
                if(SectionButton(i)&&i!=section){section=i;scroll=Vector2.zero;GUI.FocusControl(null);}
                GUILayout.Space(2);
            }
            GUILayout.EndVertical();
            GUILayout.Space(narrow?12:24);
            scroll=GUILayout.BeginScrollView(scroll,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
            try{
                GUILayout.Label(Sections[section],subhead,GUILayout.Height(28));
                Hint(introductions[section]);
                GUILayout.Space(4);
                if(section==0)CapacitySettings();
                var row=Choices[section];
                for(int i=section==0?2:0;i<row.Length;i+=2){
                    GUILayout.BeginHorizontal();
                    for(int j=i;j<Math.Min(i+2,row.Length);j++){
                        if(j>i)GUILayout.Space(6);
                        Feature f=row[j];
                        if(Switch(names[(int)f],On(f)))Toggle(f);
                    }
                    GUILayout.EndHorizontal();
                    GUILayout.Space(6);
                    for(int j=i;j<Math.Min(i+2,row.Length);j++)if(On(row[j]))DetailFor(row[j]);
                }
                if(section==0&&(On(Feature.Haul)||On(Feature.Materials)||loadAlerts>0))Hint(BackupReport()+" · 详见诊断");
                if(section==2&&Chip("打开营地  /  蓝图缺料与取材"))Panel(7);
                if(section==3){
                    if(Chip("攻略点   /   切换游戏模式、查找物资和蓝图"))Panel(9);
                    GUILayout.Space(6);
                    if(Chip("图层   /   动物与图例"))Panel(8);
                }
            }finally{GUILayout.EndScrollView();GUILayout.EndHorizontal();}
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            GUILayout.Label(string.Join("     ",KeyLabels()),muted,GUILayout.MinHeight(24));
            GUILayout.FlexibleSpace();
            GUILayout.Label("设置自动保存   /   联机不暂停",muted,GUILayout.Width(195),GUILayout.MinHeight(24));
            GUILayout.EndHorizontal();
        }
        void DetailFor(Feature f){
            switch(f){
                case Feature.Durability:
                    Hint("保护手持工具、武器和已穿护甲的当前耐久，不修复已有损耗。");
                    Hint(WearStatus());break;
                case Feature.Visibility:
                    GUILayout.BeginHorizontal();
                    if(Chip("探索模式  /  夜间如黄昏",visibilityMode.Value==0))visibilityMode.Value=0;
                    GUILayout.Space(6);
                    if(Chip("建造模式  /  全天如正午",visibilityMode.Value==1))visibilityMode.Value=1;
                    GUILayout.EndHorizontal();
                    Hint("仅改变本机画面。探索模式在日落后逐渐补光，建造模式全天提亮并减轻远处雾感。");
                    Hint(VisibilityStatus());break;
                case Feature.Weight:Slide("负重上限 kg",capacity,50,500);break;
                case Feature.Drop:
                    Hint(dropKey.Value+"  瞄准地面丢出一件。优先丢出背包里鼠标指过的物品，其次按下方 ID 选择。");
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("优先物品 ID",detail,GUILayout.Width(112),GUILayout.Height(30));
                    dropItem.Value=GUILayout.TextField(dropItem.Value??"",60,GUILayout.Height(30));
                    GUILayout.EndHorizontal();
                    Hint("用英文逗号分隔，如 Rope,Stick。留空时丢出第一件可丢物品。");
                    break;
                case Feature.Vines:
                    Slide("采绳倍率",vineYield,1,10);
                    Slide("采绳范围 m",vineRadius,0,20);
                    Hint("范围为 0 时只采当前藤蔓。背包满时不生成多余份数。");
                    break;
                case Feature.Craft:
                    Hint("游戏制作界面  /  2 小木棍＋绳 → 木棍，3 木棍＋绳 → 长木棍，3 长木棍＋绳 → 原木。");break;
                case Feature.Stash:Slide("入箱时每种保留",keepStock,0,20);break;
                case Feature.Find:Slide("视野距离 m",radius,5,100);break;
                case Feature.Mini:
                    MiniSettings();
                    Slide("中心到边缘 m",miniRange,20,200);
                    Slide("底图不透明度 %",miniOpacity,30,100);
                    break;
                case Feature.Keys:
                    if(Chip(folded.Value?"展开侧边快捷键":"收起侧边快捷键，仅保留面板入口"))folded.Value=!folded.Value;
                    GUILayout.Space(6);break;
                case Feature.Color:
                    Slide("环境亮度 %",brightness,70,155);
                    Slide("环境色饱和度 %",saturation,60,150);
                    Slide("日光与反射 %",contrast,70,130);break;
            }
        }
        int Range(int current,int low,int high){
            GUILayout.Space(10);
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.Space(8);
            int n=Mathf.RoundToInt(GUILayout.HorizontalSlider(current,low,high,GUILayout.ExpandWidth(true)));
            GUILayout.EndVertical();
            GUILayout.Space(10);
            return n;
        }
        void Slide(string title,ConfigEntry<int> field,int low,int high){
            GUILayout.Space(5);
            GUILayout.BeginHorizontal();
            GUILayout.Label(title+"    "+field.Value,detail,GUILayout.Width(188),GUILayout.Height(33));
            int current=field.Value;
            if(Chip("−",false,38))current=Math.Max(low,current-1);
            int n=Range(current,low,high);
            if(Chip("+",false,38))n=Math.Min(high,n+1);
            if(n!=field.Value){field.Value=n;nextSlow=0;}
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
        }

        void SetWanted(){
            wanted.Value=string.Join(",",selected.OrderBy(x=>x));nextScan=0;
        }
        void Finder(){
            Title("寻找 · 仅勾选的目标进入视野高亮，空选时不显示");
            if(!On(Feature.Find)&&Chip("开启视野高亮"))Toggle(Feature.Find);
            GUILayout.BeginHorizontal();
            GUILayout.Label("名称 / ID",GUILayout.Width(90));search=GUILayout.TextField(search,48,GUILayout.Height(30));
            if(GUILayout.Button("清空筛选",GUILayout.Width(95)))search="";
            if(GUILayout.Button("全不选",GUILayout.Width(80))){selected.Clear();SetWanted();}
            GUILayout.EndHorizontal();
            GUILayout.Label("已选 "+selected.Count+" 项  ·  "+string.Join("、",selected.Select(s=>Rules.ById.TryGetValue(s,out var i)?i.Name:s).Take(12)),Wrap);
            for(int i=0;i<Rules.Groups.Length;i+=4){
                GUILayout.BeginHorizontal();
                for(int j=i;j<i+4&&j<Rules.Groups.Length;j++){
                    if(j>i)GUILayout.Space(5);
                    if(Chip(Rules.Groups[j],group==j)){group=j;search="";GUI.FocusControl(null);}
                }
                GUILayout.EndHorizontal();GUILayout.Space(5);
            }
            string keyword=search.Trim();
            var list=Rules.Items.Where(i=>keyword.Length==0?i.Group==group:i.Name.IndexOf(keyword,StringComparison.OrdinalIgnoreCase)>=0||i.Names.Any(a=>a.IndexOf(keyword,StringComparison.OrdinalIgnoreCase)>=0)).OrderBy(i=>i.Group).ThenBy(i=>i.Name).ToArray();
            if(list.Length==0)GUILayout.Label("暂无记录。现场发现会随附近物资加载而补充。",Wrap);
            for(int i=0;i<list.Length;i+=2){
                GUILayout.BeginHorizontal();
                for(int j=i;j<i+2&&j<list.Length;j++){
                    var item=list[j];bool yes=selected.Contains(item.Id);
                    if(j!=i)GUILayout.Space(6);
                    if(Switch(item.Name,yes)){
                        if(yes)selected.Remove(item.Id);else selected.Add(item.Id);SetWanted();
                    }
                }
                GUILayout.EndHorizontal();GUILayout.Space(5);
            }
            if(Chip("去地图查看所选物资",true)){paint=0;if(!On(Feature.MapItems))Toggle(Feature.MapItems);Panel(2);}
        }
        void Care(){
            Title("身体检查   ·   具体用法见游戏笔记 N");
            if(!On(Feature.Health))GUILayout.Label("异常提示已关闭。");
            else{
                if(illness.Count==0)GUILayout.Label("未读取到异常。若游戏有放大镜提示，请检查四肢。",Wrap);
                foreach(var a in illness)GUILayout.Label(a,Wrap);
                if(needs.Count>0&&GUILayout.Button("只寻找背包缺少的候选材料")){
                    selected.Clear();foreach(string s in needs)selected.Add(s);
                    if(!On(Feature.Find))Toggle(Feature.Find);
                    SetWanted();Close();
                }
            }
            if(On(Feature.Diet)){
                Title("营养缺口与食物建议");
                foreach(string s in diet)GUILayout.Label(s,Wrap);
                if(diet.Count==0)GUILayout.Label("尚未读取到营养数据。");
                GUILayout.Label("以游戏中食物的新鲜度、已知效果和安全饮水提示为准。",Wrap);
            }
            Title("游戏内状态速查");
            foreach(var a in Rules.Advice.Values)GUILayout.Label(a[0]+(a[1].Length==0?"":"    "+a[1]),Wrap);
        }
        void References(){
            Title("地图资料");
            if(Chip("打开攻略点  /  物资、蓝图、事件")){Panel(9);return;}
            if(GUILayout.Button("查看 Steam 社区蓝图位置指南 ↗"))Application.OpenURL("https://steamcommunity.com/sharedfiles/filedetails/?id=2414461324");
            GUILayout.Label("原版 M 地图保持原样。F7 打开独立地图。可直接点选或输入 W、S 导航至目标格中心。出发时点“记为营地”，返程点“返回营地”。黄色为直线方向，路线不会自动绕开悬崖和河流。小点只代表游戏已经加载的物资。选择“全部物资”不改变视野过滤。历史仅记录本局探索过的位置，可能已经采空。",Wrap);
            if(GUILayout.Button("在浏览器查看 Steam 中文地图攻略 ↗"))Application.OpenURL("https://steamcommunity.com/sharedfiles/filedetails/?id=3707290096&l=schinese");
            if(GUILayout.Button("在浏览器查看 Steam 多区域交互地图指南 ↗"))Application.OpenURL("https://steamcommunity.com/sharedfiles/filedetails/?id=3668523366");
            GUILayout.Label("也可以在 BepInEx/config/GreenHellAssistant 目录添加自己有权使用的 map.png 和 map-bounds.txt。后者填 x最小值,x最大值,z最小值,z最大值，使用 Unity 世界坐标，图上方为 +Z。重启游戏生效。",Wrap);
            Title("联机共享");
            GUILayout.Label("双方开启标点与共享开关，发送方在 F7 地图复制标点码，通过聊天发送。接收方复制后在地图点击导入。没有选中目标时分享自己所在的位置。只在同一游戏地图使用。",Wrap);
        }
        void Diagnostics(){
            Title("接口检测 · 已挂接只表示找到方法，具体效果需实机确认");
            GUILayout.Label("玩家 "+(player?"已读取":"等待存档")+"    摄像机 "+(cam?"就绪":"未读取")+"    自定义地图 "+(mapImage?"已读取":"未加载"),Wrap);
            GUILayout.Label("匹配资源 "+hits.Count+"    已扩展搬运对象 "+extra.Count+"    注册配方 "+(changes.Count/2)+"    队友 "+allies.Count,Wrap);
            GUILayout.Label(WearStatus(),Wrap);
            GUILayout.Label(VisibilityStatus(),Wrap);
            GUILayout.Label(LoadReport(),Wrap);
            GUILayout.Label(BackupReport(),Wrap);
            if(Switch("读写前备份旧档（独立于 F9）",saveCopies.Value)){
                saveCopies.Value=!saveCopies.Value;
                backupStatus="等待下一次存读档检查";
            }
            GUILayout.Label("备份在 BepInEx/config/GreenHellAssistant/SaveBackups。识别到已有存档时才尝试备份，未确认前请手动保留副本。",Wrap);
            GUILayout.Label(HarvestSummary(),Wrap);
            GUILayout.Label(ExtrasSummary(),Wrap);
            RecordControls();
            foreach(string c in checks)GUILayout.Label(c,Wrap);
        }
    }
}
