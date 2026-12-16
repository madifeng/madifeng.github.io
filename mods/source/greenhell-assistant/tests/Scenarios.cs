using System;
using System.Linq;
using System.Collections.Generic;
using GreenHellAssistant;
internal partial class Verify {
    class Token {}
    enum Result {Ok,Full}
    class Bin {
        public List<Token> m_Items=new List<Token>();
        public bool reject=false,throwsAfter=false,neverRemove=false;
        public void RemoveItem(Token t,bool destroy){if(!neverRemove)m_Items.Remove(t);}
        protected Result Accept(Token t){
            if(reject)return Result.Full;
            m_Items.Add(t);
            if(throwsAfter)throw new InvalidOperationException();
            return Result.Ok;
        }
    }
    class Satchel:Bin {
        public Result InsertItem(Token t,object slot,object group,bool a,bool b,bool c,bool d,bool e)=>Accept(t);
    }
    class Crate:Bin {
        public Result InsertItem(Token t,object slot,object group,bool a,bool b,bool c)=>Accept(t);
    }
    static void TestCamp(){
        var s=new Satchel();var c=new Crate();
        var from=new Pocket(s,true,typeof(Token));var to=new Pocket(c,false,typeof(Token));
        var item=new Token();s.m_Items.Add(item);
        int rescued=0;
        void Rescue(object o){rescued++;}
        Check(from.Ready&&to.Ready&&!new Pocket(s,false,typeof(Token)).Ready,"signature check");
        Check(from.Move(item,to,Rescue)==MoveResult.Moved&&c.m_Items.Single()==item&&!from.Contains(item),"deposit");
        Check(from.Move(item,to,Rescue)==MoveResult.Skipped&&c.m_Items.Count==1,"idempotent");
        Check(to.Move(item,from,Rescue)==MoveResult.Moved&&from.Contains(item)&&!to.Contains(item),"take");
        c.reject=true;
        Check(from.Move(item,to,Rescue)==MoveResult.Returned&&from.Contains(item)&&!to.Contains(item),"full box rollback");
        s.neverRemove=true;
        Check(from.Move(item,to,Rescue)==MoveResult.Skipped&&s.m_Items.Single()==item,"failed remove");
        s.neverRemove=false;c.reject=false;c.throwsAfter=true;
        Check(from.Move(item,to,Rescue)==MoveResult.Moved&&c.m_Items.Single()==item&&s.m_Items.Count==0,"recover thrown after success");
        c.throwsAfter=false;s.reject=true;
        Check(to.Move(item,from,Rescue)==MoveResult.Returned&&to.Contains(item)&&rescued==0,"full pack rollback");
        c.reject=true;
        Check(to.Move(item,from,Rescue)==MoveResult.Uncertain&&rescued==1,"rescue called once");
        var stock=new Stock();var box=new Stock();var need=new Stock();
        stock.Add("Log",1);stock.Add("Rope",4);box.Add("Log",3);box.Add("Rope",2);
        Check(!stock.CanDeposit("Log",box,1)&&stock.CanDeposit("Log",box,0)&&stock.CanDeposit("Rope",box,1),"keep stock");
        stock.Add("Stone",4);Check(!stock.CanDeposit("Stone",box,0),"only matching");
        object Slot(string key,bool done=false)=>new {m_ItemID=key,m_ItemName="Log",m_Fulfilled=done};
        var steps=new[]{new{m_Slots=new[]{Slot("Log")}},new{m_Slots=new[]{Slot("None"),Slot("Log",true),Slot("Log")}},new{m_Slots=new[]{Slot("Rope"),Slot("Log")}}};
        object Ghost(string state,bool challenge,int step)=>new{m_Challenge=challenge,m_State=state,m_CurrentStep=step,m_Steps=steps};
        need.AddGhost(Ghost("Building",false,1));
        Check(need["Log"]==3&&need["Rope"]==1,"remaining ghost materials");
        need.AddGhost(Ghost("Building",true,1));need.AddGhost(Ghost("Preview",false,0));need.AddGhost(Ghost("Building",false,-1));
        Check(need["Log"]==3&&need["Rope"]==1,"ignore preview, challenge and broken");
        Check(need.Pull("Log",stock,box)==2&&need.Lacking("Log",stock,box)==0&&need.Pull("Rope",stock,box)==0,"cap by blueprint");
        need.AddGhost(Ghost("Building",false,1));
        Check(need.Pull("Log",stock,box)==3&&need.Lacking("Log",stock,box)==2,"cap by chest");
    }
    static void TestGuide(){
        var labels=new List<string>();
        Check(Rules.Hint(labels,12)=="","healthy");
        labels.Add(Rules.Advice["VenomBite"][0]);labels.Add(Rules.Advice["Fever"][0]);
        Check(Rules.Hint(labels,0)=="毒伤－烟草敷料"&&Rules.Hint(labels,4)=="发烧－骨汤"&&Rules.Hint(labels,8)==labels[0],"one short alert");
        Check(Rules.Advice.Values.All(a=>!a[0].Contains("缺")&&!a[0].Contains("＋")&&!a[0].Contains("\n")),"no recipes on HUD");
        Check(Rules.Advice["VenomBite"][1].Contains("叶子绷带＋烟草叶"),"detail");
        var ids=new HashSet<string>();
        Check(Rules.Missing("VenomBite",ids).Length==2,"empty supplies");
        ids.Add("Leaf_Bandage");
        Check(Rules.Missing("VenomBite",ids).Single()=="Tobacco_Leaf","bandage ready");
        ids.Add("Tobacco_Leaf");Check(Rules.Missing("VenomBite",ids).Length==0,"ingredients");
        ids.Clear();ids.Add("Tabaco_Dressing");
        Check(Rules.Missing("VenomBite",ids).Length==0,"finished");
    }
    static void ExportSymbols(string file){
        var icons=Enum.GetValues<Icon>().Select(k=>new{
            key=k.ToString(),label=Markers.Labels[(int)k],color="#"+Markers.Colors[(int)k].ToString("x6"),size=Markers.Sizes[(int)k],
            mask=Enumerable.Range(0,64).Select(y=>new string(Enumerable.Range(0,64).Select(x=>Markers.Ink(k,(x+.5)/32-1,(y+.5)/32-1)?'1':'0').ToArray())).ToArray()
        });
        var places=Markers.Places.Select(p=>new{p.Name,p.W,p.S,p.Story});
        System.IO.File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{icons,places}));
    }
    static void TestMarkers(){
        foreach(string name in new[]{"SouthAmericanRattlesnake","GiantAnteater","Jaguar","Stingray","Scorpion","BlackCaiman","PoisonDartFrog"}){
            Check(Markers.Identify(name,true,out var group)&&group.Risk,"warning "+name);
            Check(!Markers.Identify(name,false,out _),"dead excluded");
        }
        Check(!Markers.Identify(null,true,out _)&&!Markers.Identify("unlisted",true,out _),"unknown filtered");
        Check(Markers.Identify("Capybara",true,out var a)&&!a.Risk,"non-warning animal");
        Check(Markers.Groups.Count(g=>g.Risk)==7&&Markers.Groups.Count(g=>!g.Risk)==3,"ten filters");
        Check(Markers.Sizes[(int)Icon.Friend]>Markers.Sizes[(int)Icon.Supply],"friend larger");
        Check(Markers.Colors[(int)Icon.Death]!=Markers.Colors[(int)Icon.Risk],"death distinct");
        Check(!Markers.Ink(Icon.Friend,.6,.6)&&Markers.Ink(Icon.Supply,.6,.6),"diamond and square");
        Check(Markers.Ink(Icon.Risk,0,0)&&!Markers.Ink(Icon.Animal,0,0),"solid danger");
        Check(Markers.ForPin("事件 4")==Icon.Event&&Markers.ForPin("洞穴 8")==Icon.Site&&Markers.ForPin("物资 3")==Icon.Stash,"pin type");
        foreach(var k in Enum.GetValues<Icon>()){
            Check(!Markers.Ink(k,1.2,0)&&Markers.Sizes[(int)k]>0&&Markers.Labels[(int)k].Length>0,"icon "+k);
        }
        Check(Markers.Places.Count(p=>p.Story)==4&&Markers.Places.Count(p=>!p.Story)==8,"landmarks");
        Check(Markers.Places.All(p=>new Navigation.Cell(p.W,p.S).Valid)&&Markers.Places.Select(p=>(p.W,p.S)).Distinct().Count()==12,"valid cells");
    }
    static void TestNav(){
        Check(Navigation.Turn(-90).Contains("左转")&&Navigation.Turn(90).Contains("右转"),"steer");
        Check(Navigation.Turn(0).Contains("直行")&&Navigation.Turn(-157).Contains("掉头")&&Navigation.Turn(180).Contains("掉头"),"reverse");
        foreach(var p in new[]{(0f,0f),(1f,-20f),(-240f,-160f),(0f,890f),(900f,-344f),(-99f,123f)}){
            float edge=Navigation.Edge(p.Item1,p.Item2,83);
            Check(edge>0&&edge<=1&&Math.Max(Math.Abs(p.Item1*edge),Math.Abs(p.Item2*edge))<83.01,"edge clamp");
            Check(edge==1||Math.Abs(Math.Max(Math.Abs(p.Item1*edge),Math.Abs(p.Item2*edge))-83)<.01,"edge distance");
        }
        foreach(bool swap in new[]{false,true})foreach(int dx in new[]{-1,1})foreach(int dz in new[]{-1,1}){
            Navigation.Cell Read(float a,float b){
                var ew=swap?b:a;var ns=swap?a:b;
                return new Navigation.Cell(45+(int)Math.Floor(ew*dx/100f),30+(int)Math.Floor(ns*dz/125f));
            }
            string expected=swap?(dz>0?"←":"→"):(dz>0?"↓":"↑");
            Check(Navigation.North(Read,92.2f,177.8f)==expected,"compass "+expected);
            foreach(var p in new[]{(45,30),(32,39),(50,15),(27,24),(39,28)}){
                var ok=Navigation.Resolve(Read,92.2f,177.8f,p.Item1,p.Item2,out float x,out float z);
                Check(ok&&Read(x,z).W==p.Item1&&Read(x,z).S==p.Item2,"grid "+p);
                Check(Math.Abs((swap?z:x)-(p.Item1-45+.5)*100*dx)<.1&&Math.Abs((swap?x:z)-(p.Item2-30+.5)*125*dz)<.1,"center");
            }
        }
        Check(Navigation.North((x,z)=>default,0,0)=="","do not guess north");
        Check(!Navigation.Resolve((x,z)=>new Navigation.Cell(1,1),0,0,44,32,out _,out _),"constant API");
        Check(!Navigation.Resolve((x,z)=>default,0,0,44,32,out _,out _),"missing API");
        Check(!Navigation.Resolve((x,z)=>new Navigation.Cell(43,32),0,0,-5,125,out _,out _),"invalid grid");
        Navigation.Cell Clip(float x,float z)=>new Navigation.Cell(Math.Clamp(42+(int)Math.Floor(x/100),30,54),Math.Clamp(26+(int)Math.Floor(z/100),16,47));
        Check(!Navigation.Resolve(Clip,0,0,29,30,out _,out _),"outside map");
    }
}
