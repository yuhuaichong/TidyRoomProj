// Destination-specific example. Keep outside the generic LargeCash runtime.
using System.Collections.Generic;
using LargeCash;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TidyRoom {
public sealed partial class RoomGame {
    public bool enableLargeCash=true;
    public LargeCashApp Commercial {get;private set;}
    int commercialLevel,commercialReleaseFrame;
    readonly List<RaycastResult> commercialHits=new List<RaycastResult>();
    readonly Dictionary<Transform,Vector3> commercialBaseScales=new Dictionary<Transform,Vector3>();
    void InitializeCommercial(){
        if(!enableLargeCash||Commercial)return;
        Commercial=new GameObject("LargeCash Commercialization").AddComponent<LargeCashApp>();
        Commercial.Initialize("tidyroom:"+saveSlot,"US",state.level,ContinueCommercialWin);
        if(modal&&modal.name=="LevelWinDialog")modal.gameObject.SetActive(false);
        Commercial.MidRewardTitle="Cash Reward";
        Commercial.RestartRequested=()=>{CloseDialog();OpenLevel(state.level);};
        Commercial.PrivacyUrl=RoomNotice.PrivacyUrl;
        Commercial.SupportUrl=SupportMailUrl(SupportIdentityProvider?.Invoke()??ServerSupportIdentity(),Application.version);
        Commercial.SoundState=()=>PlayerPrefs.GetInt("TidyRoom.Sound",1)==1;
        Commercial.VibrationState=()=>PlayerPrefs.GetInt("TidyRoom.Vibration",1)==1;
        Commercial.DisplayUserId=SupportIdentityProvider?.Invoke()??ServerSupportIdentity();
        if(string.IsNullOrEmpty(Commercial.DisplayUserId))Commercial.DisplayUserId=PlayerPrefs.GetString("TidyRoom.Profile.DeviceId",SystemInfo.deviceUniqueIdentifier);
        Commercial.ModalChanged+=open=>{commercialReleaseFrame=Time.frameCount+1;drag=false;ignoreRelease=true;ReleaseButtonPress();};
        Commercial.SettingsChanged+=(sound,vibrate)=>{PlayerPrefs.SetInt("TidyRoom.Sound",sound?1:0);PlayerPrefs.SetInt("TidyRoom.Vibration",vibrate?1:0);PlayerPrefs.Save();};
        commercialLevel=state.level;
        // Cash, game controls, orders and tray share one transparent 294-design-pixel header.
        LayoutCommercialGameplay();
        ApplyPan();
    }
    void LayoutCommercialGameplay(){
        if(!Commercial)return;
        FitCommercialNative(top.Find("RestartButton"),654,98,38,38);
        FitCommercialNative(top.Find("PauseButton"),712,98,38,38);
        FitCommercialNative(hud.Find("Baskets"),375,170,708,106);
        FitCommercialNative(hud.Find("Tray"),375,258,708,68);
    }
    void FitCommercialNative(Transform node,float x,float y,float width,float height){
        if(!node)return;
        if(!commercialBaseScales.TryGetValue(node,out var original)){original=node.localScale;commercialBaseScales.Add(node,original);}
        node.localScale=original;
        if(!CommercialBounds(node,out var bounds))return;
        float pixels=Screen.width/750f;
        var min=roomCamera.WorldToScreenPoint(bounds.min);var max=roomCamera.WorldToScreenPoint(bounds.max);
        float factor=Mathf.Min(width*pixels/Mathf.Max(1,max.x-min.x),height*pixels/Mathf.Max(1,max.y-min.y));
        node.localScale=original*factor;
        if(!CommercialBounds(node,out bounds))return;
        var screenCenter=roomCamera.WorldToScreenPoint(bounds.center);
        var destination=roomCamera.ScreenToWorldPoint(new Vector3(x*pixels,Screen.safeArea.yMax-y*pixels,screenCenter.z));
        node.position+=destination-bounds.center;
    }
    static bool CommercialBounds(Transform node,out Bounds bounds){
        bounds=default;bool any=false;
        foreach(var renderer in node.GetComponentsInChildren<Renderer>()){
            if(!renderer.enabled||!renderer.gameObject.activeInHierarchy||!(renderer is SpriteRenderer||renderer is MeshRenderer))continue;
            if(!any){bounds=renderer.bounds;any=true;}else bounds.Encapsulate(renderer.bounds);
        }
        return any;
    }
    bool CommercialConsumesPointer(Vector2 screen){
        if(!Commercial)return false;
        if(Commercial.BlocksGameplay||Time.frameCount<=commercialReleaseFrame)return true;
        if(!EventSystem.current)return false;
        commercialHits.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=screen},commercialHits);
        return commercialHits.Exists(hit=>hit.gameObject&&hit.gameObject.transform.IsChildOf(Commercial.transform));
    }
    void TickCommercial(){if(!Commercial)return;if(commercialLevel!=state.level){commercialLevel=state.level;Commercial.SetHostLevel(state.level);}}
    void CommercialPickup(BoardPiece piece){
        if(!Commercial)return;
        string eventId="room:"+state.level+":item:"+piece.Index;
        bool remaining=false;foreach(var p in pieces)if(!p.Removed){remaining=true;break;}
        Commercial.AcceptedElimination(eventId,roomCamera.WorldToScreenPoint(piece.View.transform.position),remaining);
    }
    void CommercialWin(){
        if(!Commercial)return;
        modal.gameObject.SetActive(false);
        Commercial.CompleteLevel("room:"+state.level,ContinueCommercialWin);
    }
    void ContinueCommercialWin(){
        // Existing gameplay keeps its coin/life reward and next-room state transitions.
        currentWinReward=WinCoins;
        if(state.lifeReserved){RestoreLives();SetLifeAmount(state.lives+1);state.lifeReserved=false;}
        CloseDialog();CompleteLevelReward(1);
    }
    void ShutdownCommercial(){if(Commercial)Destroy(Commercial.gameObject);}
}
}
