using UnityEngine;

namespace LxHdCode {
[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "LargeCash", sourceAssembly: "Assembly-CSharp", sourceClassName: "SourceIdentity")]
public sealed class OriginSignature : MonoBehaviour {
    public string sourceAsset;
    public int sourceObject;
    [TextArea(2,12)] public string components;
    internal bool EmphasisEntry,ContainsFallback;
    internal bool CapturedTypeface;internal Font InitialTypeface;
    string latestTypefaceCopy;
    void OnEnable(){SessionCopy.Use(this);}
    void LateUpdate(){if(EmphasisEntry&&TryGetComponent<UnityEngine.UI.Text>(out var captionEntry)&&captionEntry.text!=latestTypefaceCopy){latestTypefaceCopy=captionEntry.text;SessionCopy.UseTypeface(captionEntry,ContainsFallback);}}
}
}
