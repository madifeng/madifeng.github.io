using System;
using System.Collections.Generic;
using System.Linq;
namespace GreenHellAssistant {
    internal enum Icon {Supply, Friend, Risk, Animal, Death, Home, Water, Site, Event, Stash, Pin, Goal, Cache, Blueprint}
    internal static class Markers {
        internal static readonly string[] Labels={"所选物资","队友","危险动物","普通动物","上次死亡","营地","水源","特殊地点","剧情或事件","物资点","普通标记","导航目标","关键物资","蓝图解锁点"};
        internal static readonly int[] Colors={0xcafa83,0x66dbff,0xff504e,0xffb15e,0xfff5ef,0xfff4cb,0x38ebd9,0xcfa4ff,0xff91d9,0xcafa83,0xe6ede7,0xffd45b,0x4ee6cf,0x72afff};
        internal static readonly int[] Sizes={5,11,8,8,11,13,11,12,13,9,8,9,13,14};
        internal static Icon ForPin(string label){
            if(label.StartsWith("营地"))return Icon.Home;
            if(label.StartsWith("水源"))return Icon.Water;
            if(label.StartsWith("物资"))return Icon.Stash;
            if(label.StartsWith("事件"))return Icon.Event;
            if(label.StartsWith("地标")||label.StartsWith("洞穴"))return Icon.Site;
            return Icon.Pin;
        }
        // Normalised icon coordinates: y points down. The same masks drive the in-game and preview symbols.
        internal static bool Ink(Icon k,double x,double y){
            double u=Math.Abs(x),v=Math.Abs(y),r=x*x+y*y;
            if(u>1||v>1)return false;
            switch(k){
                case Icon.Friend: return u+v<=1;
                case Icon.Risk: return r<=1;
                case Icon.Animal: return r<=1&&r>=.24;
                case Icon.Death: return Math.Abs(u-v)<.34&&u+v<1.58;
                case Icon.Home: return (y<=0&&u<=1+y)||(y>0&&y<.83&&u<.72&&(u>.21||y<.22));
                case Icon.Water: return y<.23?u<(y+1)*.63:r-.46*y+.0529<.59;
                case Icon.Site: return (x>=-.74&&x<-.43&&y<.95)||(y>=-.87&&y<=.23&&x>=-.6&&x<.92-.55*(.55-Math.Abs(y+.32)));
                case Icon.Event: {
                    double sector=Math.PI/5,angle=Math.Atan2(x,-y);
                    double theta=Math.Abs(angle-2*sector*Math.Round(angle/(2*sector)));
                    double inner=.48;
                    return Math.Sqrt(r)*(Math.Sin(theta)+inner*Math.Sin(sector-theta))<=inner*Math.Sin(sector);
                }
                case Icon.Cache:return v<.76&&(u>.69||v>.49||Math.Abs(y+.14)<.11||u<.17&&v<.31);
                case Icon.Blueprint:return u<.79&&x-y<1.22&&(u>.55||v>.78||u<.4&&(Math.Abs(y+.16)<.1||Math.Abs(y-.32)<.1)||x>.06&&y<-.34&&(x<.26||y>-.52));
                case Icon.Stash:return Math.Max(u,v)>.51;
                case Icon.Pin:return u+v<=1&&u+v>=.45;
                default:return true;
            }
        }
        internal sealed class Group {
            public readonly string Key,Label; public readonly bool Risk;
            public readonly string[] Names;
            internal Group(string key,string label,bool risk,string ids){
                Key=key;Label=label;Risk=risk;Names=ids.Split('|');
            }
        }
        internal static readonly Group[] Groups={
            new Group("snake","蛇类",true,"SouthAmericanRattlesnake|BoaConstrictor|GreenAnaconda"),
            new Group("anteater","大食蚁兽",true,"GiantAnteater"),
            new Group("cats","大型猫科",true,"Jaguar|Puma|BlackPanther|Quest_BlackPanther|Jaguar_Arena|Puma_Arena_Farmer|Jaguar_Arena_Farmer"),
            new Group("caiman","凯门鳄",true,"BlackCaiman|AlbinoCaiman"),
            new Group("bugs","蜘蛛、蝎子与蜈蚣",true,"BrasilianWanderingSpider|BrazilianWanderingSpider|GoliathBirdEater|Scorpion|Centipede"),
            new Group("aquatic","水中风险",true,"Stingray|Piranha|VampireFish"),
            new Group("frog","箭毒蛙",true,"PoisonDartFrog"),
            new Group("forest","水豚、貘与西猯",false,"Capybara|Tapir|Tapir_baby|Peccary"),
            new Group("small","犰狳、龟与其他小动物",false,"Agouti|Armadillo|ArmadilloThreeBanded|GreenIguana|Mouse|MudTurtle|RedFootedTortoise|CaimanLizard|GoldenLionTamarin|Atelinae|CaneToad"),
            new Group("fish","鱼虾和螃蟹",false,"AngelFish|DiscusFish|PeacockBass|Arowana|Prawn|Crab")
        };
        static readonly Dictionary<string,Group> Species=Groups.SelectMany(g=>g.Names.Select(n=>new{n,g})).ToDictionary(e=>e.n,e=>e.g,StringComparer.OrdinalIgnoreCase);
        internal static bool Identify(string id,bool alive,out Group kind){
            kind=null;
            return alive&&!string.IsNullOrEmpty(id)&&Species.TryGetValue(id,out kind);
        }
        internal static string AnimalName(string id, Group g){
            switch(id){
                case "SouthAmericanRattlesnake":return "响尾蛇";
                case "BoaConstrictor":return "红尾蚺";
                case "GreenAnaconda":return "绿水蚺";
                case "Jaguar":return "美洲豹";
                case "Puma":return "美洲狮";
                case "BlackPanther":return "黑豹";
                case "Scorpion":return "蝎子";
                case "Centipede":return "蜈蚣";
                case "Stingray":return "黄貂鱼";
                case "Piranha":return "食人鱼";
                case "Capybara":return "水豚";
                case "Tapir":case "Tapir_baby":return "貘";
                case "Peccary":return "西猯";
                case "GoliathBirdEater":case "BrasilianWanderingSpider":case "BrazilianWanderingSpider":return "蜘蛛";
                default:return g.Label;
            }
        }
    }
}
