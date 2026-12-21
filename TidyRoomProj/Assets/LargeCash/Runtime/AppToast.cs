using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LargeCash {
// Tips.js center toast, using the original sliced tip texture and timing.
public sealed class AppToast : MonoBehaviour {
    static readonly List<AppToast> active=new List<AppToast>();float drift;
    public static void Show(Transform host,string message){active.RemoveAll(t=>!t);if(active.Count>=5)return;foreach(var existing in active)existing.drift+=((RectTransform)existing.transform).rect.height+5;
        var go=new GameObject("tip",typeof(RectTransform),typeof(Image),typeof(CanvasGroup),typeof(AppToast));go.transform.SetParent(host,false);var image=go.GetComponent<Image>();image.sprite=Resources.Load<Sprite>("LargeCash/Artwork/cocos-module-common/texture/tip");image.type=Image.Type.Sliced;image.raycastTarget=false;
        var labelObject=new GameObject("lab",typeof(RectTransform),typeof(Text));labelObject.transform.SetParent(go.transform,false);var text=labelObject.GetComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontStyle=FontStyle.Bold;text.fontSize=30;text.alignment=TextAnchor.MiddleCenter;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;text.text=message;float width=Mathf.Min(message.Length*30,((RectTransform)host).rect.width*.6f);text.rectTransform.sizeDelta=new Vector2(width,200);float height=30*(1+Mathf.FloorToInt(message.Length*30/(((RectTransform)host).rect.width*.6f)));text.lineSpacing=35f/30;text.rectTransform.sizeDelta=new Vector2(width,height);go.GetComponent<RectTransform>().sizeDelta=new Vector2(Mathf.Max(image.sprite.rect.width,width),Mathf.Max(image.sprite.rect.height,height));
        var toast=go.GetComponent<AppToast>();active.Add(toast);toast.StartCoroutine(toast.Animate());
    }
    IEnumerator Animate(){var group=GetComponent<CanvasGroup>();var rect=(RectTransform)transform;float time=0,offset=0;while(time<5f/3){time+=Time.unscaledDeltaTime;group.alpha=time<1f/3?Mathf.Lerp(.5f,1,time*3):time<4f/3?1:1-(time-4f/3)*3;offset=Mathf.MoveTowards(offset,drift,Time.unscaledDeltaTime*(rect.rect.height+5)*10);rect.anchoredPosition=new Vector2(0,offset+Mathf.Clamp01((time-4f/3)*3)*100);yield return null;}active.Remove(this);Destroy(gameObject);}
    void OnDestroy(){active.Remove(this);}
}
}
