namespace GreenHellAssistant
{
    public sealed partial class Plugin
    {
        internal enum Feature {Master,Health,Find,Weight,Fresh,Build,Craft,Color,Position,Route,Haul,Keep,Fell,Team,Share,Death,Diet,MapItems,History,Sort,Stash,Bill,Supply,Refund,Keys,Status,Mini,Risk,Animal,Sites,Story,Materials,Drop,Vines,GuideLoot,Blueprints,Durability,Visibility}
        internal static readonly string[] names={"总开关","异常状态与处理","寻物与视野高亮","背包负重","食物永久新鲜","放宽建筑摆放","增加基础合成","色彩与光照","地图显示自己","标点与导航","搬运增强","死亡保留背包","一刀伐木","队友常显与距离","共享标点码","死亡地点记录","营养与食物推荐","地图物资图层","历史发现点","背包自动整理","一键同类入箱","蓝图缺料清单","附近仓库取材","拆除全返","侧边快捷键","异常简报","常驻小地图","危险动物","普通动物","特殊地点","剧情与传说","背包材料扩容","快捷丢包","采绳增强","关键物资点","蓝图解锁点","装备不耗耐久","可见度增强"};
        internal static readonly string[] Sections={"背包与搬运","生存与采集","建造与仓储","地图与探索","小地图","画面与提示"};
        // Total power lives in the header. The first two entries have dedicated multiplier controls.
        internal static readonly Feature[][] Choices={
            new[]{Feature.Haul,Feature.Materials,Feature.Weight,Feature.Sort,Feature.Drop},
            new[]{Feature.Health,Feature.Diet,Feature.Fresh,Feature.Keep,Feature.Fell,Feature.Vines,Feature.Durability},
            new[]{Feature.Build,Feature.Craft,Feature.Bill,Feature.Supply,Feature.Refund,Feature.Stash},
            new[]{Feature.Position,Feature.Route,Feature.Team,Feature.Share,Feature.Death,Feature.History,
                  Feature.MapItems,Feature.Find,Feature.Risk,Feature.Animal,Feature.Sites,Feature.Story,Feature.GuideLoot,Feature.Blueprints},
            new[]{Feature.Mini},
            new[]{Feature.Keys,Feature.Status,Feature.Visibility,Feature.Color}
        };
    }
}
