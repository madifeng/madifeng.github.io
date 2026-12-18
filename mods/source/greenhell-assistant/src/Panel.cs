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
        void Window(){
            float w=Mathf.Min(Screen.width-30,page==2?1120:790),h=Mathf.Min(Screen.height-40,page==2?850:770);
            Rect box=new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h);
            Fill(box,new Color(.035f,.088f,.074f,.98f));Fill(new Rect(box.x,box.y,box.width,3),Mint);
            GUILayout.BeginArea(new Rect(box.x+16,box.y+12,box.width-32,box.height-24));
            try{
                GUILayout.BeginHorizontal();
                GUILayout.Label("GreenHell Assistant   /   0.3.8",Wrap);
                GUILayout.FlexibleSpace();
                if(GUILayout.Button("关闭  Esc",GUILayout.Width(92)))Close();
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                for(int i=1;i<titles.Length;i++){
                    GUI.color=page==i?Mint:Color.white;
                    if(GUILayout.Button(titles[i],GUILayout.Height(30))&&i!=page)Panel(i);
                }
                GUI.color=Color.white;GUILayout.EndHorizontal();
                if(page==2){Atlas();return;}
                scroll=GUILayout.BeginScrollView(scroll);
                try{
                    if(page==1)Options();else if(page==3)Finder();else if(page==4)Care();else if(page==5)References();else if(page==6)Diagnostics();else if(page==7)CampPage();else if(page==8)ShowLayers();
                }finally{GUILayout.EndScrollView();}
            }finally{GUILayout.EndArea();}
        }
        void Title(string label){GUI.color=Mint;GUILayout.Label(label,Wrap);GUI.color=Color.white;}
        void MiniSettings(){
            if(!On(Feature.Mini))return;
            int max=Math.Max(100,MiniLimit());
            GUILayout.BeginHorizontal();
            GUILayout.Label("小地图大小   "+Math.Min(miniSize.Value,max)+" px",Wrap,GUILayout.Width(184));
            foreach(int size in new[]{120,184,260,360,480}){
                if(size>max)continue;
                GUI.color=miniSize.Value==size?Mint:Color.white;
                if(GUILayout.Button(size==184?"默认 184":size+"",GUILayout.Height(27)))miniSize.Value=size;
            }
            GUI.color=Color.white;
            if(GUILayout.Button("最大 "+max,GUILayout.Height(27)))miniSize.Value=max;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            int current=Math.Min(max,miniSize.Value);
            if(GUILayout.Button("−10",GUILayout.Width(56)))miniSize.Value=current=Math.Max(100,current-10);
            int n=Mathf.RoundToInt(GUILayout.HorizontalSlider(current,100,max,GUILayout.ExpandWidth(true)));
            if(GUILayout.Button("+10",GUILayout.Width(56)))n=Math.Min(max,current+10);
            if(n!=current)miniSize.Value=n;
            GUILayout.EndHorizontal();
            if(miniSize.Value>max)GUILayout.Label("已保存 "+miniSize.Value+" px。为避开快捷键和原生界面，当前显示 "+max+" px。",Wrap);
        }
        static readonly Feature[] otherFeatures=Enum.GetValues(typeof(Feature)).Cast<Feature>()
            .Where(f=>f!=Feature.Haul&&f!=Feature.Materials).ToArray();
        void CapacityRow(Feature feature,ConfigEntry<int> factor,string sample){
            bool active=On(feature);
            GUILayout.BeginHorizontal();
            GUI.color=active?Mint:Color.white;
            if(GUILayout.Button((active?"[开]  ":"[关]  ")+names[(int)feature]+" · "+sample,GUILayout.Width(196),GUILayout.Height(30)))
                Toggle(feature);
            // Selecting a preset never enables a feature that the player switched off.
            for(int n=Rules.MinBoost;n<=Rules.MaxBoost;n++){
                GUI.color=factor.Value==n?Mint:Color.white;
                if(GUILayout.Button(n+"×",GUILayout.Height(30),GUILayout.ExpandWidth(true))&&factor.Value!=n){
                    factor.Value=n;
                    nextSlow=nextScan=0;
                }
            }
            GUI.color=Color.white;
            GUILayout.EndHorizontal();
        }
        void CapacitySettings(){
            CapacityRow(Feature.Haul,multiplier,"竹材等");
            CapacityRow(Feature.Materials,materialScale,"绳子等");
            if(!On(Feature.Haul)&&!On(Feature.Materials))
                GUILayout.Label("左侧开关启用增强，右侧可预选倍率。关闭时使用原版容量。",Wrap);
            if(On(Feature.Haul))
                GUILayout.Label("竹材、木材和香蕉叶等共用 "+multiplier.Value+" 倍。竹材原限 3 根时，目标 "+3*multiplier.Value+" 根。降档或关闭前先放下重物。",Wrap);
            if(On(Feature.Materials)){
                GUILayout.Label("绳子、树枝和竹棍等共用 "+materialScale.Value+" 倍。绳子原限 10 根时，目标 "+10*materialScale.Value+" 根。负重上限单独设置。",Wrap);
                GUILayout.Label("绳子  "+ropeStatus+" · 超额绳子叠放在原位。仅减少总数仍可能占用扩展格。",Wrap);
            }
        }
        void Options(){
            GUILayout.Label(string.Join("    ",KeyLabels())+"   ·   联机不会暂停。",Wrap);
            CapacitySettings();
            if(loadAlerts>0)Title("读档检查出现风险 · 请勿覆盖原档，详情见诊断");
            if(On(Feature.Haul)||On(Feature.Materials)||ExtendedInUse()){
                GUILayout.Label("超额存读档待实测。先卸下重物、移出整类扩容材料再关闭扩容。另存空槽并保留原档。",Wrap);
                GUILayout.Label(BackupReport()+" · 详见诊断",Wrap);
            }
            MiniSettings();
            for(int i=0;i<otherFeatures.Length;i+=2){
                GUILayout.BeginHorizontal();
                for(int j=i;j<Math.Min(i+2,otherFeatures.Length);j++){
                    Feature f=otherFeatures[j];var on=options[f].Value;
                    GUI.color=on?Mint:Color.white;
                    if(GUILayout.Button((on?"[开]  ":"[关]  ")+names[(int)f],GUILayout.Height(29),GUILayout.ExpandWidth(true)))Toggle(f);
                }
                GUI.color=Color.white;GUILayout.EndHorizontal();
                if(page==0)return;
            }
            if(On(Feature.Mini)){
                Slide("中心到边缘 m",miniRange,20,200);
                Slide("底图不透明度 %",miniOpacity,30,100);
                GUILayout.Label("白箭头为朝向，黄线通往目标。绿方块仅显示 F6 勾选的附近物资，红点提示危险动物，蓝菱形为队友，关闭地图物资图层即可隐藏。",Wrap);
            }
            if(On(Feature.Keys)&&GUILayout.Button(folded.Value?"展开侧边快捷键":"收起侧边快捷键，仅保留面板入口"))folded.Value=!folded.Value;
            if(On(Feature.Stash))Slide("每种物品至少保留",keepStock,0,20);
            if(GUILayout.Button("营地 · 整理 / 入箱 / 蓝图与取材",GUILayout.Height(32)))Panel(7);
            if(On(Feature.Weight))Slide("负重上限 kg",capacity,50,500);
            if(On(Feature.Drop)){
                GUILayout.Label("快捷丢包  "+dropKey.Value+" 键：瞄准地面按 "+dropKey.Value+"，从背包移出一件物品丢到瞄准点。背包界面里鼠标指向过的物品会优先被丢出。",Wrap);
                GUILayout.BeginHorizontal();
                GUILayout.Label("优先物品 ID",Wrap,GUILayout.Width(110));
                dropItem.Value=GUILayout.TextField(dropItem.Value??"",60,GUILayout.Height(28));
                GUILayout.EndHorizontal();
                GUILayout.Label("多个 ID 用英文逗号分隔（如 Rope,Stick）；留空时丢背包第一件可丢物品。键位可在 cfg 的 [Keys] DropItem 修改。",Wrap);
            }
            if(On(Feature.Vines)){
                Slide("采绳倍率",vineYield,1,10);
                Slide("范围采绳 m（0=仅当前）",vineRadius,0,20);
                GUILayout.Label("采绳倍率只增加产量。要装更多绳子，请另开「背包材料扩容」。范围大于 0 时同时采集附近同款藤蔓，背包满时多余份数不会生成。",Wrap);
            }
            if(On(Feature.Find))Slide("视野距离 m",radius,5,100);
            if(On(Feature.Color)){
                Slide("环境亮度 %",brightness,70,155);Slide("环境色饱和度 %",saturation,60,150);Slide("日光与反射 %",contrast,70,130);
            }
            if(On(Feature.Craft))GUILayout.Label("2 小木棍＋绳 → 木棍   /   3 木棍＋绳 → 长木棍   /   3 长木棍＋绳 → 原木。使用游戏制作界面。",Wrap);
            GUILayout.Label("更改即时保存。测试版建议先复制存档，在单人新档中试用。关掉功能不会撤回已经发生的合成、采集或存档变化。",Wrap);
        }
        void Slide(string title,ConfigEntry<int> field,int low,int high){
            GUILayout.BeginHorizontal();GUILayout.Label(title+"    "+field.Value,Wrap,GUILayout.Width(200));
            if(GUILayout.Button("−",GUILayout.Width(32)))field.Value=Math.Max(low,field.Value-1);
            int n=Mathf.RoundToInt(GUILayout.HorizontalSlider(field.Value,low,high,GUILayout.ExpandWidth(true)));
            if(GUILayout.Button("+",GUILayout.Width(32)))n=Math.Min(high,n+1);
            if(n!=field.Value){field.Value=n;nextSlow=nextGfx=0;}
            GUILayout.EndHorizontal();
        }
        void SetWanted(){
            wanted.Value=string.Join(",",selected.OrderBy(x=>x));nextScan=0;
        }
        void Finder(){
            Title("寻找 · 仅勾选的目标进入视野高亮，空选时不显示");
            if(!On(Feature.Find)&&GUILayout.Button("开启视野高亮"))Toggle(Feature.Find);
            GUILayout.BeginHorizontal();
            GUILayout.Label("名称 / ID",GUILayout.Width(90));search=GUILayout.TextField(search,48,GUILayout.Height(30));
            if(GUILayout.Button("清空筛选",GUILayout.Width(95)))search="";
            if(GUILayout.Button("全不选",GUILayout.Width(80))){selected.Clear();SetWanted();}
            GUILayout.EndHorizontal();
            GUILayout.Label("已选 "+selected.Count+" 项  ·  "+string.Join("、",selected.Select(s=>Rules.ById.TryGetValue(s,out var i)?i.Name:s).Take(12)),Wrap);
            group=GUILayout.SelectionGrid(group,Rules.Groups,4,GUILayout.Height(64));
            string keyword=search.Trim();
            var list=Rules.Items.Where(i=>keyword.Length==0?i.Group==group:i.Name.IndexOf(keyword,StringComparison.OrdinalIgnoreCase)>=0||i.Names.Any(a=>a.IndexOf(keyword,StringComparison.OrdinalIgnoreCase)>=0)).OrderBy(i=>i.Group).ThenBy(i=>i.Name).ToArray();
            if(list.Length==0)GUILayout.Label("暂无记录。现场发现会随附近物资加载而补充。",Wrap);
            for(int i=0;i<list.Length;i+=2){
                GUILayout.BeginHorizontal();
                for(int j=i;j<i+2&&j<list.Length;j++){
                    var item=list[j];bool yes=selected.Contains(item.Id);GUI.color=yes?Mint:Color.white;
                    if(GUILayout.Button((yes?"✓  ":"＋  ")+item.Name,GUILayout.Height(32))){
                        if(yes)selected.Remove(item.Id);else selected.Add(item.Id);SetWanted();
                    }
                }
                GUI.color=Color.white;GUILayout.EndHorizontal();
            }
            if(GUILayout.Button("去地图查看所选物资",GUILayout.Height(34))){paint=0;if(!On(Feature.MapItems))Toggle(Feature.MapItems);Panel(2);}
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
            GUILayout.Label(LoadReport(),Wrap);
            GUILayout.Label(BackupReport(),Wrap);
            if(GUILayout.Button((saveCopies.Value?"[开] ":"[关] ")+"读写前备份旧档（独立于 F9）")){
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
