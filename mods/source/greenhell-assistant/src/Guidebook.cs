using System;
using System.Collections.Generic;
using System.Linq;
namespace GreenHellAssistant {
    // Grid references, not observed spawns. Each location is a single map marker even if several layers match.
    [Flags] internal enum GuideMode { Survival=1, Story=2, Amazonia=4, Main=Survival|Story }
    [Flags] internal enum GuideLayer { None=0, Site=1, Loot=2, Plan=4, Event=8 }
    internal sealed class GuidePlace {
        internal readonly int W,S;
        internal readonly GuideMode Modes;
        internal readonly string Name,Loot,Plan,Event;
        internal readonly bool Site;
        internal GuidePlace(string name,int w,int s,GuideMode modes,string loot="",string plan="",string story="",bool site=true){
            Name=name;W=w;S=s;Modes=modes;Loot=loot;Plan=plan;Event=story;Site=site;
        }
        internal string Position=>W+"W "+S+"S";
        internal GuideLayer Visible(GuideMode mode,GuideLayer selected){
            if((Modes&mode)==0)return GuideLayer.None;
            var mask=Site?GuideLayer.Site:GuideLayer.None;
            if(Loot.Length!=0)mask|=GuideLayer.Loot;
            if(Plan.Length!=0)mask|=GuideLayer.Plan;
            if(Event.Length!=0)mask|=GuideLayer.Event;
            return mask&selected;
        }
        internal string Details(GuideLayer visible){
            var parts=new List<string>(3);
            if((visible&GuideLayer.Loot)!=0&&Loot.Length>0)parts.Add("物资 · "+Loot);
            if((visible&GuideLayer.Plan)!=0&&Plan.Length>0)parts.Add("蓝图 · "+Plan);
            if((visible&GuideLayer.Event)!=0&&Event.Length>0)parts.Add("事件 · "+Event);
            return string.Join("   /   ",parts);
        }
        internal Icon Symbol(GuideLayer visible){
            if((visible&GuideLayer.Event)!=0)return Icon.Event;
            if((visible&GuideLayer.Plan)!=0)return Icon.Blueprint;
            return (visible&GuideLayer.Loot)!=0?Icon.Cache:Icon.Site;
        }
        internal bool Matches(GuideMode mode,GuideLayer selected,string query){
            var shown=Visible(mode,selected);
            if(shown==0)return false;
            return string.IsNullOrWhiteSpace(query)||(Name+" "+Position+" "+Details(shown)).IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0;
        }
    }
    internal static class Guidebook {
        internal static readonly string[] Modes={"生存","剧情","亚马逊之魂"};
        internal static GuideMode Mode(int index)=>index==1?GuideMode.Story:index==2?GuideMode.Amazonia:GuideMode.Survival;
        const GuideMode S=GuideMode.Survival,T=GuideMode.Story,A=GuideMode.Amazonia,B=GuideMode.Main;
        // Separate rows for the same cell when the loot or event differs by campaign. Sources in GUIDE.md.
        internal static readonly GuidePlace[] All={
            new GuidePlace("废弃村庄",46,26,S,plan:"风干架、笼子陷阱"),
            new GuidePlace("废弃村庄",46,26,T,"地图、残页","风干架、笼子陷阱","第一次仪式，检查火堆附近"),
            new GuidePlace("渔码头",51,19,B,"食物、四叉矛线索","水源过滤器、大小捕鱼陷阱、石环、营火"),
            new GuidePlace("制毒厂",50,27,S,"地图、铁锅、勺子","水源收集器、烤架、杀手陷阱，另查西侧田地"),
            new GuidePlace("制毒厂",50,27,T,"铁锅、勺子","水源收集器、烤架、杀手陷阱，另查西侧田地"),
            new GuidePlace("翻覆吉普车",44,17,S,"抓钩（钩爪）、金属水壶"),
            new GuidePlace("翻覆吉普车",44,17,T,"燃料、金属水壶",story:"带燃料去矿区升降机"),
            new GuidePlace("西部部落",47,18,B,plan:"武器架、部落生火器，向北也查 17S"),
            new GuidePlace("竹林营地",52,17,B,"竹材","竹制熏肉架、营火"),
            new GuidePlace("蝎子洞",52,16,B,plan:"中型竹庇护所，另查相邻 53W"),
            new GuidePlace("东部部落",37,19,B,plan:"熏肉架"),
            new GuidePlace("坠机洞穴",40,24,B,plan:"原木床（木床），向北也查 23S"),
            new GuidePlace("升降机洞穴",40,19,S,plan:"沿矿区入口一带找诱捕陷阱，另查 17S"),
            new GuidePlace("升降机洞穴",40,19,T,plan:"沿矿区入口一带找诱捕陷阱，另查 17S",story:"寻找发电机和升降机"),
            new GuidePlace("金矿",40,14,T,"抓钩（钩爪），另查南边矿区",story:"矿区探索"),
            new GuidePlace("金矿工棚",40,15,T,"金袋"),
            new GuidePlace("拉姆达 2",41,26,T,story:"第二次仪式",site:false),
            new GuidePlace("竹桥",37,20,B),
            new GuidePlace("蛇岛（湖心岛）",35,25,S,plan:"鱼竿陷阱、捕虾笼，沿岸查看至 26S"),
            new GuidePlace("蛇岛（湖心岛）",35,25,T,plan:"鱼竿陷阱、捕虾笼，沿岸查看至 26S",story:"检查营地线索"),
            new GuidePlace("机场",29,22,S,"地图、攀岩设备（攀爬装备），另查仓库"),
            new GuidePlace("机场",29,22,T,"地图、攀岩设备（攀爬装备），另查仓库",story:"无线电和机场线索"),
            new GuidePlace("机场仓库附近",28,23,T,"钥匙"),
            new GuidePlace("天然井",27,24,B,"潜水装备（潜水器），沿入口查至 25S"),
            new GuidePlace("仪式洞穴",25,31,B,"抓钩枪（钩爪枪），检查洞穴和相邻落差"),
            new GuidePlace("欧米茄营地",25,33,T,story:"实验室与解药线索",site:false),
            new GuidePlace("欧米茄帐篷区",26,34,B,"地图，另查相邻 25W 33S"),
            new GuidePlace("大村庄",31,35,S,"地图"),
            new GuidePlace("大村庄",31,36,T,story:"后期仪式区域",site:false),
            new GuidePlace("蒸汽船",36,42,S,"旧地图，检查船舱与上层"),
            new GuidePlace("蒸汽船",36,42,A,"旧地图、金色神器"),
            new GuidePlace("制毒厂",50,27,A,"地图"),
            new GuidePlace("机场",29,23,A,"地图线索"),
            new GuidePlace("东南营区",28,34,A,"地图线索"),
            new GuidePlace("穆阿吉村火堆",41,35,A,plan:"在烤火处附近找风干架"),
            new GuidePlace("穆阿吉村岩石",40,35,A,plan:"大石后找笼子陷阱"),
            new GuidePlace("瓦拉哈营地",48,33,A,plan:"武器架，向南也查 34S"),
            new GuidePlace("西部营区",47,17,A,plan:"武器架备用点"),
            new GuidePlace("洞内营地",47,37,A,plan:"熏肉架、竹制庇护所，进入大洞群寻找"),
            new GuidePlace("南岸河道",38,37,A,plan:"诱捕陷阱，沿村庄对岸查找"),
            new GuidePlace("东南营地附近",36,32,A,plan:"杀手陷阱，检查洞口"),
            new GuidePlace("穆阿吉水域",40,39,A,story:"诅咒之水 · 任务区域",site:false),
            new GuidePlace("林间石刻",49,31,A,story:"诅咒之水 · 传说石",site:false),
            new GuidePlace("峡谷石刻",44,34,A,story:"工匠 · 传说石",site:false),
            new GuidePlace("洞区石刻",46,35,A,story:"白色恶魔 · 传说石",site:false),
            new GuidePlace("河港附近",53,22,A,story:"血泪 · 传说石，留意失踪儿童线索",site:false),
            new GuidePlace("东部石刻",27,29,A,story:"幸运之鱼 · 传说石",site:false),
            new GuidePlace("林中囚笼",49,24,A,story:"营救线索，检查附近营地",site:false)
        };
        internal static IEnumerable<GuidePlace> Find(GuideMode mode,GuideLayer selected,string query)=>
            All.Where(p=>p.Matches(mode,selected,query));
    }
}
