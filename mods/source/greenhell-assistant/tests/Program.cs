using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using GreenHellAssistant;
internal partial class Verify {
    class Base { private float m_Health=93; public float Hp=>m_Health; }
    class Dummy:Base {
        public int Capacity=19; public readonly int Fixed=9;
        public bool m_InStorage=false; public int Count=>Capacity;
        private string Join(string t)=>t+Capacity;
    }
    static int n;
    static void Check(bool value,string name) {
        if(!value)throw new Exception("FAIL "+name);
        n++;
    }
    static void Main(string[] args) {
        var all=Enum.GetValues<Plugin.Feature>();
        var shown=Plugin.Choices.SelectMany(row=>row).Append(Plugin.Feature.Master);
        Check(Plugin.Sections.Length==Plugin.Choices.Length&&Plugin.Sections.Distinct().Count()==6,"settings sections");
        Check(Plugin.names.Length==all.Length&&Plugin.names.All(name=>!string.IsNullOrWhiteSpace(name)),"settings labels");
        Check(shown.OrderBy(f=>f).SequenceEqual(all),"each feature reachable once in settings and header");
        Check(Plugin.Choices[0].Take(2).SequenceEqual(new[]{Plugin.Feature.Haul,Plugin.Feature.Materials}),"first two settings have separate presets");
        Check(Plugin.Choices[4].SequenceEqual(new[]{Plugin.Feature.Mini}),"minimap controls");
        TestGuidebook(); TestTuning(); TestBackups(); TestHarvest(); TestExtras(); TestMarkers(); TestNav();
        if(args.Length>1)ExportSymbols(args[1]); TestGuide(); TestCamp();
        var known=Rules.Items.Count;
        Check(known>=45&&Rules.Groups.Length==8,"catalog");
        foreach(var e in Rules.Items)Check(e.Group>=0&&e.Group<Rules.Groups.Length&&e.Names.All(x=>Rules.ById[x]==e),"aliases "+e.Id);
        Check(Rules.ById["tobacco_leaf"]==Rules.ById["small_plant_08_cut"],"alternate ID");
        Check(Rules.Add(7,"新发现","test_item")==Rules.Add(7,"重复","test_item")&&Rules.Items.Count==known+1,"discovery dedup");
        var sel=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Check(!Rules.Show(true,sel,"Banana"),"empty");
        sel.Add("Banana");
        Check(!Rules.Show(false,sel,"Banana")&&Rules.Show(true,sel,"banana")&&!Rules.Show(true,sel,"Log"),"only selected");
        Check(Rules.InView(.5f,0,1,35,35,true),"screen");
        Check(!Rules.InView(-.01f,.5f,1,1,35,true)&&!Rules.InView(.1f,1.1f,1,1,35,true),"offscreen");
        Check(!Rules.InView(.5f,.5f,-1,1,35,true)&&!Rules.InView(.5f,.5f,1,36,35,true)&&!Rules.InView(.5f,.5f,1,5,35,false),"depth/range/occlusion");
        foreach(string item in new[]{"Long_Stick","Log","Banana_Leaf","Bamboo_Log","Bamboo_Long_Stick"})Check(Rules.Cargo(item),"cargo "+item);
        Check(!Rules.Cargo("Stick")&&!Rules.Cargo("Palm_Leaf")&&!Rules.Cargo("Bamboo_Spear"),"exclude");
        foreach(int slots in new[]{2,4,5}) for(int i=1;i<=10;i++){
            int goal=Rules.Capacity(slots,i);
            Check(goal+1==(slots+1)*i&&goal==Rules.Capacity(slots,i),"scale "+slots+" x "+i);
        }
        Check(Rules.Scale(-100)==1&&Rules.Scale(500)==10,"clamp");
        CultureInfo.CurrentCulture=new CultureInfo("fr-FR");
        foreach(var pos in new[]{-928.5f,0f,0.1f,10.8f,22222.2f}) {
            var t=Rules.Code(pos,-pos);
            Check(!t.Contains(",")&&Rules.Decode("  "+t+"\n",out float x,out float z)&&Math.Abs(x-pos)<.01&&Math.Abs(z+pos)<.01,"code roundtrip");
        }
        foreach(var raw in new[]{null,"","foo","GHA1|1|2|3","GHA1|NaN|1","GHA1|0|Infinity","GHA1|200000|1","GHA1|-100000|1","GHA1|1,1|1","GHA2|0|0",new string('X',100)})
            Check(!Rules.Decode(raw,out _,out _),"reject "+raw);
        foreach(var a in Rules.Advice.Values)Check(a.Skip(3).All(i=>Rules.ById.ContainsKey(i)),"known remedy "+a[0]);
        Check(Rules.Kind("SnakeBite","Open")=="VenomBite"&&Rules.Kind("SmallWound1","Closed")==""&&Rules.Kind("LacerationCat","Infected")=="Infected","injury");
        Check(Rules.Part("LLeg")=="左腿"&&Rules.Part("RHand")=="右臂","body");
        Check(Rules.Grade(50,100)==50&&Rules.Grade(-1,100)==0&&Rules.Grade(160,100)==100&&Rules.Grade(10,0)==100,"diet range");
        Check(Rules.Nutrients.Length==4&&Rules.Sources.Length==4,"diet count");
        foreach(var row in Rules.Recipes)Check(Rules.ById.ContainsKey(row[0])&&Rules.ById.ContainsKey(row[1])&&int.Parse(row[2])>0&&row[3]=="Rope"&&row[4]=="1","recipe "+row[0]);
        var o=new Dummy();
        Check(Game.Call(o,"Join","x") as string=="x19"&&!Game.Stored(o),"method/flag");
        o.m_InStorage=true;
        Check(Game.Stored(o)&&Game.Str(o,"Count")=="19","storage");
        Check(Game.Read(o,"NotFound")==null&&Game.Call(o,"NoTarget")==null&&Change.Set(o,"Fixed",42)==null&&Change.Set(o,"Capacity","xx")==null,"fail safe");
        var cap=Change.Set(o,"Capacity",100);
        Check(o.Count==100,"apply"); cap.Undo(); Check(o.Count==19,"restore");
        var hp=Change.Set(o,"m_Health",.0001f);Check(o.Hp==.0001f,"tree");
        hp.Undo(); Check(o.Hp==93,"blocked hit restores");
        hp=Change.Set(o,"m_Health",.0001f);Game.Write(o,"m_Health",0);hp.Undo(); Check(o.Hp==0,"preserve external change");
        using var bin=File.OpenRead(args[0]);
        using var pe=new PEReader(bin);
        Check(pe.HasMetadata&&(pe.PEHeaders.CorHeader.Flags&CorFlags.ILOnly)!=0,"IL");
        var md=pe.GetMetadataReader();
        var asm=md.GetAssemblyDefinition();
        Check(md.GetString(asm.Name)=="GreenHellAssistant"&&asm.Version.ToString()=="0.4.1.0","identity");
        var refs=md.AssemblyReferences.Select(r=>md.GetString(md.GetAssemblyReference(r).Name)).ToArray();
        Check(new[]{"BepInEx","0Harmony","UnityEngine.CoreModule","UnityEngine.IMGUIModule"}.All(refs.Contains)&&!refs.Contains("Assembly-CSharp"),"references");
        Check(!refs.Contains("netstandard") && refs.Contains("mscorlib") && refs.Contains("System.Core"),"Windows Mono references");
        foreach(var handle in md.TypeReferences){
            var t=md.GetTypeReference(handle);
            if(t.ResolutionScope.Kind!=HandleKind.AssemblyReference)continue;
            string scope=md.GetString(md.GetAssemblyReference((AssemblyReferenceHandle)t.ResolutionScope).Name);
            string ns=md.GetString(t.Namespace),name=md.GetString(t.Name);
            if(ns!="System" && !ns.StartsWith("System."))continue;
            Check(scope==(ns=="System.Linq" || (ns=="System.Collections.Generic" && name=="HashSet`1")?"System.Core":"mscorlib"),"framework scope "+name);
        }
        var pl=md.TypeDefinitions.Select(r=>md.GetTypeDefinition(r)).First(t=>md.GetString(t.Name)=="Plugin");
        Check(md.GetString(md.GetTypeReference((TypeReferenceHandle)pl.BaseType).Name)=="BaseUnityPlugin"&&pl.GetCustomAttributes().Count>=2,"plugin");
        var order=pl.GetCustomAttributes().Select(h=>md.GetCustomAttribute(h)).Single(at=>{
            if(at.Constructor.Kind!=HandleKind.MemberReference)return false;
            var type=md.GetMemberReference((MemberReferenceHandle)at.Constructor).Parent;
            return type.Kind==HandleKind.TypeReference && md.GetString(md.GetTypeReference((TypeReferenceHandle)type).Name)=="DefaultExecutionOrder";
        });
        var blob=md.GetBlobReader(order.Value);
        Check(blob.ReadUInt16()==1 && blob.ReadInt32()==30000,"cursor execution order");
        var methods=pl.GetMethods().Select(r=>md.GetString(md.GetMethodDefinition(r).Name)).ToArray();
        Check(!methods.Any(m=>m=="RegisterClock"||m=="ClockBegin"||m=="ClockEnd"||m=="DurationRow"),"no duration hook");
        Check(!md.MemberReferences.Select(h=>md.GetString(md.GetMemberReference(h).Name)).Contains("set_timeScale"),"no timescale writes");
        Check(Plugin.Choices[5].Contains(Plugin.Feature.Visibility)&&!Enum.GetNames<Plugin.Feature>().Contains("DayNight"),"local display option only");
        foreach(string m in "Awake Update LateUpdate OnGUI OnDestroy Tree TreeDone RegisterSaveGuard ObserveSaveStart ObserveLoadStart ResolveSavedSlot PrepareStack PrepareHand ExtendedInUse RestoreBoost CapacityRow CapacitySettings RegisterHarvest Expand CheckHand AfterFreeSlot PrepareBamboo RefreshBamboo AfterCanAttach BeforeMaterialInsert ObserveInsert RopeDestination AfterSearch NewMaterialSlot MiniSettings SaveDiagnostic InspectContracts ScanMaterials Resize GrowRow CheckFresh Relax MarkDeath ApplyRecipes KeepBag Scan Team Health Atlas Finder Care Overlay Weight Restore MiniMap MinimapScan Travel RouteRow SetGrid CampPage RegisterCamp StashItems Fetch SortPack RegisterRefund RefundRolls SmallHud GuidePanel GuideDetails PrepareVisibility BindVisibility UnbindVisibility BeforeView AfterView RestoreLight RegisterGear GearDamage GearDecay MapSites ScanFauna DrawMark ShowLayers RegisterVines VineTaken RegisterExtras DropFromBackpack PickDropItem RememberDropTarget ExtrasSummary".Split(" "))Check(methods.Contains(m),"method "+m);
        Console.WriteLine($"PASS {n} offline assertions | {known} preset resources / {Rules.Groups.Length} groups | {Rules.Advice.Count} game hints | {Rules.Recipes.Length} recipes | GreenHellAssistant {asm.Version}");
        Console.WriteLine("C# rules, mock field changes and PE metadata only. No running Unity, Steam or multiplayer session.");
    }
}
