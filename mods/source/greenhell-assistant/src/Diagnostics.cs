using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace GreenHellAssistant {
    public sealed partial class Plugin {
        readonly SessionRecord session=new SessionRecord();
        readonly List<string> contracts=new List<string>();
        ConfigEntry<bool> saveSummary;
        float nextReport;
        bool reportWarning;
        string ReportText(){
            var runtime="玩家 "+(player?"已读取":"未读取")+" · 相机 "+(cam?"可用":"未读取")+
                "\n小地图 "+(On(Feature.Mini)?miniSize.Value+" px，当前上限 "+MiniLimit()+" px":"关")+"\n"+HarvestSummary()+"\n"+LoadReport()+"\n"+BackupReport()+"\n"+ExtrasSummary()+"\n"+WearStatus()+"\n"+VisibilityStatus();
            return session.Format("0.4.1",Application.version,Application.unityVersion,
                System.Linq.Enumerable.Concat(checks,contracts),runtime);
        }
        void InspectContracts(){
            foreach(string spec in new[]{
                "Item.m_IsTree","Item.m_DestroyableObject","ItemInfo.m_Health","DamageInfo.m_Damage",
                "DestroyableObject.m_CutData","HeavyObject.m_Attached","HeavyObject.m_DummiesToAttach",
                "HeavyObject.m_NumObjectsToAttach","InventoryBackpack.m_RightSlots","InventoryBackpack.m_TopSlots",
                "Item.m_InventorySlot","ItemSlotStack.m_StackDummies","ItemSlotStack.m_Items",
                "ItemSlot.m_ItemIDList","ItemSlot.m_BackpackSlot","Item.m_CurrentSlot","Item.m_InPlayersHand"
            }){
                var pair=spec.Split('.');
                contracts.Add(spec+" · "+Game.Describe(pair[0],pair[1]));
            }
        }
        void SaveDiagnostic(bool manual=false){
            if(!manual&&(saveSummary==null||!saveSummary.Value||!On(Feature.Master)))return;
            try{
                if(manual)Safe("刷新容量记录",ObserveBeforeSave);
                session.Write(dir,ReportText());
                if(manual)Flash("已保存到 GreenHellAssistant/Diagnostics");
            }catch(Exception e){
                if(!reportWarning)Logger.LogWarning("保存诊断摘要 "+e.GetType().Name);
                reportWarning=true;
                if(manual)Flash("写入失败，请改用复制接口摘要");
            }
        }
        void RecordControls(){
            GUILayout.BeginHorizontal();
            if(GUILayout.Button((saveSummary.Value?"[开] ":"[关] ")+"本地自动摘要")){
                saveSummary.Value=!saveSummary.Value;
                if(saveSummary.Value)SaveDiagnostic();
            }
            if(GUILayout.Button("保存本次摘要"))SaveDiagnostic(true);
            if(GUILayout.Button("复制接口摘要")){
                Safe("刷新容量记录",ObserveBeforeSave);
                GUIUtility.systemCopyBuffer=ReportText();
                Flash("已复制接口摘要");
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("每次启动一个文件，保存在 BepInEx/config/GreenHellAssistant/Diagnostics，仅本机可见。",Wrap);
        }
    }
}
