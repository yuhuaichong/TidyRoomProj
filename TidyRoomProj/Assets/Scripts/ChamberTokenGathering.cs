using System.Collections;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        GameObject tokenGathering;
        Coroutine tokenGatheringRoutine;
        sealed class PrizeToken
        {
            public Transform view,shadow;
            public SpriteRenderer face;
            public Animator animator;
            public Vector3 start,shadowStart;
            public float appear,depart;
            public bool launched,arrived;
        }
        void ResetTokenGathering()
        {
            if(tokenGatheringRoutine!=null)StopCoroutine(tokenGatheringRoutine);
            tokenGatheringRoutine=null;
            if(tokenGathering)Destroy(tokenGathering);
            tokenGathering=null;
        }
        void BeginTokenGathering(int quantity,int earlier)
        {
            ResetTokenGathering();
            tokenGatheringRoutine=StartCoroutine(CollectPrizeTokens(quantity,earlier));
        }
        IEnumerator CollectPrizeTokens(int quantity,int earlier)
        {
            var ownerEntry=homeEntry;
            var controlEntry=ownerEntry.Find(HomePageRoute+"/TopUI/CoinsButton/Button/PressDownTransform");
            var destinationEntryEntry=controlEntry.Find("Icon");
            var balanceEntry=controlEntry.Find("Text").GetComponent<SceneCaption>();
            balanceEntry.Assign(earlier.ToString());
            tokenGathering=Instantiate(Resources.Load<GameObject>("Views/CoinCollectAnimation"));
            tokenGathering.name="CoinCollectAnimation";
            var baseEntry=tokenGathering.transform;
            var copyEntry=baseEntry.Find("Root/Text");
            copyEntry.GetComponent<SceneCaption>().Assign("+"+quantity);
            var legend=copyEntry.GetComponent<TMPro.TextMeshPro>();
            var tokens=new PrizeToken[7];
            for(int iEntry=0;iEntry<tokens.Length;iEntry++)
            {
                var panelEntry=Instantiate(Resources.Load<GameObject>("Views/CoinView"),baseEntry,false).transform;
                panelEntry.name="RewardCoin";
                tokens[iEntry]=new PrizeToken{view=panelEntry,face=panelEntry.Find("Base").GetComponent<SpriteRenderer>(),
                    shadow=panelEntry.Find("Shadow"),animator=panelEntry.GetComponent<Animator>(),
                    start=new Vector3(Random.Range(-.3f,.3f),-.02f*iEntry+Random.Range(-.3f,.3f),0),
                    appear=iEntry*(.07f+Random.Range(0,.01f))};
                var tokenEntry=tokens[iEntry];
                tokenEntry.shadowStart=tokenEntry.shadow.localPosition;tokenEntry.depart=tokenEntry.appear+.4f+Random.Range(0,.05f);
                tokenEntry.view.localPosition=tokenEntry.start;tokenEntry.view.localScale=Vector3.zero;
                tokenEntry.face.sortingOrder+=iEntry;tokenEntry.animator.speed=.5f;
            }
            Audio(SoundSampleKind.TokenAppear);
            int arrivedEntry=0;
            for(float passedEntry=0;ownerEntry && ownerEntry==homeEntry && arrivedEntry<7;passedEntry+=Time.deltaTime)
            {
                copyEntry.localPosition=Vector3.up*(2*Mathf.Pow(Mathf.Clamp01(passedEntry/2),2));
                copyEntry.localScale=Vector3.one*Mathf.Sin(Mathf.Clamp01(passedEntry/.5f)*Mathf.PI*.5f);
                float opacityEntry=passedEntry<1?1-Mathf.Pow(1-passedEntry,2):passedEntry<1.5f?1:Mathf.Pow(1-Mathf.Clamp01((passedEntry-1.5f)/.5f),2);
                legend.color=new Color(1,1,1,opacityEntry);
                foreach(var tokenEntry in tokens)
                {
                    if(tokenEntry.arrived)continue;
                    float appearanceEntry=Mathf.Clamp01((passedEntry-tokenEntry.appear)/.4f);
                    tokenEntry.view.localScale=Vector3.one*Mathf.Sin(appearanceEntry*Mathf.PI*.5f);
                    tokenEntry.face.color=new Color(1,1,1,1-(1-appearanceEntry)*(1-appearanceEntry));
                    if(passedEntry<tokenEntry.depart)continue;
                    if(!tokenEntry.launched)
                    {tokenEntry.launched=true;tokenEntry.animator.speed=1;tokenEntry.animator.Play("Flip",0,Random.Range(0,.1f));}
                    float tEntry=Mathf.Clamp01(passedEntry-tokenEntry.depart);
                    // Native CoinView: X InQuad; Y and shadow InBack with overshoot 1; duration 1 second.
                    float backEntry=tEntry*tEntry*(2*tEntry-1);
                    var destinationEntry=destinationEntryEntry.position;
                    tokenEntry.view.position=new Vector3(Mathf.LerpUnclamped(tokenEntry.start.x,destinationEntry.x,tEntry*tEntry),
                        Mathf.LerpUnclamped(tokenEntry.start.y,destinationEntry.y,backEntry),destinationEntry.z);
                    tokenEntry.shadow.localPosition=Vector3.LerpUnclamped(tokenEntry.shadowStart,Vector3.zero,backEntry);
                    if(tEntry<1)continue;
                    tokenEntry.arrived=true;arrivedEntry++;Destroy(tokenEntry.view.gameObject);
                    Audio(SoundSampleKind.TokenHit);
                    RunStockHit(destinationEntryEntry,1.95f,true);
                    balanceEntry.Assign((earlier+(quantity/7)*arrivedEntry).ToString());
                }
                yield return null;
            }
            if(ownerEntry && ownerEntry==homeEntry)RenewCurrencyDisplays();
            if(tokenGathering)Destroy(tokenGathering);
            tokenGathering=null;tokenGatheringRoutine=null;
        }
    }
}
