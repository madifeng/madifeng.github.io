using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
namespace GreenHellAssistant
{
    [BepInPlugin(Id,"GreenHell Assistant","0.4.1")]
    [BepInProcess("GH.exe")]
    // Run the existing cursor unlock in Update and LateUpdate after the game's UI.
    [DefaultExecutionOrder(30000)]
    public sealed partial class Plugin : BaseUnityPlugin
    {
        const string Id="io.github.madifeng.greenhellassistant";
        internal static Plugin Active;
        Harmony harmony;
        readonly Dictionary<Feature,ConfigEntry<bool>> options=new Dictionary<Feature,ConfigEntry<bool>>();
        readonly HashSet<string> selected=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> warnings=new HashSet<string>();
        readonly List<string> checks=new List<string>();
        ConfigEntry<int> multiplier,materialScale,capacity,radius,brightness,saturation,contrast;
        ConfigEntry<string> wanted;
        ConfigEntry<KeyCode> menuKey,mapKey,findKey,allKey,stashKey;
        ConfigEntry<bool> folded;
        ConfigEntry<int> keepStock,miniSize,miniRange,miniOpacity;
        internal bool On(Feature f)=>options[Feature.Master].Value&&options[f].Value;
        Component player;
        Camera cam;
        float nextScan,nextSlow;
        bool wasRunning;
        string message="";
        float until;
        string dir;
        void Flash(string text){message=text;until=Time.unscaledTime+4f;}
        void Safe(string label,Action action){
            try{action();}catch(Exception e){if(warnings.Add(label)){Logger.LogWarning(label+" "+e.GetType().Name+" "+e.Message);checks.Add(label+" · "+e.GetType().Name);}}
        }
        // Old configurations used 1 to leave capacity unchanged even when enabled.
        // Keep that behavior on upgrade. Only the switch controls native capacity now.
        static void RestoreBoost(ConfigEntry<bool> enabled,ConfigEntry<int> factor){
            if(factor.Value>=Rules.MinBoost)return;
            enabled.Value=false;
            factor.Value=Rules.MinBoost;
        }
        void Awake(){
            Active=this;dir=Path.Combine(Paths.ConfigPath,"GreenHellAssistant");
            foreach(Feature f in Enum.GetValues(typeof(Feature))){
                bool start=f==Feature.Master||f==Feature.Health||f==Feature.Diet||f==Feature.Find||f==Feature.MapItems||f==Feature.Position||f==Feature.Route||f==Feature.Death||f==Feature.Keys||f==Feature.Status||f==Feature.Bill||f==Feature.Mini||f==Feature.Risk||f==Feature.Drop||f==Feature.Vines;
                options[f]=Config.Bind("Features",f.ToString(),start,names[(int)f]);
            }
            ConfigEntry<int> Num(string key,int def,int min,int max)=>Config.Bind("Options",key,def,new ConfigDescription(key,new AcceptableValueRange<int>(min,max)));
            // Accept 1 on disk for migration only. F8 offers 2 through 10.
            multiplier=Num("CarryMultiplier",Rules.MinBoost,1,Rules.MaxBoost);
            materialScale=Num("MaterialMultiplier",Rules.MinBoost,1,Rules.MaxBoost);
            RestoreBoost(options[Feature.Haul],multiplier);
            RestoreBoost(options[Feature.Materials],materialScale);
            guideMode=Num("GuideMode",0,0,2);
            visibilityMode=Num("VisibilityMode",0,0,1);
            capacity=Num("BackpackKg",150,50,500);radius=Num("SearchMeters",35,5,100);
            brightness=Num("Brightness",110,70,155);saturation=Num("Saturation",108,60,150);contrast=Num("Contrast",105,70,130);
            wanted=Config.Bind("Finder","SelectedIds","","Comma separated selected resources");
            foreach(string id in wanted.Value.Split(','))if(id.Length>0)selected.Add(id);
            menuKey=Config.Bind("Keys","Panel",KeyCode.F8);mapKey=Config.Bind("Keys","Map",KeyCode.F7);
            findKey=Config.Bind("Keys","Find",KeyCode.F6);allKey=Config.Bind("Keys","Enable",KeyCode.F9);
            stashKey=Config.Bind("Keys","StoreMatches",KeyCode.F10);
            dropKey=Config.Bind("Keys","DropItem",KeyCode.Q,"Shortcut: aim at the ground and drop one backpack item");
            dropItem=Config.Bind("Options","DropItemIds","","Comma separated item IDs to drop first; empty drops the first eligible backpack item");
            vineYield=Num("VineYield",2,1,10);
            vineRadius=Num("VineRange",5,0,20);
            folded=Config.Bind("Options","FoldKeys",false,"Show a single help line");
            keepStock=Num("KeepEach",1,0,20);
            miniSize=Num("MinimapSize",184,100,480);
            miniRange=Num("MinimapRange",75,20,200);
            miniOpacity=Num("MinimapOpacity",78,30,100);
            saveSummary=Config.Bind("Options","SaveSessionSummary",true,"Save a technical summary locally for each game session.");
            saveCopies=Config.Bind("Options","BackupSaves",true,"Keep verified local copies before recognized slot reads and writes, independently of F9.");
            harmony=new Harmony(Id);
            Safe("旧档保护",RegisterSaveGuard);
            Safe("注册接口",Register);Safe("伐木与搬运",RegisterHarvest);Safe("动物图层",SetupLayers);
            Safe("丢包接口",RegisterExtras);Safe("采绳接口",RegisterVines);
            Safe("营地接口",RegisterCamp);
            Safe("装备耐久",RegisterGear);
            Safe("本机画面",BindVisibility);
            Safe("拆除接口",RegisterRefund);
            checks.Add("背包 "+Game.Validate("InventoryBackpack","m_MaxWeight"));
            checks.Add("搬运 "+Game.Validate("HeavyObject","m_DummiesToAttach"));
            checks.Add("物品 "+Game.Validate("Item","s_AllItems"));
            checks.Add("伤口 "+Game.Validate("PlayerInjuryModule","m_Injuries"));
            checks.Add("队友 "+(new[]{"m_Player","m_PlayerTransform","m_CoopPlayer","m_PlayerObject"}.Any(k=>Game.Has("HUDCoopPlayer",k))?"已匹配角色字段":"未找到队友角色字段"));
            checks.Add("营养 "+(new[]{"Hydration","NutritionCarbo","NutritionFat","NutritionProtein"}.Count(k=>Game.Method("PlayerConditionModule","Get"+k,0)!=null&&Game.Method("PlayerConditionModule","GetMax"+k,0)!=null))+"/4");
            checks.Add("手表坐标定位 "+(Game.Method("Player","GetGPSCoordinates",3)!=null?"已匹配":"请用地图点选"));
            checks.Add("GPS "+(Game.Method("Player","GetGPSCoordinates",2)!=null?"已匹配":"仅显示世界坐标"));
            checks.Add("疾病 "+(Game.Method("PlayerDiseasesModule","GetAllDiseases",0)!=null?"已匹配":"未匹配"));
            checks.Add("地图定位 "+(Game.T("Player")!=null?"已识别玩家类型":"未匹配"));
            foreach(string s in checks)Logger.LogInfo(s);
            Logger.LogInfo("GreenHell Assistant 0.4.1 | target Steam 21698250 | Unity "+Application.unityVersion+" | F8 menu");
            Safe("地图文件",LoadLocal);
            Safe("接口类型",InspectContracts);
            SaveDiagnostic();
        }
        void Toggle(Feature f){
            if(f==Feature.Master&&On(Feature.Master))SaveDiagnostic();
            if(options[f].Value&&(f==Feature.Master||f==Feature.Materials||f==Feature.Haul))
                Safe("存档提示",()=>{if(ExtendedInUse())Flash("仍占用扩展位置，请先卸货再存档");});
            options[f].Value=!options[f].Value;
            if(!On(Feature.Master)){
                Close();Restore();wasRunning=false;
            }else{
                if(!On(Feature.Weight))UndoWeight();
                if(!On(Feature.Craft))UndoRecipes();
                if(f==Feature.Color||f==Feature.Visibility)RestoreLight();
                if(f==Feature.Haul||f==Feature.Materials)Safe("同步搬运",()=>ReduceSlots());
                if(!On(Feature.History))memory.Clear();
                if(GuideSwitch(f))ClearPlaces();
                if(f==Feature.Animal||f==Feature.Risk)wildlife.Clear();
            }
            nextSlow=nextScan=0;
        }
        void Update(){
            // A disabled camera or render error can cancel onPostRender.
            if(lightFrame)Safe("恢复画面",RestoreLight);
            if(player&&On(Feature.Visibility))Safe("可见度",PrepareVisibility);
            if(Input.GetKeyDown(allKey.Value)){Toggle(Feature.Master);Flash(On(Feature.Master)?"助手已启用":"助手已关闭 · "+allKey.Value+" 恢复");return;}
            if(!On(Feature.Master)){
                if((extra.Count!=0||rows.Count!=0)&&Time.unscaledTime>=nextSlow){
                    nextSlow=Time.unscaledTime+1f; Safe("恢复搬运",()=>ReduceSlots(true));
                }
                return;
            }
            if(Input.GetKeyDown(menuKey.Value)){if(page!=0)Close();else Panel(1);}
            else if(Input.GetKeyDown(mapKey.Value))Panel(2);
            else if(Input.GetKeyDown(findKey.Value))Panel(3);
            else if(page!=0&&Input.GetKeyDown(KeyCode.Escape))Close();
            if(page==0&&player&&On(Feature.Stash)&&Input.GetKeyDown(stashKey.Value))Safe("同类入箱",StashItems);
            if(page==0&&player&&On(Feature.Drop)){Safe("丢包记忆",RememberDropTarget);if(Input.GetKeyDown(dropKey.Value))Safe("快捷丢包",DropFromBackpack);}
            if(player){Safe("营地",UpdateCamp);if(Layers!=0)Safe("地点",MapSites);}
            if(page!=0){Cursor.visible=true;Cursor.lockState=CursorLockMode.None;}
            float now=Time.unscaledTime;
            if(now>=nextReport){nextReport=now+10;SaveDiagnostic();}
            if(now>=nextScan){
                nextScan=now+.65f;
                var p=Game.Instance("Player") as Component;
                if(p!=player||!p){
                    if(wasRunning){SaveDiagnostic();Close();Restore();}
                    player=p;wasRunning=false;nextSlow=0;
                }
                if(!player)return;
                cam=Camera.main;
                if(!cam){var c=Game.Instance("PlayerCamera") as Component;if(c)cam=c.GetComponent<Camera>();}
                if(!wasRunning&&loadAlerts>0)Flash("读档格位异常 · 请检查物资，勿覆盖原档");
                wasRunning=true;
                Safe("动物",ScanFauna);Safe("物资",Scan);Safe("身体",Health);
                if(now>=nextSlow){
                    nextSlow=now+1.7f;
                    Safe("背包",Weight);Safe("配方",ApplyRecipes);Safe("队伍",Team);Safe("搬运",()=>ReduceSlots());
                    Safe("角色",Life);
                }
            }
        }
        void LateUpdate(){
            if(page!=0){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
        }
        void OnGUI(){
            if(!On(Feature.Master)&&Time.unscaledTime>=until)return;
            var prior=GUI.skin.font;
            try{
                if(!fontChecked){fontChecked=true; chinese=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","SimSun","Arial"},16);}
                if(chinese)GUI.skin.font=chinese;
                if(Time.unscaledTime<until&&page==0)GUI.Box(new Rect(Screen.width/2-215,66,430,29),message);
                if(!On(Feature.Master))return;
                if(page==0&&player&&cam&&Event.current.type==EventType.Repaint)Safe("视野",Overlay);
                if(page!=0)Window();
            }catch(Exception ex){if(!(ex is ExitGUIException)&&warnings.Add("ui"))Logger.LogWarning("GUI "+ex.Message);}
            finally{GUI.skin.font=prior;GUI.color=Color.white;}
        }
        Font chinese;bool fontChecked;
        void Restore(){
            Safe("恢复负重",UndoWeight);Safe("恢复配方",UndoRecipes);Safe("还原画面",RestoreLight);Safe("恢复搬运",()=>ReduceSlots(true));
            foreach(var t in terrains.Values)if(t)Destroy(t);terrains.Clear();
            wildlife.Clear();ClearPlaces();ClearCamp();alerts.Clear();nearDots.Clear();north="";nextCompass=0;localTiles=Array.Empty<Terrain>();nextTiles=0;hits.Clear();vision.Clear();allies.Clear();illness.Clear();diet.Clear();memory.Clear();timeKnown=false;dead=false;
        }
        void OnDisable(){if(Active==this){SaveDiagnostic();Close();Restore();}}
        void OnDestroy(){
            if(Active!=this)return;
            Safe("移除本机画面",UnbindVisibility);
            Restore();harmony?.UnpatchSelf();Active=null;
            foreach(var t in symbols.Values)if(t)Destroy(t);symbols.Clear();
            if(pointer)Destroy(pointer);if(chinese)Destroy(chinese);if(mapImage)Destroy(mapImage);
        }
    }
}
