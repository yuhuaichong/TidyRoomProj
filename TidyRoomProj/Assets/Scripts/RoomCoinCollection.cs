using System.Collections;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        GameObject coinCollection;
        Coroutine coinCollectionRoutine;
        sealed class RewardCoin
        {
            public Transform view,shadow;
            public SpriteRenderer face;
            public Animator animator;
            public Vector3 start,shadowStart;
            public float appear,depart;
            public bool launched,arrived;
        }
        void ClearCoinCollection()
        {
            if(coinCollectionRoutine!=null)StopCoroutine(coinCollectionRoutine);
            coinCollectionRoutine=null;
            if(coinCollection)Destroy(coinCollection);
            coinCollection=null;
        }
        void StartCoinCollection(int amount,int before)
        {
            ClearCoinCollection();
            coinCollectionRoutine=StartCoroutine(CollectRewardCoins(amount,before));
        }
        IEnumerator CollectRewardCoins(int amount,int before)
        {
            var owner=home;
            var button=owner.Find(HomePagePath+"/TopUI/CoinsButton/Button/PressDownTransform");
            var target=button.Find("Icon");
            var balance=button.Find("Text").GetComponent<WorldLabel>();
            balance.Set(before.ToString());
            coinCollection=Instantiate(Resources.Load<GameObject>("Views/CoinCollectAnimation"));
            coinCollection.name="CoinCollectAnimation";
            var root=coinCollection.transform;
            var text=root.Find("Root/Text");
            text.GetComponent<WorldLabel>().Set("+"+amount);
            var caption=text.GetComponent<TMPro.TextMeshPro>();
            var coins=new RewardCoin[7];
            for(int i=0;i<coins.Length;i++)
            {
                var view=Instantiate(Resources.Load<GameObject>("Views/CoinView"),root,false).transform;
                view.name="RewardCoin";
                coins[i]=new RewardCoin{view=view,face=view.Find("Base").GetComponent<SpriteRenderer>(),
                    shadow=view.Find("Shadow"),animator=view.GetComponent<Animator>(),
                    start=new Vector3(Random.Range(-.3f,.3f),-.02f*i+Random.Range(-.3f,.3f),0),
                    appear=i*(.07f+Random.Range(0,.01f))};
                var coin=coins[i];
                coin.shadowStart=coin.shadow.localPosition;coin.depart=coin.appear+.4f+Random.Range(0,.05f);
                coin.view.localPosition=coin.start;coin.view.localScale=Vector3.zero;
                coin.face.sortingOrder+=i;coin.animator.speed=.5f;
            }
            Sound(AudioClipType.CoinAppear);
            int arrived=0;
            for(float elapsed=0;owner && owner==home && arrived<7;elapsed+=Time.deltaTime)
            {
                text.localPosition=Vector3.up*(2*Mathf.Pow(Mathf.Clamp01(elapsed/2),2));
                text.localScale=Vector3.one*Mathf.Sin(Mathf.Clamp01(elapsed/.5f)*Mathf.PI*.5f);
                float opacity=elapsed<1?1-Mathf.Pow(1-elapsed,2):elapsed<1.5f?1:Mathf.Pow(1-Mathf.Clamp01((elapsed-1.5f)/.5f),2);
                caption.color=new Color(1,1,1,opacity);
                foreach(var coin in coins)
                {
                    if(coin.arrived)continue;
                    float appearance=Mathf.Clamp01((elapsed-coin.appear)/.4f);
                    coin.view.localScale=Vector3.one*Mathf.Sin(appearance*Mathf.PI*.5f);
                    coin.face.color=new Color(1,1,1,1-(1-appearance)*(1-appearance));
                    if(elapsed<coin.depart)continue;
                    if(!coin.launched)
                    {coin.launched=true;coin.animator.speed=1;coin.animator.Play("Flip",0,Random.Range(0,.1f));}
                    float t=Mathf.Clamp01(elapsed-coin.depart);
                    // Native CoinView: X InQuad; Y and shadow InBack with overshoot 1; duration 1 second.
                    float back=t*t*(2*t-1);
                    var destination=target.position;
                    coin.view.position=new Vector3(Mathf.LerpUnclamped(coin.start.x,destination.x,t*t),
                        Mathf.LerpUnclamped(coin.start.y,destination.y,back),destination.z);
                    coin.shadow.localPosition=Vector3.LerpUnclamped(coin.shadowStart,Vector3.zero,back);
                    if(t<1)continue;
                    coin.arrived=true;arrived++;Destroy(coin.view.gameObject);
                    Sound(AudioClipType.CoinHit);
                    PlayInventoryHit(target,1.95f,true);
                    balance.Set((before+(amount/7)*arrived).ToString());
                }
                yield return null;
            }
            if(owner && owner==home)RefreshCurrencyDisplays();
            if(coinCollection)Destroy(coinCollection);
            coinCollection=null;coinCollectionRoutine=null;
        }
    }
}
