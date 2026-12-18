using System;
using System.Collections.Generic;
using GreenHellAssistant;
internal partial class Verify {
    sealed class Damage { public float m_Damage=5f; }
    sealed class PropertyDamage { public float m_Damage { get; set; }=2f; }
    sealed class Cut { public float m_Health { get; set; }=175; }
    sealed class WoodInfo {
        public string m_ID="tree_02",m_Type="Tree";
        public bool m_CantDestroy;
        public float m_Health { get; set; }=100f;
    }
    sealed class Timber {
        public WoodInfo m_Info=new WoodInfo();
        public bool m_IsTree=true,m_IsFallen,m_InInventory;
        public LiveCut m_DestroyableObject;
    }
    sealed class LiveCut {
        public Timber m_Item;
        public List<Cut> m_CutData=new List<Cut>{new Cut(),new Cut{m_Health=320f}};
    }
    sealed class WoodSlot {
        public string[] m_ItemID;
        public List<Timber> m_Items=new List<Timber>();
        public Timber m_Item;
    }
    static void TestHarvest(){
        foreach(string kind in new[]{"Rope","Small_Stick","Bamboo_Stick","Stick"})
            foreach(int idx in new[]{0,9,10,89,431})
                Check(CarryRules.SavedSlot("GHA_Wood_"+kind+"_"+idx,out string key,out int n)&&kind==key&&n==idx,"saved material identity");
        foreach(string bad in new[]{null,"","GHA_Wood_Rope_432","GHA_Wood_Rope_-1","GHA_Wood_Rope_3.5","GHA_Wood_Axe_0","GHA_Wood_Rope_01","GHA_Wood_Rope_","GHA_Wood_Rope_1x"})
            Check(!CarryRules.SavedSlot(bad,out _,out _),"reject invalid saved names");
        foreach(string id in new[]{"Bamboo_Log","Bamboo_Long_Stick","BambooLongStick","BambooLog"}){
            Check(CarryRules.Bamboo(id)&&CarryRules.SameBamboo(id,id),"held bamboo "+id);
            for(int m=1;m<=10;m++)
                Check(CarryRules.Capacity(2,m,true)+1==3*m,"same capacity calculation as logs");
        }
        Check(!CarryRules.SameBamboo("Bamboo_Long_Stick","Bamboo_Log"),"keep bamboo types separate");
        Check(!CarryRules.Bamboo("Bamboo_Stick")&&!CarryRules.Bamboo("Bamboo_Spear"),"bag and weapon excluded");
        Check(!CarryRules.SameBamboo("Log","Log")&&!CarryRules.SameBamboo("Log","Bamboo_Log"),"no new wood override");
        var report=new SessionRecord();
        report.Capacity(true,"Bamboo_Log",3,6,2);
        report.Capacity(false,"Rope",10,20,2);
        report.Capacity(false,"../forbidden",10,20,2);
        var text=report.Format("0.3.3","2.9","2021",new[]{"test","test"},"manual check pending");
        Check(text.Contains("3 → 6")&&text.Contains("10 → 20")&&!text.Contains("forbidden"),"session capacity and identifier filtering");
        string path=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"gha-session-"+System.Guid.NewGuid().ToString("N"));
        try{
            Check(report.Write(path,text)&&!report.Write(path,text),"skip unchanged summary");
            Check(report.Write(path,text+"+")&&System.IO.Directory.GetFiles(System.IO.Path.Combine(path,"Diagnostics")).Length==1,"same session updates one file");
            Check(new SessionRecord().Write(path,text)&&System.IO.Directory.GetFiles(System.IO.Path.Combine(path,"Diagnostics")).Length==2,"preserve previous sessions");
        }finally{if(System.IO.Directory.Exists(path))System.IO.Directory.Delete(path,true);}
        var tree=new Timber();var damage=new Damage();
        var cut=tree.m_DestroyableObject=new LiveCut{m_Item=tree};
        var outer=TreeHit.Begin(tree,damage);
        Check(outer!=null&&damage.m_Damage>=320&&tree.m_Info.m_Health==100,"one strike on multi-cut trunk");
        var inner=TreeHit.Begin(cut,damage);
        Check(inner==null,"nested forwarding keeps outer hit");
        cut.m_CutData[1].m_Health=Math.Max(0,cut.m_CutData[1].m_Health-damage.m_Damage);
        outer.Restore();outer.Restore();
        Check(damage.m_Damage==5&&cut.m_CutData[1].m_Health==0&&cut.m_CutData[0].m_Health==175,"only selected cut felled, damage reset");
        var prop=new PropertyDamage();
        var direct=TreeHit.Begin(cut,prop);
        Check(prop.m_Damage>=175,"direct destroyable section");
        direct.Restore();Check(prop.m_Damage==2,"damage property restoration");
        tree.m_DestroyableObject=null;
        var regular=TreeHit.Begin(tree,damage);
        tree.m_Info.m_Health=Math.Max(0,tree.m_Info.m_Health-damage.m_Damage);
        regular.Restore();Check(tree.m_Info.m_Health==0&&damage.m_Damage==5,"ordinary tree with property HP");
        tree.m_Info.m_Health=100;tree.m_Info.m_CantDestroy=true;
        Check(TreeHit.Begin(tree,damage)==null,"protected tree");
        tree.m_Info.m_CantDestroy=false;tree.m_IsFallen=true;
        Check(TreeHit.Begin(tree,damage)==null,"fallen trunk");
        tree.m_IsFallen=false;tree.m_InInventory=true;
        Check(TreeHit.Begin(tree,damage)==null,"in bag");
        tree.m_InInventory=false;tree.m_IsTree=false;
        foreach(string id in new[]{"Bamboo_Log","Stick","building_bamboo_wall","tree_02_cut","tree_01_fallen"}){
            tree.m_Info.m_ID=id;
            Check(TreeHit.Begin(tree,damage)==null,"exclude "+id);
        }
        tree.m_Info.m_Type="Animal";tree.m_Info.m_ID="Tapir";
        Check(TreeHit.Begin(tree,damage)==null,"animal");
        tree.m_Info.m_Type="BambooTree";tree.m_Info.m_ID="BambooTree_04";
        var bamboo=TreeHit.Begin(tree,damage);Check(bamboo!=null,"bamboo tree");
        damage.m_Damage=7;bamboo.Restore();Check(damage.m_Damage==7,"preserve a later writer");
        foreach(float amount in new[]{0,-1,float.NaN,float.PositiveInfinity}){
            damage.m_Damage=amount;Check(TreeHit.Begin(tree,damage)==null,"invalid damage");
        }
        Check(Rules.MinBoost==2&&Rules.MaxBoost==10,"nine selectable capacity multipliers");
        Check(CarryRules.Capacity(2,1,true)==2&&CarryRules.Capacity(10,1,false)==10,"off restores native capacity");
        for(int multiplier=Rules.MinBoost;multiplier<=Rules.MaxBoost;multiplier++){
            Check(CarryRules.Capacity(2,multiplier,true)+1==3*multiplier,"bamboo includes root");
            Check(CarryRules.Capacity(10,multiplier,false)==10*multiplier,"backpack counts every slot");
        }
        foreach(string id in new[]{"Small_Stick","Stick","Bamboo_Stick","Rope"}){
            var pocket=new WoodSlot{m_ItemID=new[]{id}};
            Check(CarryRules.MaterialKind(pocket)==id,"dedicated pocket "+id);
            pocket.m_Item=tree;Check(CarryRules.Occupied(pocket),"single item in use");
            pocket.m_Item=null;pocket.m_Items.Add(tree);
            Check(CarryRules.Occupied(pocket),"stack in use");
        }
        Check(CarryRules.MaterialKind(new WoodSlot{m_ItemID=new[]{"Stick","Blade"}})=="","mixed pocket");
        Check(CarryRules.Capacity(0,4,true)==3,"one heavy object with no prior attachments");
        Check(CarryRules.MaterialKind(new WoodSlot{m_ItemID=new[]{"Rope","Bow"}})=="","rope with weapon slot");
        Check(CarryRules.MaterialKind(new WoodSlot{m_ItemID=new[]{"Axe"}})=="","exclude weapon");
        Check(CarryRules.MaterialKind(new WoodSlot())=="","unknown pocket");
        var rope=new WoodSlot{m_ItemID=new[]{"Rope"}};
        Check(CarryRules.RopeOnly(rope)&&CarryRules.RopeOnly(new WoodSlot{m_ItemID=new[]{"rope","Rope"}}),"dedicated rope id");
        Check(!CarryRules.RopeOnly(new WoodSlot{m_ItemID=new[]{"Rope","Axe"}}),"no mixed template");
        Check(!CarryRules.SameMaterialFilter(rope,new WoodSlot{m_ItemID=new[]{"Stick"}}),"do not retain a different slot filter");
        Check(CarryRules.SameMaterialFilter(rope,new WoodSlot{m_ItemID=new[]{"rope"}}),"copied slot filter");
        Check(CarryRules.MaterialKind(new WoodSlot{m_ItemID=new[]{"Rope","Stick"}})=="","do not convert shared slots");
        Check(CarryRules.MaterialKind(new {m_ItemID="Rope"})=="Rope","single identifier");
        Check(CarryRules.MaterialKind(new {m_ItemID=new[]{"Rope"},m_ItemType="Bow"})=="","scalar mixed filter");
    }
    static void TestExtras(){
        Check(DropRules.Pick(null,new[]{"Stick","Rope"})==0,"drop first by default");
        Check(DropRules.Pick(new[]{"rope"},new[]{"Stick","Rope"})==1,"preferred id");
        Check(DropRules.Pick(new[]{"Stone","rope"},new[]{"Stick","Rope"})==1,"preferred order");
        Check(DropRules.Pick(new[]{"Stone"},new[]{"Stick","Rope"})==0,"fallback first");
        Check(DropRules.Pick(new[]{"Stick"},new string[0])==-1&&DropRules.Pick(null,null)==-1,"empty backpack");
        Check(DropRules.Split(null).Length==0&&DropRules.Split(" , ").Length==0,"blank ids");
        var parts=DropRules.Split(" Rope , Stick,,Liane ");
        Check(parts.Length==3&&parts[0]=="Rope"&&parts[1]=="Stick"&&parts[2]=="Liane","split ids");
        foreach(int scale in new[]{-5,0,1})Check(VineRules.Extra(scale)==0,"no bonus at "+scale);
        Check(VineRules.Extra(2)==1&&VineRules.Extra(5)==4&&VineRules.Extra(10)==9&&VineRules.Extra(99)==9,"clamped bonus");
        Check(VineRules.IsLiane("Liane_ToHoldHarvest","")&&VineRules.IsLiane("","Liane_ToHoldHarvest")&&VineRules.IsLiane("liane_toholdharvest",""),"liane by name");
        foreach(string other in new[]{"Rope","Bird_Nest_ToHoldHarvest","","Stick"})Check(!VineRules.IsLiane(other,other),"not liane "+other);
        Check(VineRules.InRadius(0,0,0,5)&&VineRules.InRadius(3,0,4,5)&&!VineRules.InRadius(3,0,4.1f,5),"radius edge");
        Check(!VineRules.InRadius(0,0,0,0)&&!VineRules.InRadius(0,0,0,-1)&&VineRules.InRadius(19.9f,0,0,20),"radius bounds");
    }
}
