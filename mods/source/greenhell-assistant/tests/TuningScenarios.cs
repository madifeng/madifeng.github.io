using System;
using System.Collections;
using System.Linq;
using GreenHellAssistant;

internal partial class Verify {
    static void TestGuidebook(){
        var all=GuideLayer.Site|GuideLayer.Loot|GuideLayer.Plan|GuideLayer.Event;
        for(int i=0;i<3;i++){
            var mode=Guidebook.Mode(i);
            var places=Guidebook.Find(mode,all,"").ToArray();
            Check(places.Length>0&&places.Select(p=>(p.W,p.S)).Distinct().Count()==places.Length,"one reference per cell "+mode);
            for(int mask=0;mask<16;mask++){
                var filters=(GuideLayer)mask;
                foreach(var p in Guidebook.Find(mode,filters,"")){
                    var visible=p.Visible(mode,filters);
                    Check(visible!=0&&(visible&filters)==visible&&(mode&p.Modes)!=0,"guide layer subset");
                    if((filters&GuideLayer.Event)==0)Check(!p.Details(visible).Contains("事件")&&p.Symbol(visible)!=Icon.Event,"no hidden events");
                }
            }
            Check(!Guidebook.Find(mode,0,"").Any(),"all layers off");
        }
        Check(Guidebook.All.Select(p=>(p.W,p.S)).Distinct().Count()==40,"reference cells across editions");
        Check(Guidebook.Find(GuideMode.Amazonia,GuideLayer.Plan,"武器架").Count()==2,"Amazonia rack alternatives");
        Check(Guidebook.All.All(p=>new Navigation.Cell(p.W,p.S).Valid),"coordinate ranges");
        Check(Guidebook.Find(GuideMode.Survival,GuideLayer.Loot,"抓钩").Any(p=>p.W==44&&p.S==17),"survival hook");
        Check(!Guidebook.Find(GuideMode.Story,GuideLayer.Loot,"抓钩").Any(p=>p.W==44),"no survival loot in story");
        Check(Guidebook.Find(GuideMode.Story,GuideLayer.Loot,"抓钩").Any(p=>p.W==40&&p.S==14),"mine hook");
        Check(Guidebook.Find(GuideMode.Survival,GuideLayer.Plan,"武器架").Single().W==47,"rack");
        Check(!Guidebook.Find(GuideMode.Survival,GuideLayer.Loot,"武器架").Any(),"hidden blueprint");
        Check(Guidebook.Find(GuideMode.Amazonia,GuideLayer.Event,"诅咒之水").Any(),"legends");
        Check(!Guidebook.Find(GuideMode.Story,GuideLayer.Site|GuideLayer.Loot,"仪式区域").Any(),"hidden story search");
        Check(Guidebook.Find(GuideMode.Survival,GuideLayer.Plan," 51w 19s ").Single().Symbol(GuideLayer.Plan)==Icon.Blueprint,"coordinate lookup");
        Check(Markers.Colors[(int)Icon.Cache]!=Markers.Colors[(int)Icon.Supply],"guide cache vs live resource");
    }
    sealed class GearInfo {
        public float m_Health{get;set;}=1f;
        public string kind="Axe";
        public bool IsAxe()=>kind=="Axe";
        public bool IsArmor()=>kind=="Armor";
        public bool IsBow()=>kind=="Bow";
        public bool IsWeapon()=>kind=="Weapon";
    }
    sealed class Equipment {
        public GearInfo m_Info=new GearInfo();
        public bool m_IsTree,m_InStorage;
    }
    static void TestTuning(){
        var item=new Equipment();
        bool Held()=>WearRules.IsGear(item,null,item,null,null);
        Check(Held()&&item.m_Info.m_Health==1f,"protect worn axe without repair");
        Check(!WearRules.IsGear(item,new Equipment(),null,null,null),"not held");
        item.m_InStorage=true;Check(!Held(),"storage");item.m_InStorage=false;
        item.m_IsTree=true;Check(!Held(),"tree not equipment");item.m_IsTree=false;
        item.m_Info.kind="Bow";Check(WearRules.IsGear(item,null,null,item,null),"left hand bow");
        item.m_Info.kind="Food";Check(!Held(),"food");
        item.m_Info.kind="Armor";Check(!Held(),"unattached armor");
        var armor=new Hashtable{{2,new{m_AttachedArmor=item}}};
        Check(WearRules.IsGear(item,null,null,null,armor),"worn armor");
        item.m_Info.m_Health=0;Check(!WearRules.IsGear(item,null,null,null,armor),"broken armor not repaired");
        foreach(var value in new[]{0f,-1f,float.NaN,float.PositiveInfinity,1.25f})
            Check(WearRules.Loss(new{m_Damage=value})==(value==1.25f),"wear direction");
        Check(ClockStep.Solo("Singleplayer","")&&ClockStep.Solo(null,"SinglePlayer"),"singleplayer");
        Check(!ClockStep.Solo(null,"")&&!ClockStep.Solo("Private","Singleplayer")&&!ClockStep.Solo("Singleplayer","Multiplayer"),"unknown and co-op");
        int[] durations={25,50,75,100,150,200,300,400};
        foreach(int a in durations)foreach(int b in durations){
            float day=20,night=10;
            for(int n=0;n<3;n++){
                var step=ClockStep.Begin(ref day,ref night,a,b);
                Check(step.Applied&&day==20f*a/100&&night==10f*b/100,"independent day and night");
                step.End(ref day,ref night);
                Check(day==20&&night==10,"clock restore / no compounding");
            }
        }
        float d=20,t=10;
        var restore=ClockStep.Begin(ref d,ref t,200,50);
        d=33;restore.End(ref d,ref t);
        Check(d==33&&t==10,"retain unrelated setting change");
        Check(!ClockStep.Begin(ref d,ref t,0,400).Applied&&d==33&&t==10,"invalid duration");
        Console.WriteLine("PASS 64 clock combinations, equipment scope and guide layers in three modes");
    }
}
