// Destination-specific example. Keep outside the generic LargeCash runtime.
using System.Collections.Generic;
using LxHdCode;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LxHdCode {
public sealed partial class ChamberSession {
    public bool enableLargeCash=true;
    public GrandPayoutApplication Commerce {get;private set;}
    int commerceStage,commerceFreeCycle;
    readonly List<RaycastResult> commerceHits=new List<RaycastResult>();
    void PrepareCommerce(){
        if(Commerce)return;
        Commerce=levelView.GetComponentInChildren<GrandPayoutApplication>(true);
        if(!Commerce)throw new System.InvalidOperationException("LevelScenePrefab requires its authored LargeCashRoot instance");
        if(!enableLargeCash){Commerce.gameObject.SetActive(false);Commerce=null;return;}
        Commerce.gameObject.SetActive(true);
        Commerce.Prepare("tidyroom:"+saveSlot,"US",statusEntry.level,ResumeCommerceVictory);
        if(popupEntryEntry&&popupEntryEntry.name=="LevelWinDialog")popupEntryEntry.gameObject.SetActive(false);
        Commerce.MidRewardTitle="Cash Reward";
        Commerce.RestartRequested=()=>{DismissPopup();EnterStage(statusEntry.level);};
        Commerce.PrivacyUrl=ChamberAnnouncement.ConfidentialityAddress;
        Commerce.SupportUrl=AssistanceLetterAddress(AssistanceSignatureSupplier?.Invoke()??BackendAssistanceSignature(),Application.version);
        Commerce.SoundState=()=>PlayerPrefs.GetInt("TidyRoom.Sound",1)==1;
        Commerce.VibrationState=()=>PlayerPrefs.GetInt("TidyRoom.Vibration",1)==1;
        Commerce.DisplayUserId=AssistanceSignatureSupplier?.Invoke()??BackendAssistanceSignature();
        if(string.IsNullOrEmpty(Commerce.DisplayUserId))Commerce.DisplayUserId=PlayerPrefs.GetString("TidyRoom.Profile.DeviceId",SystemInfo.deviceUniqueIdentifier);
        Commerce.PopupModified+=enter=>{commerceFreeCycle=Time.frameCount+1;swipeEntry=false;ignoreFree=true;FreeControlPush();};
        Commerce.PreferencesModified+=(audioEntry,vibrateEntry)=>{PlayerPrefs.SetInt("TidyRoom.Sound",audioEntry?1:0);PlayerPrefs.SetInt("TidyRoom.Vibration",vibrateEntry?1:0);PlayerPrefs.Save();};
        commerceStage=statusEntry.level;
    }
    bool CommerceConsumesCursor(Vector2 displayEntryEntryEntryEntry){
        if(!Commerce)return false;
        if(Commerce.BlocksGameplayEntry||Time.frameCount<=commerceFreeCycle)return true;
        if(!EventSystem.current)return false;
        commerceHits.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=displayEntryEntryEntryEntry},commerceHits);
        return commerceHits.Exists(hitEntry=>hitEntry.gameObject&&hitEntry.gameObject.transform.IsChildOf(Commerce.transform));
    }
    void PulseCommerce(){if(!Commerce)return;if(commerceStage!=statusEntry.level){commerceStage=statusEntry.level;Commerce.AssignHostStage(statusEntry.level);}}
    void CommerceGather(PlayfieldTile tile){
        if(!Commerce)return;
        string eventIdEntry="room:"+statusEntry.level+":item:"+tile.OffsetEntry;
        bool leftEntry=false;foreach(var pEntry in tiles)if(!pEntry.Removed){leftEntry=true;break;}
        Commerce.ApprovedElimination(eventIdEntry,roomCamera.WorldToScreenPoint(tile.PanelEntry.transform.position),leftEntry);
    }
    void CommerceVictory(){
        if(!Commerce)return;
        popupEntryEntry.gameObject.SetActive(false);
        Commerce.FinishStage("room:"+statusEntry.level,ResumeCommerceVictory);
    }
    void ResumeCommerceVictory(){
        // Existing gameplay keeps its coin/life reward and next-room state transitions.
        presentVictoryPrize=VictoryTokens;
        if(statusEntry.lifeReserved){RestoreHearts();AssignHeartQuantity(statusEntry.lives+1);statusEntry.lifeReserved=false;}
        DismissPopup();FinishStagePrize(1);
    }
    void TerminateCommerce(){if(Commerce)Destroy(Commerce.gameObject);}
}
}
