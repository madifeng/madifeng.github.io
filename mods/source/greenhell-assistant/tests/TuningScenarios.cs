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
        for(int minute=0;minute<=1440;minute++){
            float hour=minute/60f;
            float v=VisibilityRules.Strength(0,hour,null);
            Check(v>=0&&v<=1&&VisibilityRules.Strength(1,hour,null)==1,"per-minute visibility bounds");
            if(hour>=6.5f&&hour<=17.5f)Check(v==0,"exploration leaves day unchanged");
            if(hour<=4.5f||hour>=19.5f)Check(v==1,"exploration after sunset");
            if(minute>0)Check(Math.Abs(v-VisibilityRules.Strength(0,(minute-1)/60f,null))<.013f,"smooth twilight");
        }
        Check(VisibilityRules.Strength(0,float.NaN,null)==0&&VisibilityRules.Strength(0,float.NaN,true)==1,"unknown time fallback");
        Check(VisibilityRules.Strength(1,float.NaN,null)==1&&VisibilityRules.Strength(9,0,null)==0,"build independent of time");
        Check(VisibilityRules.Fill(true,1,2)==0&&VisibilityRules.Fill(false,1,0)<VisibilityRules.Fill(true,1,0),"bright scene and distinct presets");
        Console.WriteLine("PASS 1,441 clock samples for local visibility, equipment scope and guide layers in three modes");
    }
}
