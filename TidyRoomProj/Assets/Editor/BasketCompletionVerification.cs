using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TidyRoom;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class PickupEffectsVerification
{
    static bool BasketFlowCheck=>SessionState.GetBool(Session+".BasketFlow",false);
    static RoomBasketComplete basketMotion;
    static int basketTarget,waitingTarget,secondWaitingTarget,leftoverTarget;
    static Vector3 secondWaitingOrigin,leftoverOrigin;
    static string fullBasketSave;
    static bool sawTerminalSequence;
    [MenuItem("Tidy Room/Verify Basket Completion")]
    static void RunBasketFlow()
    {
        SessionState.SetInt(Session+".BasketSoundPreference",PlayerPrefs.GetInt("TidyRoom.Sound",1));
        PlayerPrefs.SetInt("TidyRoom.Sound",1);SessionState.SetBool(Session+".BasketFlow",true);Run();
    }
    static bool HasFlights=>( (System.Collections.IList)typeof(RoomGame).GetField("flights",PrivateInstance).GetValue(game)).Count>0;
    static void TickBasketFlow()
    {
        switch(step)
        {
            case 0:
                var level=RoomCatalog.Level(1);
                basketTarget=Array.FindLastIndex(level.Items,item=>int.Parse(item.Id.Split('-')[0])==level.Orders[0].Type);
                waitingTarget=Array.FindIndex(level.Items,item=>int.Parse(item.Id.Split('-')[0])==level.Orders[2].Type);
                secondWaitingTarget=Array.FindLastIndex(level.Items,item=>int.Parse(item.Id.Split('-')[0])==level.Orders[2].Type);
                leftoverTarget=Array.FindIndex(level.Items,item=>int.Parse(item.Id.Split('-')[0])==level.Orders[3].Type);
                var seed=new RoomProgress{level=1,seconds=180,started=true,pinchLearned=true};
                seed.removed=Enumerable.Range(0,level.Items.Length).Where(i=>int.Parse(level.Items[i].Id.Split('-')[0])==level.Orders[0].Type && i!=basketTarget).ToList();
                seed.removed.AddRange(new[]{waitingTarget,leftoverTarget,secondWaitingTarget});seed.tray.AddRange(new[]{waitingTarget,leftoverTarget,secondWaitingTarget});seed.basketCounts[0]=level.Orders[0].Count-1;
                game.OpenLevel(1,seed);game.ApplyLayout(540,960,new Rect(0,0,540,960));
                basketMotion=game.levelView.Find("UI/Top/RoomHud/Baskets/Basket0").GetComponent<RoomBasketComplete>();
                var allMotions=game.levelView.GetComponentsInChildren<RoomBasketComplete>(true);
                Require(allMotions.Length==3 && allMotions.All(view=>view.Root && view.CountRoot && view.Box && view.Lid && view.StampHalf && view.StampCheck &&
                    view.Star && view.AdditiveMaterial && !ShaderUtil.ShaderHasError(view.AdditiveMaterial.shader)),
                    "All three original basket identities bind the shared completion implementation with original lid, stamp/check/star sprites and supported additive material.");
                secondWaitingOrigin=game.levelView.Find("UI/Top/RoomHud/Tray/Slot2/Root/Icon").position;
                leftoverOrigin=game.levelView.Find("UI/Top/RoomHud/Tray/Slot1/Root/Icon").position;
                Capture("unity-basket-before-completion");PlayedSounds.Clear();
                game.Tap(game.PiecePosition(basketTarget));
                Require(game.Progress.basketOrders[0]==0 && game.Progress.nextOrder==2 && game.Progress.basketCounts[0]==level.Orders[0].Count &&
                    game.Dialog=="" && HasFlights && !basketMotion.Busy,
                    "A real last-item tap reserves its original basket without taking the next order or completing the room before landing.");
                fullBasketSave=JsonUtility.ToJson(game.Progress);
                step++;break;
            case 1:
                if(!basketMotion.Busy)return;
                Require(game.Progress.basketOrders[0]==0 && game.Progress.nextOrder==2 && basketMotion.Lid.gameObject.activeSelf,
                    "Only the actual final landing starts the native completion; the full old order and its lid remain visible.");
                step++;break;
            case 2:
                if(basketMotion.Elapsed<.32f)return;
                var stamp=basketMotion.transform.Find("BasketCompletionEffects/Stamp");
                Require(stamp && stamp.childCount==3 && stamp.GetComponentsInChildren<SpriteRenderer>().Count(view=>view.sprite==basketMotion.StampHalf)==2 &&
                    stamp.GetComponentsInChildren<SpriteRenderer>().Count(view=>view.flipX)==1 && game.Progress.nextOrder==2,
                    "The real native stamp uses two mirrored original halves and its check, while the completed old order is still held.");
                Require(PlayedSounds.ContainsKey(AudioClipType.BasketComplete),"Lid impact invokes the native BasketComplete sound at its first phase boundary.");
                Capture("unity-native-basket-stamp");step++;break;
            case 3:
                if(basketMotion.Elapsed<.75f)return;
                Require(game.Progress.nextOrder==2 && basketMotion.Box.color.a>0 && basketMotion.Box.color.a<1 && basketMotion.Root.localScale.x>1,
                    "The old basket fades and expands during the native final 0.24-second phase, without early replacement.");
                Require(PlayedSounds.ContainsKey(AudioClipType.BasketLeave) && basketMotion.transform.GetComponentsInChildren<SortingGroup>().Any(group=>group.sortingOrder==214) &&
                    basketMotion.transform.GetComponentsInChildren<SortingGroup>().Any(group=>group.sortingOrder==215),
                    "Stamp impact binds the original UI hit/burst at 214/215 and the leave boundary emits its distinct sound.");
                Capture("unity-native-basket-fade");step++;break;
            case 4:
                if(game.Progress.nextOrder==2)return;
                Require(game.Progress.nextOrder==3 && game.Progress.basketOrders[0]==2 && basketMotion.Busy && game.Progress.tray.Contains(waitingTarget) &&
                    game.Progress.basketCounts[0]==0 && PlayedSounds.ContainsKey(AudioClipType.BasketAppear),
                    "Completion takes the next order once, starts its native 0.35-second entry and leaves matching tray items untouched until entry ends.");
                step++;break;
            case 5:
                if(basketMotion.Busy)return;
                Require(!game.Progress.tray.Contains(waitingTarget) && !game.Progress.tray.Contains(secondWaitingTarget) && game.Progress.basketCounts[0]==2 && HasFlights && basketMotion.Root.localScale==Vector3.one,
                    "Only the completed new-order entry pulls both matching landed tray items into real basket flights; it does not credit instant invisible deposits.");
                var secondFly=UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Single(view=>view.name=="FlyingItem" && view.sprite==game.Pieces[secondWaitingTarget].View.sprite);
                Require(Vector3.Distance(secondFly.transform.position,secondWaitingOrigin)<.01f &&
                    Vector3.Distance(game.levelView.Find("UI/Top/RoomHud/Tray/Slot0/Root/Icon").position,leftoverOrigin)<.01f &&
                    PlayedSounds.ContainsKey(AudioClipType.ItemsFlyOut),
                    "The second pull retains its original pre-removal slot pose during the native 0.08-second stagger; the unmatched icon waits at its original position for delayed compaction.");
                Capture("unity-native-tray-to-basket");step++;break;
            case 6:
                if(HasFlights)return;
                Require(game.Progress.basketOrders[0]==2 && game.Progress.basketCounts[0]==2 && game.Progress.coins==1000 && errors.Count==0 &&
                    game.Progress.tray.SequenceEqual(new[]{leftoverTarget}) &&
                    game.levelView.Find("UI/Top/RoomHud/Tray/Slot0/Root/Icon").localPosition.sqrMagnitude<.001f,
                    "Both queued flights land once and the unmatched icon completes its delayed 0.2-second OutQuad compaction, with unchanged currency and zero runtime errors.");
                var pending=JsonUtility.FromJson<RoomProgress>(fullBasketSave);
                Require((bool)typeof(RoomGame).GetMethod("UsableSave",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{pending}),
                    "A committed full basket is a valid pending-completion save rather than discarded corrupt progress.");
                game.OpenLevel(1,pending);basketMotion=game.levelView.Find("UI/Top/RoomHud/Baskets/Basket0").GetComponent<RoomBasketComplete>();
                Require(basketMotion.Busy && game.Progress.basketOrders[0]==0 && game.Dialog=="",
                    "Reopening that JSON resumes the held old basket completion without losing the once-collected item or advancing early.");
                game.OpenLevel(3);step++;wait=EditorApplication.timeSinceStartup+.15;break;
            case 7:
                if(EditorApplication.timeSinceStartup<wait)return;
                Require(!basketMotion.Busy && !basketMotion.transform.Find("BasketCompletionEffects") && !basketMotion.Lid.transform.Find("LidFlash") &&
                    game.LevelNumber==3 && game.Progress.nextOrder==2 && game.Progress.coins==1000,
                    "Changing rooms cancels the old callbacks and destroys its attached stamp/flash/particles before they can modify the new board.");
                var lastLevel=RoomCatalog.Level(1);int last=lastLevel.Orders.Length-1;
                basketTarget=Array.FindLastIndex(lastLevel.Items,item=>int.Parse(item.Id.Split('-')[0])==lastLevel.Orders[last].Type);
                var terminal=new RoomProgress{level=1,seconds=180,started=true,pinchLearned=true,basketOrders=new[]{last,-1},
                    basketCounts=new[]{lastLevel.Orders[last].Count-1,0},nextOrder=lastLevel.Orders.Length,
                    removed=Enumerable.Range(0,lastLevel.Items.Length).Where(i=>i!=basketTarget).ToList()};
                game.OpenLevel(1,terminal);game.Tap(game.PiecePosition(basketTarget));sawTerminalSequence=false;
                Require(game.Dialog=="" && game.Progress.basketOrders[0]==last,"The final room item also waits for landing and the original completion instead of opening rewards on tap.");
                step++;break;
            case 8:
                if(game.Dialog!="LevelWinDialog")
                {
                    if(basketMotion.Busy)
                    {
                        if(game.Progress.basketOrders[0]<0)throw new InvalidOperationException("The terminal order advanced before its sequence ended.");
                        if(!sawTerminalSequence)report.Add("The terminal sequence still holds its full old order.");sawTerminalSequence=true;
                    }
                    return;
                }
                Require(sawTerminalSequence && game.Progress.basketOrders.All(order=>order<0) && game.Progress.coins==1000 && errors.Count==0,
                    "The terminal completion releases the last operation, then opens the existing win flow once without pre-crediting its reward.");
                report.Add("Scope: one seeded next-order completion with two queued tray items and one unmatched compaction, one pending-full-basket JSON reopen/cancellation, one terminal completion. Cached same-build native methods and original assets define expected phases. No full route, 200-room replay, production service, device input or APK.");
                Finish(0);break;
        }
    }
}
