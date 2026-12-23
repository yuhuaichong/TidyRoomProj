using UnityEngine;
using UnityEngine.UI;
namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "PrefabSwitchView")]
public sealed class TemplateTogglePanel : MonoBehaviour {
    public RectTransform onPosition,offPosition;
    public RectTransform[] movingParts;
    public Image background;
    public Sprite onSprite,offSprite;
    public void Use(bool entryEntryEntry){
        var location=entryEntryEntry?onPosition:offPosition;
        foreach(var partEntry in movingParts)partEntry.anchoredPosition=new Vector2(location.anchoredPosition.x,partEntry.anchoredPosition.y);
        background.sprite=entryEntryEntry?onSprite:offSprite;
    }
}
}
