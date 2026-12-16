using System;
using System.Linq;
using UnityEngine;
namespace GreenHellAssistant {
    public sealed partial class Plugin {
        void CampPage(){
            if(!player){GUILayout.Label("进入存档后可以查看营地。",Wrap);return;}
            Title("营地    /    15 米内的蓝图、储物箱和货架");
            GUILayout.BeginHorizontal();
            foreach(var k in new[]{Feature.Sort,Feature.Stash,Feature.Bill,Feature.Supply,Feature.Refund}){
                GUI.color=On(k)?Mint:Color.white;
                if(GUILayout.Button((On(k)?"开 ":"关 ")+names[(int)k],GUILayout.Height(30))){
                    Toggle(k);campRefresh=0;
                }
            }
            GUI.color=Color.white;GUILayout.EndHorizontal();
            if(On(Feature.Sort)){
                if(GUILayout.Button("现在整理背包   ·   打开背包时也会自动按大小整理"))SortPack();
            }
            if(On(Feature.Stash)){
                if(GUILayout.Button(stashKey.Value+"   一键同类入箱    每种保留 "+keepStock.Value+" 件（功能页可调）"))Safe("同类入箱",StashItems);
            }
            if(On(Feature.Refund))GUILayout.Label(refundReady?"拆除全返已启用。直接拆除的已建建筑按蓝图材料掉落，连锁倒塌不触发。":"未匹配拆除逻辑，维持原版掉落。",Wrap);
            if(campMessage.Length>0)Title(campMessage);
            if(!(On(Feature.Bill)||On(Feature.Supply)))return;
            if(camp==null){GUILayout.Label("正在读取营地…");return;}
            GUILayout.Label("未完成蓝图 "+camp.builds+"    储物箱 "+camp.chests.Count+"    货架 "+camp.stands.Count+"    ·    取材时会重新清点",Wrap);
            if(camp.required.Counts.Count==0){
                GUILayout.Label("尚未读取到待交材料。只统计已放下的建造蓝图，排除预览和挑战任务。",Wrap);return;
            }
            if(On(Feature.Supply))GUILayout.Label("按材料取到背包，最多取蓝图尚缺的数量。原木等手持物资可导航到货架。",Wrap);
            foreach(var row in camp.required.Counts.OrderBy(r=>r.Key)){
                string id=row.Key;
                int lack=Math.Max(0,camp.required.Lacking(id,camp.have,camp.boxes)-camp.racks[id]);
                int rackUnits=rackTake!=null&&!Rules.Cargo(id)?camp.racks[id]:0;
                int qty=Math.Min(camp.boxes[id]+rackUnits,Math.Max(0,row.Value-camp.have[id]));
                GUILayout.BeginHorizontal();
                string label=Material(id)+"   待交 "+row.Value+"   背包 "+camp.have[id]+"   箱 "+camp.boxes[id]+"   架 "+camp.racks[id];
                if(On(Feature.Bill))label+="   还缺 "+lack;
                GUILayout.Label(label,Wrap);
                if(On(Feature.Supply)&&qty>0&&GUILayout.Button("取 "+qty+" 件",GUILayout.Width(83)))Safe("仓库取材",()=>Fetch(id));
                if(camp.racks[id]>0&&On(Feature.Route)&&GUILayout.Button("去货架",GUILayout.Width(72))){
                    var st=camp.stands.FirstOrDefault(r=>r&&RackId(r)==id);
                    if(st){target=new Dot(st.transform.position,Material(id)+"货架");Close();}
                }
                if(lack>0&&On(Feature.Bill)&&Rules.ById.TryGetValue(id,out var e)&&GUILayout.Button("寻找",GUILayout.Width(58))){
                    selected.Add(e.Id);if(!On(Feature.Find))Toggle(Feature.Find);SetWanted();Close();
                }
                GUILayout.EndHorizontal();
            }
        }
    }
}
