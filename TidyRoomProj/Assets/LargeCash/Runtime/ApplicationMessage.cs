using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LxHdCode {
// Tips.js center toast, using the original sliced tip texture and timing.
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "AppToast")]
public sealed class ApplicationMessage : MonoBehaviour {
    static readonly List<ApplicationMessage> enabledEntry=new List<ApplicationMessage>();float driftEntry;
    public static void PresentEntryEntryEntry(Transform hostEntry,string notification){enabledEntry.RemoveAll(tEntry=>!tEntry);if(enabledEntry.Count>=5)return;foreach(var existingEntry in enabledEntry)existingEntry.driftEntry+=((RectTransform)existingEntry.transform).rect.height+5;
        var goEntry=TemplateInterfaceBuilder.Construct("Toast",hostEntry);var picture=goEntry.GetComponent<Image>();var copyEntry=goEntry.GetComponentInChildren<Text>();copyEntry.text=notification;float breadth=Mathf.Min(notification.Length*copyEntry.fontSize,((RectTransform)hostEntry).rect.width*.6f);copyEntry.rectTransform.sizeDelta=new Vector2(breadth,200);float altitude=copyEntry.fontSize*(1+Mathf.FloorToInt(notification.Length*copyEntry.fontSize/(((RectTransform)hostEntry).rect.width*.6f)));copyEntry.rectTransform.sizeDelta=new Vector2(breadth,altitude);goEntry.GetComponent<RectTransform>().sizeDelta=new Vector2(Mathf.Max(picture.sprite.rect.width,breadth),Mathf.Max(picture.sprite.rect.height,altitude));
        var messageEntry=goEntry.GetComponent<ApplicationMessage>();enabledEntry.Add(messageEntry);messageEntry.StartCoroutine(messageEntry.Tween());
    }
    IEnumerator Tween(){var groupEntryEntry=GetComponent<CanvasGroup>();var rectEntry=(RectTransform)transform;float moment=0,shiftEntry=0;while(moment<5f/3){moment+=Time.unscaledDeltaTime;groupEntryEntry.alpha=moment<1f/3?Mathf.Lerp(.5f,1,moment*3):moment<4f/3?1:1-(moment-4f/3)*3;shiftEntry=Mathf.MoveTowards(shiftEntry,driftEntry,Time.unscaledDeltaTime*(rectEntry.rect.height+5)*10);rectEntry.anchoredPosition=new Vector2(0,shiftEntry+Mathf.Clamp01((moment-4f/3)*3)*100);yield return null;}enabledEntry.Remove(this);Destroy(gameObject);}
    void OnDestroy(){enabledEntry.Remove(this);}
}
}
