using UnityEngine;

namespace LargeCash {
public sealed class SourceIdentity : MonoBehaviour {
    public string sourceAsset;
    public int sourceObject;
    [TextArea(2,12)] public string components;
    internal bool Emphasis,HasFallback;
    internal bool CapturedFont;internal Font OriginalFont;
    string lastFontText;
    void OnEnable(){GameText.Apply(this);}
    void LateUpdate(){if(Emphasis&&TryGetComponent<UnityEngine.UI.Text>(out var label)&&label.text!=lastFontText){lastFontText=label.text;GameText.ApplyFont(label,HasFallback);}}
}
}
