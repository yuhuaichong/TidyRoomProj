using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LargeCash {
// Source: ringsWithMoodView's channel, bind, receipt and final preflight chain.
public sealed class WithdrawalCoordinator : MonoBehaviour {
    LargeCashApp app;WithdrawPanel page;bool busy,executing;Action financialTimeout;float financialDeadline;
    public bool Busy=>busy||executing;
    bool Current=>this&&page&&page.ContextCurrent;
    public void Initialize(LargeCashApp owner,WithdrawPanel view){app=owner;page=view;}
    void SetBusy(bool value){busy=value;if(Current)page.RefreshControls();}
    void Toast(string key)=>Message(GameText.Get(key));
    void Message(string text){if(Current)AppToast.Show(GetComponentInParent<Canvas>().transform,text);}
    static bool Success(JObject response)=>WithdrawGuideFlow.Number(response?["code"])==1;
    static bool ChannelResponse(JObject response){var code=WithdrawGuideFlow.Number(response?["code"]);return response?["data"]!=null&&(!code.HasValue||code==1);}
    public static JObject PickBinding(JToken values,JArray channels,JObject preferred=null){
        if(!(values is JArray bindings))return null;var wanted=preferred==null?null:WithdrawalBinding.FindChannel(preferred,channels);if(preferred!=null&&wanted==null)return null;
        foreach(var binding in bindings.OfType<JObject>()){var channel=WithdrawalBinding.FindChannel(binding,channels);if(channel!=null&&(wanted==null||ReferenceEquals(wanted,channel)))return WithdrawalBinding.MergeChannel(binding,channel);}return null;
    }
    public void Begin(JObject selected){
        if(!Current||Busy||selected==null)return;string id=WithdrawGuideFlow.TierId(selected);SetBusy(true);
        page.Reload(ok=>{if(!Current)return;if(!ok){SetBusy(false);return;}var item=page.FindOption(id);if(item==null){SetBusy(false);return;}if(app.withdrawGuide.Action(item,page.IsOld,page.Balance,false)=="WAIT"){SetBusy(false);Toast("key_withdraw_cond_not_met");return;}
            app.service.Request("WithdrawChannels",null,response=>{if(!Current)return;SetBusy(false);if(!ChannelResponse(response)){Toast("key_common_network_error");return;}var data=response["data"] as JObject??new JObject{{"list",response["data"].DeepClone()}};var channels=WithdrawalBinding.ExtractChannelList(data);if(channels.Count==0){Toast("key_ui_channels_unavailable");return;}var fresh=page.FindOption(id);if(fresh==null||app.withdrawGuide.Action(fresh,page.IsOld,page.Balance,false)=="WAIT"){Toast("key_withdraw_cond_not_met");return;}var binding=PickBinding(app.userData["tx_bind_info"],channels);if(binding!=null)OpenProgress(fresh,binding);else ShowAccount(fresh,data,null);},error=>{if(Current){SetBusy(false);Toast("key_common_network_error");}});
        });
    }
    void ShowAccount(JObject item,JObject channels,JObject initial){
        if(!Current)return;app.Open("ringsCashArrowSetView");var node=app.TopPopup;if(!node||node.name!="ringsCashArrowSetView")return;var form=node.AddComponent<WithdrawalAccountPanel>();
        form.Initialize(app,channels,initial,()=>Current,(input,done)=>{
            if(!Current||Busy){done(false);return;}SetBusy(true);
            app.service.Request("BindTxAccount",WithdrawalBinding.BuildRequest(input),response=>{if(!Current){done(false);return;}SetBusy(false);if(!Success(response)){Message(response?["message"]?.ToString()??GameText.Get("key_cash_check_bind_failed"));done(false);return;}var binding=SyncBinding(response,input);done(true);if(form&&app.ContainsPopup(node)){app.ClosePopup(node);ShowConfirmation(item,channels,binding,input);}},error=>{if(Current){SetBusy(false);Toast("key_common_network_error");}done(false);});
        });
    }
    JObject SyncBinding(JObject response,JObject input){
        var returned=response?["data"]?["tx_bind_info"] as JArray;var bindings=(JArray)(returned??app.userData["tx_bind_info"] as JArray??new JArray()).DeepClone();int index=bindings.ToList().FindIndex(binding=>WithdrawalBinding.FindChannel(binding,new JArray(input.DeepClone()))!=null);var value=index>=0&&returned!=null?WithdrawalBinding.MergeChannel((JObject)bindings[index],input):(JObject)input.DeepClone();value.Remove("_input_data");if(index>=0)bindings[index]=value;else bindings.Add(value);app.ApplyUserData(new JObject{{"tx_bind_info",bindings}});return (JObject)value.DeepClone();
    }
    void ShowConfirmation(JObject item,JObject channels,JObject binding,JObject input){
        if(!Current)return;app.Open("ringsCashArrowCheckView");var node=app.TopPopup;if(!node||node.name!="ringsCashArrowCheckView")return;
        node.AddComponent<WithdrawalConfirmPanel>().Initialize(app,channels,binding,()=>Current,()=>ShowAccount(item,channels,input),()=>{
            if(!Current||Busy)return;SetBusy(true);string id=WithdrawGuideFlow.TierId(item);page.Reload(ok=>{if(!Current)return;SetBusy(false);if(!ok)return;var fresh=page.FindOption(id);if(fresh==null||app.withdrawGuide.Action(fresh,page.IsOld,page.Balance,true)=="WAIT"){Toast("key_withdraw_cond_not_met");return;}var bound=PickBinding(app.userData["tx_bind_info"],WithdrawalBinding.ExtractChannelList(channels),binding);OpenProgress(fresh,bound!=null&&WithdrawalBinding.SameAccount(binding,bound)?bound:binding);});
        });
    }
    public void OpenProgress(JObject selected,JObject binding,bool suppressConfirm=false){
        if(!Current||app.withdrawGuide.Action(selected,page.IsOld,page.Balance,binding!=null)=="WAIT")return;
        var flow=app.withdrawGuide;bool first=flow.IsFirst(selected);string id=WithdrawGuideFlow.TierId(selected);double? money=WithdrawGuideFlow.Number(selected["money"]);var model=flow.GateModel(selected,page.IsOld,page.Balance);string token=model["token"].Value<string>();model["confirm"]=model["confirm"].Value<bool>()&&binding!=null&&!suppressConfirm;
        bool IsCurrent(){if(!Current||!ReferenceEquals(flow,app.withdrawGuide)||(first?flow.Token!=token:flow.IsFirst(selected)))return false;var fresh=first?flow.State["snapshot"] as JObject:page.FindOption(id);return WithdrawGuideFlow.ServerStatus(fresh)==model["revealStatus"].Value<int>()&&WithdrawGuideFlow.Number(fresh?["money"])==money&&WithdrawGuideFlow.GateMet(fresh,0,page.IsOld,page.Balance);}
        if(!IsCurrent())return;app.Open("ringsWithdrawGateGuide");var node=app.TopPopup;if(!node||node.name!="ringsWithdrawGateGuide")return;
        node.AddComponent<WithdrawalReceiptPanel>().Initialize(app,model,IsCurrent,stage=>{bool accepted=!first||flow.MarkRevealed(stage,token);if(Current)page.RefreshControls();return accepted;},name=>{if(first)flow.MarkGateSeen(name,token);},()=>{
            if(!Current)return;var banner=first?flow.BannerAfterReveal(flow.State["snapshot"] as JObject,page.IsOld,page.Balance):null;app.ClosePopup(page.gameObject);if(banner!=null)app.intro.ShowHomeBanner(banner);
        },done=>{if(model["confirm"].Value<bool>()&&IsCurrent())Execute(selected,binding,node,token,first,done);else done(false);});
    }
    void Execute(JObject selected,JObject binding,GameObject receipt,string token,bool first,Action<bool> completed){
        var flow=app.withdrawGuide;string id=WithdrawGuideFlow.TierId(selected);bool ended=false;
        bool Scope()=>Current&&ReferenceEquals(flow,app.withdrawGuide)&&first==flow.IsFirst(selected)&&(!first||flow.Token==token);
        void Finish(bool ok){if(ended)return;ended=true;financialTimeout=null;executing=false;if(Current)page.RefreshControls();completed(ok);}
        void Reject(){if(!ended){Toast("key_withdraw_cond_not_met");Finish(false);}}
        if(executing||binding==null||id==""||!Scope()){completed(false);return;}executing=true;page.RefreshControls();
        page.Reload(ok=>{if(ended)return;if(!ok||!Scope()){Reject();return;}var fresh=page.FindOption(id);int revision=page.Revision;
            if(fresh==null||WithdrawGuideFlow.Number(fresh["money"])!=WithdrawGuideFlow.Number(selected["money"])||WithdrawGuideFlow.ServerStatus(fresh)!=4||!WithdrawGuideFlow.GateMet(fresh,0,page.IsOld,page.Balance)||!(app.userData["tx_bind_info"] is JArray)){Reject();return;}
            var accounts=app.userData["tx_bind_info"].DeepClone();
            app.service.Request("WithdrawChannels",null,response=>{if(ended)return;if(!Scope()||page.Revision!=revision||!ChannelResponse(response)||!WithdrawGuideFlow.GateMet(fresh,0,page.IsOld,page.Balance)){Reject();return;}var bound=PickBinding(accounts,WithdrawalBinding.ExtractChannelList(response["data"]),binding);if(bound==null||!WithdrawalBinding.SameAccount(binding,bound)){Reject();return;}var tier=fresh["tx_id"]??fresh["id"];if(tier==null||tier.Type==JTokenType.Null||tier.ToString()==""){Reject();return;}
                financialDeadline=Time.unscaledTime+20;financialTimeout=()=>{Toast("key_common_network_error");Finish(false);};
                app.service.Request("WithdrawCash",new JObject{{"tx_id",tier.DeepClone()},{"channel",bound["channel"]?.DeepClone()??new JValue("")},{"sub_channel",bound["sub_channel"]?.DeepClone()??new JValue("")}},result=>{
                    if(ended)return;if(!Scope()){Finish(false);return;}if(Success(result)){if(first){flow.Sync(fresh,page.IsOld,page.Balance);flow.CompleteTier(token);}if(result["data"] is JObject user)app.ApplyUserData(user);Toast("key_cash_check_withdraw_success");if(receipt)app.ClosePopup(receipt);Finish(true);page.Load();}else{Message(result?["message"]?.ToString()??GameText.Get("key_cash_check_withdraw_failed"));Finish(false);page.Load();}
                },error=>{if(ended)return;if(Current)Toast("key_common_network_error");Finish(false);if(Current)page.Load();});
            },error=>Reject());
        });
    }
    void Update(){if(financialTimeout!=null&&Time.unscaledTime>=financialDeadline){var action=financialTimeout;financialTimeout=null;action();}}
}
}
