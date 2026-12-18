using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
namespace GreenHellAssistant
{
    internal static class Rules
    {
        // A scale of one is reserved for returning items to native capacity.
        internal const int MinBoost=2, MaxBoost=10;
        internal static int Scale(int v) => Math.Max(1,Math.Min(MaxBoost,v));
        internal static int Capacity(int slots,int factor) => checked((slots+1)*Scale(factor)-1);
        // Known IDs for rack exclusions and tree identification only. Hauling is capability-based.
        internal static bool PackMaterial(string id)=>Stick(id)||string.Equals(id,"Rope",StringComparison.OrdinalIgnoreCase);
        internal static bool Cargo(string id) => id=="Log" || id=="Long_Stick" || id=="Banana_Leaf" ||
            id=="Bamboo_Log" || id=="Bamboo_Long_Stick";
        internal static bool Stick(string id){
            switch(id?.Replace("_","").ToLowerInvariant()){
                case "stick": case "smallstick": case "bamboostick":return true;
                default:return false;
            }
        }
        internal static bool InView(float x,float y,float z,float distance,float limit,bool sight)
            => x>=0 && x<=1 && y>=0 && y<=1 && z>0 && distance<=limit && sight;
        internal static bool Show(bool on, HashSet<string> selected,string key)
            => on && selected.Count>0 && selected.Contains(key);
        internal static readonly string[] Groups={"药用植物","水果与坚果","菌类","木材与叶片","石矿和树脂","动物材料","其他采集物","现场发现"};
        internal sealed class Entry
        {
            public int Group;
            public string Name,Id;
            public string[] Names;
        }
        internal static readonly Dictionary<string,Entry> ById=new Dictionary<string,Entry>(StringComparer.OrdinalIgnoreCase);
        internal static readonly List<Entry> Items=new List<Entry>();
        public static Entry Add(int group,string title,string ids)
        {
            string[] names=ids.Split('|');
            if(ById.TryGetValue(names[0],out var old))return old;
            var item=new Entry{Group=group,Name=title,Id=names[0],Names=names};
            Items.Add(item);
            foreach(string n in names)ById[n]=item;
            return item;
        }
        static Rules()
        {
            Add(0,"船子草 · 绷带叶","Molineria_leaf|medium_plant_02_cut");
            Add(0,"烟草叶","Tobacco_Leaf|small_plant_08_cut");
            Add(0,"玉簪叶 · 百合","Plantain_lily_leaf|small_plant_10_cut");
            Add(0,"苦木","Quassia_Amara_flowers|medium_plant_10_cut");
            Add(0,"睡莲花","lily_flower|water_plant_lilly_spawner");
            Add(0,"罗勒","Ficus_leaf|small_plant_13_cut");
            Add(1,"香蕉","Banana|Banana_fruit");
            Add(1,"青椰子","Coconut_Green|Coconut_Green_Destroyable|coconuts_on_tree_01");
            Add(1,"椰子","Coconut");Add(1,"巴西坚果","Brazil_nut_whole|Brazil_nut");
            Add(1,"酒椰果","Raffia_nut");Add(1,"可可纳果","Cocona_fruit|small_plant_11_cut");
            Add(1,"刺果番荔枝","Guanabana_fruit|medium_plant_12_cut");
            Add(1,"龟背竹果实","Monstera_fruit|medium_plant_04_fruit_spawner");
            Add(1,"木薯","Cassava|medium_plant_08_cut");Add(1,"芋头","Malanga|small_plant_01_cut");
            Add(2,"橙色蘑菇","Gerronema_retiarium");Add(2,"杯状蘑菇","copa_hongo");
            Add(2,"发光蘑菇","Gerronema_viridilucens");Add(2,"蓝色蘑菇","indigo_blue_leptonia");
            Add(3,"原木","Log"); Add(3,"长木棍","Long_Stick");Add(3,"木棍","Stick");Add(3,"小木棍","Small_Stick");
            Add(3,"香蕉叶","Banana_Leaf");Add(3,"棕榈叶","Palm_Leaf");Add(3,"竹节","Bamboo_Log");
            Add(3,"长竹棍","Bamboo_Long_Stick");Add(3,"竹棍","Bamboo_Stick");Add(3,"干叶","Dry_leaf");
            Add(3,"小叶堆","Small_leaf_pile");Add(3,"藤蔓与绳子","Rope|Liane|Liane_ToHoldHarvest|Liana");
            Add(4,"石头","Stone");Add(4,"大石头","Big_Stone");Add(4,"黑曜石","Obsidian_Stone");
            Add(4,"铁矿","iron_vein|Iron_ore");Add(4,"树脂","Wood_Resin");Add(4,"河泥","River_silt");
            Add(5,"骨头","Bone");Add(5,"鱼骨","Fish_Bone");Add(5,"羽毛","Bird_feather");
            Add(5,"蛆虫","Maggots");Add(5,"幼虫","Larva");Add(5,"蚂蚁","Ants|Anthill");
            Add(5,"蜂巢","wasp_nest|Honeycomb");Add(6,"鸟窝","Bird_Nest|Bird_Nest_ToHoldHarvest");
            Add(6,"木炭","Charcoal");Add(6,"灰烬","Campfire_ash");Add(6,"纤维","Fiber");
        }
        // Short label, recipe or ingredient, finished item ID, then the raw resources to look for.
        internal static readonly Dictionary<string,string[]> Advice=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["VenomBite"]=new[]{"毒伤－烟草敷料","叶子绷带＋烟草叶 → 烟草敷料","Tabaco_Dressing","Molineria_leaf","Tobacco_Leaf"},
            ["ParasiteSickness"]=new[]{"肠道寄生虫－杯状蘑菇","杯状蘑菇","copa_hongo","copa_hongo"},
            ["FoodPoisoning"]=new[]{"食物中毒－睡莲花","睡莲花（备选木炭）","lily_flower","lily_flower"},
            ["Fever"]=new[]{"发烧－骨汤","水＋骨头 → 骨汤","","Bone"},
            ["Infected"]=new[]{"伤口感染－蛆虫","蛆虫、灰烬敷料（叶子绷带＋灰烬）","","Maggots","Molineria_leaf","Campfire_ash"},
            ["Worm"]=new[]{"皮下蠕虫－鱼骨","鱼骨或骨针、叶子绷带","","Fish_Bone","Molineria_leaf"},
            ["Leech"]=new[]{"水蛭－无需药品","",""},
            ["Laceration"]=new[]{"撕裂伤－灰烬敷料","叶子绷带＋灰烬 → 灰烬敷料","ash_dressing","Molineria_leaf","Campfire_ash"},
            ["Scratch"]=new[]{"擦伤－叶子绷带","船子草叶 → 叶子绷带","Leaf_Bandage","Molineria_leaf"},
            ["Rash"]=new[]{"皮疹－蜂蜜敷料","叶子绷带＋蜂巢 → 蜂蜜敷料","Honey_Dressing","Molineria_leaf","Honeycomb"},
            ["DirtSickness"]=new[]{"污垢－水源","",""},
            ["Insomnia"]=new[]{"失眠－床铺","",""}
        };
        internal static string[] Missing(string key,HashSet<string> pack){
            var a=Advice[key];
            if((a[2].Length>0&&pack.Contains(a[2]))||(key=="FoodPoisoning"&&pack.Contains("Charcoal")))return Array.Empty<string>();
            return a.Skip(3).Where(id=>!pack.Contains(id)
                &&!(id=="Molineria_leaf"&&pack.Contains("Leaf_Bandage"))
                &&!(id=="Fish_Bone"&&pack.Contains("Bone_Needle"))
                &&!(key=="Infected"&&id!="Maggots"&&pack.Contains("ash_dressing"))).ToArray();
        }
        internal static string Hint(IList<string> labels,float seconds){
            return labels.Count==0?"":labels[(int)(Math.Max(0,seconds)/4f)%labels.Count];
        }
        internal static string Kind(string type,string state)
        {
            if(state=="Closed"||type=="LeechHole"||(type=="WormHole"&&state=="WormInside"))return "";
            if(state=="Infected")return "Infected";
            if(type=="SnakeBite"||type=="Poison")return "VenomBite";
            if(type=="LacerationCat")return "Laceration";
            if(type.StartsWith("SmallWound",StringComparison.Ordinal)||type=="WormHole")return "Scratch";
            return type;
        }
        internal static string Part(string x)=>x=="LHand"?"左臂":x=="RHand"?"右臂":x=="RLeg"?"右腿":x=="LLeg"?"左腿":"";
        internal static string[] Nutrients={"水分","碳水","脂肪","蛋白质"};
        internal static string[] Sources={"安全饮水","香蕉、可可纳果","巴西坚果、椰肉","熟肉或熟鱼"};
        internal static string Code(float x,float z) => string.Format(CultureInfo.InvariantCulture,"GHA1|{0:0.0}|{1:0.0}",x,z);
        internal static bool Decode(string text,out float x,out float z)
        {
            x=z=0;if(string.IsNullOrEmpty(text)||text.Length>64)return false;
            var t=text.Trim().Split('|');
            return t.Length==3&&t[0]=="GHA1"&&float.TryParse(t[1],NumberStyles.Float,CultureInfo.InvariantCulture,out x)&&
               float.TryParse(t[2],NumberStyles.Float,CultureInfo.InvariantCulture,out z)&&Math.Abs(x)<100000&&Math.Abs(z)<100000;
        }
        internal static int Grade(float now,float max)=>max<=0?100:Math.Max(0,Math.Min(100,(int)Math.Round(now/max*100)));
        internal static readonly string[][] Recipes={
          new[]{"Stick","Small_Stick","2","Rope","1"},
          new[]{"Long_Stick","Stick","3","Rope","1"},
          new[]{"Log","Long_Stick","3","Rope","1"}};
    }
}
