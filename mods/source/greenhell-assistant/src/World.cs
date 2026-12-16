using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace GreenHellAssistant
{
    public sealed partial class Plugin
    {
        internal sealed class Dot {
            public Vector3 Pos; public string Name,Key;public Component Obj;
            public float Seen;
            public Dot(Vector3 pos,string name,string id="",Component t=null){Pos=pos;Name=name;Key=id;Obj=t;Seen=Time.unscaledTime;}
            public Vector3 Location=>Obj?Obj.transform.position:Pos;
        }
        readonly List<Dot> hits=new List<Dot>(),memory=new List<Dot>(),allies=new List<Dot>(),vision=new List<Dot>();
        readonly List<string> illness=new List<string>(),diet=new List<string>();
        readonly List<string> needs=new List<string>(),alerts=new List<string>();
        bool bagKnown;
        readonly HashSet<string> pack=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<int> seenItems=new HashSet<int>();
        readonly Dictionary<string,Tuple<float,string>> meals=new Dictionary<string,Tuple<float,string>>();
        bool dead;
        float lastDeath=-99;
        string gps="";
        static float Number(object obj,float fallback=0){try{return obj==null?fallback:Convert.ToSingle(obj);}catch{return fallback;}}
        static string Clean(string name)=>name.Replace("(Clone)","").Trim();
        static string Text(string s)=>string.IsNullOrEmpty(s)?"":s.Replace("<","").Replace(">","").Replace("\n"," ");
        void Scan(){
            vision.Clear();hits.Clear();seenItems.Clear();
            var pos=player.transform.position;double dt=FreshClock();
            bool trace=On(Feature.Find)&&selected.Count>0;
            bool all=On(Feature.MapItems)&&(page==2||On(Feature.History));
            bool indexing=page==3||trace||all||(On(Feature.Mini)&&On(Feature.MapItems)&&selected.Count>0);
            var items=(!indexing&&dt<=0)?null:Game.Read(Game.T("Item"),"s_AllItems") as IEnumerable;
            if((indexing||dt>0)&&items==null&&Game.T("Item")!=null)items=UnityEngine.Object.FindObjectsOfType(Game.T("Item"));
            if(items!=null&&(indexing||dt>0))foreach(object item in items){
                var t=item as Component;
                if(!t)continue;
                if(dt>0)Freeze(item,dt);
                if(indexing)Index(t,pos,all);
            }
            if(indexing&&Game.Read(Game.T("Trigger"),"s_ActiveTriggers") is IEnumerable triggers)
                foreach(object item in triggers)if(item is Component t&&t)Index(t,pos,all);
            if(On(Feature.History)&&all){
                float now=Time.unscaledTime;
                memory.RemoveAll(d=>now-d.Seen>1200||((d.Pos-pos).sqrMagnitude<35*35&&(!d.Obj||!seenItems.Contains(d.Obj.GetInstanceID())||Game.Stored(d.Obj))));
                foreach(var t in hits){
                    if((pos-t.Pos).sqrMagnitude>2500)continue;
                    Dot old=memory.Find(x=>x.Key==t.Key&&(x.Pos-t.Pos).sqrMagnitude<2);
                    if(old!=null){old.Seen=now;old.Obj=t.Obj;old.Pos=t.Pos;}
                    else if(memory.Count<800)memory.Add(new Dot(t.Pos,t.Name,t.Key,t.Obj));
                }
            }
            MinimapScan(pos);
            if(trace&&cam){
                vision.AddRange(hits.Where(h=>Rules.Show(trace,selected,h.Key)&&(h.Pos-pos).sqrMagnitude<=radius.Value*radius.Value)
                    .OrderBy(h=>(h.Pos-pos).sqrMagnitude).Take(90));
            }
            if(On(Feature.Position)){
                object[] a={0,0};Game.Call(player,"GetGPSCoordinates",a);
                gps=a[0].ToString()=="0"&&a[1].ToString()=="0"?"":a[0]+" W   "+a[1]+" S";
            }else gps="";
        }
        void Index(Component t,Vector3 pos,bool all){
            if(!t.gameObject.activeInHierarchy||!seenItems.Add(t.GetInstanceID())||Game.Stored(t)||Game.Bool(t,"m_IsTree"))return;
            string raw=Game.ItemName(t);
            if(string.IsNullOrEmpty(raw)||raw=="None")raw=Clean(t.gameObject.name);
            if(!Rules.ById.TryGetValue(raw,out var entry)){
                if(raw.Length>64||raw.IndexOfAny(new[]{'|',',','\n','\r','<','>'})>=0||string.IsNullOrWhiteSpace(raw)||Game.Bool(t,"m_IsConstruction")||raw.IndexOf("Spoiled",StringComparison.OrdinalIgnoreCase)>=0)return;
                var info=Game.Read(t,"m_Info");
                if(!Game.Bool(info,"m_CanBeAddedToInventory")&&!Game.Bool(t,"m_IsPlant")&&!Game.Bool(info,"m_Harvestable"))return;
                if(Rules.Items.Count>=850)return;
                string label=Text(Game.Call(info,"GetName") as string);
                entry=Rules.Add(7,string.IsNullOrWhiteSpace(label)?raw:label,raw);
            }
            if(!all&&!selected.Contains(entry.Id))return;
            hits.Add(new Dot(t.transform.position,entry.Name,entry.Id,t));
        }
        void Team(){
            allies.Clear();
            if(!On(Feature.Team)||Game.T("HUDCoopPlayer")==null)return;
            foreach(var hud in Resources.FindObjectsOfTypeAll(Game.T("HUDCoopPlayer"))){
                var remote=Game.Read(hud,"m_Player")??Game.Read(hud,"m_PlayerTransform")??Game.Read(hud,"m_CoopPlayer")??Game.Read(hud,"m_PlayerObject");
                GameObject g=remote as GameObject;
                if(!g&&remote is Component c&&c)g=c.gameObject;
                if(!g||g.transform is RectTransform||!g.scene.isLoaded||!g.activeInHierarchy||g==player.gameObject||allies.Any(a=>a.Obj==g.transform))continue;
                object tag=Game.Read(hud,"m_PlayerName")??Game.Read(hud,"m_NameText");
                string label=Text(tag as string??Game.Str(tag,"text"));
                allies.Add(new Dot(g.transform.position,label.Length==0?"队友":label.Substring(0,Math.Min(24,label.Length)),"",g.transform));
            }
        }
        void MarkDeath(){
            if(!player||Time.unscaledTime-lastDeath<8)return;
            lastDeath=Time.unscaledTime;
            deathDot=new Dot(player.transform.position,"上次死亡");if(On(Feature.Route))target=deathDot;
            SavePins();Flash("已记录死亡地点");
        }
        void Life(){
            bool now=Game.Call(player,"IsDead") as bool?==true||Number(Game.Read(Game.Instance("PlayerConditionModule"),"m_HP"),100)<=0;
            if(now&&!dead&&On(Feature.Death))MarkDeath();dead=now;
        }
        void Health(){
            pack.Clear();alerts.Clear();illness.Clear();needs.Clear();diet.Clear();meals.Clear();
            if(!On(Feature.Health)&&!On(Feature.Diet))return;
            var bagItems=Game.Read(Game.Instance("InventoryBackpack"),"m_Items") as IEnumerable;
            bagKnown=bagItems!=null;
            if(bagKnown)
                foreach(object item in bagItems){
                    string k=Game.ItemName(item);if(k.Length==0)continue;
                    pack.Add(k);
                    var food=Game.Read(item,"m_FInfo");
                    if(food==null)continue;
                    var state=Game.Str(food,"m_State");
                    var info=Game.Read(item,"m_Info");
                    if(state=="Burned"||state=="Spoiled"||k.ToLowerInvariant().Contains("_raw")||k.EndsWith("_Spoiled")||
                      (state=="Normal"&&Game.Bool(food,"m_CanCook")&&Game.Call(info,"IsMeat") as bool?==true)||
                      Number(Game.Read(food,"m_ConsumeEffectLevel"))>0)continue;
                    foreach(var field in new[]{"m_Water","m_Carbohydrates","m_Fat","m_Proteins"}){
                        float value=Number(Game.Read(food,field));
                        if(value<=0||meals.TryGetValue(field,out var prev)&&prev.Item1>=value)continue;
                        meals[field]=Tuple.Create(value,Rules.ById.TryGetValue(k,out var type)?type.Name:Text(Game.Call(info,"GetName") as string??k));
                    }
                }
            if(On(Feature.Health)){
                object inj=Game.Instance("PlayerInjuryModule");
                if(Game.Read(inj,"m_Injuries") is IEnumerable list)foreach(object i in list){
                    if(Game.Read(i,"m_Bandage") is UnityEngine.Object wrap&&wrap||Game.Call(i,"IsHealing") as bool?==true)continue;
                    Advise(Rules.Kind(Game.Str(i,"m_Type"),Game.Str(i,"m_State")),Rules.Part(Game.Str(i,"m_Place")));
                }
                if(Game.Call(Game.Instance("PlayerDiseasesModule"),"GetAllDiseases") is IDictionary diseases)
                foreach(object dx in diseases.Values){
                    float level=Number(Game.Read(dx,"m_Level"));if(level<=0||Game.Call(dx,"IsActive") as bool?==false)continue;
                    Advise(Rules.Kind(Game.Str(dx,"m_Type"),"")," ×"+level);
                }
            }
            if(!On(Feature.Diet))return;
            var condition=Game.Instance("PlayerConditionModule");
            string[] props={"Hydration","NutritionCarbo","NutritionFat","NutritionProtein"},fields={"m_Water","m_Carbohydrates","m_Fat","m_Proteins"};
            for(int n=0;n<props.Length;n++){
                float max=Number(Game.Call(condition,"GetMax"+props[n]));
                float val=Number(Game.Call(condition,"Get"+props[n]),-1);
                if(max<=0||val<0)continue;
                int pct=Rules.Grade(val,max);
                string recommend=meals.TryGetValue(fields[n],out var meal)?"背包候选 "+meal.Item2+" +"+meal.Item1.ToString("0.#"):Rules.Sources[n];
                diet.Add(Rules.Nutrients[n]+"  "+pct+"%    缺 "+Math.Ceiling(Math.Max(0,max-val))+"   "+(pct<75?recommend:""));
            }
        }
        void Advise(string key,string detail){
            if(!Rules.Advice.TryGetValue(key,out var a))return;
            if(!alerts.Contains(a[0]))alerts.Add(a[0]);
            string text=a[0]+(string.IsNullOrWhiteSpace(detail)?"":"   "+detail);
            if(a[1].Length>0)text+="\n"+a[1];
            if(a.Skip(3).Contains("Molineria_leaf")&&key!="Scratch")text+="\n船子草叶 → 叶子绷带";
            if(a.Length>3){
                if(!bagKnown)text+="\n背包状态未读取";
                else {
                    var missing=Rules.Missing(key,pack);
                    foreach(var k in missing)if(!needs.Contains(k))needs.Add(k);
                    if(a[2].Length>0&&pack.Contains(a[2]))text+="\n背包已有成品";
                    else if(missing.Length>0)text+="\n待找  "+string.Join("、",missing.Select(k=>k=="Molineria_leaf"?"船子草叶":Rules.ById[k].Name));
                    else text+="\n已找到对应的可搜索材料";
                }
            }
            if(!illness.Contains(text))illness.Add(text);
        }
    }
}
